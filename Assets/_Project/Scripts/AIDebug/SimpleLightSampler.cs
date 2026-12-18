// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>
    /// Stand-in for Kartal's PlayerVisibility: estimates the 0..1 light value under the player from
    /// enabled point/spot lights (distance falloff, spot cone, wall occlusion). Light switches that
    /// disable a Light component work automatically. Replace with PlayerVisibility when it lands.
    /// </summary>
    [RequireComponent(typeof(GuardTarget))]
    public class SimpleLightSampler : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float _ambient = 0.05f;
        [Tooltip("Light intensity that counts as fully lit at the light's position")]
        [SerializeField] float _fullIntensity = 2f;
        [SerializeField] LayerMask _occluders = 1;
        [SerializeField] float _sampleInterval = 0.1f;
        [SerializeField] float _refreshLightsInterval = 2f;

        GuardTarget _target;
        Light[] _lights = new Light[0];
        float _sampleTimer, _refreshTimer;

        void Awake() => _target = GetComponent<GuardTarget>();

        void Update()
        {
            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = _refreshLightsInterval;
                _lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            }
            _sampleTimer -= Time.deltaTime;
            if (_sampleTimer > 0f) return;
            _sampleTimer = _sampleInterval;
            _target.LightValue = Sample(_target.AimPoint);
        }

        float Sample(Vector3 p)
        {
            float v = _ambient;
            foreach (var l in _lights)
            {
                if (l == null || !l.isActiveAndEnabled || l.type == LightType.Directional) continue;
                if (l.transform.IsChildOf(transform)) continue;
                Vector3 to = p - l.transform.position;
                float dist = to.magnitude;
                if (dist > l.range) continue;
                if (l.type == LightType.Spot && Vector3.Angle(l.transform.forward, to) > l.spotAngle * 0.5f) continue;
                if (Physics.Linecast(l.transform.position, p, _occluders, QueryTriggerInteraction.Ignore)) continue;
                float atten = 1f - dist / l.range;
                v += Mathf.Clamp01(l.intensity / _fullIntensity) * atten * atten;
            }
            return Mathf.Clamp01(v);
        }
    }
}
