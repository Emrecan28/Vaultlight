// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Core
{
    /// <summary>
    /// One difficulty mode (FINAL_DESIGN 8). Each mode points at its own GuardConfig asset
    /// (guard speeds x0.85 / x1.0 / x1.15) and sets the player's gadgets and the heat cooldown.
    /// </summary>
    [CreateAssetMenu(menuName = "Vaultlight/Difficulty Preset", fileName = "Difficulty")]
    public class DifficultyPreset : ScriptableObject
    {
        public string displayName = "Normal";
        [TextArea] public string description = "The intended experience.";
        public GuardConfig guardConfig;
        public int coins = 3;
        public int emps = 2;
        [Tooltip("Seconds without a chase before museum heat drops one level")]
        public float heatCooldownSeconds = 45f;
    }

    /// <summary>The chosen mode, kept between scenes and sessions (menu writes it, GameManager reads it).</summary>
    public static class DifficultySelection
    {
        const string Key = "Vaultlight.Difficulty";
        public const int Easy = 0, Normal = 1, Hard = 2;

        public static int Index
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Key, Normal), Easy, Hard);
            set { PlayerPrefs.SetInt(Key, Mathf.Clamp(value, Easy, Hard)); PlayerPrefs.Save(); }
        }
    }
}
