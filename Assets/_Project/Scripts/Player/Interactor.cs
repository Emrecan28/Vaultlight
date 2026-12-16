// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using UnityEngine;
using Vaultlight.Core;

namespace Vaultlight.Player
{
    /// <summary>
    /// Finds the nearest usable IInteractable (relic, hiding spot, switch, fuse box) and runs it when Interact
    /// is held for its HoldTime. Moving away cancels. The prompt and progress go to the HUD via GameEvents.
    /// While hidden, only the hiding spot itself can be used (to get out).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class Interactor : MonoBehaviour
    {
        PlayerController _pc;
        IInteractable _current;
        float _hold;
        bool _waitRelease;
        string _lastPrompt;
        float _lastProgress = -1f;

        public IInteractable Current => _current;
        public float Progress => _current != null && _current.HoldTime > 0f ? Mathf.Clamp01(_hold / _current.HoldTime) : 0f;

        void Awake() => _pc = GetComponent<PlayerController>();

        void Update()
        {
            IInteractable best = null;
            if (_pc.ControlsEnabled && GameManager.IsPlaying)
                best = _pc.IsHiding ? _pc.HidingIn : InteractableRegistry.FindBest(transform.position, _pc.Config.interactRange, gameObject);

            if (best != _current) { _current = best; _hold = 0f; }

            var input = _pc.Input;
            if (!input.InteractHeld) _waitRelease = false;

            if (_current != null && input.InteractHeld && !_waitRelease)
            {
                _hold += Time.deltaTime;
                if (_hold >= _current.HoldTime)
                {
                    var it = _current;
                    _hold = 0f;
                    _waitRelease = true;   // one use per press
                    it.Interact(gameObject);
                    _current = null;
                }
            }
            else _hold = 0f;

            Publish();
        }

        void Publish()
        {
            string prompt = _current?.Prompt;
            float progress = Progress;
            if (prompt == _lastPrompt && Mathf.Abs(progress - _lastProgress) < 0.01f) return;
            _lastPrompt = prompt; _lastProgress = progress;
            GameEvents.RaiseInteractPrompt(prompt, progress);
        }

        void OnDisable() => GameEvents.RaiseInteractPrompt(null, 0f);
    }
}
