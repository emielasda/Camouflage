using System;
using System.Collections.Generic;
using AdminToys;
using LabApi.Features.Wrappers;
using MEC;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using PrimitiveObjectToy = LabApi.Features.Wrappers.PrimitiveObjectToy;
using Random = UnityEngine.Random;

namespace Camouflage.Utils
{
    // Короткий «пуф»: несколько серых шариков разлетаются и тают за полсекунды
    // Сделано примитивами AdminToys - клиентских модов не нужно
    public static class PuffEffect
    {
        private const int Parts = 6;
        private const float Duration = 0.5f;
        private const float Step = 0.05f;

        private static readonly List<PrimitiveObjectToy> Alive = new List<PrimitiveObjectToy>();

        public static void Play(Vector3 position)
        {
            Timing.RunCoroutine(Run(position), Plugin.CoroutineTag);
        }

        // Удалить все шарики (конец раунда); safe = false - объекты уже удалила игра
        public static void Cleanup(bool safe)
        {
            if (safe)
            {
                foreach (PrimitiveObjectToy toy in Alive)
                    TryDestroy(toy);
            }

            Alive.Clear();
        }

        private static IEnumerator<float> Run(Vector3 position)
        {
            var parts = new List<PrimitiveObjectToy>(Parts);
            var directions = new List<Vector3>(Parts);
            try
            {
                for (int i = 0; i < Parts; i++)
                {
                    PrimitiveObjectToy toy = PrimitiveObjectToy.Create(position, Quaternion.identity, Vector3.one * 0.1f, null, networkSpawn: false);
                    toy.Type = PrimitiveType.Sphere;
                    toy.Color = new Color(0.8f, 0.8f, 0.8f, 0.8f);
                    toy.Flags = PrimitiveFlags.Visible;
                    toy.MovementSmoothing = 60;
                    toy.Spawn();
                    parts.Add(toy);
                    Alive.Add(toy);

                    Vector3 direction = Random.onUnitSphere;
                    direction.y = Mathf.Abs(direction.y) * 0.6f + 0.2f;
                    directions.Add(direction.normalized);
                }
            }
            catch (Exception e)
            {
                Logger.Debug($"Пуф не создан: {e.Message}", Plugin.DebugEnabled);
            }

            for (float time = 0f; time < Duration; time += Step)
            {
                yield return Timing.WaitForSeconds(Step);
                float t = (time + Step) / Duration;
                for (int i = 0; i < parts.Count; i++)
                {
                    PrimitiveObjectToy toy = parts[i];
                    if (toy == null || toy.IsDestroyed)
                        continue;

                    toy.Position = position + directions[i] * (0.6f * t);
                    toy.Scale = Vector3.one * Mathf.Lerp(0.1f, 0.45f, t);
                    toy.Color = new Color(0.8f, 0.8f, 0.8f, Mathf.Lerp(0.8f, 0f, t));
                }
            }

            foreach (PrimitiveObjectToy toy in parts)
            {
                Alive.Remove(toy);
                TryDestroy(toy);
            }
        }

        private static void TryDestroy(PrimitiveObjectToy toy)
        {
            try
            {
                if (toy != null && !toy.IsDestroyed)
                    toy.Destroy();
            }
            catch (Exception e)
            {
                Logger.Debug($"Ошибка удаления пуфа: {e.Message}", Plugin.DebugEnabled);
            }
        }
    }
}
