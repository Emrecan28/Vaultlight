// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Vaultlight.AI;

namespace Vaultlight.Audio
{
    /// <summary>
    /// N5 · Sound effects. Listens to the AI and gameplay events only (no direct references to the player):
    ///  • NoiseSystem: footsteps by floor surface, coin, light switch, relic pick-up
    ///  • SecurityCamera.Triggered: camera alarm · camera going Disabled: EMP zap
    ///  • GuardDirector power outage / restore · AlertManager radio calls (squelch, voice bus)
    ///  • GuardEvents.PlayerCaught: hit · heartbeat while any guard's meter is above 0.6
    /// Sounds are 2D with stereo pan from the screen position, so the far iso camera does not make them quiet.
    /// Placeholder clips come from ProceduralAudio; assign real clips in the Inspector to replace them.
    /// </summary>
    public class SfxDirector : MonoBehaviour
    {
        [System.Serializable]
        public class SurfaceClips
        {
            public Surface surface;
            public AudioClip[] clips;
        }

        [Header("Clip overrides (empty = procedural placeholder)")]
        [SerializeField] SurfaceClips[] _footsteps;
        [SerializeField] AudioClip _coin, _switchClick, _pickup, _emp, _powerDown, _powerUp, _cameraAlarm, _heartbeat, _caught, _radio;

        [Header("Mixer (optional)")]
        [SerializeField] AudioMixerGroup _sfxGroup;
        [SerializeField] AudioMixerGroup _voiceGroup;

        [Header("Mix")]
        [SerializeField] int _voices = 14;
        [SerializeField] float _hearingRange = 28f;
        [SerializeField] float _runStepGain = 1.25f, _walkStepGain = 0.8f;
        [SerializeField, Range(0f, 1f)] float _heartbeatThreshold = 0.6f;

        readonly List<AudioSource> _pool = new List<AudioSource>();
        readonly Dictionary<Surface, AudioClip[]> _steps = new Dictionary<Surface, AudioClip[]>();
        readonly Dictionary<SecurityCamera, SecurityCamera.CamState> _camStates = new Dictionary<SecurityCamera, SecurityCamera.CamState>();
        SecurityCamera[] _cameras = new SecurityCamera[0];
        float _camRefresh, _nextBeat;
        bool _powerOut;
        int _next;

        /// <summary>Heartbeat interval (s) for a meter value; null when below the threshold. Tested in EditMode.</summary>
        public static float? HeartbeatInterval(float maxMeter, float threshold = 0.6f)
        {
            if (maxMeter <= threshold) return null;
            float k = Mathf.InverseLerp(threshold, 1f, maxMeter);
            return Mathf.Lerp(0.95f, 0.42f, k);
        }

        /// <summary>Guess the floor surface from the material or object name (Marble, Parquet, Carpet, ...).</summary>
        public static Surface SurfaceFromName(string name)
        {
            if (string.IsNullOrEmpty(name)) return Surface.Concrete;
            string n = name.ToLowerInvariant();
            if (n.Contains("marble")) return Surface.Marble;
            if (n.Contains("parquet") || n.Contains("wood")) return Surface.Wood;
            if (n.Contains("carpet") || n.Contains("runner") || n.Contains("rug")) return Surface.Carpet;
            return Surface.Concrete;
        }

        void Awake()
        {
            for (int i = 0; i < _voices; i++)
            {
                var go = new GameObject("Sfx" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                _pool.Add(s);
            }
            foreach (Surface surf in System.Enum.GetValues(typeof(Surface)))
                _steps[surf] = new[] { ProceduralAudio.Footstep(surf, 0), ProceduralAudio.Footstep(surf, 1), ProceduralAudio.Footstep(surf, 2) };
            if (_footsteps != null)
                foreach (var f in _footsteps)
                    if (f != null && f.clips != null && f.clips.Length > 0) _steps[f.surface] = f.clips;

            _coin = _coin != null ? _coin : ProceduralAudio.Coin();
            _switchClick = _switchClick != null ? _switchClick : ProceduralAudio.Click();
            _pickup = _pickup != null ? _pickup : ProceduralAudio.Chime();
            _emp = _emp != null ? _emp : ProceduralAudio.Zap();
            _powerDown = _powerDown != null ? _powerDown : ProceduralAudio.Power(false);
            _powerUp = _powerUp != null ? _powerUp : ProceduralAudio.Power(true);
            _cameraAlarm = _cameraAlarm != null ? _cameraAlarm : ProceduralAudio.CameraAlarm();
            _heartbeat = _heartbeat != null ? _heartbeat : ProceduralAudio.Heartbeat();
            _caught = _caught != null ? _caught : ProceduralAudio.Caught();
            _radio = _radio != null ? _radio : ProceduralAudio.RadioSquelch();
        }

        void OnEnable()
        {
            NoiseSystem.NoiseEmitted += OnNoise;
            SecurityCamera.Triggered += OnCamera;
            GuardEvents.PlayerCaught += OnCaught;
            AlertManager.RadioCalled += OnRadio;
        }

        void OnDisable()
        {
            NoiseSystem.NoiseEmitted -= OnNoise;
            SecurityCamera.Triggered -= OnCamera;
            GuardEvents.PlayerCaught -= OnCaught;
            AlertManager.RadioCalled -= OnRadio;
        }

        // ------------------------------------------------------------------ events

        void OnNoise(NoiseEvent n)
        {
            switch (n.Type)
            {
                case NoiseType.Footstep:
                case NoiseType.Run:
                    var clips = _steps[DetectSurface(n.Position)];
                    float g = n.Type == NoiseType.Run ? _runStepGain : _walkStepGain;
                    Play(clips[Random.Range(0, clips.Length)], n.Position, 0.55f * g, 0.08f, AudioBus.Sfx);
                    break;
                case NoiseType.Coin: Play(_coin, n.Position, 0.9f, 0.06f, AudioBus.Sfx); break;
                case NoiseType.Switch: Play(_switchClick, n.Position, 0.8f, 0.05f, AudioBus.Sfx); break;
                case NoiseType.Pickup: Play(_pickup, n.Position, 0.9f, 0f, AudioBus.Sfx); break;
            }
        }

        void OnCamera(SecurityCamera c) => Play(_cameraAlarm, c.transform.position, 0.8f, 0f, AudioBus.Sfx);

        void OnCaught(GuardBrain g)
        {
            Play(_caught, null, 1f, 0f, AudioBus.Sfx);
            AudioDucker.Request(0.7f, 1.2f);
        }

        void OnRadio(GuardBrain g, Vector3 point)
        {
            Play(_radio, g != null ? g.transform.position : (Vector3?)null, 0.7f, 0.05f, AudioBus.Voice);
            AudioDucker.Request(0.35f, 1.5f);
        }

        // ------------------------------------------------------------------ polling (no events exist for these)

        void Update()
        {
            PollCameras();
            PollPower();
            Heartbeat();
        }

        void PollCameras()
        {
            _camRefresh -= Time.unscaledDeltaTime;
            if (_camRefresh <= 0f)
            {
                _camRefresh = 5f;
                _cameras = FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None);
            }
            foreach (var c in _cameras)
            {
                if (c == null) continue;
                _camStates.TryGetValue(c, out var before);
                if (c.State == SecurityCamera.CamState.Disabled && before != SecurityCamera.CamState.Disabled)
                    Play(_emp, c.transform.position, 0.9f, 0f, AudioBus.Sfx);
                _camStates[c] = c.State;
            }
        }

        void PollPower()
        {
            bool out_ = GuardDirector.Instance != null && GuardDirector.Instance.PowerOut;
            if (out_ == _powerOut) return;
            _powerOut = out_;
            Play(out_ ? _powerDown : _powerUp, null, 0.9f, 0f, AudioBus.Sfx);
        }

        void Heartbeat()
        {
            if (Time.timeScale <= 0f) return;
            float max = 0f;
            foreach (var g in AlertManager.Guards)
                if (g != null && g.Perception != null) max = Mathf.Max(max, g.Meter);
            var interval = HeartbeatInterval(max, _heartbeatThreshold);
            if (interval == null) { _nextBeat = 0f; return; }
            if (Time.time < _nextBeat) return;
            _nextBeat = Time.time + interval.Value;
            Play(_heartbeat, null, Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(_heartbeatThreshold, 1f, max)), 0f, AudioBus.Sfx);
        }

        // ------------------------------------------------------------------ playback

        /// <summary>Play a one-shot. worldPos null = centred, not attenuated.</summary>
        public void Play(AudioClip clip, Vector3? worldPos, float volume, float pitchJitter, AudioBus bus)
        {
            if (clip == null || _pool.Count == 0) return;
            var src = NextFree();
            float pan = 0f, dist = 1f;
            if (worldPos.HasValue)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    var vp = cam.WorldToViewportPoint(worldPos.Value);
                    pan = Mathf.Clamp((vp.x - 0.5f) * 1.4f, -0.9f, 0.9f);
                }
                var listener = GuardTarget.Current != null ? GuardTarget.Current.Position : (cam != null ? cam.transform.position : worldPos.Value);
                float d = Vector3.Distance(listener, worldPos.Value);
                dist = Mathf.Lerp(1f, 0.15f, Mathf.Clamp01(d / Mathf.Max(1f, _hearingRange)));
            }
            src.outputAudioMixerGroup = bus == AudioBus.Voice ? _voiceGroup : _sfxGroup;
            src.clip = clip;
            src.panStereo = pan;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.volume = volume * dist * VolumeSettings.Gain(bus);
            src.Play();
        }

        AudioSource NextFree()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                var s = _pool[(_next + i) % _pool.Count];
                if (!s.isPlaying) { _next = (_next + i + 1) % _pool.Count; return s; }
            }
            var steal = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            return steal;
        }

        static Surface DetectSurface(Vector3 pos)
        {
            if (!Physics.Raycast(pos + Vector3.up * 0.3f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                return Surface.Concrete;
            var r = hit.collider.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null)
            {
                var s = SurfaceFromName(r.sharedMaterial.name);
                if (s != Surface.Concrete) return s;
            }
            return SurfaceFromName(hit.collider.name);
        }
    }
}
