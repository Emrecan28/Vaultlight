// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Presentation;

namespace Vaultlight.Core
{
    /// <summary>
    /// K6: a relic the player steals with Interact (hold 1.0 s, GDD 4). Makes a 2 m pick-up noise, tells the
    /// GuardDirector (guard checks the empty pedestal 30 s later) and the GameManager (score, checkpoint, carry).
    /// Added automatically to every relic the RelicSpawner creates.
    /// </summary>
    public class RelicPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] string _relicName = "Relic";
        [SerializeField] int _value = 1000;
        [SerializeField] int _index;
        [SerializeField] float _holdTime = 1.0f;
        [SerializeField] float _pickupNoise = 2f;

        Vector3 _pedestal;
        bool _taken;

        public string RelicName => _relicName;
        public int Index => _index;
        public bool Taken => _taken;

        public string Prompt => $"Steal {_relicName}";
        public float HoldTime => _holdTime;
        public Vector3 Position => _pedestal;

        /// <summary>Adds (or returns) the pickup on a spawned relic. Reads name/value from RelicVisual when present.</summary>
        public static RelicPickup EnsureOn(GameObject relic, int index)
        {
            if (relic == null) return null;
            var p = relic.GetComponent<RelicPickup>();
            if (p == null) p = relic.AddComponent<RelicPickup>();
            p._index = index;
            var v = relic.GetComponent<RelicVisual>();
            if (v != null) { p._relicName = v.relicName; p._value = v.value; }
            return p;
        }

        void Awake() => _pedestal = transform.position;
        void OnEnable() => InteractableRegistry.Register(this);
        void OnDisable() => InteractableRegistry.Unregister(this);

        public bool CanInteract(GameObject who) => !_taken && GameManager.IsPlaying;

        public void Interact(GameObject who)
        {
            if (_taken) return;
            _taken = true;
            NoiseSystem.Emit(_pedestal, _pickupNoise, NoiseType.Pickup, who);
            if (GuardDirector.Instance != null) GuardDirector.Instance.ReportRelicTaken(_pedestal);
            GameEvents.RaiseRelicCollected(new RelicInfo(_relicName, _value, _index, _pedestal));

            var visual = GetComponent<RelicVisual>();
            if (visual != null) visual.Collect();   // fires RelicVisual.Collected and destroys the object
            else Destroy(gameObject);
        }
    }
}
