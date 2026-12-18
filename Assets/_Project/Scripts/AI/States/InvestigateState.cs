// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>Walk to the last known position, look around 4 s, then Return.
    /// Fallback: point not on NavMesh (coin on a shelf) -> look at it from here, then Return.</summary>
    public class InvestigateState : GuardState
    {
        bool _unreachable;
        bool _looking;
        float _lookTimer;
        float _lookTotal;
        bool _idle;
        Quaternion _baseRot;

        public InvestigateState(GuardBrain b) : base(b) { }
        public override GuardStateId Id => GuardStateId.Investigate;

        public override void Enter() => Restart();

        public void Restart()
        {
            _looking = false;
            float normal = Config.investigateLookTime;
            _lookTotal = Brain.ConsumeLookTime(normal);
            _idle = _lookTotal != normal;
            _unreachable = !Brain.TryMoveTo(Brain.InterestPoint, Config.investigateSpeed);
            if (_unreachable)
            {
                Brain.StopMoving();
                _lookTimer = Config.investigateLookTime * 0.5f;
            }
        }

        public override void Tick(float dt)
        {
            if (_unreachable)
            {
                Brain.TurnTowards(Brain.InterestPoint);
                _lookTimer -= dt;
                if (_lookTimer <= 0f) Brain.ChangeState(GuardStateId.Return);
                return;
            }

            if (!_looking)
            {
                if (!Brain.HasArrived) return;
                _looking = true;
                _lookTimer = _lookTotal;
                _baseRot = Brain.transform.rotation;
                return;
            }

            float t = 1f - _lookTimer / Mathf.Max(_lookTotal, 0.01f);
            if (!_idle) Brain.transform.rotation = _baseRot * Quaternion.Euler(0f, Mathf.Sin(t * Mathf.PI * 2f) * 90f, 0f);
            _lookTimer -= dt;
            if (_lookTimer <= 0f)
            {
                if (!_idle) Brain.Memory.RegisterFalseAlarm(Time.time); // came here, found nothing
                Brain.ChangeState(GuardStateId.Return);
            }
        }

        public override void OnStuck() => Brain.ChangeState(GuardStateId.Return, force: true);
    }
}
