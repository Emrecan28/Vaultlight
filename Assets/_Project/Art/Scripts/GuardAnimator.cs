// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using UnityEngine;
using UnityEngine.AI;
using Vaultlight.AI;

namespace Vaultlight.Level
{
    /// <summary>Y7: feeds the guard Animator from NavMeshAgent.velocity and GuardBrain.StateId.
    /// Speed drives the idle/walk/run blend; Look plays the look-around loop while a guard is suspicious or searching and standing still.</summary>
    [RequireComponent(typeof(Animator))]
    public class GuardAnimator : MonoBehaviour
    {
        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int LookHash = Animator.StringToHash("Look");

        Animator _anim;
        NavMeshAgent _agent;
        GuardBrain _brain;
        float _speed;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _agent = GetComponentInParent<NavMeshAgent>();
            _brain = GetComponentInParent<GuardBrain>();
        }

        void Update()
        {
            float v = _agent != null ? _agent.velocity.magnitude : 0f;
            _speed = Mathf.Lerp(_speed, v, 1f - Mathf.Exp(-12f * Time.deltaTime));
            _anim.SetFloat(SpeedHash, _speed);
            bool look = _brain != null && (_brain.StateId == GuardStateId.Suspicious || _brain.StateId == GuardStateId.Search)
                        && _speed < 0.25f;
            _anim.SetBool(LookHash, look);
        }
    }
}
