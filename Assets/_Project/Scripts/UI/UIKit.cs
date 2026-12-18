// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Vaultlight.UI
{
    /// <summary>
    /// Builds the uGUI hierarchy in code (same approach as the scene builder): no prefabs to merge,
    /// no TextMeshPro resources to import. One palette for every screen (GDD §9: same chip style everywhere).
    /// </summary>
    public static class UIKit
    {
        // ---------- palette (final design §9: amber lamps, cold moonlight, red only for danger) ----------
        public static readonly Color Panel = new Color(0.02f, 0.03f, 0.06f, 0.78f);
        public static readonly Color PanelSolid = new Color(0.02f, 0.03f, 0.06f, 0.94f);
        public static readonly Color Ink = new Color(0.94f, 0.92f, 0.86f);
        public static readonly Color InkDim = new Color(0.72f, 0.75f, 0.82f);
        public static readonly Color InkFaint = new Color(1f, 1f, 1f, 0.45f);
        public static readonly Color Amber = new Color(1f, 0.82f, 0.42f);
        public static readonly Color Moon = new Color(0.5f, 0.68f, 1f);
        public static readonly Color Danger = new Color(1f, 0.25f, 0.22f);
        public static readonly Color[] Heat =
        {
            new Color(0.45f, 0.75f, 1f), new Color(1f, 0.85f, 0.3f), new Color(1f, 0.5f, 0.15f), new Color(1f, 0.18f, 0.16f),
        };

        public const int UILayer = 5;

        static Font s_font;
        static Sprite s_rounded, s_disc, s_ring;

        public static Font Font => s_font != null ? s_font : (s_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        /// <summary>Rounded rectangle, 9-sliced.</summary>
        public static Sprite Rounded => s_rounded != null ? s_rounded : (s_rounded = MakeRounded());
        public static Sprite Disc => s_disc != null ? s_disc : (s_disc = MakeCircle("UI_Disc", 0f));
        /// <summary>Thick ring for radial meters (use Image.Type.Filled).</summary>
        public static Sprite Ring => s_ring != null ? s_ring : (s_ring = MakeCircle("UI_Ring", 0.72f));

        // ---------- hierarchy ----------

        public static RectTransform MakeRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = UILayer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Anchor and pivot at the same corner/edge, then offset inwards by pos.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image MakeImage(string name, Transform parent, Color color, Sprite sprite = null, bool sliced = false)
        {
            var rt = MakeRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced && sprite != null) img.type = Image.Type.Sliced;
            return img;
        }

        public static Image MakePanel(string name, Transform parent, Color? color = null) =>
            MakeImage(name, parent, color ?? Panel, Rounded, true);

        public static Text MakeLabel(string name, Transform parent, string text, int size, Color color,
                                     TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, bool shadow = false)
        {
            var rt = MakeRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.8f);
                s.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return t;
        }

        public static VerticalLayoutGroup VerticalList(RectTransform rt, float spacing, int padding, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            return v;
        }

        public static LayoutElement Size(Component c, float width, float height)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0f) le.preferredWidth = width;
            if (height >= 0f) le.preferredHeight = height;
            return le;
        }

        static ColorBlock Colors()
        {
            var cb = ColorBlock.defaultColorBlock;
            cb.normalColor = new Color(0.13f, 0.15f, 0.21f, 0.95f);
            cb.highlightedColor = new Color(0.36f, 0.29f, 0.15f, 1f);
            cb.selectedColor = new Color(0.36f, 0.29f, 0.15f, 1f);
            cb.pressedColor = new Color(0.75f, 0.6f, 0.3f, 1f);
            cb.disabledColor = new Color(0.1f, 0.1f, 0.12f, 0.5f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            return cb;
        }

        public static Button MakeButton(Transform parent, string label, UnityAction onClick, float width = 380f, float height = 58f)
        {
            var rt = MakeRect("Btn_" + label, parent);
            rt.sizeDelta = new Vector2(width, height);
            Size(rt, width, height);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.colors = Colors();
            if (onClick != null) b.onClick.AddListener(onClick);
            var t = MakeLabel("Label", rt, label, 24, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Stretch();
            return b;
        }

        public static Text ButtonLabel(Button b) => b.GetComponentInChildren<Text>();

        public static Slider MakeSlider(Transform parent, string label, float value, UnityAction<float> onChange)
        {
            var row = MakeRect("Row_" + label, parent);
            Size(row, 560f, 52f);
            var lbl = MakeLabel("Label", row, label, 22, Ink);
            lbl.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(200f, 40f));

            var area = MakeRect("Slider", row).Place(new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(330f, 30f));
            var bg = area.gameObject.AddComponent<Image>();
            bg.sprite = Rounded; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 1f, 1f, 0.12f);

            var fillArea = MakeRect("Fill Area", area).Stretch();
            fillArea.offsetMin = new Vector2(6f, 7f); fillArea.offsetMax = new Vector2(-6f, -7f);
            var fill = MakeImage("Fill", fillArea, Amber, Rounded, true);
            var fillRt = fill.rectTransform;
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0f, 1f); fillRt.sizeDelta = Vector2.zero;

            var handleArea = MakeRect("Handle Slide Area", area).Stretch();
            handleArea.offsetMin = new Vector2(12f, 0f); handleArea.offsetMax = new Vector2(-12f, 0f);
            var handle = MakeImage("Handle", handleArea, Ink, Disc);
            handle.raycastTarget = true;
            var hRt = handle.rectTransform;
            hRt.anchorMin = Vector2.zero; hRt.anchorMax = new Vector2(0f, 1f); hRt.sizeDelta = new Vector2(28f, 4f);

            var s = area.gameObject.AddComponent<Slider>();
            s.fillRect = fillRt;
            s.handleRect = hRt;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f; s.maxValue = 1f;
            s.SetValueWithoutNotify(value);
            s.colors = Colors();
            var cb = s.colors; cb.normalColor = Ink; cb.highlightedColor = Amber; cb.selectedColor = Amber; s.colors = cb;
            if (onChange != null) s.onValueChanged.AddListener(onChange);
            return s;
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        /// <summary>Little scale "pop" curve: 1 → peak → 1 over <paramref name="duration"/> seconds.</summary>
        public static float Pop(float sinceStart, float duration = 0.35f, float peak = 0.35f)
        {
            if (sinceStart < 0f || sinceStart > duration) return 1f;
            float k = sinceStart / duration;
            return 1f + peak * Mathf.Sin(k * Mathf.PI) * (1f - k);
        }

        // ---------- procedural sprites ----------

        static Sprite MakeRounded()
        {
            const int size = 32, radius = 10;
            var tex = NewTex("UI_Rounded", size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                                 new Vector4(radius, radius, radius, radius));
        }

        static Sprite MakeCircle(string name, float inner)
        {
            const int size = 128;
            var tex = NewTex(name, size);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01((1f - d) * r);
                    if (inner > 0f) a *= Mathf.Clamp01((d - inner) * r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Texture2D NewTex(string name, int size) =>
            new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_rounded = null; s_disc = null; s_ring = null; }
    }
}
