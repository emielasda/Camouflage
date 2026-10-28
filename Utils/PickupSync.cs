using System;
using System.Reflection;
using InventorySystem.Items.Pickups;
using LabApi.Features.Wrappers;
using Mirror;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace Camouflage.Utils
{
    // Синхронизация пикапа с клиентами (тот же способ что в GravityGun)
    // Игра сама шлёт положение пикапа раз в 0.25 с и перестаёт слать если тело «уснуло» или кинематическое
    // Поэтому вызываем тот же метод отправки что и игра (PickupStandardPhysics.ServerSendRpc с её же записью тела)
    // Это штатный пакет физики пикапа: клиенты без модов принимают его как обычное обновление
    // Методы закрытые поэтому через рефлексию; если их переименуют - остаётся штатная частота
    public static class PickupSync
    {
        private static readonly MethodInfo SendRpcMethod = typeof(PickupPhysicsModule).GetMethod("ServerSendRpc", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo WriterField = typeof(PickupStandardPhysics).GetField("_serverWriteRigidbody", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo DeceleratedField = typeof(PickupStandardPhysics).GetField("_serverEverDecelerated", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo NextUpdateField = typeof(PickupStandardPhysics).GetField("_serverNextUpdateTime", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool _warned;

        // Выключить физику: предмет не падает; не отлетает и не реагирует на взрывы
        public static void Freeze(Pickup pickup)
        {
            Rigidbody rb = pickup?.Rigidbody;
            if (rb == null)
                return;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Поставить тело в точку и сразу отправить клиентам
        public static void Move(Pickup pickup, Vector3 position, Quaternion rotation)
        {
            Rigidbody rb = pickup?.Rigidbody;
            if (rb == null)
            {
                if (pickup != null)
                {
                    pickup.Position = position;
                    pickup.Rotation = rotation;
                }

                return;
            }

            rb.position = position;
            rb.rotation = rotation;
            rb.transform.SetPositionAndRotation(position, rotation);
            Send(pickup);
        }

        // Отправить текущее положение тела всем клиентам прямо сейчас
        public static void Send(Pickup pickup)
        {
            PickupStandardPhysics physics = pickup?.PickupStandardPhysics;
            if (physics?.Rb == null)
                return;

            try
            {
                if (SendRpcMethod != null && WriterField?.GetValue(physics) is Action<NetworkWriter> writer)
                {
                    // Неподвижное тело клиент «замораживает» и плавно подтягивает к точке
                    DeceleratedField?.SetValue(physics, true);
                    SendRpcMethod.Invoke(physics, new object[] { writer });
                    NextUpdateField?.SetValue(physics, NetworkTime.time + 0.25);
                    return;
                }
            }
            catch (Exception e)
            {
                Logger.Debug($"Не удалось отправить физику пикапа: {e.Message}", Plugin.DebugEnabled);
            }

            if (!_warned)
            {
                _warned = true;
                Logger.Warn("PickupStandardPhysics изменился в игре: предмет будет догонять игрока рывками.");
            }

            // Запасной путь: игра отправит положение сама при следующем обновлении
            NextUpdateField?.SetValue(physics, 0d);
        }
    }
}
