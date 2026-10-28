using System;
using System.Linq;
using Camouflage.Configs;
using Camouflage.Utils;
using Hints;
using LabApi.Features.Wrappers;
using UserSettings.ServerSpecific;

namespace Camouflage
{
    // Клавиша «повернуть предмет» в меню «Настройки сервера» (Server-Specific Settings)
    // Игрок может переназначить её в меню; сервер получает только факт нажатия
    // Свои настройки добавляются к общим не затирая чужие (например меню других плагинов)
    public sealed class KeybindMenu
    {
        private readonly PluginConfig _config;
        private SSGroupHeader _header;
        private SSKeybindSetting _keybind;
        private bool _registered;

        public KeybindMenu(PluginConfig config)
        {
            _config = config;
        }

        // Хинт с клавишей: {key} заменяется на параметр который клиент сам подставит
        // Сервер не знает какую клавишу назначил игрок а клиент знает и покажет её или «клавиша не назначена»
        // По умолчанию клавиша НЕ назначена: default_key только предлагается в меню
        // С HintServiceMeow параметр клиента не работает: {key} = hint_key_name или default_key
        public void SendHint(Player player, string text, float duration)
        {
            if (player == null || player.IsDestroyed || string.IsNullOrEmpty(text))
                return;

            if (HintSender.UseMeow || !text.Contains("{key}"))
            {
                string key = string.IsNullOrWhiteSpace(_config.HintKeyName) ? _config.DefaultKey.ToString() : _config.HintKeyName;
                HintSender.Show(player, text.Replace("{key}", key), duration);
                return;
            }

            // Фигурные скобки в тексте экранируются: хинт форматируется через string.Format
            string format = text.Replace("{", "{{").Replace("}", "}}").Replace("{{key}}", "{0}");
            player.SendHint(format, new HintParameter[] { new SSKeybindHintParameter(_config.KeybindId, "{0}") }, null, duration);
        }

        public void Register()
        {
            if (_registered)
                return;

            _header = new SSGroupHeader(_config.SettingsHeaderId, _config.SettingsHeaderLabel);
            _keybind = new SSKeybindSetting(_config.KeybindId, _config.KeybindLabel, _config.DefaultKey, preventInteractionOnGui: true, allowSpectatorTrigger: false, hint: _config.KeybindHint);

            ServerSpecificSettingBase[] existing = ServerSpecificSettingsSync.DefinedSettings ?? Array.Empty<ServerSpecificSettingBase>();
            ServerSpecificSettingsSync.DefinedSettings = existing
                .Where(s => s.SettingId != _config.SettingsHeaderId && s.SettingId != _config.KeybindId)
                .Concat(new ServerSpecificSettingBase[] { _header, _keybind })
                .ToArray();

            ServerSpecificSettingsSync.ServerOnSettingValueReceived += OnValueReceived;
            _registered = true;
        }

        public void Unregister()
        {
            if (!_registered)
                return;

            ServerSpecificSettingsSync.ServerOnSettingValueReceived -= OnValueReceived;
            ServerSpecificSettingsSync.DefinedSettings = (ServerSpecificSettingsSync.DefinedSettings ?? Array.Empty<ServerSpecificSettingBase>())
                .Where(s => !ReferenceEquals(s, _header) && !ReferenceEquals(s, _keybind))
                .ToArray();

            _registered = false;
        }

        // Нажатие клавиши (отпускание тоже присылается но нам не нужно)
        private void OnValueReceived(ReferenceHub hub, ServerSpecificSettingBase setting)
        {
            if (hub == null || !(setting is SSKeybindSetting keybind) || keybind.SettingId != _config.KeybindId || !keybind.SyncIsPressed)
                return;

            Player player = Player.Get(hub);
            int orientation = CamouflageManager.NextOrientation(player);
            if (orientation < 0)
                return;

            var names = _config.Texts.OrientationNames;
            string name = names != null && orientation < names.Count ? names[orientation] : (orientation + 1).ToString();
            HintSender.Show(player, _config.Texts.RotatedHint?.Replace("{orientation}", name), 1.5f);
        }
    }
}
