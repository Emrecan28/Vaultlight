// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System.Reflection;
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Core
{
    /// <summary>
    /// The two settings difficulty needs that the AI code keeps private: GuardBrain._config and
    /// AlertDirector._cooldown. Kept in one place so it is easy to replace with public setters
    /// (requested from Emrecan in the PR) without touching the rest of the gameplay code.
    /// </summary>
    public static class AIBridge
    {
        static readonly FieldInfo s_guardConfig =
            typeof(GuardBrain).GetField("_config", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo s_heatCooldown =
            typeof(AlertDirector).GetField("_cooldown", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>Swap a guard's config. Works before Awake and at runtime (perception is re-initialised).</summary>
        public static bool SetGuardConfig(GuardBrain guard, GuardConfig config)
        {
            if (guard == null || config == null) return false;
            if (s_guardConfig == null) { Debug.LogWarning("[AIBridge] GuardBrain._config not found; difficulty not applied."); return false; }
            s_guardConfig.SetValue(guard, config);
            if (guard.Perception != null) guard.Perception.Init(config);
            return true;
        }

        public static bool SetHeatCooldown(AlertDirector director, float seconds)
        {
            if (director == null) return false;
            if (s_heatCooldown == null) { Debug.LogWarning("[AIBridge] AlertDirector._cooldown not found; heat cooldown not applied."); return false; }
            s_heatCooldown.SetValue(director, Mathf.Max(1f, seconds));
            return true;
        }

        public static float GetHeatCooldown(AlertDirector director) =>
            director != null && s_heatCooldown != null ? (float)s_heatCooldown.GetValue(director) : -1f;
    }
}
