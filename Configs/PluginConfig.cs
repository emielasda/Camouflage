using System.Collections.Generic;
using System.ComponentModel;

namespace Camouflage.Configs
{
    // Конфиг плагина (configs/<порт>/Camouflage/config.yml)
    public sealed class PluginConfig
    {
        [Description("Включён ли плагин")]
        public bool IsEnabled { get; set; } = true;

        [Description("Подробные логи в консоль сервера")]
        public bool Debug { get; set; } = false;

        [Description("Масштаб игрока для предметов которых нет в item_scales")]
        public float DefaultScale { get; set; } = 0.3f;

        [Description("Минимальный масштаб: меньше игрок проваливается сквозь пол и застревает")]
        public float MinScale { get; set; } = 0.1f;

        [Description("Масштаб игрока для конкретных предметов")]
        public Dictionary<ItemType, float> ItemScales { get; set; } = new Dictionary<ItemType, float>
        {
            [ItemType.Coin] = 0.15f,
            [ItemType.KeycardJanitor] = 0.15f,
            [ItemType.Painkillers] = 0.2f,
            [ItemType.Medkit] = 0.3f,
            [ItemType.Adrenaline] = 0.25f,
            [ItemType.GrenadeHE] = 0.25f,
            [ItemType.GunCOM15] = 0.3f,
            [ItemType.GunE11SR] = 0.45f,
            [ItemType.MicroHID] = 0.5f,
            [ItemType.ArmorHeavy] = 0.5f,
        };

        [Description("Высота предмета над ногами игрока м")]
        public float ItemOffset { get; set; } = 0.05f;

        [Description("Как часто предмет догоняет игрока с")]
        public float FollowInterval { get; set; } = 0.05f;

        [Description("Сглаживание движения предмета (0.1 - плавно и с отставанием; 1 - без сглаживания)")]
        public float FollowSmoothing { get; set; } = 0.6f;

        [Description("Прятать ник; бейдж; роль и Custom Info при наведении на игрока")]
        public bool HideNickname { get; set; } = true;

        [Description("Запрет стрелять; использовать; бросать и выбрасывать предметы")]
        public bool BlockItemUsage { get; set; } = true;

        [Description("Запрет открывать двери; лифты; шкафы и нажимать кнопки")]
        public bool BlockInteractions { get; set; } = false;

        [Description("Может ли замаскированный игрок говорить")]
        public bool KeepVoice { get; set; } = true;

        [Description("Множитель урона по замаскированному игроку")]
        public float DamageMultiplier { get; set; } = 1f;

        [Description("Сколько игроков может быть замаскировано одновременно")]
        public int MaxCamouflaged { get; set; } = 20;

        [Description("Предметы в которые превращать нельзя")]
        public List<ItemType> BlacklistedItems { get; set; } = new List<ItemType>
        {
            ItemType.None,
            ItemType.SCP330,
            ItemType.SCP244a,
            ItemType.SCP244b,
            ItemType.DebugRagdollMover,
            ItemType.KeycardCustomTaskForce,
            ItemType.KeycardCustomSite02,
            ItemType.KeycardCustomManagement,
            ItemType.KeycardCustomMetalCase,
        };

        [Description("Не пускать замаскированных туда куда не пройдёт обычный игрок (под ворота; в щели; за текстуры)")]
        public bool BlockSmallPassages { get; set; } = true;

        [Description("Как часто проверять позицию замаскированных с")]
        public float PositionCheckInterval { get; set; } = 0.5f;

        [Description("Высота прохода в которую пролезает обычный игрок присев м")]
        public float ClearanceHeight { get; set; } = 1.3f;

        [Description("Короткий эффект «пуф» на месте смерти замаскированного")]
        public bool DeathPuff { get; set; } = true;

        [Description("Сколько секунд висят хинты")]
        public float HintDuration { get; set; } = 4f;

        [Description("Показывать хинты через HintServiceMeow (если он установлен)")]
        public bool UseHintServiceMeow { get; set; } = true;

        [Description("HintServiceMeow: высота хинта (0 - верх экрана; 1080 - низ)")]
        public float HintPositionY { get; set; } = 750f;

        [Description("HintServiceMeow: размер шрифта хинта")]
        public int HintFontSize { get; set; } = 24;

        [Description("Тексты хинтов и ответов команды")]
        public Texts Texts { get; set; } = new Texts();
    }
}
