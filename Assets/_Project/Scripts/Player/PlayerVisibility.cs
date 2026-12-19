// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System.Collections.Generic;
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Player
{
    /// <summary>
    /// K2: real light value under the player (0 = dark, 1 = lit), written to GuardTarget.LightValue every frame.
    /// Samples three points on the body (feet, chest, head) against every enabled light: range falloff,
    /// spot cone (inner/outer angle), and a raycast on the Occluders layer so walls cast "shadow".
    /// Directional moonlight counts only where the sky is not blocked. Switched-off lights, power outages and
    /// guard flashlights work automatically. Dawn adds a bonus (shadows shrink).
    /// Target values: dark corner about 0.1, under a lamp about 0.9.
    /// </summary>
    [RequireComponent(typeof(GuardTarget))]
    public class PlayerVisibility : MonoBehaviour
    {
        /// <summary>Light added to every player reading, e.g. by a dawn phase in the run manager (0 = none).</summary>
        public static float ExtraLight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetExtraLight() => ExtraLight = 0f;

        [SerializeField] PlayerConfig _config;
        [Tooltip("Walls that block light (the Occluders layer in the museum)")]
        [SerializeField] LayerMask _occluders = 1;
        [Tooltip("Show the raw value as a label above the player (debug)")]
        [SerializeField] bool _debugLabel;

        GuardTarget _target;
        readonly List<Light> _lights = new List<Light>();
        float _refreshTimer;
        bool _first = true;

        /// <summary>Unsmoothed value of the last sample (debug / tests).</summary>
        public float RawValue { get; private set; }
        public float Value => _target != null ? _target.LightValue : 0f;

        public void Setup(PlayerConfig config, LayerMask occluders) { _config = config; _occluders = occluders; }

        void Awake()
        {
            _target = GetComponent<GuardTarget>();
            if (_config == null) _config = ScriptableObject.CreateInstance<PlayerConfig>();
        }

        void Update()
        {
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = _config.lightRefreshInterval;
                RefreshLights();
            }

            RawValue = SampleBody();
            float bonus = ExtraLight;
            float target = Mathf.Clamp01(RawValue + bonus);
            float v = _first ? target : Mathf.Lerp(_target.LightValue, target, 1f - Mathf.Exp(-_config.lightSmoothing * Time.deltaTime));
            _first = false;
            _target.LightValue = v;
        }

        /// <summary>Re-read the scene's lights (also call after spawning a lamp at runtime).</summary>
        public void RefreshLights()
        {
            _lights.Clear();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (!l.transform.IsChildOf(transform)) _lights.Add(l);
        }

        float SampleBody()
        {
            Vector3 p = transform.position;
            Vector3 head = _target.AimPoint;
            Vector3 feet = new Vector3(p.x, head.y - 1.85f, p.z);
            Vector3 chest = Vector3.Lerp(feet, head, 0.6f);
            float a = SamplePoint(feet), b = SamplePoint(chest), c = SamplePoint(head);
            float max = Mathf.Max(a, Mathf.Max(b, c));
            return Mathf.Clamp01(max * 0.7f + (a + b + c) / 3f * 0.3f);
        }

        /// <summary>Light value at one world point (0..1).</summary>
        public float SamplePoint(Vector3 p)
        {
            float v = _config.ambient;
            for (int i = 0; i < _lights.Count; i++)
            {
                var l = _lights[i];
                if (l == null || !l.isActiveAndEnabled || l.intensity <= 0f) continue;
                if (l.type == LightType.Directional)
                {
                    if (!Physics.Raycast(p, -l.transform.forward, 60f, _occluders, QueryTriggerInteraction.Ignore))
                        v += l.intensity * _config.directionalWeight;
                    continue;
                }
                Vector3 to = p - l.transform.position;
                float dist = to.magnitude;
                if (dist >= l.range) continue;
                float c = PointContribution(l.intensity, l.range, dist, _config.fullIntensity);
                if (l.type == LightType.Spot)
                    c *= SpotFactor(Vector3.Angle(l.transform.forward, to), l.innerSpotAngle, l.spotAngle);
                if (c <= 0.001f) continue;
                if (dist > 0.05f && Physics.Raycast(l.transform.position, to / dist, dist - 0.05f, _occluders, QueryTriggerInteraction.Ignore)) continue;
                v += c;
            }
            return Mathf.Clamp01(v);
        }

        /// <summary>Pure math (unit tested): smooth window falloff, full strength near the source.</summary>
        public static float PointContribution(float intensity, float range, float distance, float fullIntensity)
        {
            if (range <= 0f || distance >= range) return 0f;
            float f = Mathf.Clamp01(1f - distance / range);
            float s = f * f * (3f - 2f * f);   // smoothstep: 1 at the source, 0 at the edge of the range
            float window = s * s;              // squared: bright pools, quick drop into shadow (readable)
            return Mathf.Clamp01(intensity / Mathf.Max(0.01f, fullIntensity)) * window;
        }

        /// <summary>1 inside the inner cone, 0 outside the outer cone, smooth in between.</summary>
        public static float SpotFactor(float angleFromAxis, float innerAngle, float outerAngle)
        {
            float outer = outerAngle * 0.5f;
            float inner = Mathf.Min(innerAngle > 0f ? innerAngle * 0.5f : outer * 0.75f, outer - 0.01f);
            if (angleFromAxis >= outer) return 0f;
            if (angleFromAxis <= inner) return 1f;
            float t = 1f - (angleFromAxis - inner) / (outer - inner);
            return t * t * (3f - 2f * t);
        }

        void OnGUI()
        {
            if (!_debugLabel || Camera.main == null) return;
            Vector3 s = Camera.main.WorldToScreenPoint(_target.AimPoint + Vector3.up * 0.6f);
            if (s.z < 0f) return;
            GUI.Label(new Rect(s.x - 40, Screen.height - s.y - 10, 80, 20), $"light {Value:0.00}");
        }
    }
}
