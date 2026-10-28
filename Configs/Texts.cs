using System.Collections.Generic;
using System.ComponentModel;

namespace Camouflage.Configs
{
    // Все тексты плагина
    // Подстановки: {player} - ник; {id} - ID игрока; {item} - предмет; {count} {max} - числа; {query} - что ввёл админ; {key} - клавиша поворота
    public sealed class Texts
    {
        [Description("Хинт игроку после превращения")]
        public string CamouflagedHint { get; set; } = "Ты замаскирован под <color=#7fd17f>{item}</color>. Не двигайся, чтобы тебя не нашли!\n<size=20>{key} - повернуть предмет</size>";

        [Description("Хинт при попытке запрещённого действия")]
        public string BlockedHint { get; set; } = "Ты замаскирован";

        [Description("Хинт после поворота предмета ({orientation} - как он теперь лежит)")]
        public string RotatedHint { get; set; } = "Предмет: {orientation}";

        [Description("Названия положений предмета по порядку")]
        public List<string> OrientationNames { get; set; } = new List<string> { "плашмя", "на боку", "стоя", "вверх ногами" };

        [Description("Хинт при снятии камуфляжа")]
        public string RemovedHint { get; set; } = "Камуфляж снят";

        [Description("Ответы команды")]
        public string Usage { get; set; } = "Использование: cf <id|1.2.3|*> <предмет|off> | cf off all | cf list | cf items";

        public string NoPermission { get; set; } = "Нет прав: {query}.";

        public string Disabled { get; set; } = "Camouflage выключен.";

        public string Camouflaged { get; set; } = "Игрок {player} ({id}) превращён в {item}";

        public string Changed { get; set; } = "Игрок {player} ({id}) теперь {item}";

        public string Removed { get; set; } = "Игрок {player} ({id}) возвращён в нормальное состояние";

        public string NotCamouflaged { get; set; } = "Игрок {player} ({id}) не замаскирован";

        public string RemovedAll { get; set; } = "Камуфляж снят со всех ({count})";

        public string PlayerNotFound { get; set; } = "Игрок не найден: {query}";

        public string NoPlayers { get; set; } = "Нет подходящих игроков";

        public string UnknownItem { get; set; } = "Неизвестный предмет: {query}. Список: cf items";

        public string BlacklistedItem { get; set; } = "В {item} превращать нельзя";

        public string PlayerDead { get; set; } = "Игрок {player} ({id}) мёртв/зритель";

        public string NoBody { get; set; } = "Игрок {player} ({id}) играет ролью без тела";

        public string LimitReached { get; set; } = "Лимит замаскированных: {max}";

        public string Failed { get; set; } = "Не удалось превратить {player} ({id}) в {item}";

        public string ListHeader { get; set; } = "Замаскированы ({count}/{max}):";

        public string ListEmpty { get; set; } = "Никто не замаскирован";

        public string ItemsHeader { get; set; } = "Доступные предметы:";
    }
}
