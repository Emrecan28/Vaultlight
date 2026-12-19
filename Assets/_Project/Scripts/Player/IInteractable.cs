// AI-assisted: Claude (Claude Code), 2026-12-16 / 2026-12-19; reviewed by Kartal Yavuz
using System.Collections.Generic;
using UnityEngine;

namespace Vaultlight.Player
{
    /// <summary>Anything the player can use with Interact (E / gamepad A): relics, hiding spots, switches, fuse box.</summary>
    public interface IInteractable
    {
        /// <summary>Text for the prompt, e.g. "Steal Sun Disk".</summary>
        string Prompt { get; }
        /// <summary>Seconds the button must be held (0 = instant).</summary>
        float HoldTime { get; }
        /// <summary>World position used for the range check.</summary>
        Vector3 Position { get; }
        bool CanInteract(GameObject who);
        void Interact(GameObject who);
    }

    /// <summary>All active interactables. The player's Interactor picks the nearest one in range.</summary>
    public static class InteractableRegistry
    {
        static readonly List<IInteractable> s_items = new List<IInteractable>();
        public static IReadOnlyList<IInteractable> All => s_items;

        public static void Register(IInteractable i) { if (!s_items.Contains(i)) s_items.Add(i); }
        public static void Unregister(IInteractable i) => s_items.Remove(i);

        /// <summary>Nearest usable interactable within range (flat distance), or null.</summary>
        public static IInteractable FindBest(Vector3 from, float range, GameObject who)
        {
            IInteractable best = null;
            float bestSqr = range * range;
            for (int i = 0; i < s_items.Count; i++)
            {
                var it = s_items[i];
                if (it == null || (it is Object o && o == null)) continue;
                Vector3 d = it.Position - from; d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr > bestSqr || !it.CanInteract(who)) continue;
                bestSqr = sqr; best = it;
            }
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_items.Clear();
    }
}
