// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Level
{
    /// <summary>Loose floorboard (Y6). Stepping on it makes noise a guard can hear regardless of sneaking.
    /// Reads GuardTarget.Current against its box (no physics events needed).</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class SqueakyTile : MonoBehaviour
    {
        [SerializeField] float _radius = 6f;
        [SerializeField] float _cooldown = 1.5f;
        [SerializeField] Transform _board;

        Bounds _bounds;
        bool _was;
        float _next, _press;

        void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
        void Awake() => _bounds = GetComponent<BoxCollider>().bounds;

        void Update()
        {
            var t = GuardTarget.Current;
            bool on = t != null && Inside(t.Position);
            if (on && !_was && Time.time >= _next)
            {
                _next = Time.time + _cooldown;
                _press = 0.25f;
                NoiseSystem.Emit(transform.position, _radius, NoiseType.Other, gameObject);
            }
            _was = on;
            if (_board == null) return;
            _press = Mathf.MoveTowards(_press, 0f, Time.deltaTime);
            _board.localPosition = new Vector3(0, _press > 0f ? -0.012f : 0f, 0);
        }

        bool Inside(Vector3 p) => p.x >= _bounds.min.x && p.x <= _bounds.max.x && p.z >= _bounds.min.z && p.z <= _bounds.max.z;
    }
}
