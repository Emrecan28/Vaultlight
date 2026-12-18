// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>Radio call: a guard entering Chase alerts guards within radioRadius (GDD §5).</summary>
    public static class AlertManager
    {
        static readonly List<GuardBrain> s_guards = new List<GuardBrain>();
        public static IReadOnlyList<GuardBrain> Guards => s_guards;
        public static event Action<GuardBrain, Vector3> RadioCalled;

        public static void Register(GuardBrain g) { if (!s_guards.Contains(g)) s_guards.Add(g); }
        public static void Unregister(GuardBrain g) => s_guards.Remove(g);

        public static void RadioCall(GuardBrain from, Vector3 position)
        {
            float r = from.Config.radioRadius;
            for (int i = 0; i < s_guards.Count; i++)
            {
                var g = s_guards[i];
                if (g == from || g == null) continue;
                bool inRange = (g.transform.position - from.transform.position).sqrMagnitude <= r * r;
                if (inRange || g.HearsAllRadio) g.ReceiveRadio(position);
            }
            RadioCalled?.Invoke(from, position);
        }

        /// <summary>Radio from a non-guard source (security camera, alarm): the N nearest guards respond.</summary>
        public static void RadioCallFrom(Vector3 position, int guardCount)
        {
            var sorted = new List<GuardBrain>(s_guards);
            sorted.RemoveAll(g => g == null);
            sorted.Sort((a, b) => (a.transform.position - position).sqrMagnitude
                .CompareTo((b.transform.position - position).sqrMagnitude));
            for (int i = 0; i < sorted.Count && i < guardCount; i++) sorted[i].ReceiveRadio(position);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_guards.Clear(); RadioCalled = null; }
    }
}
