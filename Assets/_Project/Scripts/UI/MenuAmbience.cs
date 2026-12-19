// AI-assisted: Claude, 2026-12-19; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Vaultlight.UI
{
    /// <summary>
    /// Cinematic main menu: dark gradient + vignette over the live museum, a slow searchlight sweep,
    /// drifting dust, a flickering letter-spaced title and text-only menu items that slide in one by one.
    /// Everything runs on unscaled time because the game is paused (timeScale 0) behind the menu.
    /// </summary>
    public class MenuAmbience : MonoBehaviour
    {
        RectTransform _beam, _beam2, _rule;
        Text _title, _kicker;
        CanvasGroup _group;
        readonly List<RectTransform> _motes = new List<RectTransform>();
        readonly List<Vector3> _moteData = new List<Vector3>(); // x speed, y speed, phase
        readonly List<MenuItemFX> _items = new List<MenuItemFX>();
        float _shownAt;
        RectTransform _column;

        static Sprite s_soft, s_beam;

        public RectTransform Column => _column;

        public static MenuAmbience Build(RectTransform overlay)
        {
            var a = overlay.gameObject.AddComponent<MenuAmbience>();
            a.Create(overlay);
            return a;
        }

        void Create(RectTransform root)
        {
            var bg = root.GetComponent<Image>();
            if (bg != null) bg.color = new Color(0.01f, 0.012f, 0.025f, 0.35f);

            // searchlights (behind everything else)
            _beam = Beam(root, "Searchlight", new Vector2(0.92f, 1.05f), new Color(1f, 0.85f, 0.55f, 0.09f), 2200f);
            _beam2 = Beam(root, "Searchlight2", new Vector2(0.62f, 1.08f), new Color(0.55f, 0.7f, 1f, 0.06f), 2000f);

            // gradient: dark left (text side) to clear right, plus vignette
            var grad = UIKit.MakeImage("Gradient", root, new Color(0.0f, 0.005f, 0.015f, 0.92f), HGrad());
            grad.rectTransform.Stretch();
            grad.raycastTarget = false;
            var vig = UIKit.MakeImage("Vignette", root, new Color(0f, 0f, 0f, 0.85f), Vignette());
            vig.rectTransform.Stretch(); vig.raycastTarget = false;

            // dust
            for (int i = 0; i < 46; i++)
            {
                var m = UIKit.MakeImage("Dust", root, new Color(1f, 0.9f, 0.7f, 0f), Soft).rectTransform;
                float s = Random.Range(3f, 9f);
                m.anchorMin = m.anchorMax = new Vector2(Random.value, Random.value);
                m.sizeDelta = new Vector2(s, s);
                m.GetComponent<Image>().raycastTarget = false;
                _motes.Add(m);
                _moteData.Add(new Vector3(Random.Range(-0.004f, 0.004f), Random.Range(0.003f, 0.012f), Random.value * 6.28f));
            }

            // content column, left third
            _column = UIKit.MakeRect("Column", root);
            _column.anchorMin = new Vector2(0.08f, 0.12f); _column.anchorMax = new Vector2(0.45f, 0.88f);
            _column.offsetMin = _column.offsetMax = Vector2.zero;
            _group = _column.gameObject.AddComponent<CanvasGroup>();
            var v = UIKit.VerticalList(_column, 6f, 0, TextAnchor.MiddleLeft);
            v.childForceExpandWidth = false;

            _kicker = Label("PIXEL FORGE  PRESENTS", 15, UIKit.InkFaint, 26f);
            _title = Label("V A U L T L I G H T", 72, UIKit.Amber, 96f, FontStyle.Bold);
            var glow = _title.gameObject.AddComponent<Shadow>();
            glow.effectColor = new Color(1f, 0.6f, 0.2f, 0.35f); glow.effectDistance = new Vector2(0f, -4f);
            _title.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.7f, 0.3f, 0.18f);

            _rule = UIKit.MakeImage("Rule", _column, UIKit.Amber).rectTransform;
            UIKit.Size(_rule, 0f, 2f);
            Label("One night. Three relics. Stay out of the light.", 19, UIKit.InkDim, 34f, FontStyle.Italic);
            UIKit.Size(UIKit.MakeRect("Gap", _column), 10f, 22f);

            // footer
            var hint = UIKit.MakeLabel("Hint", root, "↑ ↓  navigate     ENTER  select     ESC  back", 14, UIKit.InkFaint, TextAnchor.LowerLeft);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = new Vector2(0f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(48f, 32f); hint.rectTransform.sizeDelta = new Vector2(700f, 24f);
            var ver = UIKit.MakeLabel("Version", root, $"NIGHT {SceneFlow.Night} / {SceneFlow.MaxNights}   ·   v{Application.version}   ·   PIXEL FORGE", 14, UIKit.InkFaint, TextAnchor.LowerRight);
            ver.rectTransform.anchorMin = ver.rectTransform.anchorMax = ver.rectTransform.pivot = new Vector2(1f, 0f);
            ver.rectTransform.anchoredPosition = new Vector2(-48f, 32f); ver.rectTransform.sizeDelta = new Vector2(700f, 24f);
        }

        Text Label(string text, int size, Color c, float h, FontStyle style = FontStyle.Normal)
        {
            var t = UIKit.MakeLabel("Text", _column, text, size, c, TextAnchor.MiddleLeft, style);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Size(t, 700f, h);
            return t;
        }

        /// <summary>Text-only menu entry with an amber accent bar; slides in on show, nudges right when selected.</summary>
        public Button AddItem(string label, UnityAction onClick)
        {
            var rt = UIKit.MakeRect("Item_" + label, _column);
            UIKit.Size(rt, 420f, 44f);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = hit; b.transition = Selectable.Transition.None;
            if (onClick != null) b.onClick.AddListener(onClick);
            var t = UIKit.MakeLabel("Label", rt, label, 26, UIKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.Stretch();
            var bar = UIKit.MakeImage("Accent", rt, UIKit.Amber).rectTransform;
            bar.anchorMin = new Vector2(0f, 0.2f); bar.anchorMax = new Vector2(0f, 0.8f); bar.pivot = new Vector2(0f, 0.5f);
            bar.sizeDelta = new Vector2(0f, 0f); bar.anchoredPosition = Vector2.zero;
            var fx = rt.gameObject.AddComponent<MenuItemFX>();
            fx.Init(t, bar, _items.Count);
            _items.Add(fx);
            return b;
        }

        /// <summary>Small caption under the last item (e.g. difficulty description).</summary>
        public Text AddCaption(int size = 15)
        {
            var t = Label("", size, UIKit.InkFaint, 22f);
            t.text = "";
            return t;
        }

        void OnEnable() { _shownAt = Time.unscaledTime; foreach (var i in _items) i.Restart(_shownAt); }

        void Update()
        {
            float t = Time.unscaledTime, since = t - _shownAt;
            _group.alpha = Mathf.Clamp01(since / 0.6f);
            _rule.GetComponent<LayoutElement>().preferredWidth = Mathf.Lerp(0f, 360f, Ease(Mathf.Clamp01((since - 0.3f) / 0.9f)));
            if (_beam != null) _beam.localEulerAngles = new Vector3(0, 0, 200f + Mathf.Sin(t * 0.23f) * 28f);
            if (_beam2 != null) _beam2.localEulerAngles = new Vector3(0, 0, 165f + Mathf.Sin(t * 0.17f + 1.3f) * 32f);

            // neon flicker: mostly steady, rare double-blink
            float f = Mathf.PerlinNoise(t * 3.1f, 0.37f);
            float blink = (Mathf.Repeat(t, 7.3f) > 7.05f && Mathf.Repeat(t * 9f, 1f) > 0.5f) ? 0.45f : 1f;
            var c = UIKit.Amber; c.a = Mathf.Lerp(0.82f, 1f, f) * blink;
            _title.color = c;
            _kicker.color = new Color(1f, 1f, 1f, 0.3f + 0.15f * Mathf.Sin(t * 1.4f));

            for (int i = 0; i < _motes.Count; i++)
            {
                var m = _motes[i]; var d = _moteData[i];
                Vector2 p = m.anchorMin + new Vector2(d.x + Mathf.Sin(t + d.z) * 0.0006f, d.y) * Time.unscaledDeltaTime * 2f;
                if (p.y > 1.05f) p = new Vector2(Random.value, -0.05f);
                if (p.x < -0.05f) p.x = 1.05f; else if (p.x > 1.05f) p.x = -0.05f;
                m.anchorMin = m.anchorMax = p;
                m.GetComponent<Image>().color = new Color(1f, 0.88f, 0.65f, 0.08f + 0.22f * Mathf.Abs(Mathf.Sin(t * 0.8f + d.z)));
            }
        }

        static float Ease(float x) => 1f - Mathf.Pow(1f - x, 3f);

        static RectTransform Beam(RectTransform root, string name, Vector2 anchor, Color c, float length)
        {
            var img = UIKit.MakeImage(name, root, c, BeamSprite);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(length * 0.42f, length);
            return rt;
        }

        // ---------- procedural sprites ----------
        static Sprite Soft => s_soft != null ? s_soft : (s_soft = Radial("UI_Soft", 32, 0f, 2f));
        static Sprite s_vig, s_h;
        static Sprite Vignette() => s_vig != null ? s_vig : (s_vig = Radial("UI_Vignette", 128, 0.55f, 1.6f, true));

        static Sprite HGrad()
        {
            if (s_h != null) return s_h;
            var tex = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "UI_HGrad" };
            for (int x = 0; x < 256; x++) { float k = x / 255f; tex.SetPixel(x, 0, new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.SmoothStep(0.15f, 0.75f, k)))); }
            tex.Apply();
            return s_h = Sprite.Create(tex, new Rect(0, 0, 256, 1), new Vector2(0.5f, 0.5f));
        }

        static Sprite BeamSprite
        {
            get
            {
                if (s_beam != null) return s_beam;
                const int w = 64, h = 256;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "UI_Beam" };
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (h - 1f), half = Mathf.Lerp(0.04f, 0.5f, v);
                    float u = Mathf.Abs(x / (w - 1f) - 0.5f) / half;
                    float a = Mathf.Clamp01(1f - u); a *= a; a *= Mathf.Lerp(1f, 0.15f, v) * Mathf.SmoothStep(0f, 0.08f, v);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
                tex.Apply();
                return s_beam = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f));
            }
        }

        static Sprite Radial(string name, int size, float inner, float power, bool invert = false)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = invert ? Mathf.Pow(Mathf.Clamp01((d - inner) / (1.42f - inner)), power)
                                 : Mathf.Pow(1f - Mathf.Clamp01(d), power);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_soft = s_beam = s_vig = s_h = null; }
    }

    /// <summary>Hover/selection feel for a menu entry: slide-in on show, accent bar + nudge + amber when selected.</summary>
    public class MenuItemFX : MonoBehaviour, IPointerEnterHandler
    {
        Text _label; RectTransform _bar; int _index; float _start; float _sel;

        public void Init(Text label, RectTransform bar, int index) { _label = label; _bar = bar; _index = index; }
        public void Restart(float t) => _start = t;

        public void OnPointerEnter(PointerEventData e)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        void Update()
        {
            float since = Time.unscaledTime - _start - 0.45f - _index * 0.07f;
            float intro = Mathf.Clamp01(since / 0.4f);
            intro = 1f - Mathf.Pow(1f - intro, 3f);
            bool selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            _sel = Mathf.MoveTowards(_sel, selected ? 1f : 0f, Time.unscaledDeltaTime * 8f);

            _label.rectTransform.offsetMin = new Vector2(Mathf.Lerp(-40f, 0f, intro) + 22f * _sel, 0f);
            _label.rectTransform.offsetMax = new Vector2(0f, 0f);
            var c = Color.Lerp(UIKit.InkDim, UIKit.Amber, _sel); c.a = intro;
            _label.color = c;
            _label.fontSize = Mathf.RoundToInt(Mathf.Lerp(26f, 28f, _sel));
            _bar.sizeDelta = new Vector2(4f * _sel, 0f);
        }
    }
}
