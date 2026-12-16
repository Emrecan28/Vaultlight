// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Core;

namespace Vaultlight.Player
{
    /// <summary>
    /// K5: locker or display case. Hold Interact 0.6 s to get in (GDD 4), press again to get out.
    /// While inside, GuardTarget.IsHidden = true: guards cannot see the player unless one saw them get in
    /// (GuardPerception handles that rule). A searching guard opens the nearest spot (IGuardSearchable):
    /// if the player is inside, they are pulled out in front of the guard.
    /// </summary>
    public class HidingSpot : MonoBehaviour, IInteractable, IGuardSearchable
    {
        [SerializeField] string _label = "locker";
        [SerializeField] float _enterTime = 0.6f;
        [SerializeField] float _exitTime = 0.2f;
        [Tooltip("Local point in front of the spot: where the player stands to use it and where a guard opens it")]
        [SerializeField] Vector3 _frontOffset = new Vector3(0f, 0f, 1f);
        [Tooltip("Local point where the hidden player is kept")]
        [SerializeField] Vector3 _insideOffset = Vector3.zero;
        [Tooltip("Optional door that swings open when a guard searches")]
        [SerializeField] Transform _door;

        PlayerController _occupant;
        float _doorOpenUntil;
        Quaternion _doorClosed;

        public bool Occupied => _occupant != null;
        public string Label => _label;

        public void Setup(string label, Vector3 frontOffset, Vector3 insideOffset, Transform door = null)
        {
            _label = label; _frontOffset = frontOffset; _insideOffset = insideOffset; _door = door;
            if (_door) _doorClosed = _door.localRotation;
        }

        // ---------- IInteractable ----------
        public string Prompt => _occupant != null ? $"Leave the {_label}" : $"Hide in the {_label}";
        public float HoldTime => _occupant != null ? _exitTime : _enterTime;
        public Vector3 Position => FrontPosition;

        public bool CanInteract(GameObject who)
        {
            var pc = who != null ? who.GetComponent<PlayerController>() : null;
            if (pc == null) return false;
            return _occupant == null ? !pc.IsHiding : _occupant == pc;
        }

        public void Interact(GameObject who)
        {
            var pc = who.GetComponent<PlayerController>();
            if (pc == null) return;
            if (_occupant == null) Enter(pc);
            else if (_occupant == pc) ForceExit(pc, false);
        }

        // ---------- IGuardSearchable ----------
        public Vector3 SearchPosition => FrontPosition;

        public void OpenBy(GuardBrain guard)
        {
            OpenDoor();
            if (_occupant == null) return;
            var pc = _occupant;
            ForceExit(pc, true);
            if (guard != null) guard.Say("Got you!");
            GameEvents.RaiseToast($"{(guard != null ? guard.GuardName : "A guard")} opened the {_label}!");
        }

        // ---------- enter / exit ----------
        Vector3 FrontPosition
        {
            get
            {
                Vector3 p = transform.TransformPoint(_frontOffset);
                return new Vector3(p.x, FloorY(p), p.z);
            }
        }

        float FloorY(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform)) return hit.point.y;
            return 0f;
        }

        void Enter(PlayerController pc)
        {
            _occupant = pc;
            pc.EnterHiding(this, transform.TransformPoint(_insideOffset));
        }

        /// <summary>Leave the spot. found = a guard pulled the player out.</summary>
        public void ForceExit(PlayerController pc, bool found)
        {
            if (_occupant != pc) return;
            _occupant = null;
            pc.ExitHiding(FrontPosition + Vector3.up * 1.0f);
            if (found) pc.SetControlsEnabled(true);
        }

        void OpenDoor()
        {
            if (_door == null) return;
            _doorOpenUntil = Time.time + 2f;
        }

        void Update()
        {
            if (_door == null) return;
            var target = Time.time < _doorOpenUntil ? _doorClosed * Quaternion.Euler(0f, -100f, 0f) : _doorClosed;
            _door.localRotation = Quaternion.RotateTowards(_door.localRotation, target, 360f * Time.deltaTime);
        }

        void Awake() { if (_door) _doorClosed = _door.localRotation; }

        void OnEnable()
        {
            InteractableRegistry.Register(this);
            HidingSpotRegistry.Register(this);
        }

        void OnDisable()
        {
            InteractableRegistry.Unregister(this);
            HidingSpotRegistry.Unregister(this);
            if (_occupant != null) ForceExit(_occupant, false);
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.5f, 0.7f, 1f);
            Gizmos.DrawWireSphere(transform.TransformPoint(_frontOffset), 0.25f);
            Gizmos.DrawLine(transform.position, transform.TransformPoint(_frontOffset));
        }
#endif
    }
}
