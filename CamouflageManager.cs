using System;
using System.Collections.Generic;
using System.Linq;
using Camouflage.Configs;
using Camouflage.Utils;
using InventorySystem;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles.FirstPersonControl;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace Camouflage
{
    public enum ApplyResult
    {
        Camouflaged,
        Changed,
        Dead,
        NoBody,
        LimitReached,
        Failed,
    }

    // Все замаскированные игроки: включение; выключение; общая корутина следования и проверка позиции
    public static class CamouflageManager
    {
        // Дальше этого предмет не догоняет плавно а сразу встаёт к игроку (телепорт; лифт)
        private const float SnapDistance = 2.5f;

        // Сдвиг игрока за одну проверку больше этого = телепорт (лифт; SCP-106; админ) - отрезок не проверяется
        private const float TeleportDistance = 6f;

        // Вертикальный сдвиг больше этого = падение; лестница или лифт - отрезок не проверяется
        private const float VerticalSkip = 1f;

        private static readonly Dictionary<Player, CamouflageState> States = new Dictionary<Player, CamouflageState>();
        private static readonly Dictionary<ushort, CamouflageState> BySerial = new Dictionary<ushort, CamouflageState>();

        private static CoroutineHandle _follow;

        public static int Count => States.Count;

        public static IReadOnlyCollection<CamouflageState> All => States.Values;

        private static PluginConfig Config => Plugin.Instance?.Config;

        public static bool IsCamouflaged(Player player) => player != null && States.ContainsKey(player);

        public static bool TryGet(Player player, out CamouflageState state)
        {
            state = null;
            return player != null && States.TryGetValue(player, out state);
        }

        // Пикап принадлежит камуфляжу - его нельзя трогать
        public static bool IsCamouflagePickup(Pickup pickup) => pickup != null && pickup.Serial != 0 && BySerial.ContainsKey(pickup.Serial);

        public static bool IsCamouflagePickup(ushort serial) => serial != 0 && BySerial.ContainsKey(serial);

        // Масштаб игрока для предмета с учётом минимума
        public static float ScaleFor(ItemType item)
        {
            PluginConfig config = Config;
            if (config == null)
                return 0.3f;

            float scale = config.ItemScales != null && config.ItemScales.TryGetValue(item, out float value) ? value : config.DefaultScale;
            return Mathf.Clamp(scale, Mathf.Max(0.01f, config.MinScale), 1f);
        }

        // В этот предмет можно превращать
        public static bool IsAllowedItem(ItemType item)
        {
            if (item == ItemType.None || !InventoryItemLoader.AvailableItems.ContainsKey(item))
                return false;

            return Config?.BlacklistedItems == null || !Config.BlacklistedItems.Contains(item);
        }

        // Превратить игрока или сменить предмет если он уже превращён
        public static ApplyResult Apply(Player player, ItemType item)
        {
            if (player == null || player.IsDestroyed || !player.IsAlive)
                return ApplyResult.Dead;

            if (!(player.RoleBase is IFpcRole))
                return ApplyResult.NoBody;

            PluginConfig config = Config;
            bool existing = States.TryGetValue(player, out CamouflageState state);
            if (!existing && config != null && States.Count >= config.MaxCamouflaged)
                return ApplyResult.LimitReached;

            try
            {
                if (!existing)
                {
                    state = new CamouflageState(player)
                    {
                        OriginalScale = player.Scale,
                        OriginalCustomInfo = player.CustomInfo,
                        OriginalInfoArea = player.InfoArea,
                    };
                }
                else
                {
                    // Смена предмета: старый пикап убираем; исходное состояние не трогаем
                    DestroyPickup(state);
                }

                state.Item = item;
                state.Scale = ScaleFor(item);
                player.Scale = Vector3.one * state.Scale;

                if (!SpawnPickup(state))
                {
                    if (!existing)
                        Restore(state);
                    else
                        Remove(player, showHint: false);

                    return ApplyResult.Failed;
                }

                if (!existing)
                {
                    States[player] = state;
                    state.LastValidPosition = player.Position;
                    state.HasValidPosition = true;

                    if (config != null && config.HideNickname)
                    {
                        player.CustomInfo = string.Empty;
                        player.InfoArea = 0;
                    }

                    // С предметом в руках маленький игрок выдал бы себя
                    if (config != null && config.BlockItemUsage && player.CurrentItem != null)
                        player.CurrentItem = null;
                }

                HintSender.Show(player, Format(config?.Texts.CamouflagedHint, player, item));
                EnsureFollowRunning();
                Logger.Debug($"{player.Nickname} ({player.PlayerId}) -> {item} масштаб {state.Scale}", Plugin.DebugEnabled);
                return existing ? ApplyResult.Changed : ApplyResult.Camouflaged;
            }
            catch (Exception e)
            {
                Logger.Error($"Ошибка превращения {player.Nickname} в {item}: {e}");
                if (state != null)
                {
                    States.Remove(player);
                    Restore(state);
                }

                return ApplyResult.Failed;
            }
        }

        // Снять камуфляж; puff - эффект на месте игрока
        public static bool Remove(Player player, bool showHint = true, bool puff = false)
        {
            if (player == null || !States.TryGetValue(player, out CamouflageState state))
                return false;

            States.Remove(player);
            Vector3 position = Vector3.zero;
            try
            {
                if (!player.IsDestroyed)
                    position = player.Position;
            }
            catch
            {
                // Игрок уже удаляется
            }

            Restore(state);

            if (puff && Config != null && Config.DeathPuff && position != Vector3.zero)
                PuffEffect.Play(position);

            if (showHint)
                HintSender.Show(player, Config?.Texts.RemovedHint);

            Logger.Debug($"Камуфляж снят: {player.Nickname}", Plugin.DebugEnabled);
            return true;
        }

        // Снять со всех; возвращает сколько было
        public static int RemoveAll(bool showHint = true)
        {
            List<Player> players = States.Keys.ToList();
            foreach (Player player in players)
                Remove(player, showHint);

            return players.Count;
        }

        // Рестарт раунда: игроки и пикапы уже удалены игрой - просто забываем
        public static void Forget()
        {
            Timing.KillCoroutines(_follow);
            States.Clear();
            BySerial.Clear();
        }

        // Вернуть игроку масштаб и подпись; удалить пикап
        private static void Restore(CamouflageState state)
        {
            DestroyPickup(state);

            Player player = state.Player;
            if (player == null || player.IsDestroyed)
                return;

            try
            {
                // Масштаб хранится игрой отдельно от роли поэтому возвращаем его до смены роли
                if (player.RoleBase is IFpcRole)
                    player.Scale = state.OriginalScale == Vector3.zero ? Vector3.one : state.OriginalScale;

                if (Config != null && Config.HideNickname)
                {
                    player.InfoArea = state.OriginalInfoArea;
                    player.CustomInfo = state.OriginalCustomInfo ?? string.Empty;
                }
            }
            catch (Exception e)
            {
                Logger.Debug($"Ошибка возврата состояния {player.Nickname}: {e.Message}", Plugin.DebugEnabled);
            }
        }

        private static bool SpawnPickup(CamouflageState state)
        {
            Player player = state.Player;
            Vector3 position = TargetPosition(player);
            Quaternion rotation = TargetRotation(player);

            Pickup pickup = Pickup.Create(state.Item, position, rotation, Vector3.one, networkSpawn: false);
            if (pickup == null)
                return false;

            // Замок: игра сама не даёт его искать; события подбора тоже отменяются
            pickup.IsLocked = true;
            PickupSync.Freeze(pickup);
            pickup.Spawn();
            PickupSync.Send(pickup);

            state.Pickup = pickup;
            state.PickupSerial = pickup.Serial;
            BySerial[pickup.Serial] = state;
            return true;
        }

        private static void DestroyPickup(CamouflageState state)
        {
            if (state.PickupSerial != 0)
                BySerial.Remove(state.PickupSerial);

            Pickup pickup = state.Pickup;
            state.Pickup = null;
            state.PickupSerial = 0;
            try
            {
                if (pickup != null && !pickup.IsDestroyed)
                    pickup.Destroy();
            }
            catch (Exception e)
            {
                Logger.Debug($"Ошибка удаления пикапа: {e.Message}", Plugin.DebugEnabled);
            }
        }

        private static Vector3 TargetPosition(Player player) => MapPhysics.Feet(player) + Vector3.up * (Config?.ItemOffset ?? 0.05f);

        // Предмет смотрит туда же куда игрок (только поворот по Y)
        private static Quaternion TargetRotation(Player player) => Quaternion.Euler(0f, player.Rotation.eulerAngles.y, 0f);

        private static void EnsureFollowRunning()
        {
            if (!_follow.IsRunning)
                _follow = Timing.RunCoroutine(Follow(), Plugin.CoroutineTag);
        }

        // Одна корутина на всех; сама завершается когда замаскированных нет
        private static IEnumerator<float> Follow()
        {
            var buffer = new List<CamouflageState>();
            float checkTimer = 0f;
            while (States.Count > 0)
            {
                PluginConfig config = Config;
                float interval = Mathf.Max(0.02f, config?.FollowInterval ?? 0.05f);
                yield return Timing.WaitForSeconds(interval);

                checkTimer += interval;
                bool checkPositions = config != null && config.BlockSmallPassages && checkTimer >= Mathf.Max(0.1f, config.PositionCheckInterval);
                if (checkPositions)
                    checkTimer = 0f;

                buffer.Clear();
                buffer.AddRange(States.Values);
                foreach (CamouflageState state in buffer)
                {
                    try
                    {
                        Tick(state, config, checkPositions);
                    }
                    catch (Exception e)
                    {
                        Logger.Debug($"Ошибка следования за {state.Player?.Nickname}: {e.Message}", Plugin.DebugEnabled);
                    }
                }
            }
        }

        private static void Tick(CamouflageState state, PluginConfig config, bool checkPosition)
        {
            Player player = state.Player;
            if (player == null || player.IsDestroyed || !player.IsAlive || !(player.RoleBase is IFpcRole))
            {
                // Событие снятия почему-то не пришло - снимаем сами
                if (player == null || player.IsDestroyed)
                {
                    States.Remove(player);
                    DestroyPickup(state);
                }
                else
                {
                    Remove(player);
                }

                return;
            }

            if (checkPosition)
                CheckPosition(state, config);

            // Пикап мог удалить кто-то другой (очистка предметов; другой плагин) - создаём заново
            if (state.Pickup == null || state.Pickup.IsDestroyed)
            {
                DestroyPickup(state);
                SpawnPickup(state);
                return;
            }

            Vector3 target = TargetPosition(player);
            Quaternion rotation = TargetRotation(player);
            Vector3 current = state.Pickup.Position;
            float smoothing = Mathf.Clamp(config?.FollowSmoothing ?? 0.6f, 0.05f, 1f);

            Vector3 next = (current - target).sqrMagnitude > SnapDistance * SnapDistance ? target : Vector3.Lerp(current, target, smoothing);
            Quaternion nextRotation = Quaternion.Slerp(state.Pickup.Rotation, rotation, smoothing);

            // Если предмет уже на месте пакет не шлём
            if ((next - current).sqrMagnitude < 0.00002f && Quaternion.Angle(nextRotation, state.Pickup.Rotation) < 0.5f)
                return;

            PickupSync.Freeze(state.Pickup);
            PickupSync.Move(state.Pickup, next, nextRotation);
        }

        // Маленький игрок не должен проходить туда куда не пройдёт обычный
        // 1) в точке ног должен помещаться обычный игрок присев (капсула ClearanceHeight)
        // 2) между прошлой допустимой точкой и текущей на высоте пояса нет стены или закрытой двери
        // Иначе игрок возвращается в последнюю допустимую точку
        private static void CheckPosition(CamouflageState state, PluginConfig config)
        {
            Player player = state.Player;
            Vector3 position = player.Position;

            // Ноклип - это решение админа
            if (player.IsNoclipEnabled || !state.HasValidPosition)
            {
                state.LastValidPosition = position;
                state.HasValidPosition = true;
                return;
            }

            Vector3 feet = MapPhysics.Feet(player);
            bool valid = MapPhysics.FitsNormalPlayer(feet, config.ClearanceHeight);

            if (valid)
            {
                Vector3 last = state.LastValidPosition;
                Vector3 delta = position - last;
                bool teleported = delta.sqrMagnitude > TeleportDistance * TeleportDistance || Mathf.Abs(delta.y) > VerticalSkip;
                if (!teleported)
                {
                    // Пояс обычного игрока: 0.6 м над ногами; ноги прошлой точки считаем так же как текущие
                    Vector3 waist = Vector3.up * 0.6f;
                    Vector3 lastFeet = last - (position - feet);
                    valid = !MapPhysics.Blocked(lastFeet + waist, feet + waist);
                }
            }

            if (valid)
            {
                state.LastValidPosition = position;
                return;
            }

            player.Position = state.LastValidPosition;
            HintSender.Show(player, config.Texts.BlockedAreaHint, 2f);
            Logger.Debug($"{player.Nickname} возвращён: туда не пролезть", Plugin.DebugEnabled);
        }

        // Подстановка {player} {id} {item} в текст
        public static string Format(string text, Player player, ItemType item)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            return text
                .Replace("{player}", player?.Nickname ?? "?")
                .Replace("{id}", player?.PlayerId.ToString() ?? "?")
                .Replace("{item}", item.ToString());
        }
    }
}
