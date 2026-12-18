// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Level
{
    /// <summary>Pressure plate in front of a pedestal (Y6). Stepping on it sends a silent alarm: a loud noise
    /// at the plate, so the nearest guard investigates. Sinks while pressed; re-arms after leaving.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class PressurePlate : MonoBehaviour
    {
        [SerializeField] float _radius = 10f;
        [SerializeField] Transform _plate;
        [SerializeField] Renderer _led;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock _mpb;
        Bounds _bounds;
        bool _down;

        void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
        void Awake() => _bounds = GetComponent<BoxCollider>().bounds;
        void Start() => Paint(false);

        void Update()
        {
            var t = GuardTarget.Current;
            bool on = t != null && t.Position.x >= _bounds.min.x && t.Position.x <= _bounds.max.x
                                && t.Position.z >= _bounds.min.z && t.Position.z <= _bounds.max.z;
            if (on == _down) return;
            _down = on;
            Paint(on);
            if (on) NoiseSystem.Emit(transform.position, _radius, NoiseType.Other, gameObject);
        }

        void Paint(bool down)
        {
            if (_plate) _plate.localPosition = new Vector3(0, down ? -0.025f : 0f, 0);
            if (_led)
            {
                _mpb ??= new MaterialPropertyBlock();
                _led.GetPropertyBlock(_mpb);
                _mpb.SetColor(Emission, down ? new Color(3f, 0.15f, 0.1f) : new Color(0.15f, 1.6f, 0.4f));
                _led.SetPropertyBlock(_mpb);
            }
        }
    }
}
