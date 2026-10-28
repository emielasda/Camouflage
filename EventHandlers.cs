using System.Collections.Generic;
using Camouflage.Configs;
using Camouflage.Utils;
using LabApi.Events.Arguments.Interfaces;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;

namespace Camouflage
{
    // Отмена подбора пикапов камуфляжа; блокировка действий замаскированных; автоснятие
    public static class EventHandlers
    {
        // Хинт «Ты замаскирован» не чаще раза в это время (стрельба шлёт событие каждый выстрел)
        private const float BlockedHintCooldown = 1.5f;

        private static readonly Dictionary<Player, float> LastBlockedHint = new Dictionary<Player, float>();

        private static PluginConfig Config => Plugin.Instance?.Config;

        public static void Subscribe()
        {
            // Пикап камуфляжа нельзя подобрать никому и 914 его не трогает
            PlayerEvents.SearchingPickup += OnSearchingPickup;
            PlayerEvents.PickingUpItem += OnPickingUp;
            PlayerEvents.PickingUpArmor += OnPickingUp;
            PlayerEvents.PickingUpAmmo += OnPickingUp;
            PlayerEvents.PickingUpScp330 += OnPickingUp;
            Scp914Events.ProcessingPickup += OnScp914ProcessingPickup;

            // Предметы
            PlayerEvents.ChangingItem += OnChangingItem;
            PlayerEvents.UsingItem += BlockUsage;
            PlayerEvents.ShootingWeapon += BlockUsage;
            PlayerEvents.DryFiringWeapon += BlockUsage;
            PlayerEvents.ReloadingWeapon += BlockUsage;
            PlayerEvents.UnloadingWeapon += BlockUsage;
            PlayerEvents.ThrowingProjectile += BlockUsage;
            PlayerEvents.ThrowingItem += BlockUsage;
            PlayerEvents.DroppingItem += BlockUsage;
            PlayerEvents.DroppingAmmo += BlockUsage;
            PlayerEvents.FlippingCoin += BlockUsage;
            PlayerEvents.TogglingFlashlight += BlockUsage;
            PlayerEvents.TogglingWeaponFlashlight += BlockUsage;
            PlayerEvents.Cuffing += BlockUsage;

            // Взаимодействия с картой
            PlayerEvents.InteractingDoor += BlockInteraction;
            PlayerEvents.InteractingElevator += BlockInteraction;
            PlayerEvents.InteractingLocker += BlockInteraction;
            PlayerEvents.InteractingGenerator += BlockInteraction;
            PlayerEvents.InteractingScp330 += BlockInteraction;
            PlayerEvents.InteractingWarheadLever += BlockInteraction;
            PlayerEvents.UnlockingWarheadButton += BlockInteraction;
            PlayerEvents.InteractingShootingTarget += BlockInteraction;
            PlayerEvents.SearchingToy += BlockInteraction;
            PlayerEvents.UsingIntercom += BlockInteraction;

            PlayerEvents.SendingVoiceMessage += OnSendingVoiceMessage;
            PlayerEvents.Hurting += OnHurting;

            // Автоснятие
            PlayerEvents.ChangingRole += OnChangingRole;
            PlayerEvents.Cuffed += OnCuffed;
            PlayerEvents.Left += OnLeft;
        }

        public static void Unsubscribe()
        {
            PlayerEvents.SearchingPickup -= OnSearchingPickup;
            PlayerEvents.PickingUpItem -= OnPickingUp;
            PlayerEvents.PickingUpArmor -= OnPickingUp;
            PlayerEvents.PickingUpAmmo -= OnPickingUp;
            PlayerEvents.PickingUpScp330 -= OnPickingUp;
            Scp914Events.ProcessingPickup -= OnScp914ProcessingPickup;

            PlayerEvents.ChangingItem -= OnChangingItem;
            PlayerEvents.UsingItem -= BlockUsage;
            PlayerEvents.ShootingWeapon -= BlockUsage;
            PlayerEvents.DryFiringWeapon -= BlockUsage;
            PlayerEvents.ReloadingWeapon -= BlockUsage;
            PlayerEvents.UnloadingWeapon -= BlockUsage;
            PlayerEvents.ThrowingProjectile -= BlockUsage;
            PlayerEvents.ThrowingItem -= BlockUsage;
            PlayerEvents.DroppingItem -= BlockUsage;
            PlayerEvents.DroppingAmmo -= BlockUsage;
            PlayerEvents.FlippingCoin -= BlockUsage;
            PlayerEvents.TogglingFlashlight -= BlockUsage;
            PlayerEvents.TogglingWeaponFlashlight -= BlockUsage;
            PlayerEvents.Cuffing -= BlockUsage;

            PlayerEvents.InteractingDoor -= BlockInteraction;
            PlayerEvents.InteractingElevator -= BlockInteraction;
            PlayerEvents.InteractingLocker -= BlockInteraction;
            PlayerEvents.InteractingGenerator -= BlockInteraction;
            PlayerEvents.InteractingScp330 -= BlockInteraction;
            PlayerEvents.InteractingWarheadLever -= BlockInteraction;
            PlayerEvents.UnlockingWarheadButton -= BlockInteraction;
            PlayerEvents.InteractingShootingTarget -= BlockInteraction;
            PlayerEvents.SearchingToy -= BlockInteraction;
            PlayerEvents.UsingIntercom -= BlockInteraction;

            PlayerEvents.SendingVoiceMessage -= OnSendingVoiceMessage;
            PlayerEvents.Hurting -= OnHurting;

            PlayerEvents.ChangingRole -= OnChangingRole;
            PlayerEvents.Cuffed -= OnCuffed;
            PlayerEvents.Left -= OnLeft;

            LastBlockedHint.Clear();
        }

        public static void Reset() => LastBlockedHint.Clear();

        private static void OnSearchingPickup(PlayerSearchingPickupEventArgs ev)
        {
            if (CamouflageManager.IsCamouflagePickup(ev.Pickup))
                ev.IsAllowed = false;
        }

        private static void OnPickingUp<T>(T ev) where T : IPickupEvent, ICancellableEvent
        {
            if (CamouflageManager.IsCamouflagePickup(ev.Pickup))
                ev.IsAllowed = false;
        }

        private static void OnScp914ProcessingPickup(Scp914ProcessingPickupEventArgs ev)
        {
            if (CamouflageManager.IsCamouflagePickup(ev.Pickup))
                ev.IsAllowed = false;
        }

        // Достать предмет в руки нельзя: убрать в инвентарь можно
        private static void OnChangingItem(PlayerChangingItemEventArgs ev)
        {
            if (ev.NewItem != null && Config != null && Config.BlockItemUsage && CamouflageManager.IsCamouflaged(ev.Player))
                Deny(ev);
        }

        private static void BlockUsage<T>(T ev) where T : IPlayerEvent, ICancellableEvent
        {
            if (Config != null && Config.BlockItemUsage && CamouflageManager.IsCamouflaged(ev.Player))
                Deny(ev);
        }

        private static void BlockInteraction<T>(T ev) where T : IPlayerEvent, ICancellableEvent
        {
            if (Config != null && Config.BlockInteractions && CamouflageManager.IsCamouflaged(ev.Player))
                Deny(ev);
        }

        private static void OnSendingVoiceMessage(PlayerSendingVoiceMessageEventArgs ev)
        {
            if (Config != null && !Config.KeepVoice && CamouflageManager.IsCamouflaged(ev.Player))
                ev.IsAllowed = false;
        }

        private static void OnHurting(PlayerHurtingEventArgs ev)
        {
            if (Config == null || Mathf.Approximately(Config.DamageMultiplier, 1f) || !CamouflageManager.IsCamouflaged(ev.Player))
                return;

            if (ev.DamageHandler is StandardDamageHandler handler)
                handler.Damage *= Mathf.Max(0f, Config.DamageMultiplier);
        }

        // Смерть; побег; смена роли админом: роль ещё старая - масштаб возвращается до смены
        private static void OnChangingRole(PlayerChangingRoleEventArgs ev)
        {
            if (!CamouflageManager.IsCamouflaged(ev.Player))
                return;

            bool died = ev.ChangeReason == RoleChangeReason.Died;
            CamouflageManager.Remove(ev.Player, showHint: true, puff: died);
        }

        private static void OnCuffed(PlayerCuffedEventArgs ev) => CamouflageManager.Remove(ev.Target);

        private static void OnLeft(PlayerLeftEventArgs ev)
        {
            CamouflageManager.Remove(ev.Player, showHint: false);
            LastBlockedHint.Remove(ev.Player);
        }

        private static void Deny<T>(T ev) where T : IPlayerEvent, ICancellableEvent
        {
            ev.IsAllowed = false;

            Player player = ev.Player;
            float now = Time.time;
            if (LastBlockedHint.TryGetValue(player, out float last) && now - last < BlockedHintCooldown)
                return;

            LastBlockedHint[player] = now;
            HintSender.Show(player, Config?.Texts.BlockedHint, 2f);
        }
    }
}
