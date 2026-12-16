// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;

namespace Vaultlight.Player
{
    /// <summary>All player tuning (GDD 3-4). Create via Assets > Create > Vaultlight > Player Config.</summary>
    [CreateAssetMenu(menuName = "Vaultlight/Player Config", fileName = "PlayerConfig")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Movement (m/s)")]
        public float sneakSpeed = 1.8f;
        public float walkSpeed = 3.5f;
        public float runSpeed = 6f;
        [Tooltip("How fast the player reaches the target speed (m/s per second)")]
        public float acceleration = 30f;
        public float turnSharpness = 14f;
        public float gravity = -20f;

        [Header("Crouch (sneak posture)")]
        [Tooltip("Body height scale while sneaking (visual only; the capsule keeps its size)")]
        public float crouchVisualScale = 0.72f;

        [Header("Noise radius (m)")]
        public float sneakNoise = 0f;
        public float walkNoise = 3f;
        public float runNoise = 8f;
        public float landingNoise = 6f;
        [Tooltip("Fall speed (m/s) that counts as a loud landing")]
        public float landingMinSpeed = 4f;

        [Header("Stride (m between footsteps)")]
        public float sneakStride = 1.0f;
        public float walkStride = 1.5f;
        public float runStride = 2.1f;

        [Header("Light value")]
        [Tooltip("Light value in total darkness")]
        public float ambient = 0.04f;
        [Tooltip("A light this strong counts as fully lit at its source")]
        public float fullIntensity = 2.5f;
        [Tooltip("Directional light (moon) weight per unit of intensity")]
        public float directionalWeight = 0.12f;
        [Tooltip("How fast the value follows the real light (1/s)")]
        public float lightSmoothing = 12f;
        public float lightRefreshInterval = 1f;

        [Header("Coin")]
        public int coins = 3;
        public float coinRange = 10f;
        public float coinNoise = 7f;
        public float coinArcHeight = 1.2f;
        public float coinFlightTime = 0.6f;

        [Header("EMP")]
        public int emps = 2;
        public float empRadius = 6f;
        public float empDuration = 12f;

        [Header("Interact")]
        public float interactRange = 1.7f;
    }
}
