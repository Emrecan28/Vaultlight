// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>
    /// Sight: 90° cone, 10 m, raycast on Occluders layer, fill speed scaled by player light value.
    /// Meter: 0.4 = Suspicious, 1.0 = Chase, drains 0.2/s out of sight (GDD §5 Perception rules).
    /// </summary>
    public class GuardPerception : MonoBehaviour
    {
        GuardConfig _config;
        bool _sawTargetHide;
        bool _prevVisible;

        public float Meter { get; private set; }
        public bool CanSeeTarget { get; private set; }
        public Vector3 LastSeenPosition { get; private set; }
        public float TimeSinceSeen { get; private set; } = float.MaxValue;
        public GuardTarget Target => GuardTarget.Current;

        public void Init(GuardConfig config) => _config = config;

        /// <summary>Pure math, unit tested. Meter gained per second while the player is seen.</summary>
        public static float ComputeFillRate(float lightValue, float distance, GuardConfig c)
        {
            float rate = Mathf.Lerp(c.shadowDetection, c.lightDetection, Mathf.Clamp01(lightValue));
            if (distance < c.closeDistance) rate *= c.closeMultiplier;
            return rate;
        }

        public void Tick(float dt)
        {
            if (_config == null) return;
            var target = Target;
            float dist = 0f;
            bool seen = target != null && CheckSight(target, out dist);

            if (target != null)
            {
                // Hidden player is invisible unless this guard saw them get in.
                if (target.IsHidden)
                {
                    if (_prevVisible && !_sawTargetHide) _sawTargetHide = true;
                    seen = _sawTargetHide && InCone(target, out dist);
                }
                else _sawTargetHide = false;
            }

            CanSeeTarget = seen;
            _prevVisible = seen;

            if (seen)
            {
                Meter = Mathf.Min(1f, Meter + ComputeFillRate(target.LightValue, dist, _config) * AdaptiveDifficulty.Scale * dt);
                LastSeenPosition = target.Position;
                TimeSinceSeen = 0f;
            }
            else
            {
                Meter = Mathf.Max(0f, Meter - _config.meterDrainPerSecond * AlertDirector.DrainMultiplier * dt);
                TimeSinceSeen += dt;
            }
        }

        public void SetMeter(float value) => Meter = Mathf.Clamp01(value);

        public void ForgetTarget()
        {
            Meter = 0f; _sawTargetHide = false; _prevVisible = false; CanSeeTarget = false;
            TimeSinceSeen = float.MaxValue;
        }

        Vector3 Eye => transform.position + Vector3.up * _config.eyeHeight;

        bool InCone(GuardTarget t, out float dist)
        {
            Vector3 to = t.AimPoint - Eye;
            dist = to.magnitude;
            if (dist > _config.viewDistance * AlertDirector.ViewMultiplier) return false;
            Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
            if (flat.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(transform.forward, flat) <= _config.viewAngle * 0.5f;
        }

        bool CheckSight(GuardTarget t, out float dist)
        {
            if (!InCone(t, out dist)) return false;
            Vector3 dir = (t.AimPoint - Eye) / Mathf.Max(dist, 0.0001f);
            return !Physics.Raycast(Eye, dir, dist, _config.occluderMask, QueryTriggerInteraction.Ignore);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (_config == null) return;
            Gizmos.color = CanSeeTarget ? Color.red : new Color(1f, 0.9f, 0.3f, 0.8f);
            Vector3 eye = Eye;
            Vector3 l = Quaternion.Euler(0, -_config.viewAngle * 0.5f, 0) * transform.forward * _config.viewDistance;
            Vector3 r = Quaternion.Euler(0, _config.viewAngle * 0.5f, 0) * transform.forward * _config.viewDistance;
            Gizmos.DrawLine(eye, eye + l);
            Gizmos.DrawLine(eye, eye + r);
            Gizmos.DrawLine(eye + l, eye + r);
            if (TimeSinceSeen < 30f) Gizmos.DrawWireSphere(LastSeenPosition, 0.3f);
        }
#endif
    }
}
