// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Vaultlight.AI;
using Vaultlight.Presentation;
using Vaultlight.UI;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>
    /// Run rules (GameManager): relics, catches, dawn timer, escape and score, read by the UI through IRunInfo.
    /// steal relics by touching them, get caught → back to start, escape through the loading dock with
    /// at least one relic → rank screen (FINAL_DESIGN §7 scoring). Includes the in-game HUD.
    /// Implements IRunInfo so the final UI (Vaultlight.UI) can show it; when a VaultlightUI is in the scene
    /// the old OnGUI HUD below is skipped.
    /// </summary>
    public class HeistGameManager : MonoBehaviour, IRunInfo
    {
        public Transform playerStart;
        public Transform exitZone;
        public Vector3 exitSize = new Vector3(4f, 3f, 3f);
        public float pickupRadius = 1.2f;
        [Tooltip("Catches allowed before the run is lost (GDD: 3)")]
        public int maxCatches = 3;
        [Tooltip("Dawn: the run is lost when the night ends (seconds, 0 = no limit)")]
        public float dawnSeconds = 600f;
        bool _failed;

        GuardTarget _player;
        CharacterController _cc;
        DebugPlayerMover _mover;
        Vaultlight.Player.PlayerGadgets _gadgets;
        StealthFeedback _stealth;
        int _relics, _total = 3, _alerts, _catches;
        float _time, _toastTime;
        string _toast = "Steal the relics. Stay in the shadows.";
        bool _finished;
        GUIStyle _h1, _h2, _body, _box;
        Texture2D _panel, _bar;

        void Awake()
        {
            RelicSpawner.FallbackFactory = RelicVisual.Build;
        }

        void Start()
        {
            _player = GuardTarget.Current != null ? GuardTarget.Current : FindAnyObjectByType<GuardTarget>();
            if (_player != null)
            {
                _cc = _player.GetComponent<CharacterController>();
                _mover = _player.GetComponent<DebugPlayerMover>();
                _gadgets = _player.GetComponent<Vaultlight.Player.PlayerGadgets>();
            }
            _stealth = FindAnyObjectByType<StealthFeedback>();
            _toastTime = Time.time + 4f;
            ApplyNight(Vaultlight.UI.SceneFlow.Night);
            if (GetComponent<HeistCinematics>() == null) gameObject.AddComponent<HeistCinematics>();
#if UNITY_EDITOR
            if (GetComponent<TrailerCapture>() == null) gameObject.AddComponent<TrailerCapture>(); // F9: record trailer frames
            if (GetComponent<TrailerDirector>() == null) gameObject.AddComponent<TrailerDirector>(); // F10: cinematic close-ups
#endif
        }

        /// <summary>Campaign scaling: each night is faster, sharper-eyed, shorter and needs more relics.</summary>
        int _night = 1;
        public int Night => _night;
        public int RelicsRequired => Mathf.Clamp(_night, 1, Mathf.Max(1, _total));

        void ApplyNight(int night)
        {
            _night = Mathf.Max(1, night);
            float k = _night - 1;
            dawnSeconds = Mathf.Max(300f, dawnSeconds - 60f * k);
            maxCatches = Mathf.Max(1, maxCatches - (int)k);
            foreach (var g in FindObjectsByType<GuardBrain>(FindObjectsSortMode.None))
            {
                if (g.Config == null) continue;
                var c = Instantiate(g.Config);
                c.patrolSpeed *= 1f + 0.12f * k;
                c.investigateSpeed *= 1f + 0.12f * k;
                c.chaseSpeed *= 1f + 0.08f * k;
                c.viewDistance *= 1f + 0.10f * k;
                g.OverrideConfig(c);
            }
            Toast(_night == 1 ? "NIGHT 1 — Steal a relic and reach the loading dock"
                              : $"NIGHT {_night} — Guards are sharper. Take {RelicsRequired} relics.");
            _toastTime = Time.time + 5f;
        }

        void OnEnable()
        {
            RunInfo.Register(this);
            GuardEvents.PlayerCaught += OnCaught;
            GuardEvents.AlertRaised += OnAlert;
            GuardDirector.NightEvent += Toast;
        }

        void OnDisable()
        {
            RunInfo.Unregister(this);
            GuardEvents.PlayerCaught -= OnCaught;
            GuardEvents.AlertRaised -= OnAlert;
            GuardDirector.NightEvent -= Toast;
        }

        void Toast(string msg) { _toast = msg; _toastTime = Time.time + 3f; }
        void OnAlert(GuardBrain g) { _alerts++; Toast($"{g.GuardName} spotted you!"); }

        void OnCaught(GuardBrain g)
        {
            _catches++;
            if (maxCatches > 0 && _catches >= maxCatches) { Toast($"Caught by {g.GuardName}. The heist is over."); Fail(); return; }
            Toast($"Caught by {g.GuardName}. Back to the staff room ({maxCatches - _catches} left).");
            if (_player == null || playerStart == null) return;
            if (_cc) _cc.enabled = false;
            _player.transform.position = playerStart.position + Vector3.up;
            if (_cc) _cc.enabled = true;
            _player.IsHidden = false;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (_finished)
            {
                if (kb != null && kb.enterKey.wasPressedThisFrame)
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0
                        ? SceneManager.GetActiveScene().name : SceneManager.GetActiveScene().path);
                }
                return;
            }
            _time += Time.deltaTime;
            if (dawnSeconds > 0f && _time >= dawnSeconds) { Toast("Dawn. The day shift arrives."); Fail(); return; }
            if (_player == null) return;

            foreach (var r in FindObjectsByType<RelicVisual>(FindObjectsSortMode.None))
            {
                Vector3 d = r.transform.position - _player.Position; d.y = 0f;
                if (d.magnitude > pickupRadius) continue;
                _relics++;
                Toast($"{r.relicName} taken ({_relics}/{_total})");
                NoiseSystem.Emit(r.transform.position, 2.5f, NoiseType.Pickup, _player.gameObject);
                if (GuardDirector.Instance != null) GuardDirector.Instance.ReportRelicTaken(r.transform.position);
                r.Collect();
            }

            if (exitZone != null && _relics >= RelicsRequired)
            {
                Vector3 local = exitZone.InverseTransformPoint(_player.Position);
                if (Mathf.Abs(local.x) < exitSize.x * 0.5f && Mathf.Abs(local.z) < exitSize.z * 0.5f) Finish();
            }
        }

        int Score()
        {
            int s = _relics * 1000 + (_alerts == 0 ? 1500 : 0) + Mathf.Max(0, (int)(600 - _time)) * 5
                    - _alerts * 200 - _catches * 500;
            s += Gadgets * 100;
            return Mathf.Max(0, s);
        }

        static string Rank(int s) => s >= 4500 ? "S" : s >= 3500 ? "A" : s >= 2500 ? "B" : "C";

        void Fail()
        {
            _failed = true;
            Finish();
        }

        void Finish()
        {
            _finished = true;
            Time.timeScale = 0f;
        }

        // ---------------- HUD ----------------

        void Styles()
        {
            if (_h1 != null) return;
            _panel = Solid(new Color(0.02f, 0.03f, 0.06f, 0.78f));
            _bar = Solid(Color.white);
            _box = new GUIStyle { normal = { background = _panel }, padding = new RectOffset(16, 16, 12, 12) };
            _h1 = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.45f) } };
            _h2 = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.95f, 0.92f, 0.85f) } };
            _body = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, normal = { textColor = new Color(0.8f, 0.82f, 0.88f) } };
        }

        static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        // ---------------- IRunInfo (read by Vaultlight.UI) ----------------

        readonly List<ScoreLine> _breakdown = new List<ScoreLine>();
        RelicSpawner _spawner;
        int Gadgets => Mathf.Max(0, Coins) + Mathf.Max(0, Emps);

        public int RelicsCollected => _relics;
        public int RelicsTotal => _total;
        public int Coins => _gadgets != null ? _gadgets.Coins : _mover != null ? _mover.Coins : -1;
        public int Emps => _gadgets != null ? _gadgets.Emps : _mover != null ? _mover.Emps : -1;
        public int Catches => _catches;
        public int MaxCatches => maxCatches;
        public int Alerts => _alerts;
        public float Elapsed => _time;
        public float TimeLeft => dawnSeconds > 0f ? Mathf.Max(0f, dawnSeconds - _time) : -1f;
        public int Seed
        {
            get
            {
                if (_spawner == null) _spawner = FindAnyObjectByType<RelicSpawner>();
                return _spawner != null ? _spawner.LastSeed : 0;
            }
        }
        public RunPhase Phase => _failed ? RunPhase.Failed : _finished ? RunPhase.Escaped : RunPhase.Playing;
        int IRunInfo.Score => ScoreRules.Compute(_relics, _alerts, _catches, _time, Gadgets);
        string IRunInfo.Rank => ScoreRules.Rank(ScoreRules.Compute(_relics, _alerts, _catches, _time, Gadgets));
        public IReadOnlyList<ScoreLine> ScoreBreakdown
        {
            get { ScoreRules.Compute(_relics, _alerts, _catches, _time, Gadgets, _breakdown); return _breakdown; }
        }

        void OnGUI()
        {
            if (VaultlightUI.Instance != null) return; // the final UI draws the HUD and the rank screen
            Styles();
            float sw = Screen.width, sh = Screen.height;

            // Objective + stats (top-left)
            GUILayout.BeginArea(new Rect(16, 16, 330, 96), _box);
            GUILayout.Label(_relics < RelicsRequired ? $"NIGHT {_night}  ·  Steal relics ({_relics}/{RelicsRequired})" : $"NIGHT {_night}  ·  Escape via the loading dock", _h2);
            int m = (int)_time / 60, s = (int)_time % 60;
            string coins = Coins >= 0 ? $"   Coins {Coins}   EMP {Emps}" : "";
            GUILayout.Label($"<b>Relics {_relics}/{_total}</b>   {m:00}:{s:00}{coins}", _body);
            string vis = _stealth != null && _stealth.IsHidden ? "<color=#7fa6ff>HIDDEN</color>" : "<color=#ffd27a>VISIBLE</color>";
            GUILayout.Label($"{vis}   Alerts {_alerts}   Caught {_catches}", _body);
            GUILayout.EndArea();

            // Heat bar (top-centre)
            int heat = (int)AlertDirector.Level;
            string[] names = { "CALM", "WARY", "ALARMED", "LOCKDOWN" };
            Color[] cols = { new Color(0.4f, 0.75f, 1f), new Color(1f, 0.85f, 0.3f), new Color(1f, 0.5f, 0.15f), new Color(1f, 0.15f, 0.15f) };
            var bar = new Rect(sw * 0.5f - 160, 18, 320, 34);
            GUI.Box(bar, GUIContent.none, _box);
            for (int i = 0; i < 4; i++)
            {
                GUI.color = i <= heat ? cols[heat] : new Color(1f, 1f, 1f, 0.12f);
                GUI.DrawTexture(new Rect(bar.x + 10 + i * 75, bar.y + 22, 70, 5), _bar);
            }
            GUI.color = cols[heat];
            GUI.Label(new Rect(bar.x, bar.y + 2, bar.width, 20), $"MUSEUM  {names[heat]}", new GUIStyle(_body) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold });
            GUI.color = Color.white;

            // Toast
            if (Time.time < _toastTime && !_finished)
            {
                var a = Mathf.Clamp01(_toastTime - Time.time);
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(0, sh * 0.16f, sw, 30), _toast, new GUIStyle(_h2) { alignment = TextAnchor.MiddleCenter });
                GUI.color = Color.white;
            }

            // Controls (bottom)
            GUI.Label(new Rect(16, sh - 28, sw, 24),
                "WASD move · Ctrl sneak · Shift run · Click coin · H hide · E EMP · F fuse box · Q/Tab rotate · Wheel zoom · F1 AI panel · F2 AI overlay",
                new GUIStyle(_body) { fontSize = 12, normal = { textColor = new Color(1, 1, 1, 0.55f) } });

            if (_finished)
            {
                int score = Score();
                var r = new Rect(sw * 0.5f - 230, sh * 0.5f - 170, 460, 340);
                GUILayout.BeginArea(r, _box);
                GUILayout.Label("ESCAPED", _h1);
                GUILayout.Space(6);
                GUILayout.Label($"Rank  <size=40><b><color=#ffd27a>{Rank(score)}</color></b></size>", new GUIStyle(_body) { alignment = TextAnchor.MiddleCenter, fontSize = 20 });
                GUILayout.Space(8);
                GUILayout.Label($"Relics   {_relics} × 1000", _body);
                GUILayout.Label($"Ghost bonus   {(_alerts == 0 ? "+1500" : "—")}", _body);
                GUILayout.Label($"Time   {(int)_time / 60:00}:{(int)_time % 60:00}", _body);
                GUILayout.Label($"Alerts {_alerts}  ·  Caught {_catches}", _body);
                GUILayout.Label($"<b>Score  {score}</b>", _h2);
                GUILayout.Space(8);
                GUILayout.Label("Press ENTER to play again", new GUIStyle(_body) { alignment = TextAnchor.MiddleCenter });
                GUILayout.EndArea();
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (exitZone == null) return;
            Gizmos.color = Color.green;
            Gizmos.matrix = exitZone.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, exitSize);
        }
#endif
    }
}
