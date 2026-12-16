// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Vaultlight.AI;
using Vaultlight.Presentation;

namespace Vaultlight.Core
{
    /// <summary>
    /// K7: owns the run (replaces the temporary DemoHeistLoop). Start, pause, checkpoints, catches, heat Lockdown,
    /// dawn timer, exit, score, rank and seed. Guards and the player never talk to each other directly; the
    /// GameManager only listens to GuardEvents / AlertDirector / GameEvents.
    /// UI (Nebil) reads the public properties and GameEvents. A simple built-in UI is drawn until his screens land
    /// (turn off "Fallback UI").
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool IsPlaying => Instance == null || Instance.State == RunState.Playing;

        static readonly List<ExitZone> s_exits = new List<ExitZone>();
        public static void RegisterExit(ExitZone e) { if (!s_exits.Contains(e)) s_exits.Add(e); }
        public static void UnregisterExit(ExitZone e) => s_exits.Remove(e);
        public static IReadOnlyList<ExitZone> Exits => s_exits;

        [SerializeField] RunConfig _config;
        [SerializeField] Transform _playerStart;
        [SerializeField] RelicSpawner _spawner;
        [SerializeField] DawnTimer _dawn;
        [SerializeField] DifficultyApplier _difficulty;
        [Tooltip("Draw the built-in HUD / pause / rank screen (until the final UI replaces it)")]
        [SerializeField] bool _fallbackUI = true;
        [Tooltip("Show the difficulty picker before the first run")]
        [SerializeField] bool _askDifficultyOnStart = true;

        RunState _state = RunState.None;
        Vector3 _checkpoint;
        float _elapsed;
        float _freezeUntil;
        bool _relicsTagged;
        bool _firstRun = true;
        bool _choosingDifficulty;

        // ---------- public read-only state (HUD) ----------
        public RunConfig Config => _config;
        public RunState State => _state;
        public int Relics { get; private set; }
        public int RelicsTotal => _config.relicsTotal;
        public int Alerts { get; private set; }
        public int Catches { get; private set; }
        public int CatchesLeft => Mathf.Max(0, _config.maxCatches - Catches);
        public float Elapsed => _elapsed;
        public float TimeLeft => _dawn != null ? _dawn.Remaining : Mathf.Max(0f, _config.runSeconds - _elapsed);
        public string Clock => _dawn != null ? _dawn.Clock() : "";
        public bool IsDawn => _dawn != null && _dawn.IsDawn;
        public int Seed => _spawner != null ? _spawner.LastSeed : 0;
        public Vector3 Checkpoint => _checkpoint;
        public RunResult LastResult { get; private set; }
        public bool ChoosingDifficulty => _choosingDifficulty;
        public string DifficultyName => _difficulty != null && _difficulty.Current != null ? _difficulty.Current.displayName : "Normal";
        public bool ExitOpen => Relics >= _config.relicsToExit;

        /// <summary>Tests and the scene builder wire references from code.</summary>
        public void Setup(RunConfig config, Transform playerStart, RelicSpawner spawner, DawnTimer dawn, DifficultyApplier difficulty, bool fallbackUI, bool askDifficulty)
        {
            _config = config; _playerStart = playerStart; _spawner = spawner; _dawn = dawn; _difficulty = difficulty;
            _fallbackUI = fallbackUI; _askDifficultyOnStart = askDifficulty;
        }

        // ---------- lifecycle ----------

        void Awake()
        {
            Instance = this;
            if (_config == null)
            {
                Debug.LogWarning("[GameManager] RunConfig missing, using defaults.", this);
                _config = ScriptableObject.CreateInstance<RunConfig>();
            }
            if (_dawn == null) _dawn = GetComponent<DawnTimer>();
            if (_dawn == null) _dawn = gameObject.AddComponent<DawnTimer>();
            _dawn.Init(_config);
            if (_difficulty == null) _difficulty = FindAnyObjectByType<DifficultyApplier>();
            if (_spawner == null) _spawner = FindAnyObjectByType<RelicSpawner>();

            // Every relic the spawner creates gets a RelicPickup (procedural relics until Karahan's models land).
            RelicSpawner.FallbackFactory = (i, p) =>
            {
                var go = RelicVisual.Build(i, p);
                RelicPickup.EnsureOn(go, i);
                return go;
            };
        }

        void OnEnable()
        {
            GuardEvents.PlayerCaught += OnGuardCaught;
            GuardEvents.AlertRaised += OnAlert;
            AlertDirector.LevelChanged += OnHeatChanged;
            GameEvents.RelicCollected += OnRelic;
            GuardDirector.NightEvent += GameEvents.RaiseToast;
            GameEvents.Toast += OnToast;
            GameEvents.InteractPrompt += OnPromptChanged;
            GameEvents.GadgetsChanged += OnGadgets;
        }

        void OnDisable()
        {
            GuardEvents.PlayerCaught -= OnGuardCaught;
            GuardEvents.AlertRaised -= OnAlert;
            AlertDirector.LevelChanged -= OnHeatChanged;
            GameEvents.RelicCollected -= OnRelic;
            GuardDirector.NightEvent -= GameEvents.RaiseToast;
            GameEvents.Toast -= OnToast;
            GameEvents.InteractPrompt -= OnPromptChanged;
            GameEvents.GadgetsChanged -= OnGadgets;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            if (_askDifficultyOnStart && _difficulty != null && _difficulty.Count > 0)
            {
                _choosingDifficulty = true;
                SetState(RunState.Paused);
                Time.timeScale = 0f;
                SetPlayerControls(false);
                return;
            }
            StartRun();
        }

        // ---------- run flow ----------

        /// <summary>Start (or restart) a run: reset guards, heat, relics, timer, player and score.</summary>
        public void StartRun()
        {
            _choosingDifficulty = false;
            Time.timeScale = 1f;
            Relics = 0; Alerts = 0; Catches = 0; _elapsed = 0f; _freezeUntil = 0f;
            _checkpoint = _playerStart != null ? _playerStart.position : (RunPlayer.Current != null ? RunPlayer.Current.Transform.position : Vector3.zero);

            if (!_firstRun)
            {
                foreach (var g in AlertManager.Guards) if (g != null) g.ResetToStart();
                if (_spawner != null) { _spawner.Spawn(); _relicsTagged = false; }
            }
            if (AlertDirector.Instance != null) AlertDirector.Instance.ResetForNewRun();
            var adaptive = FindAnyObjectByType<AdaptiveDifficulty>();
            if (adaptive != null) adaptive.ResetForNewRun();
            var chatter = FindAnyObjectByType<RadioChatter>();
            if (chatter != null) chatter.ResetForNewRun();
            foreach (var e in s_exits) { e.Unlock(); e.Rearm(); }
            _dawn.ResetTimer();

            var player = RunPlayer.Current;
            if (player != null)
            {
                var d = _difficulty != null ? _difficulty.Current : null;
                player.ResetForNewRun(d != null ? d.coins : 3, d != null ? d.emps : 2);
                if (_playerStart != null) player.TeleportTo(_playerStart.position + Vector3.up);
                player.SetControlsEnabled(true);
            }

            _firstRun = false;
            SetState(RunState.Playing);
            GameEvents.RaiseCatchesChanged(0, _config.maxCatches);
            GameEvents.RaiseRunStarted();
            GameEvents.RaiseToast($"Steal the relics. Stay in the shadows. ({DifficultyName})");
            Debug.Log($"[GameManager] Run started. Seed {Seed}, difficulty {DifficultyName}.");
        }

        /// <summary>Restart from the pause or rank screen.</summary>
        public void RestartRun() => StartRun();

        /// <summary>Pick a difficulty and start a fresh run with it.</summary>
        public void ChooseDifficultyAndStart(int index)
        {
            if (_difficulty != null) _difficulty.Apply(index);
            StartRun();
        }

        public void Pause()
        {
            if (_state != RunState.Playing) return;
            Time.timeScale = 0f;
            SetPlayerControls(false);
            SetState(RunState.Paused);
        }

        public void Resume()
        {
            if (_state != RunState.Paused || _choosingDifficulty) return;
            Time.timeScale = 1f;
            SetPlayerControls(true);
            SetState(RunState.Playing);
        }

        public void TogglePause()
        {
            if (_state == RunState.Playing) Pause();
            else if (_state == RunState.Paused) Resume();
        }

        /// <summary>Called by an ExitZone when the player steps in.</summary>
        public bool TryExit(ExitZone exit)
        {
            if (_state != RunState.Playing) return false;
            if (exit != null && exit.Locked)
            {
                GameEvents.RaiseToast($"The main exit is sealed ({Mathf.CeilToInt(exit.LockedFor)} s). Use the loading dock!");
                return false;
            }
            if (!ExitOpen)
            {
                GameEvents.RaiseToast($"Steal at least {_config.relicsToExit} relic before you leave.");
                return false;
            }
            EndRun(true, "Escaped");
            return true;
        }

        /// <summary>A guard caught the player (also callable from tests).</summary>
        public void NotifyCaught(string byGuard)
        {
            if (_state != RunState.Playing) return;
            Catches++;
            GameEvents.RaiseCatchesChanged(Catches, _config.maxCatches);
            if (Catches >= _config.maxCatches)
            {
                GameEvents.RaiseToast($"Caught by {byGuard}. The night is over.");
                EndRun(false, "Caught three times");
                return;
            }
            GameEvents.RaiseToast($"Caught by {byGuard}! {CatchesLeft} chance{(CatchesLeft == 1 ? "" : "s")} left.");
            var player = RunPlayer.Current;
            if (player != null)
            {
                player.TeleportTo(_checkpoint + Vector3.up);
                player.SetControlsEnabled(false);
                _freezeUntil = Time.time + _config.caughtFreezeSeconds;
            }
        }

        public void EndRun(bool escaped, string reason)
        {
            if (_state == RunState.Won || _state == RunState.Lost) return;
            var player = RunPlayer.Current;
            var r = new RunResult
            {
                escaped = escaped,
                reason = reason,
                relics = Relics,
                alerts = Alerts,
                catches = Catches,
                seconds = _elapsed,
                unusedGadgets = player != null ? player.UnusedGadgets : 0,
                seed = Seed,
                difficulty = DifficultyName,
            };
            ScoreCalculator.Fill(ref r, _config.score);
            LastResult = r;
            SetPlayerControls(false);
            SetState(escaped ? RunState.Won : RunState.Lost);
            Time.timeScale = 0f;
            Debug.Log($"[GameManager] Run ended: {reason}. Score {r.score}, rank {r.rank}, relics {r.relics}, alerts {r.alerts}, caught {r.catches}, seed {r.seed}.");
            GameEvents.RaiseRunEnded(r);
        }

        // ---------- update ----------

        void Update()
        {
            HandleMenuInput();
            if (!_relicsTagged) TagRelics();
            if (_state != RunState.Playing) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            if (_freezeUntil > 0f && Time.time >= _freezeUntil)
            {
                _freezeUntil = 0f;
                SetPlayerControls(true);
            }
            if (_dawn.Tick(dt)) EndRun(false, "Dawn broke");
        }

        void HandleMenuInput()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool pause = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            bool confirm = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame && _state != RunState.Playing))
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame && _state != RunState.Playing);

            if (_choosingDifficulty)
            {
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame) ChooseDifficultyAndStart(0);
                    else if (kb.digit2Key.wasPressedThisFrame) ChooseDifficultyAndStart(1);
                    else if (kb.digit3Key.wasPressedThisFrame) ChooseDifficultyAndStart(2);
                    else if (kb.enterKey.wasPressedThisFrame) ChooseDifficultyAndStart(DifficultySelection.Index);
                }
                if (pad != null)
                {
                    if (pad.buttonWest.wasPressedThisFrame) ChooseDifficultyAndStart(0);
                    else if (pad.buttonSouth.wasPressedThisFrame) ChooseDifficultyAndStart(1);
                    else if (pad.buttonEast.wasPressedThisFrame) ChooseDifficultyAndStart(2);
                }
                return;
            }
            if (pause && (_state == RunState.Playing || _state == RunState.Paused)) TogglePause();
            else if (confirm && (_state == RunState.Won || _state == RunState.Lost)) RestartRun();
        }

        void TagRelics()
        {
            if (_spawner == null || _spawner.Spawned.Count == 0) return;
            for (int i = 0; i < _spawner.Spawned.Count; i++) RelicPickup.EnsureOn(_spawner.Spawned[i], i);
            _relicsTagged = true;
        }

        // ---------- events ----------

        void OnGuardCaught(GuardBrain g) => NotifyCaught(g != null ? g.GuardName : "a guard");

        void OnAlert(GuardBrain g)
        {
            if (_state != RunState.Playing) return;
            Alerts++;
            GameEvents.RaiseToast($"{(g != null ? g.GuardName : "A guard")} spotted you!");
        }

        void OnRelic(RelicInfo r)
        {
            if (_state != RunState.Playing) return;
            Relics++;
            var player = RunPlayer.Current;
            if (player != null)
            {
                _checkpoint = player.Transform.position;  // GDD: caught -> back to the last relic pick-up
                if (_config.coinsPerRelic > 0) player.AddCoins(_config.coinsPerRelic);
            }
            foreach (var e in s_exits) e.Rearm();
            GameEvents.RaiseToast(Relics >= _config.relicsTotal
                ? $"{r.Name} taken. All relics! Escape via the loading dock."
                : $"{r.Name} taken ({Relics}/{_config.relicsTotal}). +{_config.coinsPerRelic} coin");
        }

        /// <summary>Lockdown seals the main exit for 20 s (loading dock stays open).</summary>
        public void OnHeatChanged(AlertLevel from, AlertLevel to)
        {
            if (to != AlertLevel.Lockdown || _state != RunState.Playing) return;
            bool any = false;
            foreach (var e in s_exits)
                if (e.IsMainExit) { e.LockFor(_config.lockdownExitSeconds); any = true; }
            if (any)
            {
                GameEvents.RaiseMainExitLocked(true);
                GameEvents.RaiseToast($"LOCKDOWN! Main exit sealed for {_config.lockdownExitSeconds:0} s.");
                CancelInvoke(nameof(MainExitReopened));
                Invoke(nameof(MainExitReopened), _config.lockdownExitSeconds);
            }
            else GameEvents.RaiseToast("LOCKDOWN! Every guard is on high alert.");
        }

        void MainExitReopened() => GameEvents.RaiseMainExitLocked(false);

        void SetState(RunState next)
        {
            if (next == _state) return;
            var old = _state;
            _state = next;
            GameEvents.RaiseStateChanged(old, next);
        }

        static void SetPlayerControls(bool on)
        {
            if (RunPlayer.Current != null) RunPlayer.Current.SetControlsEnabled(on);
        }

        // =====================================================================
        // Fallback UI (IMGUI). Nebil's HUD / menus replace this: set Fallback UI off.
        // =====================================================================

        string _toast;
        float _toastUntil;
        string _prompt;
        float _promptProgress;
        int _coins, _emps;
        GUIStyle _h1, _h2, _body, _box, _btn;
        Texture2D _panel, _white;

        void OnToast(string msg) { _toast = msg; _toastUntil = Time.unscaledTime + 3f; }

        void Styles()
        {
            if (_h1 != null) return;
            _panel = Solid(new Color(0.02f, 0.03f, 0.06f, 0.82f));
            _white = Solid(Color.white);
            _box = new GUIStyle { normal = { background = _panel }, padding = new RectOffset(16, 16, 12, 12) };
            _h1 = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.45f) } };
            _h2 = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, richText = true, normal = { textColor = new Color(0.95f, 0.92f, 0.85f) } };
            _body = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, normal = { textColor = new Color(0.82f, 0.84f, 0.9f) } };
            _btn = new GUIStyle(GUI.skin.button) { fontSize = 16, fixedHeight = 34 };
        }

        static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        void OnPromptChanged(string text, float progress) { _prompt = text; _promptProgress = progress; }
        void OnGadgets(int c, int e) { _coins = c; _emps = e; }

        void OnGUI()
        {
            if (!_fallbackUI) return;
            Styles();
            float sw = Screen.width, sh = Screen.height;

            if (_choosingDifficulty) { DrawDifficultyPicker(sw, sh); return; }

            // Objective + stats (top-left)
            GUILayout.BeginArea(new Rect(16, 16, 360, 104), _box);
            GUILayout.Label(Relics < _config.relicsToExit ? "OBJECTIVE  Steal a relic" :
                            Relics < _config.relicsTotal ? "OBJECTIVE  More relics, or escape via the dock" : "OBJECTIVE  Escape via the loading dock", _h2);
            GUILayout.Label($"<b>Relics {Relics}/{_config.relicsTotal}</b>   Coins {_coins}   EMP {_emps}", _body);
            string hearts = new string('●', CatchesLeft) + new string('○', Catches);
            GUILayout.Label($"Chances {hearts}   Alerts {Alerts}   <color=#9aa>{DifficultyName}</color>", _body);
            GUILayout.EndArea();

            // Dawn timer + heat (top-centre)
            int heat = (int)AlertDirector.Level;
            string[] names = { "CALM", "WARY", "ALARMED", "LOCKDOWN" };
            Color[] cols = { new Color(0.4f, 0.75f, 1f), new Color(1f, 0.85f, 0.3f), new Color(1f, 0.5f, 0.15f), new Color(1f, 0.15f, 0.15f) };
            var bar = new Rect(sw * 0.5f - 160, 14, 320, 62);
            GUI.Box(bar, GUIContent.none, _box);
            GUI.color = IsDawn ? new Color(1f, 0.7f, 0.4f) : Color.white;
            GUI.Label(new Rect(bar.x, bar.y + 4, bar.width, 26), (IsDawn ? "DAWN  " : "") + Clock, new GUIStyle(_h2) { alignment = TextAnchor.UpperCenter, fontSize = 22 });
            for (int i = 0; i < 4; i++)
            {
                GUI.color = i <= heat ? cols[heat] : new Color(1f, 1f, 1f, 0.12f);
                GUI.DrawTexture(new Rect(bar.x + 10 + i * 75, bar.y + 50, 70, 5), _white);
            }
            GUI.color = cols[heat];
            GUI.Label(new Rect(bar.x, bar.y + 31, bar.width, 18), $"MUSEUM  {names[heat]}", new GUIStyle(_body) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold, fontSize = 12 });
            GUI.color = Color.white;

            // Toast
            if (!string.IsNullOrEmpty(_toast) && Time.unscaledTime < _toastUntil && _state == RunState.Playing)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(_toastUntil - Time.unscaledTime));
                GUI.Label(new Rect(0, sh * 0.16f, sw, 30), _toast, new GUIStyle(_h2) { alignment = TextAnchor.MiddleCenter });
                GUI.color = Color.white;
            }

            // Interaction prompt (bottom-centre)
            if (!string.IsNullOrEmpty(_prompt) && _state == RunState.Playing)
            {
                var pr = new Rect(sw * 0.5f - 150, sh - 120, 300, 40);
                GUI.Box(pr, GUIContent.none, _box);
                GUI.Label(pr, $"<b>[E]</b>  {_prompt}", new GUIStyle(_body) { alignment = TextAnchor.MiddleCenter });
                if (_promptProgress > 0f)
                {
                    GUI.color = new Color(1f, 0.85f, 0.45f);
                    GUI.DrawTexture(new Rect(pr.x + 8, pr.yMax - 6, (pr.width - 16) * _promptProgress, 3), _white);
                    GUI.color = Color.white;
                }
            }

            // Controls (bottom)
            GUI.Label(new Rect(16, sh - 28, sw, 24),
                "WASD move · Ctrl/C sneak · Shift run · E interact/hide · Hold LMB aim, release throw coin · G EMP · Esc pause · Q/Tab rotate · F1/F2 AI debug",
                new GUIStyle(_body) { fontSize = 12, normal = { textColor = new Color(1, 1, 1, 0.55f) } });

            if (_state == RunState.Paused) DrawPause(sw, sh);
            if (_state == RunState.Won || _state == RunState.Lost) DrawResults(sw, sh);
        }

        void DrawDifficultyPicker(float sw, float sh)
        {
            var r = new Rect(sw * 0.5f - 240, sh * 0.5f - 170, 480, 340);
            GUILayout.BeginArea(r, _box);
            GUILayout.Label("VAULTLIGHT", _h1);
            GUILayout.Label("Choose the night", new GUIStyle(_h2) { alignment = TextAnchor.MiddleCenter });
            GUILayout.Space(10);
            for (int i = 0; i < _difficulty.Count; i++)
            {
                var p = _difficulty.Get(i);
                if (p == null) continue;
                string label = $"{i + 1}.  {p.displayName}   (coins {p.coins}, EMP {p.emps})";
                if (GUILayout.Button(label, _btn)) ChooseDifficultyAndStart(i);
                GUILayout.Label(p.description, new GUIStyle(_body) { fontSize = 12, wordWrap = true });
            }
            GUILayout.EndArea();
        }

        void DrawPause(float sw, float sh)
        {
            var r = new Rect(sw * 0.5f - 180, sh * 0.5f - 150, 360, 300);
            GUILayout.BeginArea(r, _box);
            GUILayout.Label("PAUSED", _h1);
            GUILayout.Space(8);
            if (GUILayout.Button("Resume  (Esc)", _btn)) Resume();
            if (GUILayout.Button("Restart", _btn)) RestartRun();
            GUILayout.Space(6);
            GUILayout.Label("Restart on another difficulty:", _body);
            GUILayout.BeginHorizontal();
            for (int i = 0; _difficulty != null && i < _difficulty.Count; i++)
            {
                var p = _difficulty.Get(i);
                if (p != null && GUILayout.Button(p.displayName, _btn)) ChooseDifficultyAndStart(i);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void DrawResults(float sw, float sh)
        {
            var res = LastResult;
            var r = new Rect(sw * 0.5f - 240, sh * 0.5f - 230, 480, 460);
            GUILayout.BeginArea(r, _box);
            GUILayout.Label(res.escaped ? "ESCAPED" : res.reason.ToUpperInvariant(), _h1);
            GUILayout.Label(res.escaped ? $"Rank  <size=40><b><color=#ffd27a>{res.rank}</color></b></size>" : "No rank: the heist failed.",
                new GUIStyle(_body) { alignment = TextAnchor.MiddleCenter, fontSize = 20 });
            GUILayout.Space(6);
            Line("Relics", $"{res.relics} x {_config.score.relicPoints}", res.relicPoints);
            Line("Ghost bonus", res.alerts == 0 && res.escaped ? "no alerts" : "-", res.ghostPoints);
            Line("Time", $"{(int)res.seconds / 60:00}:{(int)res.seconds % 60:00}", res.timePoints);
            Line("Unused gadgets", res.unusedGadgets.ToString(), res.gadgetPoints);
            Line("Alerts", res.alerts.ToString(), res.alertPoints);
            Line("Caught", res.catches.ToString(), res.caughtPoints);
            GUILayout.Space(4);
            GUILayout.Label($"<b>Score  {res.score}</b>", _h2);
            GUILayout.Label($"Seed {res.seed}   ·   {res.difficulty}", _body);
            GUILayout.Space(6);
            if (GUILayout.Button("Play again  (Enter)", _btn)) RestartRun();
            GUILayout.BeginHorizontal();
            for (int i = 0; _difficulty != null && i < _difficulty.Count; i++)
            {
                var p = _difficulty.Get(i);
                if (p != null && GUILayout.Button(p.displayName, _btn)) ChooseDifficultyAndStart(i);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void Line(string label, string detail, int points)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _body, GUILayout.Width(150));
            GUILayout.Label(detail, _body, GUILayout.Width(140));
            GUILayout.Label((points > 0 ? "+" : "") + points, new GUIStyle(_body) { alignment = TextAnchor.MiddleRight });
            GUILayout.EndHorizontal();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; s_exits.Clear(); }
    }
}
