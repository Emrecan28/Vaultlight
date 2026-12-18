// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using UnityEngine;
using UnityEngine.Audio;
using Vaultlight.AI;

namespace Vaultlight.Audio
{
    /// <summary>
    /// N4 · Adaptive music (final design §9): four looping layers that start together and stay in sync.
    /// The museum heat (AlertDirector.Level) decides how many layers are audible: Calm = 1, Wary = 2,
    /// Alarmed = 3, Lockdown = 4. A chasing guard keeps at least the Alarmed layers up.
    /// A stinger plays when a guard raises the alert (GuardEvents.AlertRaised).
    /// Layers crossfade smoothly and keep playing (quieter) while the game is paused.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        public static MusicDirector Instance { get; private set; }

        [Tooltip("Calm, Wary, Alarmed, Lockdown. Empty slots use the procedural placeholder layer.")]
        [SerializeField] AudioClip[] _layers = new AudioClip[4];
        [SerializeField] AudioClip _chaseStinger;
        [SerializeField] AudioMixerGroup _output;
        [Tooltip("Per-layer mix gain, so the base pad is not drowned by the drums")]
        [SerializeField] float[] _layerGain = { 0.9f, 0.8f, 0.7f, 0.75f };
        [SerializeField] float _fadeSeconds = 1.5f;
        [SerializeField] float _stingerCooldown = 5f;
        [SerializeField, Range(0f, 1f)] float _pausedGain = 0.45f;

        AudioSource[] _sources;
        AudioSource _stinger;
        readonly float[] _current = new float[4];
        float _lastStinger = -999f;

        /// <summary>Number of audible layers − 1 (0..3). Public for the HUD / debug panel.</summary>
        public int TargetLevel { get; private set; }

        /// <summary>Pure rule, tested in EditMode: is layer <paramref name="layer"/> on at this intensity?</summary>
        public static float LayerTarget(int layer, int level) => layer <= level ? 1f : 0f;

        /// <summary>Pure rule, tested in EditMode: heat level, but never below Alarmed during a chase.</summary>
        public static int Intensity(AlertLevel heat, bool anyChase) =>
            Mathf.Max((int)heat, anyChase ? (int)AlertLevel.Alarmed : 0);

        void Awake()
        {
            _sources = new AudioSource[4];
            for (int i = 0; i < 4; i++)
            {
                var clip = _layers != null && i < _layers.Length && _layers[i] != null ? _layers[i] : ProceduralAudio.MusicLayer(i);
                _sources[i] = NewSource($"MusicLayer{i}", clip, true);
            }
            _stinger = NewSource("Stinger", _chaseStinger != null ? _chaseStinger : ProceduralAudio.Stinger(), false);
        }

        AudioSource NewSource(string name, AudioClip clip, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.ignoreListenerPause = true;
            s.priority = 0;
            if (_output != null) s.outputAudioMixerGroup = _output;
            return s;
        }

        void OnEnable()
        {
            Instance = this;
            GuardEvents.AlertRaised += OnAlert;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            GuardEvents.AlertRaised -= OnAlert;
        }

        void Start()
        {
            // Schedule all layers on the same DSP tick so they stay sample-aligned forever.
            double at = AudioSettings.dspTime + 0.15;
            foreach (var s in _sources) s.PlayScheduled(at);
        }

        void OnAlert(GuardBrain g)
        {
            if (Time.unscaledTime - _lastStinger < _stingerCooldown) return;
            _lastStinger = Time.unscaledTime;
            _stinger.volume = VolumeSettings.Gain(AudioBus.Music);
            _stinger.Play();
            AudioDucker.Request(0.55f, 1.4f);
        }

        void Update()
        {
            TargetLevel = Intensity(AlertDirector.Level, AnyGuardChasing());
            float step = _fadeSeconds > 0f ? Time.unscaledDeltaTime / _fadeSeconds : 1f;
            float master = VolumeSettings.Gain(AudioBus.Music) * AudioDucker.MusicGain * (Time.timeScale <= 0f ? _pausedGain : 1f);
            for (int i = 0; i < 4; i++)
            {
                _current[i] = Mathf.MoveTowards(_current[i], LayerTarget(i, TargetLevel), step);
                float gain = _layerGain != null && i < _layerGain.Length ? _layerGain[i] : 1f;
                // Equal-power curve so a crossfade does not dip in loudness.
                _sources[i].volume = Mathf.Sin(_current[i] * Mathf.PI * 0.5f) * gain * master;
            }
        }

        static bool AnyGuardChasing()
        {
            foreach (var g in AlertManager.Guards)
                if (g != null && g.StateId == GuardStateId.Chase) return true;
            return false;
        }
    }
}
