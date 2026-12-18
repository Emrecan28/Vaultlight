// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    public enum NoiseResponse { Ignore, Investigate, RadioIt }

    /// <summary>Per-guard weights for the utility decision. Designers tune these per guard in the inspector.</summary>
    [System.Serializable]
    public struct GuardPersonality
    {
        [Range(0, 2)] public float curiosity;   // pull towards Investigate
        [Range(0, 2)] public float laziness;    // pull towards Ignore
        [Range(0, 2)] public float teamwork;    // pull towards RadioIt
        public static GuardPersonality Default => new GuardPersonality { curiosity = 1f, laziness = 1f, teamwork = 1f };
    }

    /// <summary>Everything the decision is allowed to look at (pure data, so it is unit-testable).</summary>
    public struct NoiseContext
    {
        public float distance;        // m from guard to noise
        public float radius;          // noise radius
        public NoiseType type;
        public int recentFalseAlarms; // investigations that found nothing in the last 60 s ("cry wolf")
        public float heat01;          // museum heat 0..1
        public bool otherGuardCloser; // another calm guard is nearer to the noise
    }

    /// <summary>
    /// Utility AI layer on top of the FSM. When a guard hears a noise it no longer always investigates:
    /// three actions are scored with response curves and the best one wins.
    ///  • Investigate: loud + close + high heat, minus fatigue from false alarms.
    ///  • Ignore:      faint, far, many recent false alarms, lazy guard, calm museum.
    ///  • RadioIt:     a colleague is closer, or the noise is far but suspicious; team player.
    /// This makes coin-spam lose its power (fatigue) and gives the three guards distinct reactions.
    /// </summary>
    public static class NoiseResponseUtility
    {
        public struct Result
        {
            public NoiseResponse choice;
            public float investigate, ignore, radio;
            public override string ToString() => $"{choice} (inv {investigate:0.00} · ign {ignore:0.00} · rad {radio:0.00})";
        }

        public static Result Decide(in NoiseContext c, in GuardPersonality p)
        {
            float proximity = 1f - Mathf.Clamp01(c.distance / Mathf.Max(c.radius, 0.01f)); // 1 at source, 0 at edge
            float loud = c.type switch { NoiseType.Run => 0.9f, NoiseType.Coin => 0.7f, NoiseType.Pickup => 1f, NoiseType.Switch => 0.6f, _ => 0.5f };
            float fatigue = 1f - Mathf.Exp(-0.6f * c.recentFalseAlarms);                    // 0, .45, .7, .83...

            // A fresh distraction works; repeated ones lose their pull (fatigue).
            float inv = 0.25f + Smooth(proximity) * 0.4f + loud * 0.4f + c.heat01 * 0.3f - fatigue * 0.7f;
            float ign = (1f - proximity) * 0.25f + (1f - loud) * 0.2f + fatigue * 0.8f + (1f - c.heat01) * 0.05f;
            float rad = (c.otherGuardCloser ? 0.45f : 0f) + (1f - proximity) * loud * 0.35f + c.heat01 * 0.15f;

            var r = new Result
            {
                investigate = Mathf.Max(0f, inv * p.curiosity),
                ignore = Mathf.Max(0f, ign * p.laziness),
                radio = Mathf.Max(0f, rad * p.teamwork)
            };
            // Something touching a relic is never ignored.
            if (c.type == NoiseType.Pickup) r.ignore = 0f;

            r.choice = NoiseResponse.Investigate;
            float best = r.investigate;
            if (r.ignore > best) { best = r.ignore; r.choice = NoiseResponse.Ignore; }
            if (r.radio > best) { r.choice = NoiseResponse.RadioIt; }
            return r;
        }

        static float Smooth(float x) => x * x * (3f - 2f * x);
    }
}
