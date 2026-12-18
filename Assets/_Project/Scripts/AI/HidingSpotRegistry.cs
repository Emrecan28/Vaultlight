// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>Lockers / display cases implement this so a searching guard can open one.</summary>
    public interface IGuardSearchable
    {
        Vector3 SearchPosition { get; }
        /// <summary>Guard opens it. If the player is inside, kick them out (IsHidden = false).</summary>
        void OpenBy(GuardBrain guard);
    }

    public static class HidingSpotRegistry
    {
        static readonly List<IGuardSearchable> s_spots = new List<IGuardSearchable>();
        public static void Register(IGuardSearchable s) { if (!s_spots.Contains(s)) s_spots.Add(s); }
        public static void Unregister(IGuardSearchable s) => s_spots.Remove(s);

        public static IGuardSearchable FindNearest(Vector3 from, float maxDistance)
        {
            IGuardSearchable best = null;
            float bestSqr = maxDistance * maxDistance;
            foreach (var s in s_spots)
            {
                float d = (s.SearchPosition - from).sqrMagnitude;
                if (d <= bestSqr) { bestSqr = d; best = s; }
            }
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_spots.Clear();
    }
}
