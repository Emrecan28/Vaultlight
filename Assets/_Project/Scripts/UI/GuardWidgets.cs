// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Vaultlight.AI;

namespace Vaultlight.UI
{
    /// <summary>
    /// N2 · Final guard widget, replaces the placeholder GuardStateIndicator (USP #2 "guards you can read").
    /// Above every guard: a radial meter arc with a notch at the Suspicious mark (0.4), and a "?" / "!" icon.
    /// It pulses when the meter crosses 0.4 and when the guard starts chasing (1.0).
    /// Colours follow the flashlight rule: white Patrol, yellow Suspicious/Investigate/Search, red Chase.
    /// Reads GuardBrain.StateId / Meter and GuardEvents.StateChanged only.
    /// </summary>
    public class GuardWidgets : MonoBehaviour
    {
        public const float SuspiciousMark = 0.4f;

        [SerializeField] float _height = 2.5f;
        [SerializeField] float _size = 64f;
        [SerializeField] bool _replaceLegacyIndicator = true;
        [SerializeField] bool _showNames = true;

        static readonly Color Calm = new Color(1f, 1f, 1f, 0.9f);
        static readonly Color Suspicious = new Color(1f, 0.82f, 0.2f);
        static readonly Color Chase = new Color(1f, 0.22f, 0.2f);

        class Widget
        {
            public GuardBrain Guard;
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Back, Fill, Notch;
            public Text Icon, Name;
            public float PrevMeter;
            public float PopAt = -9f;
        }

        RectTransform _root;
        Canvas _canvas;
        readonly Dictionary<GuardBrain, Widget> _widgets = new Dictionary<GuardBrain, Widget>();
        readonly List<GuardBrain> _dead = new List<GuardBrain>();

        public void Build(RectTransform parent)
        {
            _root = UIKit.MakeRect("GuardWidgets", parent).Stretch();
            _canvas = parent.GetComponentInParent<Canvas>();
        }

        void OnEnable() => GuardEvents.StateChanged += OnState;
        void OnDisable() => GuardEvents.StateChanged -= OnState;

        void OnState(GuardBrain g, GuardStateId from, GuardStateId to)
        {
            if (to == GuardStateId.Chase && _widgets.TryGetValue(g, out var w)) w.PopAt = Time.unscaledTime;
        }

        /// <summary>Pure rule (tested): did the meter just cross the Suspicious mark upwards?</summary>
        public static bool CrossedUp(float before, float after, float mark = SuspiciousMark) => before < mark && after >= mark;

        public static Color StateColor(GuardStateId s) => s switch
        {
            GuardStateId.Chase => Chase,
            GuardStateId.Suspicious => Suspicious,
            GuardStateId.Investigate => Suspicious,
            GuardStateId.Search => Suspicious,
            _ => Calm,
        };

        public static string StateIcon(GuardStateId s) => s switch
        {
            GuardStateId.Chase => "!",
            GuardStateId.Suspicious => "?",
            GuardStateId.Investigate => "?",
            GuardStateId.Search => "?",
            _ => "",
        };

        void LateUpdate()
        {
            if (_root == null) return;
            foreach (var g in AlertManager.Guards)
                if (g != null && !_widgets.ContainsKey(g)) _widgets[g] = Create(g);

            var cam = Camera.main;
            float now = Time.unscaledTime;
            _dead.Clear();
            foreach (var kv in _widgets)
            {
                var w = kv.Value;
                if (kv.Key == null || !kv.Key.isActiveAndEnabled)
                {
                    if (kv.Key == null) { Destroy(w.Root.gameObject); _dead.Add(kv.Key); }
                    else w.Root.gameObject.SetActive(false);
                    continue;
                }
                w.Root.gameObject.SetActive(true);
                Tick(w, cam, now);
            }
            foreach (var d in _dead) _widgets.Remove(d);
        }

        void Tick(Widget w, Camera cam, float now)
        {
            var g = w.Guard;
            var state = g.StateId;
            float meter = state == GuardStateId.Chase ? 1f : (g.Perception != null ? g.Meter : 0f);

            // Position: world → screen → canvas.
            bool onScreen = false;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(g.transform.position + Vector3.up * _height);
                onScreen = sp.z > 0f;
                if (onScreen && RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, sp,
                        _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null, out var local))
                    w.Root.anchoredPosition = local;
            }

            if (CrossedUp(w.PrevMeter, meter)) w.PopAt = now;
            w.PrevMeter = meter;

            bool active = state != GuardStateId.Patrol || meter > 0.02f;
            float targetAlpha = onScreen && active ? 1f : 0f;
            w.Group.alpha = Mathf.MoveTowards(w.Group.alpha, targetAlpha, Time.unscaledDeltaTime * 6f);

            Color c = state == GuardStateId.Patrol || state == GuardStateId.Return
                ? Color.Lerp(Calm, Suspicious, Mathf.InverseLerp(0f, SuspiciousMark, meter))
                : StateColor(state);
            w.Fill.fillAmount = meter;
            w.Fill.color = Color.Lerp(c, Chase, Mathf.InverseLerp(SuspiciousMark, 1f, meter));
            w.Icon.text = StateIcon(state);
            w.Icon.color = c;
            w.Notch.color = meter >= SuspiciousMark ? new Color(0f, 0f, 0f, 0.6f) : new Color(1f, 1f, 1f, 0.75f);
            if (w.Name != null) w.Name.color = new Color(1f, 1f, 1f, 0.55f * w.Group.alpha);

            float s = UIKit.Pop(now - w.PopAt, 0.4f, 0.55f);
            w.Root.localScale = new Vector3(s, s, 1f);
        }

        Widget Create(GuardBrain g)
        {
            if (_replaceLegacyIndicator)
            {
                var legacy = g.GetComponent<GuardStateIndicator>();
                if (legacy != null) legacy.enabled = false;
                var child = g.transform.Find("StateIndicator");
                if (child != null) child.gameObject.SetActive(false);
            }

            var w = new Widget { Guard = g };
            w.Root = UIKit.MakeRect("Guard_" + g.GuardName, _root);
            w.Root.anchorMin = w.Root.anchorMax = new Vector2(0.5f, 0.5f);
            w.Root.pivot = new Vector2(0.5f, 0f);
            w.Root.sizeDelta = new Vector2(_size, _size);
            w.Group = w.Root.gameObject.AddComponent<CanvasGroup>();
            w.Group.alpha = 0f;
            w.Group.blocksRaycasts = false;
            w.Group.interactable = false;

            w.Back = UIKit.MakeImage("Back", w.Root, new Color(0f, 0f, 0f, 0.45f), UIKit.Disc);
            w.Back.rectTransform.Stretch(-4f);
            var ringBg = UIKit.MakeImage("RingBg", w.Root, new Color(1f, 1f, 1f, 0.18f), UIKit.Ring);
            ringBg.rectTransform.Stretch();

            w.Fill = UIKit.MakeImage("Meter", w.Root, Calm, UIKit.Ring);
            w.Fill.rectTransform.Stretch();
            w.Fill.type = Image.Type.Filled;
            w.Fill.fillMethod = Image.FillMethod.Radial360;
            w.Fill.fillOrigin = (int)Image.Origin360.Top;
            w.Fill.fillClockwise = true;
            w.Fill.fillAmount = 0f;

            // Notch at the Suspicious mark (0.4 of the way round, clockwise from the top).
            var pivot = UIKit.MakeRect("NotchPivot", w.Root).Stretch();
            pivot.localRotation = Quaternion.Euler(0f, 0f, -360f * SuspiciousMark);
            w.Notch = UIKit.MakeImage("Notch", pivot, Color.white);
            w.Notch.rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(3f, _size * 0.16f));

            w.Icon = UIKit.MakeLabel("Icon", w.Root, "", Mathf.RoundToInt(_size * 0.62f), Calm, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            w.Icon.rectTransform.Stretch();

            if (_showNames)
            {
                w.Name = UIKit.MakeLabel("Name", w.Root, g.GuardName, 14, Color.white, TextAnchor.UpperCenter);
                w.Name.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(120f, 18f));
                w.Name.rectTransform.pivot = new Vector2(0.5f, 1f);
            }
            return w;
        }
    }
}
