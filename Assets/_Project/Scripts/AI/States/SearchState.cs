// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Vaultlight.AI
{
    /// <summary>Check 3 random NavMesh points within 8 m of the last seen point and open 1 hiding spot nearby.
    /// 20 s without finding the player -> Return.</summary>
    public class SearchState : GuardState
    {
        readonly List<Vector3> _points = new List<Vector3>();
        IGuardSearchable _spot;
        int _index;
        bool _looking;
        float _lookTimer;

        public SearchState(GuardBrain b) : base(b) { }
        public override GuardStateId Id => GuardStateId.Search;

        public override void Enter()
        {
            Vector3 center = Brain.InterestPoint;
            _points.Clear();
            _spot = HidingSpotRegistry.FindNearest(center, Config.searchRadius);
            if (_spot != null) _points.Add(_spot.SearchPosition);

            for (int tries = 0; _points.Count < Config.searchPoints + (_spot != null ? 1 : 0) && tries < 20; tries++)
            {
                Vector2 r = Random.insideUnitCircle * Config.searchRadius;
                if (NavMesh.SamplePosition(center + new Vector3(r.x, 0f, r.y), out var hit, 2f, NavMesh.AllAreas))
                    _points.Add(hit.position);
            }
            _index = -1;
            NextPoint();
        }

        public override void Tick(float dt)
        {
            if (Brain.StateTime >= Config.searchDuration) { Brain.ChangeState(GuardStateId.Return); return; }

            if (!_looking)
            {
                if (!Brain.HasArrived) return;
                if (_spot != null && _index == 0) { _spot.OpenBy(Brain); _spot = null; }
                _looking = true;
                _lookTimer = Config.searchLookTime;
                return;
            }

            Brain.transform.Rotate(0f, 120f * dt, 0f);
            _lookTimer -= dt;
            if (_lookTimer <= 0f) NextPoint();
        }

        public override void OnStuck() => NextPoint();

        void NextPoint()
        {
            _looking = false;
            while (++_index < _points.Count)
                if (Brain.TryMoveTo(_points[_index], Config.investigateSpeed)) return;
            Brain.ChangeState(GuardStateId.Return, force: true); // all points checked
        }
    }
}
