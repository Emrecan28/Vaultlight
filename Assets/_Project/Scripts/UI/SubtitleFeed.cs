// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Vaultlight.AI;
using Vaultlight.Presentation;

namespace Vaultlight.UI
{
    /// <summary>
    /// Pure queue behind the subtitles (tested in EditMode): at most <see cref="MaxLines"/> lines, each visible
    /// for <see cref="Duration"/> seconds, the same line from the same speaker is not repeated within 1 s.
    /// </summary>
    public class SubtitleQueue
    {
        public readonly struct Line
        {
            public readonly string Speaker, Text;
            public readonly bool Radio;
            public readonly float Time;
            public Line(string speaker, string text, bool radio, float time) { Speaker = speaker; Text = text; Radio = radio; Time = time; }
        }

        public int MaxLines { get; }
        public float Duration { get; }
        readonly List<Line> _lines = new List<Line>();

        public SubtitleQueue(int maxLines = 2, float duration = 3f) { MaxLines = maxLines; Duration = duration; }

        public IReadOnlyList<Line> Lines => _lines;

        public bool Push(string speaker, string text, bool radio, float now)
        {
            Expire(now);
            if (string.IsNullOrWhiteSpace(text)) return false;
            foreach (var l in _lines)
                if (l.Speaker == speaker && l.Text == text && now - l.Time < 1f) return false;
            _lines.Add(new Line(speaker, text, radio, now));
            while (_lines.Count > MaxLines) _lines.RemoveAt(0);
            return true;
        }

        /// <summary>Removes old lines; returns true if anything changed.</summary>
        public bool Expire(float now) => _lines.RemoveAll(l => now - l.Time >= Duration) > 0;
    }

    /// <summary>
    /// N3 · Subtitles and toasts.
    ///  • Subtitles (bottom centre): guard barks and radio lines from GuardEvents.Bark — max 2 lines, 3 s each.
    ///    Radio lines (RadioChatter prefixes "[Radio] ") get a RADIO tag in moonlight blue.
    ///  • Toasts (top centre, under the heat bar): night events, relic taken, spotted, caught — one at a time, 3 s.
    /// </summary>
    public class SubtitleFeed : MonoBehaviour
    {
        const string RadioPrefix = "[Radio] ";

        [SerializeField] float _toastSeconds = 3f;

        readonly SubtitleQueue _queue = new SubtitleQueue(2, 4.5f) // playtest: radio lines read too fast at 3 s;
        readonly Queue<string> _pendingToasts = new Queue<string>();
        Text[] _lines;
        Image[] _lineBg;
        Text _toast;
        CanvasGroup _toastGroup;
        float _toastUntil = -1f;
        bool _dirty;

        public void Build(RectTransform parent)
        {
            var root = UIKit.MakeRect("Subtitles", parent).Stretch();
            _lines = new Text[2];
            _lineBg = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var bg = UIKit.MakePanel("Line" + i, root, new Color(0f, 0f, 0f, 0.55f));
                bg.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 84f + (1 - i) * 46f), new Vector2(900f, 40f));
                var t = UIKit.MakeLabel("Text", bg.transform, "", 22, UIKit.Ink, TextAnchor.MiddleCenter, FontStyle.Normal, true);
                t.rectTransform.Stretch(6f);
                _lines[i] = t;
                _lineBg[i] = bg;
                bg.gameObject.SetActive(false);
            }

            var toastBg = UIKit.MakePanel("Toast", root);
            toastBg.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(620f, 46f));
            _toastGroup = toastBg.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toast = UIKit.MakeLabel("Text", toastBg.transform, "", 22, UIKit.Amber, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            _toast.rectTransform.Stretch(6f);
        }

        void OnEnable()
        {
            GuardEvents.Bark += OnBark;
            GuardEvents.AlertRaised += OnAlert;
            GuardEvents.PlayerCaught += OnCaught;
            GuardDirector.NightEvent += Toast;
            RelicVisual.Collected += OnRelic;
        }

        void OnDisable()
        {
            GuardEvents.Bark -= OnBark;
            GuardEvents.AlertRaised -= OnAlert;
            GuardEvents.PlayerCaught -= OnCaught;
            GuardDirector.NightEvent -= Toast;
            RelicVisual.Collected -= OnRelic;
        }

        void OnBark(GuardBrain g, string line)
        {
            bool radio = line != null && line.StartsWith(RadioPrefix);
            string text = radio ? line.Substring(RadioPrefix.Length) : line;
            if (_queue.Push(g != null ? g.GuardName : "Guard", text, radio, Time.unscaledTime)) _dirty = true;
        }

        void OnAlert(GuardBrain g) => Toast($"{g.GuardName} spotted you!");
        void OnCaught(GuardBrain g) => Toast($"Caught by {g.GuardName}.");

        void OnRelic(RelicVisual r) => Toast($"{r.relicName} taken");

        /// <summary>Show a short message under the heat bar. A toast younger than 0.6 s is not replaced:
        /// the new one waits (max 3 queued).</summary>
        public void Toast(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (Time.unscaledTime < _toastUntil - _toastSeconds + 0.6f) { if (_pendingToasts.Count < 3) _pendingToasts.Enqueue(message); return; }
            ShowToast(message);
        }

        void ShowToast(string message)
        {
            _toast.text = message;
            _toastUntil = Time.unscaledTime + _toastSeconds;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            if (_queue.Expire(now)) _dirty = true;
            if (_dirty) { _dirty = false; Redraw(); }

            if (now >= _toastUntil && _pendingToasts.Count > 0) ShowToast(_pendingToasts.Dequeue());
            float left = _toastUntil - now;
            _toastGroup.alpha = left <= 0f ? 0f : Mathf.Clamp01(left / 0.4f) * Mathf.Clamp01((_toastSeconds - left) / 0.15f);
        }

        void Redraw()
        {
            var lines = _queue.Lines;
            for (int i = 0; i < _lines.Length; i++)
            {
                // Newest line at the bottom (index 1); a single line also sits at the bottom.
                int src = lines.Count - _lines.Length + i;
                bool on = src >= 0 && src < lines.Count;
                _lineBg[i].gameObject.SetActive(on);
                if (!on) continue;
                var l = lines[src];
                string speaker = l.Radio
                    ? $"<color=#{UIKit.Hex(UIKit.Moon)}>RADIO · {l.Speaker}:</color>"
                    : $"<color=#{UIKit.Hex(UIKit.Amber)}>{l.Speaker}:</color>";
                _lines[i].text = $"{speaker} {l.Text}";
            }
        }
    }
}
