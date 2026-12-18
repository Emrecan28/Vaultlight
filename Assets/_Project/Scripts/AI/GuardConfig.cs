// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>All guard tuning values (GDD §4-5). Create via Assets > Create > Vaultlight > Guard Config.</summary>
    [CreateAssetMenu(menuName = "Vaultlight/Guard Config", fileName = "GuardConfig")]
    public class GuardConfig : ScriptableObject
    {
        [Header("Movement (m/s)")]
        public float patrolSpeed = 2.0f;
        public float investigateSpeed = 2.8f;
        public float chaseSpeed = 6.5f;
        [Tooltip("Return state: patrol speed multiplier while still alert")]
        public float alertPatrolMultiplier = 1.3f;
        public float alertPatrolDuration = 30f;
        public float waypointPause = 2f;

        [Header("Vision")]
        public float viewAngle = 90f;
        public float viewDistance = 10f;
        public float eyeHeight = 1.6f;
        public float closeDistance = 4f;
        public float closeMultiplier = 1.5f;
        [Tooltip("Fill speed multiplier when the player is fully in shadow (light value 0)")]
        public float shadowDetection = 0.25f;
        [Tooltip("Fill speed multiplier when the player is fully lit (light value 1)")]
        public float lightDetection = 1.0f;
        public float meterDrainPerSecond = 0.2f;
        public float suspiciousThreshold = 0.4f;
        public float chaseThreshold = 1.0f;
        [Tooltip("Only these layers block sight (walls = 'Occluders')")]
        public LayerMask occluderMask = 1;

        [Header("Hearing")]
        public float hearingMultiplier = 1f;

        [Header("State timings (s)")]
        public float minStateTime = 0.5f;
        public float suspiciousDecideTime = 3f;
        public float investigateLookTime = 4f;
        public float chaseLoseSightTime = 3f;
        public float searchDuration = 20f;
        public int searchPoints = 3;
        public float searchRadius = 8f;
        public float searchLookTime = 1.5f;
        public float catchDistance = 0.9f;

        [Header("Team / level")]
        public float radioRadius = 15f;
        [Range(0, 1)] public float darkRoomCheckChance = 0.6f;

        [Header("Fallbacks")]
        public float stuckDistance = 0.2f;
        public float stuckTime = 3f;
        public int stuckRetries = 3;
        public float navSampleRadius = 2f;
    }
}
