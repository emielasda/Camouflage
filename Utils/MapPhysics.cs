using LabApi.Features.Wrappers;
using PlayerRoles.FirstPersonControl;
using UnityEngine;

namespace Camouflage.Utils
{
    // Проверки места по геометрии карты
    // Препятствие = статичная геометрия (стены пол двери ворота стекло невидимые стены)
    // Всё у чего есть Rigidbody (предметы трупы гранаты) и слои игроков пропускаются
    public static class MapPhysics
    {
        // Слои из TagManager игры которые не считаются геометрией
        private static readonly string[] IgnoredLayers =
        {
            "TransparentFX", "Ignore Raycast", "Water", "Player", "InteractableNoPlayerCollision", "Viewmodel",
            "RenderAfterFog", "Hitbox", "Ragdoll", "CCTV", "Grenade", "Phantom", "Skybox", "Sight", "Text",
        };

        // Радиус обычного игрока (чуть меньше настоящего чтобы не цепляться за стены)
        private const float NormalRadius = 0.28f;

        // Зазор над полом: ступеньки и пороги не считаются препятствием
        private const float StepHeight = 0.3f;

        private static readonly RaycastHit[] Hits = new RaycastHit[24];
        private static readonly Collider[] Overlaps = new Collider[24];
        private static int _mask;

        public static int Mask
        {
            get
            {
                if (_mask != 0)
                    return _mask;

                int mask = Physics.DefaultRaycastLayers;
                foreach (string name in IgnoredLayers)
                {
                    int layer = LayerMask.NameToLayer(name);
                    if (layer >= 0)
                        mask &= ~(1 << layer);
                }

                _mask = mask;
                return _mask;
            }
        }

        // Точка ног игрока: позиция игрока = центр его капсулы
        // У уменьшенного игрока капсула тоже уменьшена поэтому ноги ближе к центру
        public static Vector3 Feet(Player player)
        {
            Vector3 center = player.Position;
            float halfHeight = 0.96f;
            if (player.RoleBase is IFpcRole fpc && fpc.FpcModule.CharControllerSet)
            {
                CharacterController controller = fpc.FpcModule.CharController;
                halfHeight = controller.height * 0.5f;
            }

            return center - Vector3.up * (halfHeight * player.Scale.y);
        }

        // Поместится ли здесь обычный (не уменьшенный) игрок присев
        public static bool FitsNormalPlayer(Vector3 feet, float clearance)
        {
            float top = Mathf.Max(clearance, StepHeight + NormalRadius * 2f + 0.05f);
            Vector3 bottom = feet + Vector3.up * (StepHeight + NormalRadius);
            Vector3 upper = feet + Vector3.up * (top - NormalRadius);

            int count = Physics.OverlapCapsuleNonAlloc(bottom, upper, NormalRadius, Overlaps, Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = Overlaps[i];
                if (collider != null && collider.attachedRigidbody == null)
                    return false;
            }

            return true;
        }

        // Есть ли стена или закрытая дверь на отрезке (на высоте пояса обычного игрока)
        public static bool Blocked(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            float distance = direction.magnitude;
            if (distance < 0.01f)
                return false;

            int count = Physics.RaycastNonAlloc(from, direction / distance, Hits, distance, Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].collider != null && Hits[i].collider.attachedRigidbody == null)
                    return true;
            }

            return false;
        }
    }
}
