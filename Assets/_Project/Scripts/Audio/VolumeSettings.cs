// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using System;
using UnityEngine;

namespace Vaultlight.Audio
{
    public enum AudioBus { Music, Sfx, Voice }

    /// <summary>
    /// Player volume settings (Options menu), saved in PlayerPrefs. Every Vaultlight AudioSource multiplies
    /// its own volume by <see cref="Gain"/>, so the game works without an AudioMixer. If the team adds a mixer
    /// later, the groups can still be assigned on MusicDirector / SfxDirector.
    /// </summary>
    public static class VolumeSettings
    {
        const string KeyMaster = "vl.vol.master", KeyMusic = "vl.vol.music", KeySfx = "vl.vol.sfx", KeyVoice = "vl.vol.voice";

        static bool s_loaded;
        static float s_master = 0.9f, s_music = 0.7f, s_sfx = 0.9f, s_voice = 1f;

        public static event Action Changed;

        public static float Master { get { Load(); return s_master; } set { Set(ref s_master, KeyMaster, value); } }
        public static float Music { get { Load(); return s_music; } set { Set(ref s_music, KeyMusic, value); } }
        public static float Sfx { get { Load(); return s_sfx; } set { Set(ref s_sfx, KeySfx, value); } }
        public static float Voice { get { Load(); return s_voice; } set { Set(ref s_voice, KeyVoice, value); } }

        /// <summary>Master × bus volume.</summary>
        public static float Gain(AudioBus bus)
        {
            Load();
            float b = bus == AudioBus.Music ? s_music : bus == AudioBus.Sfx ? s_sfx : s_voice;
            return s_master * b;
        }

        static void Load()
        {
            if (s_loaded) return;
            s_loaded = true;
            s_master = PlayerPrefs.GetFloat(KeyMaster, s_master);
            s_music = PlayerPrefs.GetFloat(KeyMusic, s_music);
            s_sfx = PlayerPrefs.GetFloat(KeySfx, s_sfx);
            s_voice = PlayerPrefs.GetFloat(KeyVoice, s_voice);
        }

        static void Set(ref float field, string key, float value)
        {
            Load();
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(field, value)) return;
            field = value;
            PlayerPrefs.SetFloat(key, value);
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Changed = null; s_loaded = false; }
    }

    /// <summary>
    /// Ducking: loud or important moments (radio call, caught, chase stinger) ask the music to step back.
    /// Several requests overlap; the deepest active one wins. Uses unscaled time so it works while paused.
    /// </summary>
    public static class AudioDucker
    {
        static float s_depth, s_until;

        /// <summary>depth 0..1 (0.5 = music at half volume) for the given seconds.</summary>
        public static void Request(float depth, float seconds)
        {
            float now = Time.unscaledTime;
            if (now > s_until) s_depth = 0f;
            s_depth = Mathf.Max(s_depth, Mathf.Clamp01(depth));
            s_until = Mathf.Max(s_until, now + seconds);
        }

        /// <summary>Gain the music should use right now (1 = no ducking).</summary>
        public static float MusicGain => Time.unscaledTime < s_until ? 1f - s_depth : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_depth = 0f; s_until = 0f; }
    }
}
