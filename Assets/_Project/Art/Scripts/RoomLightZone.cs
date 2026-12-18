// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using System.Collections.Generic;
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Level
{
    /// <summary>Room trigger (Y3). When a calm guard walks into a room whose lamps are off, the guard
    /// notices ("who turned the lights off?") via GuardBrain.NotifyDarkRoom (chance = GuardConfig.darkRoomCheckChance).
    /// Polls guard positions against the box instead of physics triggers, because NavMeshAgent guards have no Rigidbody.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RoomLightZone : MonoBehaviour
    {
        [SerializeField] Light[] _lamps;
        [SerializeField] float _recheckSeconds = 25f;
        [SerializeField] float _pollInterval = 0.2f;

        readonly HashSet<GuardBrain> _inside = new HashSet<GuardBrain>();
        Bounds _bounds;
        float _poll, _nextAllowed;

        public bool IsDark
        {
            get
            {
                if (_lamps == null || _lamps.Length == 0) return false;
                foreach (var l in _lamps) if (l && l.isActiveAndEnabled) return false;
                return true;
            }
        }

        void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
        void Awake() => _bounds = GetComponent<BoxCollider>().bounds;

        void Update()
        {
            _poll -= Time.deltaTime;
            if (_poll > 0f) return;
            _poll = _pollInterval;
            foreach (var g in AlertManager.Guards)
            {
                if (g == null) continue;
                bool inRoom = _bounds.Contains(g.transform.position);
                if (!inRoom) { _inside.Remove(g); continue; }
                if (!_inside.Add(g)) continue; // already inside: only react to the moment of entering
                if (Time.time < _nextAllowed || !IsDark) continue;
                _nextAllowed = Time.time + _recheckSeconds;
                g.NotifyDarkRoom(transform.position);
            }
        }
    }
}
