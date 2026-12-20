// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>Walk the waypoint loop, pause 2 s at each point, look left and right.</summary>
    public class PatrolState : GuardState
    {
        bool _pausing;
        float _pauseTimer, _retry;
        Quaternion _baseRot;

        public PatrolState(GuardBrain b) : base(b) { }
        public override GuardStateId Id => GuardStateId.Patrol;

        public override void Enter()
        {
            _pausing = false;
            MoveToCurrent();
        }

        public override void Tick(float dt)
        {
            if (Brain.Meter >= Config.suspiciousThreshold) { Brain.ChangeState(GuardStateId.Suspicious); return; }

            if (!_pausing)
            {
                // Standing with no path (e.g. NavMesh was built after Enter): retry once a second.
                _retry -= dt;
                if (_retry <= 0f && Brain.Agent.isOnNavMesh && !Brain.Agent.hasPath && !Brain.Agent.pathPending
                    && (Brain.transform.position - Brain.Waypoints[Brain.WaypointIndex]).sqrMagnitude > 1f)
                { _retry = 1f; MoveToCurrent(); return; }
                if (!Brain.HasArrived) return;
                Brain.ClearStuckTries();
                _pausing = true;
                _pauseTimer = Config.waypointPause * Brain.PauseMultiplier;
                _baseRot = Brain.transform.rotation;
                return;
            }

            // Look left/right during the pause.
            float total = Config.waypointPause * Brain.PauseMultiplier;
            float t = 1f - _pauseTimer / Mathf.Max(total, 0.01f);
            Brain.transform.rotation = _baseRot * Quaternion.Euler(0f, Mathf.Sin(t * Mathf.PI * 2f) * 60f, 0f);

            _pauseTimer -= dt;
            if (_pauseTimer > 0f) return;
            Brain.transform.rotation = _baseRot;
            _pausing = false;
            if (Brain.TryHunch()) return; // memory-driven detour
            Advance();
            MoveToCurrent();
        }

        public override void OnStuck() { Advance(); MoveToCurrent(); }

        void Advance() => Brain.WaypointIndex = (Brain.WaypointIndex + 1) % Brain.Waypoints.Count;

        void MoveToCurrent()
        {
            // Skip unreachable waypoints instead of "arriving" 16 m short.
            for (int i = 0; i < Brain.Waypoints.Count; i++)
            {
                if (Brain.TryMoveTo(Brain.Waypoints[Brain.WaypointIndex], Brain.PatrolSpeed)) return;
                Debug.LogWarning($"[{Brain.GuardName}] waypoint {Brain.WaypointIndex} unreachable, skipping.", Brain);
                Advance();
            }
            Brain.StopMoving(); // nothing reachable: stand still
        }
    }
}
