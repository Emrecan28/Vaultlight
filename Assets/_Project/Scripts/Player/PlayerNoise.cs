// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System;
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Player
{
    /// <summary>
    /// K3: footsteps and landings become NoiseSystem events (guards hear them, noise rings show the true radius).
    /// One step per stride of ground covered: walk 3 m, run 8 m, sneak 0 m; landing from a fall 6 m.
    /// Audio (Nebil) can listen to <see cref="Step"/> for surface footstep sounds.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerNoise : MonoBehaviour
    {
        /// <summary>(gait, position, radius) every footstep, also silent sneaking steps (for quiet SFX).</summary>
        public static event Action<Gait, Vector3, float> Step;

        PlayerController _pc;
        float _distance;
        Vector3 _last;

        void Awake() { _pc = GetComponent<PlayerController>(); _last = transform.position; }
        void OnEnable() => _pc.Landed += OnLanded;
        void OnDisable() => _pc.Landed -= OnLanded;

        void Update()
        {
            Vector3 p = transform.position;
            Vector3 delta = p - _last; delta.y = 0f;
            _last = p;
            if (_pc.IsHiding || !_pc.IsGrounded) return;
            if (delta.magnitude > 3f) { _distance = 0f; return; }   // teleport, not a step

            _distance += delta.magnitude;
            float stride = StrideFor(_pc.Gait);
            if (_distance < stride) return;
            _distance -= stride;

            float radius = RadiusFor(_pc.Gait, _pc.Config);
            Step?.Invoke(_pc.Gait, p, radius);
            if (radius > 0f) NoiseSystem.Emit(p, radius, _pc.Gait == Gait.Run ? NoiseType.Run : NoiseType.Footstep, gameObject);
        }

        float StrideFor(Gait g) => g == Gait.Sneak ? _pc.Config.sneakStride : g == Gait.Run ? _pc.Config.runStride : _pc.Config.walkStride;

        public static float RadiusFor(Gait g, PlayerConfig c) => g == Gait.Sneak ? c.sneakNoise : g == Gait.Run ? c.runNoise : c.walkNoise;

        void OnLanded(float fallSpeed)
        {
            if (fallSpeed < _pc.Config.landingMinSpeed) return;
            NoiseSystem.Emit(transform.position, _pc.Config.landingNoise, NoiseType.Other, gameObject);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Step = null;
    }
}
