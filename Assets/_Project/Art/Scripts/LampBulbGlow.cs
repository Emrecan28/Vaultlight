// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using UnityEngine;

namespace Vaultlight.Level
{
    /// <summary>Makes a lamp's bulb mesh follow its Light: during a power outage or after a light switch the bulb goes dark too,
    /// instead of staying a glowing white ball under a dead lamp.</summary>
    public class LampBulbGlow : MonoBehaviour
    {
        [SerializeField] Light _light;
        [SerializeField] Renderer _bulb;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock _mpb;
        Color _on;
        bool _lastOn = true, _init;

        void Start()
        {
            _on = _bulb != null && _bulb.sharedMaterial != null ? _bulb.sharedMaterial.GetColor(Emission) : Color.white;
            _mpb = new MaterialPropertyBlock();
            _init = true;
            Apply(_light != null && _light.enabled);
        }

        void Update()
        {
            if (!_init || _light == null) return;
            bool on = _light.enabled;
            if (on != _lastOn) Apply(on);
        }

        void Apply(bool on)
        {
            _lastOn = on;
            if (_bulb == null) return;
            _bulb.GetPropertyBlock(_mpb);
            _mpb.SetColor(Emission, on ? _on : new Color(0.02f, 0.02f, 0.02f));
            _bulb.SetPropertyBlock(_mpb);
        }
    }
}
