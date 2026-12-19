// AI-assisted: Claude (Claude Code), 2026-12-16 / 2026-12-19; reviewed by Kartal Yavuz
using System;

namespace Vaultlight.Player
{
    /// <summary>
    /// Everything the player systems tell the rest of the game: HUD text, interact prompt, gadget counts,
    /// lockpicking. The UI (Nebil) and the run manager (Emrecan) subscribe; the player never calls them directly,
    /// so this assembly needs no reference to UI or game-manager code.
    /// </summary>
    public static class PlayerEvents
    {
        /// <summary>Short HUD message, e.g. "No coins left."</summary>
        public static event Action<string> Toast;
        /// <summary>(prompt, hold progress 0..1). Null prompt = hide.</summary>
        public static event Action<string, float> InteractPrompt;
        /// <summary>(coins, emps) after any change.</summary>
        public static event Action<int, int> GadgetsChanged;
        /// <summary>"Coin" or "EMP".</summary>
        public static event Action<string> GadgetUsed;
        /// <summary>A lockpick minigame opened on this lock.</summary>
        public static event Action<LockpickTarget> LockpickStarted;
        /// <summary>(lock, success). Success = the lock opened; false = cancelled or the pick slipped too often.</summary>
        public static event Action<LockpickTarget, bool> LockpickEnded;

        public static void RaiseToast(string msg) => Toast?.Invoke(msg);
        public static void RaiseInteractPrompt(string text, float progress) => InteractPrompt?.Invoke(text, progress);
        public static void RaiseGadgetsChanged(int coins, int emps) => GadgetsChanged?.Invoke(coins, emps);
        public static void RaiseGadgetUsed(string gadget) => GadgetUsed?.Invoke(gadget);
        public static void RaiseLockpickStarted(LockpickTarget t) => LockpickStarted?.Invoke(t);
        public static void RaiseLockpickEnded(LockpickTarget t, bool success) => LockpickEnded?.Invoke(t, success);
    }
}
