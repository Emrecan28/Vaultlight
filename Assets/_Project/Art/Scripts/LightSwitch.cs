// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Level
{
    /// <summary>Wall switch for one room (Y3). Toggles the room's lamps (guards and the light sampler read Light.enabled),
    /// makes a small click noise, and updates its own indicator.</summary>
    public class LightSwitch : LevelInteractable
    {
        [SerializeField] Light[] _lights;
        [SerializeField] Renderer _indicator;
        [SerializeField] Transform _lever;
        [SerializeField] float _noiseRadius = 4f;
        [SerializeField] string _roomName = "room";

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock _mpb;
        public bool On { get; private set; } = true;
        bool _power = true; // false during a fuse-box outage: the switch must not relight a dead room
        public Light[] Lights => _lights;
        public override string Prompt => !_power ? "No power" : On ? $"Lights off ({_roomName})" : $"Lights on ({_roomName})";

        void Start() => Apply();

        protected override void OnEnable() { base.OnEnable(); GuardDirector.NightEvent += OnNightEvent; }
        protected override void OnDisable() { base.OnDisable(); GuardDirector.NightEvent -= OnNightEvent; }

        // GuardDirector switches every museum lamp on when power returns; re-apply this room's own switch state afterwards.
        void OnNightEvent(string msg)
        {
            if (msg.StartsWith("Power outage")) { _power = false; Apply(); }
            else if (msg.StartsWith("Power restored")) { _power = true; Apply(); }
        }

        public override bool CanInteract => _power;

        public override void Interact(GameObject who)
        {
            if (!_power) return;
            On = !On;
            Apply();
            NoiseSystem.Emit(transform.position, _noiseRadius, NoiseType.Switch, gameObject);
        }

        void Apply()
        {
            if (_lights != null) foreach (var l in _lights) if (l) l.enabled = On && _power;
            if (_lever) _lever.localRotation = Quaternion.Euler(On ? -22f : 22f, 0, 0);
            if (_indicator)
            {
                _mpb ??= new MaterialPropertyBlock();
                _indicator.GetPropertyBlock(_mpb);
                _mpb.SetColor(Emission, On ? new Color(0.2f, 2.2f, 0.5f) : new Color(2.4f, 0.25f, 0.15f));
                _indicator.SetPropertyBlock(_mpb);
            }
        }
    }
}
