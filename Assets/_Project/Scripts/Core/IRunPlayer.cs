// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;

namespace Vaultlight.Core
{
    /// <summary>
    /// What the GameManager needs from the player. Implemented by PlayerController (Scripts/Player),
    /// so Core never depends on the Player assembly.
    /// </summary>
    public interface IRunPlayer
    {
        Transform Transform { get; }
        /// <summary>Move the player instantly (checkpoint, restart). Also leaves any hiding spot.</summary>
        void TeleportTo(Vector3 position);
        void SetControlsEnabled(bool enabled);
        /// <summary>New run: refill gadgets, drop carried relics, stand up.</summary>
        void ResetForNewRun(int coins, int emps);
        /// <summary>Extra coin(s), e.g. +1 per stolen relic (GDD 4).</summary>
        void AddCoins(int count);
        int UnusedGadgets { get; }
    }

    public static class RunPlayer
    {
        public static IRunPlayer Current { get; private set; }
        public static void Register(IRunPlayer p) => Current = p;
        public static void Unregister(IRunPlayer p) { if (Current == p) Current = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
