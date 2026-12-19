// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using UnityEngine;
using UnityEngine.InputSystem;

namespace Vaultlight.Presentation
{
    /// <summary>
    /// 3/4 isometric perspective camera (Shadow Tactics / Desperados style): narrow FOV for a near-orthographic
    /// read, smooth follow with look-ahead, Q/E rotate in 90° steps, mouse wheel zoom, screen shake.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class IsoCameraRig : MonoBehaviour
    {
        public static IsoCameraRig Instance { get; private set; }

        public Transform target;
        [SerializeField] float _pitch = 52f;
        [SerializeField] float _yaw = 45f;
        [SerializeField] float _distance = 24f;
        [SerializeField] Vector2 _zoomRange = new Vector2(14f, 34f);
        [SerializeField] float _fov = 32f;
        [SerializeField] float _followSharpness = 6f;
        [SerializeField] float _lookAhead = 2.2f;
        [SerializeField] float _rotateSharpness = 8f;

        float _yawTarget, _distTarget, _shake;
        Vector3 _focus, _lastTargetPos;
        Camera _cam;

        /// <summary>Camera yaw in degrees: movement input is rotated by this so W is always "up the screen".</summary>
        public float Yaw => _yaw;

        void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            _cam.fieldOfView = _fov;
            _cam.nearClipPlane = 1f;
            _cam.farClipPlane = 200f;
            _yawTarget = _yaw;
            _distTarget = _distance;
            if (target != null) _focus = _lastTargetPos = target.position;
        }

        /// <summary>Temporary close-up (caught cam). Set back to the old value afterwards.</summary>
        public float DistanceTarget { get => _distTarget; set => _distTarget = Mathf.Clamp(value, 6f, _zoomRange.y); }
        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) _yawTarget -= 90f;
                if (kb.eKey.wasPressedThisFrame && kb.leftAltKey.isPressed) _yawTarget += 90f; // E is EMP; Alt+E rotates
                if (kb.tabKey.wasPressedThisFrame) _yawTarget += 90f;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f) _distTarget = Mathf.Clamp(_distTarget - Mathf.Sign(wheel) * 2f, _zoomRange.x, _zoomRange.y);
            }

            _yaw = Mathf.LerpAngle(_yaw, _yawTarget, 1f - Mathf.Exp(-_rotateSharpness * dt));
            _distance = Mathf.Lerp(_distance, _distTarget, 1f - Mathf.Exp(-6f * dt));

            Vector3 vel = (target.position - _lastTargetPos) / Mathf.Max(Time.deltaTime, 0.0001f);
            _lastTargetPos = target.position;
            vel.y = 0f;
            Vector3 goal = target.position + Vector3.ClampMagnitude(vel * 0.35f, _lookAhead);
            _focus = Vector3.Lerp(_focus, goal, 1f - Mathf.Exp(-_followSharpness * dt));

            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pos = _focus - rot * Vector3.forward * _distance;
            if (_shake > 0.001f)
            {
                pos += Random.insideUnitSphere * _shake * 0.35f;
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 2.5f);
            }
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
