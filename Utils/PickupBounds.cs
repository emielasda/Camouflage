using LabApi.Features.Wrappers;
using UnityEngine;

namespace Camouflage.Utils
{
    // Размеры предмета по его коллайдерам
    // Нужны чтобы повёрнутый предмет (на боку; стоя) не уходил в пол и не висел в воздухе
    public static class PickupBounds
    {
        // Размеры в собственных осях предмета
        // Предмет должен быть только что создан без поворота: тогда мировые границы совпадают с собственными
        public static Bounds Measure(Pickup pickup)
        {
            GameObject root = pickup?.GameObject;
            if (root == null)
                return new Bounds(Vector3.zero, Vector3.zero);

            Physics.SyncTransforms();
            Vector3 origin = root.transform.position;
            bool found = false;
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (Collider collider in root.GetComponentsInChildren<Collider>())
            {
                if (collider == null || !collider.enabled || collider.isTrigger)
                    continue;

                var local = new Bounds(collider.bounds.center - origin, collider.bounds.size);
                if (found)
                {
                    bounds.Encapsulate(local);
                }
                else
                {
                    bounds = local;
                    found = true;
                }
            }

            return bounds;
        }

        // На сколько поднять точку предмета чтобы его нижний край оказался на уровне пола
        public static float LiftAboveFloor(Bounds local, Quaternion orientation)
        {
            if (local.size == Vector3.zero)
                return 0f;

            float lowest = float.MaxValue;
            Vector3 min = local.min;
            Vector3 max = local.max;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                lowest = Mathf.Min(lowest, (orientation * corner).y);
            }

            return -lowest;
        }
    }
}
