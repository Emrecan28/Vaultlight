// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Vaultlight.AI;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>F1 toggles a live AI panel: each guard's state, meter, time in state, plus an event log
    /// (alerts, catches, radio, barks). Useful for playtests and for the final demo video.</summary>
    public class GuardDebugHUD : MonoBehaviour
    {
        [SerializeField] bool _visible = false;
        [SerializeField] int _logLines = 8;

        readonly Queue<string> _log = new Queue<string>();
        int _alerts, _catches;
        GUIStyle _style;

        void OnEnable()
        {
            GuardEvents.StateChanged += OnState;
            GuardEvents.AlertRaised += OnAlert;
            GuardEvents.PlayerCaught += OnCaught;
            GuardEvents.Bark += OnBark;
            GuardDirector.NightEvent += OnNight;
            AlertDirector.LevelChanged += OnHeat;
            SecurityCamera.Triggered += OnCam;
        }

        void OnDisable()
        {
            GuardEvents.StateChanged -= OnState;
            GuardEvents.AlertRaised -= OnAlert;
            GuardEvents.PlayerCaught -= OnCaught;
            GuardEvents.Bark -= OnBark;
            GuardDirector.NightEvent -= OnNight;
            AlertDirector.LevelChanged -= OnHeat;
            SecurityCamera.Triggered -= OnCam;
        }

        void OnNight(string msg) => Log($"<color=#80c0ff>EVENT</color> {msg}");
        void OnHeat(AlertLevel a, AlertLevel b) => Log($"<color=#ffb040>HEAT</color> {a} → {b}");
        void OnCam(SecurityCamera c) => Log("<color=#ff5050>CAMERA</color> spotted the player");

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) _visible = !_visible;
        }

        void OnState(GuardBrain g, GuardStateId a, GuardStateId b) => Log($"{g.GuardName}: {a} → {b}");
        void OnAlert(GuardBrain g) { _alerts++; Log($"<color=#ff5050>ALERT</color> by {g.GuardName}"); }
        void OnCaught(GuardBrain g) { _catches++; Log($"<color=#ff5050>CAUGHT</color> by {g.GuardName}"); }
        void OnBark(GuardBrain g, string line) => Log($"<i>{g.GuardName}: \"{line}\"</i>");

        void Log(string s)
        {
            _log.Enqueue($"{Time.time,6:0.0}  {s}");
            while (_log.Count > _logLines) _log.Dequeue();
        }

        void OnGUI()
        {
            if (!_visible) return;
            _style ??= new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13 };
            GUILayout.BeginArea(new Rect(10, 120, 420, 400), GUI.skin.box);
            GUILayout.Label($"<b>Guard AI</b>   heat <b>{AlertDirector.Level}</b> · DDA {AdaptiveDifficulty.Scale:0.00} · alerts {_alerts} · catches {_catches}   (F1)", _style);
            foreach (var g in AlertManager.Guards)
            {
                if (g == null) continue;
                string bar = new string('█', Mathf.RoundToInt(g.Meter * 10)).PadRight(10, '·');
                GUILayout.Label($"{g.GuardName,-6} {g.StateId,-11} {bar} {g.Meter:0.00}  {g.StateTime:0.0}s", _style);
            }
            GUILayout.Space(6);
            foreach (var l in _log) GUILayout.Label(l, _style);
            GUILayout.EndArea();
        }
    }
}
