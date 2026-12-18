// AI-assisted: Claude, 2026-12-11; reviewed by Emrecan Garip
using System;
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>
    /// Sweeping security camera (final design §4). Same light rule as guards: shadows are safe.
    /// Seeing the player for lockTime calls the 2 nearest guards and raises heat by 1.
    /// Players can blind it for a while with the fuse box / EMP gadget: Disable(seconds).
    /// </summary>
    public class SecurityCamera : MonoBehaviour
    {
        public enum CamState { Sweeping, Tracking, Alarm, Disabled }

        [SerializeField] Transform _head;
        [SerializeField] float _sweepAngle = 70f, _sweepSpeed = 25f;
        [SerializeField] float _viewAngle = 50f, _viewDistance = 12f;
        [SerializeField, Range(0, 1)] float _minLight = 0.3f;
        [SerializeField] float _lockTime = 1.5f, _alarmCooldown = 8f;
        [SerializeField] int _guardsCalled = 2;
        [SerializeField] LayerMask _occluders = 1;
        [SerializeField] Light _lamp;

        public CamState State { get; private set; }
        public float Lock01 => Mathf.Clamp01(_lock / _lockTime);
        public static event Action<SecurityCamera> Triggered;

        float _lock, _cooldown, _disabledFor, _sweepT;
        Quaternion _baseRot;

        void Awake()
        {
            if (_head == null) _head = transform;
            _baseRot = _head.localRotation;
        }

        public void Disable(float seconds)
        {
            _disabledFor = Mathf.Max(_disabledFor, seconds);
            State = CamState.Disabled;
            _lock = 0f;
            if (_lamp) _lamp.enabled = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_disabledFor > 0f)
            {
                _disabledFor -= dt;
                if (_disabledFor > 0f) return;
                if (_lamp) _lamp.enabled = true;
                State = CamState.Sweeping;
            }
            _cooldown -= dt;

            var t = GuardTarget.Current;
            bool sees = t != null && !t.IsHidden && t.LightValue >= _minLight && CanSee(t.AimPoint);

            if (sees)
            {
                State = CamState.Tracking;
                Vector3 dir = t.AimPoint - _head.position;
                _head.rotation = Quaternion.RotateTowards(_head.rotation, Quaternion.LookRotation(dir), 90f * dt);
                _lock += dt;
                if (_lock >= _lockTime && _cooldown <= 0f) Fire(t.Position);
            }
            else
            {
                _lock = Mathf.Max(0f, _lock - dt);
                if (State != CamState.Alarm || _cooldown <= 0f) State = CamState.Sweeping;
                _sweepT += dt * _sweepSpeed;
                float yaw = Mathf.Sin(_sweepT * Mathf.Deg2Rad * 4f) * _sweepAngle * 0.5f;
                _head.localRotation = Quaternion.Slerp(_head.localRotation, _baseRot * Quaternion.Euler(0f, yaw, 0f), 4f * dt);
            }
            if (_lamp) _lamp.color = State == CamState.Sweeping ? new Color(0.4f, 1f, 0.5f)
                                   : Color.Lerp(new Color(1f, 0.8f, 0.2f), Color.red, Lock01);
        }

        void Fire(Vector3 at)
        {
            State = CamState.Alarm;
            _cooldown = _alarmCooldown;
            _lock = 0f;
            AlertManager.RadioCallFrom(at, _guardsCalled);
            if (AlertDirector.Instance != null) AlertDirector.Instance.Raise(1);
            Triggered?.Invoke(this);
        }

        bool CanSee(Vector3 p)
        {
            Vector3 to = p - _head.position;
            float d = to.magnitude;
            if (d > _viewDistance || Vector3.Angle(_head.forward, to) > _viewAngle * 0.5f) return false;
            return !Physics.Raycast(_head.position, to / d, d, _occluders, QueryTriggerInteraction.Ignore);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Triggered = null;

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            var h = _head != null ? _head : transform;
            Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.6f);
            Vector3 l = Quaternion.AngleAxis(-_viewAngle * 0.5f, h.up) * h.forward * _viewDistance;
            Vector3 r = Quaternion.AngleAxis(_viewAngle * 0.5f, h.up) * h.forward * _viewDistance;
            Gizmos.DrawLine(h.position, h.position + l);
            Gizmos.DrawLine(h.position, h.position + r);
        }
#endif
    }
}
