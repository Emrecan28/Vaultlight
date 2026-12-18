// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
namespace Vaultlight.AI
{
    /// <summary>Stop, turn to the point of interest, "?" icon. After 3 s decide: Investigate or back to Patrol.</summary>
    public class SuspiciousState : GuardState
    {
        public SuspiciousState(GuardBrain b) : base(b) { }
        public override GuardStateId Id => GuardStateId.Suspicious;

        public override void Enter()
        {
            Brain.StopMoving();
            Brain.InterestPoint = Brain.Perception.LastSeenPosition;
        }

        public override void Tick(float dt)
        {
            if (Brain.Perception.CanSeeTarget) Brain.InterestPoint = Brain.Perception.LastSeenPosition;
            Brain.TurnTowards(Brain.InterestPoint);

            if (Brain.Meter <= 0f) { Brain.ChangeState(GuardStateId.Patrol); return; }
            if (Brain.StateTime < Config.suspiciousDecideTime) return;

            if (Brain.Meter >= Config.suspiciousThreshold) Brain.Investigate(Brain.InterestPoint);
            else Brain.ChangeState(GuardStateId.Patrol);
        }
    }
}
