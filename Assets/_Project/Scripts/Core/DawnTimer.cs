// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System.Collections.Generic;
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Core
{
    /// <summary>
    /// The night's clock (GDD 4: 8:00 countdown). In the last 2:00 the dawn phase starts: ambient light and
    /// lamps get brighter and the player's light value gets a bonus, so shadows shrink. The GameManager
    /// ticks it, so pause stops it.
    /// </summary>
    public class DawnTimer : MonoBehaviour
    {
        /// <summary>0 before dawn, then 0..1 over the dawn phase. PlayerVisibility reads it.</summary>
        public static float Dawn01 { get; private set; }
        /// <summary>Extra light value on the player right now (shadows shrink at dawn).</summary>
        public static float PlayerLightBonus { get; private set; }

        RunConfig _config;
        readonly List<(Light light, float intensity)> _lamps = new List<(Light, float)>();
        Color _sky, _equator, _ground;
        float _ambientIntensity;
        bool _captured;

        public float Duration => _config != null ? _config.runSeconds : 480f;
        public float Remaining { get; private set; }
        public float Elapsed => Duration - Remaining;
        public bool IsDawn { get; private set; }
        public bool Expired => Remaining <= 0f;

        public void Init(RunConfig config)
        {
            _config = config;
            ResetTimer();
        }

        public void ResetTimer()
        {
            RestoreLights();
            Remaining = Duration;
            IsDawn = false;
            Dawn01 = 0f;
            PlayerLightBonus = 0f;
        }

        /// <summary>Advance the clock. Returns true on the frame the timer runs out.</summary>
        public bool Tick(float dt)
        {
            if (Remaining <= 0f) return false;
            Remaining = Mathf.Max(0f, Remaining - dt);

            float warn = _config != null ? _config.dawnWarningSeconds : 120f;
            if (!IsDawn && Remaining <= warn)
            {
                IsDawn = true;
                CaptureLights();
                GameEvents.RaiseDawnStarted();
                GameEvents.RaiseToast("Dawn is coming. The shadows are shrinking.");
            }
            if (IsDawn)
            {
                Dawn01 = warn > 0f ? Mathf.Clamp01(1f - Remaining / warn) : 1f;
                ApplyDawn(Dawn01);
            }
            return Remaining <= 0f;
        }

        public string Clock()
        {
            int s = Mathf.CeilToInt(Remaining);
            return $"{s / 60}:{s % 60:00}";
        }

        void CaptureLights()
        {
            if (_captured) return;
            _captured = true;
            _sky = RenderSettings.ambientSkyColor; _equator = RenderSettings.ambientEquatorColor; _ground = RenderSettings.ambientGroundColor;
            _ambientIntensity = RenderSettings.ambientIntensity;
            _lamps.Clear();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) continue;
                if (l.GetComponentInParent<GuardBrain>() != null) continue;   // flashlights stay as they are
                if (l.GetComponentInParent<SecurityCamera>() != null) continue;
                if (l.GetComponentInParent<GuardTarget>() != null) continue;     // the player's own lights
                _lamps.Add((l, l.intensity));
            }
        }

        void ApplyDawn(float t)
        {
            if (!_captured || _config == null) return;
            float amb = Mathf.Lerp(1f, _config.dawnAmbientMultiplier, t);
            Color warm = new Color(1f, 0.85f, 0.7f);
            RenderSettings.ambientSkyColor = Color.Lerp(_sky, _sky * amb * 1.2f + warm * 0.08f * t, t);
            RenderSettings.ambientEquatorColor = _equator * amb;
            RenderSettings.ambientGroundColor = _ground * amb;
            float lamp = Mathf.Lerp(1f, _config.dawnLampMultiplier, t);
            foreach (var (light, intensity) in _lamps) if (light != null) light.intensity = intensity * lamp;
            PlayerLightBonus = _config.dawnPlayerLightBonus * t;
        }

        void RestoreLights()
        {
            if (!_captured) return;
            RenderSettings.ambientSkyColor = _sky; RenderSettings.ambientEquatorColor = _equator; RenderSettings.ambientGroundColor = _ground;
            RenderSettings.ambientIntensity = _ambientIntensity;
            foreach (var (light, intensity) in _lamps) if (light != null) light.intensity = intensity;
            _lamps.Clear();
            _captured = false;
        }

        void OnDestroy() { RestoreLights(); Dawn01 = 0f; PlayerLightBonus = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Dawn01 = 0f; PlayerLightBonus = 0f; }
    }
}
