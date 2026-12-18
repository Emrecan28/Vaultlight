// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Level
{
    /// <summary>Fuse box (Y4). Pull the lever: museum lights die (GuardDirector.TriggerPowerOutage) and every
    /// security camera is blind for the outage. A guard comes to repair it; GuardDirector restores the lights.</summary>
    public class FuseBox : LevelInteractable
    {
        [SerializeField] Transform _lever;
        [SerializeField] Renderer _led;
        [SerializeField] Light _ledLight;
        [SerializeField] float _cameraBlindSeconds = 20f;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock _mpb;
        bool _outage;

        public override bool CanInteract => !_outage && GuardDirector.Instance != null;
        public override string Prompt => "Pull the fuse lever";

        protected override void OnEnable() { base.OnEnable(); GuardDirector.NightEvent += OnNightEvent; Paint(false); }
        protected override void OnDisable() { base.OnDisable(); GuardDirector.NightEvent -= OnNightEvent; }

        public override void Interact(GameObject who)
        {
            if (!CanInteract) return;
            _outage = true;
            GuardDirector.Instance.TriggerPowerOutage(transform.position);
            foreach (var c in FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None)) c.Disable(_cameraBlindSeconds);
            NoiseSystem.Emit(transform.position, 5f, NoiseType.Switch, gameObject);
            Paint(true);
        }

        void OnNightEvent(string msg)
        {
            if (msg.StartsWith("Power outage")) { _outage = true; Paint(true); }   // also when another script (debug F key) caused it
            else if (msg.StartsWith("Power restored")) { _outage = false; Paint(false); }
        }

        void Paint(bool outage)
        {
            if (_lever) _lever.localRotation = Quaternion.Euler(outage ? 55f : -55f, 0, 0);
            if (_ledLight) _ledLight.color = outage ? new Color(1f, 0.15f, 0.1f) : new Color(1f, 0.55f, 0.1f);
            if (_led)
            {
                _mpb ??= new MaterialPropertyBlock();
                _led.GetPropertyBlock(_mpb);
                _mpb.SetColor(Emission, outage ? new Color(3f, 0.2f, 0.1f) : new Color(2.4f, 1.1f, 0.2f));
                _led.SetPropertyBlock(_mpb);
            }
        }
    }
}
