// AI-assisted: Claude, 2026-12-19; reviewed by Emrecan Garip
using System.Collections;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Presentation;
using Vaultlight.UI;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>
    /// Two "wow" touches on top of the run loop:
    ///  1. Caught cam: slow motion, camera close-up, shake and a red flash with the guard's name.
    ///  3. Heist replay map: your path through the museum and every alarm, drawn on the end screen.
    ///  2. Morning paper: when the night ends, the LLM writes tomorrow's front page about YOUR run
    ///     (relics, alerts, catches, time). Checked in code; template headlines if there is no key.
    /// </summary>
    public class HeistCinematics : MonoBehaviour
    {
        float _flashUntil, _paperShownAt = -1f;
        string _caughtBy, _headline, _sub;
        bool _paperRequested, _paperFromModel;
        GUIStyle _big, _small, _mast, _paper;

        // heist replay map: where you walked, where guards raised the alarm
        readonly System.Collections.Generic.List<Vector2> _path = new System.Collections.Generic.List<Vector2>();
        readonly System.Collections.Generic.List<Vector2> _alarms = new System.Collections.Generic.List<Vector2>();
        float _nextSample;

        void OnEnable() { GuardEvents.PlayerCaught += OnCaught; GuardEvents.AlertRaised += OnAlarm; }
        void OnDisable() { GuardEvents.PlayerCaught -= OnCaught; GuardEvents.AlertRaised -= OnAlarm; }
        void OnAlarm(GuardBrain g) { var p = GuardTarget.Current; if (p != null) _alarms.Add(new Vector2(p.Position.x, p.Position.z)); }

        void LateUpdate()
        {
            var p = GuardTarget.Current;
            if (p == null || Time.time < _nextSample || Time.timeScale == 0f) return;
            _nextSample = Time.time + 0.25f;
            var v = new Vector2(p.Position.x, p.Position.z);
            if (_path.Count == 0 || (v - _path[_path.Count - 1]).sqrMagnitude > 0.25f) _path.Add(v);
        }

        void DrawReplay()
        {
            if (_path.Count < 2) return;
            Vector2 min = _path[0], max = _path[0];
            foreach (var q in _path) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
            foreach (var q in _alarms) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
            float size = Mathf.Min(300f, Screen.height * 0.32f);
            var r = new Rect(Screen.width - size - 24f, Screen.height - size - 24f, size, size);
            GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.85f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.85f, 0.45f); GUI.Label(new Rect(r.x + 8, r.y + 4, size, 20), "HEIST REPLAY", _mapTitle);
            var span = Vector2.Max(max - min, Vector2.one);
            float sc = (size - 40f) / Mathf.Max(span.x, span.y);
            Vector2 Map(Vector2 w) => new Vector2(r.x + 20f + (w.x - min.x) * sc, r.yMax - 14f - (w.y - min.y) * sc);
            int shown = Mathf.Clamp(Mathf.RoundToInt(_path.Count * Mathf.Clamp01((Time.unscaledTime - _paperShownAt) / 3f)), 2, _path.Count);
            for (int i = 0; i < shown; i++)
            {
                float t = i / (float)_path.Count;
                GUI.color = Color.Lerp(new Color(0.5f, 0.68f, 1f), new Color(1f, 0.82f, 0.42f), t);
                var c = Map(_path[i]); GUI.DrawTexture(new Rect(c.x - 2, c.y - 2, 4, 4), Texture2D.whiteTexture);
            }
            GUI.color = new Color(1f, 0.25f, 0.22f);
            foreach (var q in _alarms) { var c = Map(q); GUI.Label(new Rect(c.x - 8, c.y - 11, 16, 20), "✕", _mapTitle); }
            GUI.color = Color.white;
        }

        // ---------------------------------------------------------------- caught cam
        void OnCaught(GuardBrain g)
        {
            _caughtBy = g != null ? g.name : "A guard";
            _flashUntil = Time.unscaledTime + 1.4f;
            StartCoroutine(SlowMo());
        }

        IEnumerator SlowMo()
        {
            var cam = IsoCameraRig.Instance;
            float oldDist = cam != null ? cam.DistanceTarget : 0f;
            if (cam != null) { cam.DistanceTarget = 9f; cam.Shake(0.6f); }
            var pad = UnityEngine.InputSystem.Gamepad.current; // playtest: gamepad feedback on catch
            if (pad != null) pad.SetMotorSpeeds(0.6f, 0.9f);
            if (Time.timeScale > 0f) Time.timeScale = 0.2f;
            yield return new WaitForSecondsRealtime(0.9f);
            if (Time.timeScale > 0f && Time.timeScale < 1f) Time.timeScale = 1f; // results/pause keep 0
            if (cam != null) cam.DistanceTarget = oldDist;
            if (pad != null) pad.SetMotorSpeeds(0f, 0f);
        }

        // ---------------------------------------------------------------- morning paper
        void Update()
        {
            var info = RunInfo.Current;
            if (info == null || info.Phase == RunPhase.Playing || _paperRequested) return;
            _paperRequested = true;
            bool escaped = info.Phase == RunPhase.Escaped;
            Template(info, escaped);
            var llm = LLMDispatcher.Instance;
            if (llm == null) { _paperShownAt = Time.unscaledTime; return; }
            string prompt =
                "You are the editor of a city newspaper. Write tomorrow's front page about last night's museum heist.\n" +
                $"Facts: thief {(escaped ? "escaped" : "was stopped")}; relics stolen {info.RelicsCollected} of {info.RelicsTotal}; " +
                $"guard alerts {info.Alerts}; times nearly caught {info.Catches}; time inside {ScoreRules.Clock(info.Elapsed)}; night {SceneFlow.Night}.\n" +
                "Reply with exactly two lines and nothing else. Line 1: a punchy headline, max 8 words. Line 2: a subheadline, max 16 words. No real people's names.";
            llm.RequestText(prompt, 80, text =>
            {
                if (Validate(text, out var h, out var s)) { _headline = h; _sub = s; _paperFromModel = true; }
                _paperShownAt = Time.unscaledTime;
            });
            StartCoroutine(Timeout());
        }

        IEnumerator Timeout() { yield return new WaitForSecondsRealtime(5f); if (_paperShownAt < 0f) _paperShownAt = Time.unscaledTime; }

        /// <summary>Two short lines, no markup leftovers. Public for tests.</summary>
        public static bool Validate(string text, out string headline, out string sub)
        {
            headline = sub = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var lines = text.Replace("\r", "").Trim().Split('\n');
            var kept = new System.Collections.Generic.List<string>();
            foreach (var l in lines) { var t = l.Trim().Trim('*', '#', '"', ' ').Replace("Line 1:", "").Replace("Line 2:", "").Trim(); if (t.Length > 0) kept.Add(t); }
            if (kept.Count < 2) return false;
            if (kept[0].Split(' ').Length > 10 || kept[1].Split(' ').Length > 20) return false;
            if (kept[0].Length < 6 || kept[0].IndexOfAny(new[] { '{', '<', '[' }) >= 0) return false;
            headline = kept[0].ToUpperInvariant(); sub = kept[1];
            return true;
        }

        void Template(IRunInfo i, bool escaped)
        {
            if (!escaped) { _headline = "NIGHT WATCH FOILS MUSEUM BREAK-IN"; _sub = $"Guards stop intruder after {i.Alerts} alarms; relics back on display by morning."; return; }
            if (i.Alerts == 0) { _headline = "GHOST THIEF EMPTIES VAULT — NO ONE SAW A THING"; _sub = $"{i.RelicsCollected} relics gone; guards swear the halls were silent all night."; return; }
            _headline = $"{i.RelicsCollected} RELICS VANISH IN DARING NIGHT RAID";
            _sub = $"Thief slips past guards despite {i.Alerts} alarms; police baffled.";
        }

        // ---------------------------------------------------------------- drawing
        void OnGUI()
        {
            Styles();
            if (Time.unscaledTime < _flashUntil)
            {
                float a = Mathf.Clamp01((_flashUntil - Time.unscaledTime) / 1.4f);
                GUI.color = new Color(1f, 0.1f, 0.08f, 0.35f * a);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(0, Screen.height * 0.38f, Screen.width, 60), "CAUGHT", _big);
                GUI.Label(new Rect(0, Screen.height * 0.38f + 62, Screen.width, 30), $"by {_caughtBy}", _small);
                GUI.color = Color.white;
            }

            if (_paperShownAt < 0f) return;
            DrawReplay();
            float k = Mathf.Clamp01((Time.unscaledTime - _paperShownAt - 1.2f) / 0.5f);
            if (k <= 0f) return;
            float w = Mathf.Min(420f, Screen.width * 0.3f), h = w * 0.62f;
            var r = new Rect(24f, Screen.height - h - 24f + (1f - k) * 200f, w, h);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(-4f * k, r.center);
            GUI.color = new Color(1f, 1f, 1f, k);
            GUI.Box(r, GUIContent.none, _paper);
            GUI.Label(new Rect(r.x + 14, r.y + 8, w - 28, 30), "THE MORNING LANTERN", _mast);
            GUI.Label(new Rect(r.x + 14, r.y + 44, w - 28, h * 0.42f), _headline, _paperHead);
            GUI.Label(new Rect(r.x + 14, r.y + 44 + h * 0.42f, w - 28, h * 0.3f), _sub, _paperSub);
            GUI.Label(new Rect(r.x + 14, r.yMax - 22, w - 28, 18), _paperFromModel ? "written live by Claude Haiku" : "edition printed from the archive", _paperFoot);
            GUI.matrix = m; GUI.color = Color.white;
        }

        GUIStyle _paperHead, _paperSub, _paperFoot, _mapTitle;
        void Styles()
        {
            if (_big != null) return;
            _big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _small = new GUIStyle(_big) { fontSize = 20, fontStyle = FontStyle.Italic };
            _mapTitle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            var tex = new Texture2D(1, 1); tex.SetPixel(0, 0, new Color(0.93f, 0.9f, 0.82f)); tex.Apply();
            _paper = new GUIStyle { normal = { background = tex } };
            var ink = new Color(0.1f, 0.09f, 0.08f);
            _mast = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = ink } };
            _paperHead = new GUIStyle(_mast) { fontSize = 22, wordWrap = true, alignment = TextAnchor.UpperLeft };
            _paperSub = new GUIStyle(_mast) { fontSize = 14, fontStyle = FontStyle.Italic, wordWrap = true, alignment = TextAnchor.UpperLeft };
            _paperFoot = new GUIStyle(_mast) { fontSize = 10, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(0.35f, 0.32f, 0.28f) } };
        }
    }
}
