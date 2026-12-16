// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System;
using UnityEngine;

namespace Vaultlight.Core
{
    public enum RunState { None, Playing, Paused, Won, Lost }

    public readonly struct RelicInfo
    {
        public readonly string Name;
        public readonly int Value;
        public readonly int Index;
        public readonly Vector3 Pedestal;

        public RelicInfo(string name, int value, int index, Vector3 pedestal)
        {
            Name = name; Value = value; Index = index; Pedestal = pedestal;
        }
    }

    /// <summary>
    /// Gameplay events for UI (Nebil), audio and other systems. Guard events stay in GuardEvents;
    /// these are the player / run side. Subscribe, never reference the GameManager from UI code directly
    /// unless you only read its properties.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>(old, new) run state. Menus and pause screen listen to this.</summary>
        public static event Action<RunState, RunState> StateChanged;
        /// <summary>A new run (first start or restart) has begun.</summary>
        public static event Action RunStarted;
        /// <summary>The run is over (escaped, caught three times, or dawn). Rank screen reads the result.</summary>
        public static event Action<RunResult> RunEnded;
        /// <summary>The player stole a relic.</summary>
        public static event Action<RelicInfo> RelicCollected;
        /// <summary>(coins, emps) left. HUD gadget counters.</summary>
        public static event Action<int, int> GadgetsChanged;
        /// <summary>(catches so far, catches allowed).</summary>
        public static event Action<int, int> CatchesChanged;
        /// <summary>Short message for the toast / subtitle line.</summary>
        public static event Action<string> Toast;
        /// <summary>Two minutes left: the dawn phase starts.</summary>
        public static event Action DawnStarted;
        /// <summary>Main exit sealed (true) or open again (false) during Lockdown.</summary>
        public static event Action<bool> MainExitLocked;
        /// <summary>Interaction prompt under the player: (text or null, hold progress 0..1).</summary>
        public static event Action<string, float> InteractPrompt;
        /// <summary>A gadget was used: "Coin" or "EMP".</summary>
        public static event Action<string> GadgetUsed;

        public static void RaiseStateChanged(RunState from, RunState to) => StateChanged?.Invoke(from, to);
        public static void RaiseRunStarted() => RunStarted?.Invoke();
        public static void RaiseRunEnded(RunResult r) => RunEnded?.Invoke(r);
        public static void RaiseRelicCollected(RelicInfo r) => RelicCollected?.Invoke(r);
        public static void RaiseGadgetsChanged(int coins, int emps) => GadgetsChanged?.Invoke(coins, emps);
        public static void RaiseCatchesChanged(int catches, int max) => CatchesChanged?.Invoke(catches, max);
        public static void RaiseToast(string msg) => Toast?.Invoke(msg);
        public static void RaiseDawnStarted() => DawnStarted?.Invoke();
        public static void RaiseMainExitLocked(bool locked) => MainExitLocked?.Invoke(locked);
        public static void RaiseInteractPrompt(string text, float progress) => InteractPrompt?.Invoke(text, progress);
        public static void RaiseGadgetUsed(string gadget) => GadgetUsed?.Invoke(gadget);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            StateChanged = null; RunStarted = null; RunEnded = null; RelicCollected = null;
            GadgetsChanged = null; CatchesChanged = null; Toast = null; DawnStarted = null;
            MainExitLocked = null; InteractPrompt = null; GadgetUsed = null;
        }
    }
}
