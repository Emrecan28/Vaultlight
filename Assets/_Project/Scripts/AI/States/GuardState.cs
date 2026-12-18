// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
namespace Vaultlight.AI
{
    public abstract class GuardState
    {
        protected readonly GuardBrain Brain;
        protected GuardConfig Config => Brain.Config;

        protected GuardState(GuardBrain brain) { Brain = brain; }

        public abstract GuardStateId Id { get; }
        public virtual void Enter() { }
        public virtual void Tick(float dt) { }
        public virtual void Exit() { }

        /// <summary>Default: the utility layer decides (investigate / ignore / radio a colleague).</summary>
        public virtual void OnNoise(NoiseEvent noise) => Brain.OnNoiseHeard(noise);
        public virtual void OnRadio(UnityEngine.Vector3 point) => Brain.Investigate(point);
        /// <summary>Called when the agent has not moved 0.2 m in 3 s.</summary>
        public virtual void OnStuck() => Brain.ChangeState(GuardStateId.Return, force: true);
    }
}
