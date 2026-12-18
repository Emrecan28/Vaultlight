// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vaultlight.Audio
{
    public enum Surface { Concrete, Marble, Wood, Carpet }

    /// <summary>
    /// PLACEHOLDER audio, synthesised in code (AI Tool Plan: "placeholder SFX until licensed or recorded
    /// sounds replace them"; no generative AI for music). Every clip here can be overridden by a real clip
    /// on MusicDirector / SfxDirector, so swapping in the final CC0 / recorded sounds needs no code change.
    /// Clips are built once and cached.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int Rate = 44100;
        public const float Bpm = 120f;
        public const int LoopBeats = 16; // 4 bars of 4/4 = 8 s at 120 BPM

        const float TwoPi = Mathf.PI * 2f;
        static readonly Dictionary<string, AudioClip> s_cache = new Dictionary<string, AudioClip>();

        // A minor loop: Am | F | Dm | E
        static readonly float[] BassRoot = { 55f, 43.65f, 73.42f, 41.2f };
        static readonly float[][] Chord =
        {
            new[] { 220f, 261.63f, 329.63f },
            new[] { 174.61f, 220f, 261.63f },
            new[] { 174.61f, 220f, 293.66f },
            new[] { 164.81f, 207.65f, 246.94f },
        };

        public static float LoopSeconds => LoopBeats * 60f / Bpm;

        // ------------------------------------------------------------------ music

        /// <summary>Music layer 0..3 (Calm, Wary, Alarmed, Lockdown). Layers are the same length and
        /// meant to be played together, sample-synchronised; higher heat unmutes more layers.</summary>
        public static AudioClip MusicLayer(int layer)
        {
            layer = Mathf.Clamp(layer, 0, 3);
            float beat = 60f / Bpm, bar = beat * 4f;
            var rng = new Noise(1000 + layer);
            float hp = 0f, lpHat = 0f;
            switch (layer)
            {
                case 0: // slow pad, fades at bar lines so the loop is seamless
                    return Make("MUS_Layer0_Pad", LoopSeconds, t =>
                    {
                        int b = (int)(t / bar) & 3;
                        float tb = t - b * bar;
                        float env = Mathf.Clamp01(tb / 0.25f) * Mathf.Clamp01((bar - tb) / 0.25f);
                        float s = 0f;
                        foreach (var f in Chord[b]) s += Sin(f, t) + 0.6f * Sin(f * 1.004f, t);
                        s += 0.8f * Sin(BassRoot[b] * 2f, t);
                        float trem = 0.85f + 0.15f * Mathf.Sin(TwoPi * 0.25f * t);
                        return s * 0.06f * env * trem;
                    });
                case 1: // bass pulse on every beat
                    return Make("MUS_Layer1_Bass", LoopSeconds, t =>
                    {
                        int b = (int)(t / bar) & 3;
                        float tb = t % beat;
                        float f = BassRoot[b] * 2f;
                        float env = Mathf.Clamp01(tb / 0.005f) * Mathf.Exp(-5f * tb);
                        return (Sin(f, t) + 0.3f * Sin(f * 2f, t)) * env * 0.3f;
                    });
                case 2: // hats on eighths + clock tick on beats
                    return Make("MUS_Layer2_Ticks", LoopSeconds, t =>
                    {
                        float eighth = beat * 0.5f;
                        float te = t % eighth;
                        int idx = (int)(t / eighth);
                        float n = rng.Next();
                        lpHat += 0.35f * (n - lpHat);
                        hp = n - lpHat;
                        float hat = hp * Mathf.Exp(-60f * te) * (idx % 2 == 1 ? 0.22f : 0.12f);
                        float tq = t % beat;
                        float tick = Sin(2000f, t) * Mathf.Exp(-120f * tq) * 0.1f;
                        return hat + tick;
                    });
                default: // lockdown ostinato on sixteenths + low tom on 1 and 3
                    return Make("MUS_Layer3_Ostinato", LoopSeconds, t =>
                    {
                        int b = (int)(t / bar) & 3;
                        float six = beat * 0.25f;
                        int idx = (int)(t / six);
                        float ts = t % six;
                        float f = BassRoot[b] * 8f * (idx % 2 == 0 ? 1f : 1.5f);
                        float ost = Saw(f, t, 4) * Mathf.Exp(-18f * ts) * Mathf.Clamp01(ts / 0.003f) * 0.09f;
                        float th = t % (beat * 2f);
                        float tomF = 50f + 70f * Mathf.Exp(-12f * th);
                        float tom = Mathf.Sin(TwoPi * tomF * th) * Mathf.Exp(-9f * th) * 0.4f;
                        return ost + tom;
                    });
            }
        }

        /// <summary>Chase stinger: short dissonant brass-like hit.</summary>
        public static AudioClip Stinger()
        {
            var rng = new Noise(7);
            float lp = 0f;
            return Make("MUS_ChaseStinger", 1.6f, t =>
            {
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-2.2f * t);
                float s = Saw(220f, t, 6) + Saw(261.63f * 1.003f, t, 6) + Saw(311.13f, t, 6) + Saw(440f * 0.997f, t, 6);
                lp += (0.08f + 0.25f * Mathf.Exp(-3f * t)) * (s - lp);
                float boom = Sin(55f, t) * Mathf.Exp(-4f * t) * 0.45f;
                float hit = rng.Next() * Mathf.Exp(-25f * t) * 0.25f;
                return lp * 0.1f * env + boom + hit;
            });
        }

        // ------------------------------------------------------------------ sfx

        public static AudioClip Footstep(Surface surface, int variant)
        {
            var rng = new Noise(50 + (int)surface * 10 + variant);
            float lp = 0f;
            float alpha, decay, amp;
            switch (surface)
            {
                case Surface.Marble: alpha = 0.6f; decay = 45f; amp = 0.5f; break;
                case Surface.Wood: alpha = 0.22f; decay = 35f; amp = 0.65f; break;
                case Surface.Carpet: alpha = 0.06f; decay = 28f; amp = 0.55f; break;
                default: alpha = 0.32f; decay = 40f; amp = 0.55f; break;
            }
            float second = 0.03f + 0.01f * variant; // heel then toe
            return Make($"SFX_Step_{surface}_{variant}", 0.2f, t =>
            {
                lp += alpha * (rng.Next() - lp);
                float env = Mathf.Exp(-decay * t) + (t > second ? 0.55f * Mathf.Exp(-decay * (t - second)) : 0f);
                float s = lp * env * amp * 2f;
                if (surface == Surface.Marble) s += Sin(1900f + 150f * variant, t) * Mathf.Exp(-40f * t) * 0.06f;
                if (surface == Surface.Wood) s += Sin(190f + 15f * variant, t) * Mathf.Exp(-30f * t) * 0.35f;
                return s;
            });
        }

        static readonly float[] CoinBounces = { 0f, 0.11f, 0.19f, 0.24f };
        static readonly float[] CoinGains = { 1f, 0.45f, 0.25f, 0.12f };
        static readonly float[] ChimeNotes = { 659.25f, 880f, 1318.5f };

        public static AudioClip Coin() => Make("SFX_Coin", 0.8f, t =>
        {
            float s = 0f;
            for (int i = 0; i < CoinBounces.Length; i++)
            {
                float tb = t - CoinBounces[i];
                if (tb < 0f) continue;
                s += CoinGains[i] * (Sin(2350f, tb) * Mathf.Exp(-8f * tb) + 0.6f * Sin(3810f, tb) * Mathf.Exp(-10f * tb)
                               + 0.4f * Sin(5230f, tb) * Mathf.Exp(-13f * tb) + 0.25f * Sin(6700f, tb) * Mathf.Exp(-16f * tb));
            }
            return s * 0.12f;
        });

        public static AudioClip Click()
        {
            var rng = new Noise(3);
            return Make("SFX_Switch", 0.08f, t => rng.Next() * Mathf.Exp(-200f * t) * 0.4f + Sin(3000f, t) * Mathf.Exp(-150f * t) * 0.25f);
        }

        public static AudioClip Chime() => Make("SFX_RelicPickup", 1.3f, t =>
        {
            float s = 0f;
            for (int i = 0; i < ChimeNotes.Length; i++)
            {
                float tn = t - i * 0.09f;
                if (tn < 0f) continue;
                s += (Sin(ChimeNotes[i], tn) + 0.3f * Sin(ChimeNotes[i] * 2f, tn)) * Mathf.Exp(-4.5f * tn) * Mathf.Clamp01(tn / 0.004f);
            }
            return s * 0.16f;
        });

        public static AudioClip Zap()
        {
            var rng = new Noise(11);
            float phase = 0f;
            return Make("SFX_EMP", 0.6f, t =>
            {
                float f = 120f + 1500f * Mathf.Exp(-7f * t);
                phase += f / Rate;
                float sq = Mathf.Sign(Mathf.Sin(TwoPi * phase));
                return (sq * 0.12f + rng.Next() * 0.1f) * Mathf.Exp(-4f * t);
            });
        }

        public static AudioClip Power(bool on)
        {
            float phase = 0f;
            return Make(on ? "SFX_PowerUp" : "SFX_PowerDown", 1.4f, t =>
            {
                float k = t / 1.4f;
                float f = on ? Mathf.Lerp(40f, 220f, k * k) : Mathf.Lerp(220f, 30f, Mathf.Sqrt(k));
                phase += f / Rate;
                float env = on ? Mathf.Clamp01(k * 3f) * (1f - k * 0.3f) : 1f - k;
                return (Mathf.Sin(TwoPi * phase) + 0.4f * Mathf.Sin(TwoPi * phase * 2f) + 0.25f * Sin(50f, t)) * env * 0.22f;
            });
        }

        public static AudioClip CameraAlarm() => Make("SFX_CameraAlarm", 0.6f, t =>
        {
            bool on = t < 0.12f || (t > 0.2f && t < 0.32f);
            return on ? Mathf.Sign(Mathf.Sin(TwoPi * 1480f * t)) * 0.12f : 0f;
        });

        public static AudioClip Heartbeat() => Make("SFX_Heartbeat", 0.5f, t =>
        {
            float lub = (Sin(55f, t) + 0.5f * Sin(80f, t)) * Mathf.Exp(-18f * t);
            float td = t - 0.16f;
            float dub = td > 0f ? (Sin(65f, td) + 0.4f * Sin(95f, td)) * Mathf.Exp(-20f * td) * 0.7f : 0f;
            return (lub + dub) * 0.6f;
        });

        public static AudioClip Caught()
        {
            var rng = new Noise(21);
            return Make("SFX_Caught", 1.1f, t =>
            {
                float f = 40f + 30f * Mathf.Exp(-5f * t);
                float boom = Mathf.Sin(TwoPi * f * t) * Mathf.Exp(-4f * t) * 0.5f;
                float hit = rng.Next() * Mathf.Exp(-20f * t) * 0.3f;
                float stab = (Saw(220f, t, 5) + Saw(233.08f, t, 5)) * Mathf.Exp(-3f * t) * 0.08f;
                return boom + hit + stab;
            });
        }

        public static AudioClip RadioSquelch()
        {
            var rng = new Noise(31);
            float lpA = 0f, lpB = 0f;
            return Make("SFX_RadioSquelch", 0.28f, t =>
            {
                float n = rng.Next();
                lpA += 0.5f * (n - lpA);
                lpB += 0.05f * (n - lpB);
                float band = lpA - lpB;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.22f - t) / 0.03f);
                float beep = t > 0.22f ? Sin(1200f, t) * 0.12f : 0f;
                return band * env * 0.5f + beep;
            });
        }

        // ------------------------------------------------------------------ helpers

        static float Sin(float f, float t) => Mathf.Sin(TwoPi * f * t);

        static float Saw(float f, float t, int harmonics)
        {
            float s = 0f;
            for (int k = 1; k <= harmonics; k++) s += Mathf.Sin(TwoPi * f * k * t) / k;
            return s * 0.6f;
        }

        static AudioClip Make(string name, float seconds, Func<float, float> sample)
        {
            if (s_cache.TryGetValue(name, out var cached) && cached != null) return cached;
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            s_cache[name] = clip;
            return clip;
        }

        /// <summary>Deterministic white noise (-1..1), so placeholder sounds are the same every run.</summary>
        sealed class Noise
        {
            uint _s;
            public Noise(int seed) { _s = (uint)(seed * 747796405 + 2891336453); if (_s == 0) _s = 1; }
            public float Next()
            {
                _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
                return (_s / (float)uint.MaxValue) * 2f - 1f;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_cache.Clear();
    }
}
