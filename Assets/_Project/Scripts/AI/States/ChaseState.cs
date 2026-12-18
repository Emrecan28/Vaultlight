// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>Run to the player (6.5 m/s), "!" icon, radio nearby guards.
    /// Touch = caught. Lost sight for 3 s = Search.</summary>
    public class ChaseState : GuardState
    {
        const float RepathInterval = 0.2f;
        float _repathTimer;
        float _lostTimer;

        public ChaseState(GuardBrain b) : base(b) { }
        public override GuardStateId Id => GuardStateId.Chase;

        public override void Enter()
        {
            _repathTimer = 0f;
            _lostTimer = 0f;
            GuardEvents.RaiseAlert(Brain);
            AlertManager.RadioCall(Brain, Brain.Perception.LastSeenPosition);
        }

        public override void Tick(float dt)
        {
            var p = Brain.Perception;
            var target = p.Target;

            if (p.CanSeeTarget) _lostTimer = 0f;
            else _lostTimer += dt;

            if (_lostTimer >= Config.chaseLoseSightTime)
            {
                Brain.InterestPoint = p.LastSeenPosition;
                Brain.ChangeState(GuardStateId.Search, force: true);
                return;
            }

            Vector3 goal = p.CanSeeTarget && target != null ? target.Position : p.LastSeenPosition;
            _repathTimer -= dt;
            if (_repathTimer <= 0f)
            {
                _repathTimer = RepathInterval;
                Brain.ChaseTowards(goal, Config.chaseSpeed);
            }
            if (p.CanSeeTarget) Brain.TurnTowards(goal, 720f);

            if (target != null && p.CanSeeTarget)
            {
                Vector3 d = target.Position - Brain.transform.position; d.y = 0f;
                if (d.magnitude <= Config.catchDistance) Brain.OnCaughtPlayer();
            }
        }

        // Already chasing: noises and radio calls are ignored.
        public override void OnNoise(NoiseEvent noise) { }
        public override void OnRadio(Vector3 point) { }
        public override void OnStuck() { _repathTimer = 0f; }
    }
}
