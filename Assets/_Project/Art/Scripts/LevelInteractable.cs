// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using UnityEngine;

namespace Vaultlight.Level
{
    /// <summary>Anything the thief can use with the interact key (light switch, fuse box).
    /// Kartal's PlayerController can call <see cref="Interact"/> directly; until then <see cref="LevelInteractor"/> does.</summary>
    public abstract class LevelInteractable : MonoBehaviour
    {
        [SerializeField] string _prompt = "Use";
        [SerializeField] float _range = 1.8f;

        public virtual string Prompt => _prompt;
        public float Range => _range;
        public virtual bool CanInteract => true;
        public abstract void Interact(GameObject who);

        static readonly System.Collections.Generic.List<LevelInteractable> s_all = new System.Collections.Generic.List<LevelInteractable>();
        public static System.Collections.Generic.IReadOnlyList<LevelInteractable> All => s_all;
        protected virtual void OnEnable() => s_all.Add(this);
        protected virtual void OnDisable() => s_all.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_all.Clear();
    }
}
