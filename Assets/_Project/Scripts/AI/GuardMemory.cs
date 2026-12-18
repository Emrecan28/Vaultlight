// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>
    /// Short-term memory: where this guard has seen or chased the player, and how often its noise
    /// investigations came to nothing. Hotspots fade over time; a guard on patrol sometimes takes a
    /// "hunch" detour to re-check the strongest one. Pure C#: owned by GuardBrain, unit-testable.
    /// </summary>
    public class GuardMemory
    {
        public struct Hotspot { public Vector3 position; public float strength; public float lastChecked; }

        readonly List<Hotspot> _spots = new List<Hotspot>();
        readonly List<float> _falseAlarms = new List<float>();
        const float MergeRadius = 3f, Decay = 0.012f; // strength lost per second (≈ 80 s to forget a full sighting)

        public IReadOnlyList<Hotspot> Hotspots => _spots;

        public void RememberSighting(Vector3 pos, float weight, float now)
        {
            for (int i = 0; i < _spots.Count; i++)
            {
                if ((_spots[i].position - pos).sqrMagnitude > MergeRadius * MergeRadius) continue;
                var h = _spots[i];
                h.position = Vector3.Lerp(h.position, pos, 0.5f);
                h.strength = Mathf.Min(1f, h.strength + weight);
                _spots[i] = h;
                return;
            }
            _spots.Add(new Hotspot { position = pos, strength = Mathf.Min(1f, weight), lastChecked = now });
            if (_spots.Count > 6) _spots.RemoveAt(0);
        }

        public void Tick(float dt)
        {
            for (int i = _spots.Count - 1; i >= 0; i--)
            {
                var h = _spots[i];
                h.strength -= Decay * dt;
                if (h.strength <= 0.05f) _spots.RemoveAt(i); else _spots[i] = h;
            }
        }

        /// <summary>Strongest hotspot not checked in the last cooldown seconds.</summary>
        public bool TryGetHunch(float now, float cooldown, out Vector3 pos, out float strength)
        {
            pos = default; strength = 0f;
            int best = -1;
            for (int i = 0; i < _spots.Count; i++)
                if (now - _spots[i].lastChecked >= cooldown && _spots[i].strength > strength) { best = i; strength = _spots[i].strength; }
            if (best < 0) return false;
            var h = _spots[best]; h.lastChecked = now; _spots[best] = h;
            pos = h.position;
            return true;
        }

        public void RegisterFalseAlarm(float now) => _falseAlarms.Add(now);

        public int RecentFalseAlarms(float now, float window = 60f)
        {
            _falseAlarms.RemoveAll(t => now - t > window);
            return _falseAlarms.Count;
        }

        public void Clear() { _spots.Clear(); _falseAlarms.Clear(); }
    }
}
