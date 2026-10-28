using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Camouflage.Configs;
using HintServiceMeow.Core.Enum;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.Core.Utilities;
using LabApi.Features.Wrappers;
using Logger = LabApi.Features.Console.Logger;

namespace Camouflage.Utils
{
    // Все хинты плагина идут через HintServiceMeow чтобы не перебивать хинты других плагинов
    // HintServiceMeow - мягкая зависимость: если её нет хинты уходят обычным SendHint
    public static class HintSender
    {
        // У каждого игрока один хинт плагина: новый заменяет старый
        private const string HintId = "Camouflage";

        public static bool UseMeow { get; private set; }

        public static void Initialize(PluginConfig config)
        {
            bool installed = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name.StartsWith("HintServiceMeow", StringComparison.OrdinalIgnoreCase));
            UseMeow = config.UseHintServiceMeow && installed;
            if (config.UseHintServiceMeow && !installed)
                Logger.Warn("HintServiceMeow не найден: хинты пойдут обычным способом.");
        }

        // duration меньше 0 - из конфига
        public static void Show(Player player, string text, float duration = -1f)
        {
            if (player == null || player.IsDestroyed || player.IsHost || string.IsNullOrEmpty(text))
                return;

            if (duration < 0f)
                duration = Plugin.Instance?.Config?.HintDuration ?? 4f;

            if (UseMeow)
            {
                try
                {
                    ShowMeow(player, text, duration);
                    return;
                }
                catch (Exception e)
                {
                    Logger.Debug($"HintServiceMeow не показал хинт: {e.Message}", Plugin.DebugEnabled);
                }
            }

            player.SendHint(text, duration);
        }

        // Методы с типами HintServiceMeow не инлайнятся: без библиотеки JIT их не трогает и плагин не падает
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ShowMeow(Player player, string text, float duration)
        {
            PlayerDisplay display = PlayerDisplay.Get(player.ReferenceHub);
            if (display == null)
            {
                player.SendHint(text, duration);
                return;
            }

            PluginConfig config = Plugin.Instance?.Config;
            display.RemoveHint(HintId);
            var hint = new Hint
            {
                Id = HintId,
                Text = text,
                FontSize = config?.HintFontSize ?? 24,
                YCoordinate = config?.HintPositionY ?? 750f,
                Alignment = HintAlignment.Center,
            };
            display.ShowHint(hint, duration);
        }
    }
}
