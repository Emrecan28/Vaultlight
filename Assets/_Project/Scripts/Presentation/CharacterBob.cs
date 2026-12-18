// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.Presentation
{
    /// <summary>Procedural walk feel for primitive characters until real animations land (Karahan Y7):
    /// vertical bob and side sway scaled by speed, lean into movement, idle breathing.</summary>
    public class CharacterBob : MonoBehaviour
    {
        [SerializeField] Transform _visual;
        [SerializeField] float _bobHeight = 0.06f, _bobFreq = 2.1f, _lean = 6f, _sway = 3f;

        Vector3 _lastPos, _basePos;
        float _phase, _speed;

        public void Setup(Transform visual) => _visual = visual;

        void Start()
        {
            if (_visual == null && transform.childCount > 0) _visual = transform.GetChild(0);
            if (_visual != null) _basePos = _visual.localPosition;
            _lastPos = transform.position;
        }

        void LateUpdate()
        {
            if (_visual == null) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 v = (transform.position - _lastPos) / dt; v.y = 0f;
            _lastPos = transform.position;
            _speed = Mathf.Lerp(_speed, v.magnitude, 1f - Mathf.Exp(-10f * dt));

            _phase += dt * _bobFreq * Mathf.Max(_speed, 0.6f);
            float move = Mathf.Clamp01(_speed / 3f);
            float bob = Mathf.Abs(Mathf.Sin(_phase * Mathf.PI)) * _bobHeight * move
                        + Mathf.Sin(Time.time * 1.6f) * 0.01f * (1f - move);
            _visual.localPosition = _basePos + Vector3.up * bob;

            Vector3 local = transform.InverseTransformDirection(v);
            float lean = Mathf.Clamp(local.z, -6f, 6f) / 6f * _lean;
            float sway = Mathf.Sin(_phase * Mathf.PI) * _sway * move;
            _visual.localRotation = Quaternion.Euler(lean, 0f, sway);
        }
    }
}
