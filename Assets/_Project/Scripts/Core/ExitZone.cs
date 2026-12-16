// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;

namespace Vaultlight.Core
{
    /// <summary>
    /// An exit (loading dock or main exit). Checks every frame whether the player stands inside its box
    /// and asks the GameManager to end the run. A main exit is sealed for 20 s at Lockdown; the loading dock never is.
    /// </summary>
    public class ExitZone : MonoBehaviour
    {
        [SerializeField] Vector3 _size = new Vector3(4f, 3f, 3f);
        [Tooltip("Main exit: sealed during Lockdown. Loading dock: leave off.")]
        [SerializeField] bool _isMainExit;
        [Tooltip("Optional object shown while the exit is sealed (bars, red light)")]
        [SerializeField] GameObject _barrier;

        bool _wasInside;
        float _lockedUntil = -1f;

        public bool IsMainExit => _isMainExit;
        public bool Locked => Time.time < _lockedUntil;
        public float LockedFor => Mathf.Max(0f, _lockedUntil - Time.time);
        public Vector3 Size => _size;

        public void Setup(Vector3 size, bool mainExit, GameObject barrier = null)
        {
            _size = size; _isMainExit = mainExit; _barrier = barrier;
        }

        public void LockFor(float seconds)
        {
            _lockedUntil = Mathf.Max(_lockedUntil, Time.time + seconds);
            if (_barrier) _barrier.SetActive(true);
        }

        public void Unlock()
        {
            _lockedUntil = -1f;
            if (_barrier) _barrier.SetActive(false);
        }

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 l = transform.InverseTransformPoint(worldPoint);
            return Mathf.Abs(l.x) <= _size.x * 0.5f && Mathf.Abs(l.z) <= _size.z * 0.5f && l.y > -1f && l.y < _size.y;
        }

        void OnEnable() => GameManager.RegisterExit(this);
        void OnDisable() => GameManager.UnregisterExit(this);
        void Start() { if (_barrier) _barrier.SetActive(false); }

        void Update()
        {
            if (_barrier && _barrier.activeSelf && !Locked) _barrier.SetActive(false);
            var p = RunPlayer.Current;
            if (p == null || p.Transform == null) { _wasInside = false; return; }
            bool inside = Contains(p.Transform.position);
            if (inside && !_wasInside && GameManager.Instance != null) GameManager.Instance.TryExit(this);
            _wasInside = inside;
        }

        /// <summary>Forget the "already inside" edge, so standing in the zone retries (after picking up a relic).</summary>
        public void Rearm() => _wasInside = false;

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = _isMainExit ? new Color(1f, 0.8f, 0.2f) : Color.green;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up * _size.y * 0.5f, _size);
        }
#endif
    }
}
