// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Player
{
    /// <summary>
    /// Makes Karahan's FuseBox prop (Y4, in Museum.unity) usable with the real player: add this component to the
    /// "FuseBox" object. Interact (hold E): lights out, the nearest guard goes to repair it. Same effect as the
    /// debug player's F key.
    /// </summary>
    public class FuseBoxInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] float _holdTime = 0.8f;
        [SerializeField] float _noise = 4f;

        public string Prompt => "Cut the power";
        public float HoldTime => _holdTime;
        public Vector3 Position => transform.position;

        void OnEnable() => InteractableRegistry.Register(this);
        void OnDisable() => InteractableRegistry.Unregister(this);

        public bool CanInteract(GameObject who) => GuardDirector.Instance != null && !GuardDirector.Instance.PowerOut;

        public void Interact(GameObject who)
        {
            NoiseSystem.Emit(transform.position, _noise, NoiseType.Switch, who);
            GuardDirector.Instance.TriggerPowerOutage(transform.position);
        }
    }
}
