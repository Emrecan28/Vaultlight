// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using System;
using UnityEngine;

namespace Vaultlight.UI
{
    public enum Difficulty { Easy = 0, Normal = 1, Hard = 2 }

    /// <summary>
    /// Choices made in the menus that gameplay reads. The menu only stores the difficulty;
    /// Kartal's K8 applies it (swaps the GuardConfig asset, coins/EMPs) by reading
    /// <see cref="Difficulty"/> at run start or listening to <see cref="DifficultyChanged"/>.
    /// </summary>
    public static class GameSettings
    {
        const string KeyDifficulty = "vl.difficulty";
        static bool s_loaded;
        static Difficulty s_difficulty = Difficulty.Normal;

        public static event Action<Difficulty> DifficultyChanged;

        public static Difficulty Difficulty
        {
            get
            {
                if (!s_loaded) { s_loaded = true; s_difficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(KeyDifficulty, 1), 0, 2); }
                return s_difficulty;
            }
            set
            {
                if (Difficulty == value) return;
                s_difficulty = value;
                PlayerPrefs.SetInt(KeyDifficulty, (int)value);
                DifficultyChanged?.Invoke(value);
            }
        }

        public static Difficulty Next(Difficulty d) => (Difficulty)(((int)d + 1) % 3);

        /// <summary>Short description for the menu (final design §8).</summary>
        public static string Describe(Difficulty d) => d switch
        {
            Difficulty.Easy => "Slower guards · 5 coins, 3 EMPs",
            Difficulty.Hard => "Faster guards · 2 coins, 1 EMP",
            _ => "The intended night · 3 coins, 2 EMPs",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { DifficultyChanged = null; s_loaded = false; }
    }
}
