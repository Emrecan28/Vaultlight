// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>
    /// Put on the player. This is the only thing guards read about the player.
    /// PlayerVisibility (Kartal) writes LightValue each frame; HidingSpot sets IsHidden.
    /// </summary>
    public class GuardTarget : MonoBehaviour
    {
        public static GuardTarget Current { get; private set; }

        [SerializeField, Range(0f, 1f)] float _lightValue = 1f;
        [SerializeField] float _aimHeight = 1.0f;

        /// <summary>0 = dark, 1 = fully lit.</summary>
        public float LightValue { get => _lightValue; set => _lightValue = Mathf.Clamp01(value); }
        public bool IsHidden { get; set; }
        public Vector3 Position => transform.position;
        public Vector3 AimPoint => transform.position + Vector3.up * _aimHeight;

        void OnEnable() => Current = this;
        void OnDisable() { if (Current == this) Current = null; }
    }
}
