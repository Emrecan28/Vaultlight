// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System;
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>Events for GameManager / UI / audio. Subscribe; don't reference guards directly.</summary>
    public static class GuardEvents
    {
        /// <summary>A guard in Chase touched the player. GameManager: count catch, move player to checkpoint.</summary>
        public static event Action<GuardBrain> PlayerCaught;
        /// <summary>A guard entered Chase (score: -200 per alert).</summary>
        public static event Action<GuardBrain> AlertRaised;
        /// <summary>Any state change (icons, flashlight, audio). Args: guard, from, to.</summary>
        public static event Action<GuardBrain, GuardStateId, GuardStateId> StateChanged;
        /// <summary>A guard says a short line (subtitle/audio).</summary>
        public static event Action<GuardBrain, string> Bark;

        internal static void RaiseCaught(GuardBrain g) => PlayerCaught?.Invoke(g);
        internal static void RaiseAlert(GuardBrain g) => AlertRaised?.Invoke(g);
        internal static void RaiseState(GuardBrain g, GuardStateId from, GuardStateId to) => StateChanged?.Invoke(g, from, to);
        internal static void RaiseBark(GuardBrain g, string line) => Bark?.Invoke(g, line);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { PlayerCaught = null; AlertRaised = null; StateChanged = null; Bark = null; }
    }
}
