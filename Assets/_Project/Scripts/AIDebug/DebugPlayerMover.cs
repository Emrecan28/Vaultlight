// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;
using UnityEngine.InputSystem;
using Vaultlight.AI;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>
    /// TEST-ONLY player so the guard AI can be tested before Kartal's PlayerController is merged.
    /// WASD move · Ctrl sneak · Shift run · Click coin · H hide · F fuse box (near) · E EMP camera (near) · R reset.
    /// Uses GDD speeds and noise radii. Do not ship; Museum.unity uses the real PlayerController.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(GuardTarget))]
    public class DebugPlayerMover : MonoBehaviour
    {
        [SerializeField] float _sneak = 1.8f, _walk = 3.5f, _run = 6f;
        [SerializeField] float _walkNoise = 3f, _runNoise = 8f, _coinNoise = 7f, _coinRange = 10f;
        [SerializeField] float _stepInterval = 0.45f;
        [SerializeField] int _coins = 3;
        [SerializeField] int _emps = 2;

        CharacterController _cc;
        GuardTarget _target;
        float _stepTimer;

        void Awake() { _cc = GetComponent<CharacterController>(); _target = GetComponent<GuardTarget>(); }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (Time.timeScale <= 0f) return; // menu / rank screen open: clicks belong to the UI

            Vector3 dir = Vector3.zero;
            if (kb.wKey.isPressed) dir.z += 1; if (kb.sKey.isPressed) dir.z -= 1;
            if (kb.dKey.isPressed) dir.x += 1; if (kb.aKey.isPressed) dir.x -= 1;
            dir = Vector3.ClampMagnitude(dir, 1f);
            // Camera-relative: W is always "up the screen", whatever way the iso camera faces.
            float yaw = Vaultlight.Presentation.IsoCameraRig.Instance != null ? Vaultlight.Presentation.IsoCameraRig.Instance.Yaw : 0f;
            dir = Quaternion.Euler(0f, yaw, 0f) * dir;

            bool sneak = kb.leftCtrlKey.isPressed, run = kb.leftShiftKey.isPressed && !sneak;
            float speed = sneak ? _sneak : run ? _run : _walk;
            float noise = sneak ? 0f : run ? _runNoise : _walkNoise;

            if (!_target.IsHidden)
            {
                _cc.SimpleMove(dir * speed);
                if (dir.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-14f * Time.deltaTime));
                    _stepTimer -= Time.deltaTime;
                    if (_stepTimer <= 0f)
                    {
                        _stepTimer = _stepInterval;
                        NoiseSystem.Emit(transform.position, noise, run ? NoiseType.Run : NoiseType.Footstep, gameObject);
                    }
                }
            }

            if (kb.hKey.wasPressedThisFrame) _target.IsHidden = !_target.IsHidden;
            if (kb.fKey.wasPressedThisFrame && GuardDirector.Instance != null)
            {
                var fuse = GameObject.Find("FuseBox");
                if (fuse != null && Vector3.Distance(fuse.transform.position, transform.position) < 3f)
                    GuardDirector.Instance.TriggerPowerOutage(fuse.transform.position);
            }
            if (kb.eKey.wasPressedThisFrame && _emps > 0)
            {
                foreach (var cam in FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None))
                    if (Vector3.Distance(cam.transform.position, transform.position) < 6f) { cam.Disable(12f); _emps--; break; }
            }
            if (kb.rKey.wasPressedThisFrame) foreach (var g in AlertManager.Guards) g.ResetToStart();

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && _coins > 0 && Camera.main != null)
            {
                var ray = Camera.main.ScreenPointToRay(mouse.position.ReadValue());
                if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d))
                {
                    Vector3 p = ray.GetPoint(d);
                    Vector3 off = Vector3.ClampMagnitude(p - transform.position, _coinRange);
                    _coins--;
                    NoiseSystem.Emit(transform.position + off, _coinNoise, NoiseType.Coin, gameObject);
                }
            }
        }

        public int Coins => _coins;
        public int Emps => _emps;
    }
}
