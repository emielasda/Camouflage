using LabApi.Features.Wrappers;
using UnityEngine;

namespace Camouflage
{
    // Состояние одного замаскированного игрока
    public sealed class CamouflageState
    {
        public CamouflageState(Player player)
        {
            Player = player;
        }

        public Player Player { get; }

        // Что было до превращения - возвращается при снятии
        public Vector3 OriginalScale { get; set; }

        public string OriginalCustomInfo { get; set; }

        public PlayerInfoArea OriginalInfoArea { get; set; }

        // Текущий предмет и его пикап
        public ItemType Item { get; set; }

        public float Scale { get; set; }

        public Pickup Pickup { get; set; }

        public ushort PickupSerial { get; set; }

        // Как лежит предмет: номер в списке положений (меняется кнопкой)
        public int Orientation { get; set; }

        // Размеры предмета в его собственных осях: нужны чтобы в любом положении он стоял на полу
        public Bounds LocalBounds { get; set; }
    }
}
