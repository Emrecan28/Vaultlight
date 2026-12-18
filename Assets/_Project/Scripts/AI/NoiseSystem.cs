// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System;
using UnityEngine;

namespace Vaultlight.AI
{
    public enum NoiseType { Footstep, Run, Coin, Switch, Pickup, Other }

    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly NoiseType Type;
        public readonly GameObject Source;

        public NoiseEvent(Vector3 position, float radius, NoiseType type, GameObject source)
        {
            Position = position; Radius = radius; Type = type; Source = source;
        }
    }

    /// <summary>Anyone (player steps, coins, switches) calls NoiseSystem.Emit. Guards in range hear it.
    /// Player and guards never call each other directly.</summary>
    public static class NoiseSystem
    {
        public static event Action<NoiseEvent> NoiseEmitted;

        public static void Emit(Vector3 position, float radius, NoiseType type, GameObject source = null)
        {
            if (radius <= 0f) return;
            NoiseEmitted?.Invoke(new NoiseEvent(position, radius, type, source));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => NoiseEmitted = null;
    }
}
