using System;
using Camouflage.Configs;
using Camouflage.Utils;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Loader.Features.Plugins;
using MEC;
using Logger = LabApi.Features.Console.Logger;

namespace Camouflage
{
    // Точка входа LabAPI: подписка на события и очистка
    public sealed class Plugin : Plugin<PluginConfig>
    {
        // Тег всех корутин плагина: на конце раунда убиваются одним вызовом
        public const string CoroutineTag = "Camouflage";

        public static Plugin Instance { get; private set; }

        public static bool DebugEnabled => Instance?.Config?.Debug ?? false;

        // Клавиша поворота предмета в меню «Настройки сервера»
        public KeybindMenu Keybind { get; private set; }

        public override string Name => "Camouflage";

        public override string Description => "Превращение игрока в предмет (прятки в стиле Prop Hunt)";

        public override string Author => "emielasda";

        public override Version Version { get; } = new Version(1, 0, 0);

        public override Version RequiredApiVersion { get; } = new Version(LabApiProperties.CompiledVersion);

        public override void Enable()
        {
            Instance = this;
            if (Config == null || !Config.IsEnabled)
            {
                Logger.Info("Выключен в конфиге.");
                return;
            }

            HintSender.Initialize(Config);
            Keybind = new KeybindMenu(Config);
            Keybind.Register();
            EventHandlers.Subscribe();

            ServerEvents.RoundEnded += OnRoundEnded;
            ServerEvents.RoundRestarted += OnRoundRestarted;
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
        }

        public override void Disable()
        {
            ServerEvents.RoundEnded -= OnRoundEnded;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;

            EventHandlers.Unsubscribe();
            Keybind?.Unregister();
            Keybind = null;
            CamouflageManager.RemoveAll();
            Timing.KillCoroutines(CoroutineTag);
            PuffEffect.Cleanup(safe: true);
            Instance = null;
        }

        // Конец раунда: всех возвращаем в норму штатно
        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            try
            {
                CamouflageManager.RemoveAll();
            }
            catch (Exception e)
            {
                Logger.Error($"Ошибка снятия камуфляжа в конце раунда: {e}");
            }
        }

        // Рестарт: игроков и объекты удалит игра - только забываем
        private void OnRoundRestarted() => Forget();

        private void OnWaitingForPlayers() => Forget();

        private static void Forget()
        {
            Timing.KillCoroutines(CoroutineTag);
            CamouflageManager.Forget();
            PuffEffect.Cleanup(safe: false);
            EventHandlers.Reset();
        }
    }
}
