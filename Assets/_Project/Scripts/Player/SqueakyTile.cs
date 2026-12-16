// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Player
{
    /// <summary>
    /// K3: a loose floor tile. Stepping on it squeaks (6 m noise); sneaking over it halves the radius.
    /// Checks the player's feet against its box each frame, so it needs no trigger or rigidbody.
    /// </summary>
    public class SqueakyTile : MonoBehaviour
    {
        [SerializeField] Vector2 _size = new Vector2(1.2f, 1.2f);
        [SerializeField] float _noise = 6f;
        [SerializeField, Range(0, 1)] float _sneakFactor = 0.5f;
        [SerializeField] float _cooldown = 0.8f;

        bool _inside;
        float _next;

        public void Setup(Vector2 size, float noise) { _size = size; _noise = noise; }

        void Update()
        {
            var t = GuardTarget.Current;
            if (t == null) return;
            var pc = t.GetComponent<PlayerController>();
            if (pc != null && (pc.IsHiding || !pc.IsGrounded)) { _inside = false; return; }

            Vector3 l = transform.InverseTransformPoint(t.Position);
            bool inside = Mathf.Abs(l.x) <= _size.x * 0.5f && Mathf.Abs(l.z) <= _size.y * 0.5f;
            if (inside && !_inside && Time.time >= _next)
            {
                _next = Time.time + _cooldown;
                bool sneaking = pc != null && pc.Gait == Gait.Sneak;
                NoiseSystem.Emit(transform.position, _noise * (sneaking ? _sneakFactor : 1f), NoiseType.Other, t.gameObject);
            }
            _inside = inside;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(_size.x, 0.05f, _size.y));
        }
#endif
    }
}
