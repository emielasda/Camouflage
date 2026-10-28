using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Camouflage.Configs;
using CommandSystem;
using InventorySystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;

namespace Camouflage.Commands
{
    // RA-команда (право camouflage.use):
    // cf <id> <предмет> - превратить (id: 5; 3.7.12; * - все живые)
    // cf <id> off - вернуть в норму
    // cf off all - снять со всех
    // cf list - кто превращён
    // cf items - список предметов
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public sealed class CamouflageCommand : ICommand, IUsageProvider
    {
        public const string Permission = "camouflage.use";

        public string Command => "cf";

        public string[] Aliases => new[] { "camouflage" };

        public string Description => "Превратить игрока в предмет: cf <id> <предмет|off>; cf off all; cf list; cf items";

        public string[] Usage => new[] { "id|1.2.3|*|off|list|items", "предмет|off|all" };

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            PluginConfig config = Plugin.Instance?.Config;
            if (config == null || !config.IsEnabled)
            {
                response = config?.Texts.Disabled ?? "Camouflage выключен.";
                return false;
            }

            Texts texts = config.Texts;
            if (!sender.HasPermissions(Permission))
            {
                response = texts.NoPermission.Replace("{query}", Permission);
                return false;
            }

            string first = arguments.Count > 0 ? arguments.At(0).Trim() : string.Empty;
            string second = arguments.Count > 1 ? arguments.At(1).Trim() : string.Empty;

            if (first.Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                response = List(config);
                return true;
            }

            if (first.Equals("items", StringComparison.OrdinalIgnoreCase))
            {
                response = Items(texts);
                return true;
            }

            if (first.Equals("off", StringComparison.OrdinalIgnoreCase) && second.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                response = texts.RemovedAll.Replace("{count}", CamouflageManager.RemoveAll().ToString());
                return true;
            }

            if (arguments.Count < 2)
            {
                response = texts.Usage;
                return false;
            }

            bool off = second.Equals("off", StringComparison.OrdinalIgnoreCase);
            ItemType item = ItemType.None;
            if (!off)
            {
                if (!TryParseItem(second, out item))
                {
                    response = texts.UnknownItem.Replace("{query}", second);
                    return false;
                }

                if (!CamouflageManager.IsAllowedItem(item))
                {
                    response = CamouflageManager.Format(texts.BlacklistedItem, null, item);
                    return false;
                }
            }

            if (!TryParsePlayers(first, out List<Player> players, out string error))
            {
                response = error.Length > 0 ? texts.PlayerNotFound.Replace("{query}", error) : texts.NoPlayers;
                return false;
            }

            var result = new StringBuilder();
            bool anySuccess = false;
            foreach (Player player in players)
            {
                if (result.Length > 0)
                    result.Append('\n');

                if (off)
                {
                    bool removed = CamouflageManager.Remove(player);
                    anySuccess |= removed;
                    result.Append(CamouflageManager.Format(removed ? texts.Removed : texts.NotCamouflaged, player, ItemType.None));
                    continue;
                }

                ApplyResult applied = CamouflageManager.Apply(player, item);
                anySuccess |= applied == ApplyResult.Camouflaged || applied == ApplyResult.Changed;
                result.Append(CamouflageManager.Format(Message(texts, applied), player, item).Replace("{max}", config.MaxCamouflaged.ToString()));
            }

            response = result.ToString();
            return anySuccess;
        }

        private static string Message(Texts texts, ApplyResult result)
        {
            switch (result)
            {
                case ApplyResult.Camouflaged:
                    return texts.Camouflaged;
                case ApplyResult.Changed:
                    return texts.Changed;
                case ApplyResult.Dead:
                    return texts.PlayerDead;
                case ApplyResult.NoBody:
                    return texts.NoBody;
                case ApplyResult.LimitReached:
                    return texts.LimitReached;
                default:
                    return texts.Failed;
            }
        }

        private static string List(PluginConfig config)
        {
            Texts texts = config.Texts;
            if (CamouflageManager.Count == 0)
                return texts.ListEmpty;

            var text = new StringBuilder(texts.ListHeader
                .Replace("{count}", CamouflageManager.Count.ToString())
                .Replace("{max}", config.MaxCamouflaged.ToString()));

            foreach (CamouflageState state in CamouflageManager.All.OrderBy(s => s.Player?.PlayerId ?? 0))
                text.Append($"\n  {state.Player?.PlayerId} {state.Player?.Nickname} - {state.Item} (масштаб {state.Scale:0.##})");

            return text.ToString();
        }

        private static string Items(Texts texts)
        {
            var text = new StringBuilder(texts.ItemsHeader);
            IEnumerable<ItemType> items = Enum.GetValues(typeof(ItemType)).Cast<ItemType>()
                .Where(CamouflageManager.IsAllowedItem)
                .OrderBy(i => (int)i);

            foreach (ItemType item in items)
                text.Append($"\n  {(int)item} - {item} (масштаб {CamouflageManager.ScaleFor(item):0.##})");

            return text.ToString();
        }

        // Предмет: число (ItemType как int) или название без учёта регистра
        private static bool TryParseItem(string query, out ItemType item)
        {
            item = ItemType.None;
            if (int.TryParse(query, out int number))
            {
                if (!Enum.IsDefined(typeof(ItemType), number))
                    return false;

                item = (ItemType)number;
                return true;
            }

            return Enum.TryParse(query, true, out item) && Enum.IsDefined(typeof(ItemType), item);
        }

        // Игроки: * - все живые; иначе ID через точку (3.7.12)
        // error пустой - игроков нет вообще; иначе - что не нашлось
        private static bool TryParsePlayers(string query, out List<Player> players, out string error)
        {
            players = new List<Player>();
            error = string.Empty;

            if (query == "*")
            {
                players.AddRange(Player.ReadyList.Where(p => !p.IsHost && p.IsAlive).OrderBy(p => p.PlayerId));
                return players.Count > 0;
            }

            var missing = new List<string>();
            foreach (string part in query.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(part, out int id) && Player.TryGet(id, out Player player) && !player.IsHost && !players.Contains(player))
                    players.Add(player);
                else if (!int.TryParse(part, out _) || !players.Any(p => p.PlayerId == id))
                    missing.Add(part);
            }

            if (players.Count == 0)
            {
                error = missing.Count > 0 ? string.Join(", ", missing) : query;
                return false;
            }

            return true;
        }
    }
}
