// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
namespace Vaultlight.AI
{
    /// <summary>Walk back to the nearest waypoint, then Patrol slightly faster for 30 s (stays alert).</summary>
    public class ReturnState : GuardState
    {
        public ReturnState(GuardBrain b) : base(b) { }
        public override GuardStateId Id => GuardStateId.Return;

        public override void Enter()
        {
            Brain.StartAlertPatrol();
            Brain.WaypointIndex = Brain.NearestWaypointIndex();
            MoveToWaypoint();
        }

        public override void Tick(float dt)
        {
            if (Brain.Meter >= Config.suspiciousThreshold) { Brain.ChangeState(GuardStateId.Suspicious); return; }
            if (Brain.HasArrived) Brain.ChangeState(GuardStateId.Patrol);
        }

        public override void OnStuck()
        {
            Brain.WaypointIndex = (Brain.WaypointIndex + 1) % Brain.Waypoints.Count;
            MoveToWaypoint();
        }

        void MoveToWaypoint()
        {
            int n = Brain.Waypoints.Count;
            for (int i = 0; i < n; i++)
            {
                if (Brain.TryMoveTo(Brain.Waypoints[Brain.WaypointIndex], Brain.PatrolSpeed)) return;
                Brain.WaypointIndex = (Brain.WaypointIndex + 1) % n;
            }
            Brain.Agent.Warp(Brain.Waypoints[Brain.WaypointIndex]); // last resort
        }
    }
}
