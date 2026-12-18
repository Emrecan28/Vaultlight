// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>Should-have: short lines per state (no barks on Patrol). Final lines are written by the team.
    /// UI/audio listen to GuardEvents.Bark.</summary>
    [RequireComponent(typeof(GuardBrain))]
    public class GuardBarks : MonoBehaviour
    {
        [SerializeField] string[] _suspicious = { "Hm?", "What was that?", "Someone there?" };
        [SerializeField] string[] _investigate = { "Let's take a look.", "Checking it out.", "Probably nothing..." };
        [SerializeField] string[] _chase = { "Hey! Stop!", "Got you!", "Intruder!" };
        [SerializeField] string[] _search = { "Where did you go?", "I know you're here.", "Come out." };
        [SerializeField] string[] _return = { "Must be the wind.", "Back to the round.", "Getting old." };
        [SerializeField] float _cooldown = 2f;

        GuardBrain _brain;
        float _nextTime;

        void Awake() => _brain = GetComponent<GuardBrain>();
        void OnEnable() => GuardEvents.StateChanged += OnState;
        void OnDisable() => GuardEvents.StateChanged -= OnState;

        void OnState(GuardBrain g, GuardStateId from, GuardStateId to)
        {
            if (g != _brain || Time.time < _nextTime) return;
            string[] lines = to switch
            {
                GuardStateId.Suspicious => _suspicious,
                GuardStateId.Investigate => _investigate,
                GuardStateId.Chase => _chase,
                GuardStateId.Search => _search,
                GuardStateId.Return => _return,
                _ => null
            };
            if (lines == null || lines.Length == 0) return;
            _nextTime = Time.time + _cooldown;
            _brain.Say(lines[Random.Range(0, lines.Length)]);
        }
    }
}
