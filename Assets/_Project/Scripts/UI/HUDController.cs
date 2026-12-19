// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using UnityEngine;
using UnityEngine.UI;
using Vaultlight.AI;
using Vaultlight.Presentation;

namespace Vaultlight.UI
{
    /// <summary>
    /// N1 · In-game HUD (GDD §9 wireframe): relics top-left, dawn timer + museum heat bar top-centre,
    /// coins/EMP and catches-left top-right, "hidden" eye tag bottom-centre. Numbers live at the edges,
    /// guard state lives in the world (GuardWidgets). Reads <see cref="RunInfo.Current"/> and AlertDirector only.
    /// Built for 1920×1080 and scaled by the CanvasScaler.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [SerializeField] float _dawnWarning = 120f;
        [SerializeField] float _controlsHintSeconds = 25f;

        static readonly string[] HeatNames = { "CALM", "WARY", "ALARMED", "LOCKDOWN" };

        RectTransform _root;
        Text _relicsText, _objective, _timer, _heatLabel, _gadgets, _catchesText, _eye, _hint;
        Image[] _relicPips = new Image[0];
        Image[] _heatSegs;
        Image _cooldownFill, _eyeBg, _catchPanel;
        RectTransform _cooldownRow, _timerChip, _heatPanel;
        Image[] _catchPips = new Image[0];
        StealthFeedback _stealth;

        int _lastRelics = -1, _lastTotal = -1, _lastCoins = int.MinValue, _lastEmps = int.MinValue, _lastCatches = -1, _lastMax = -1, _lastSecond = -1;
        AlertLevel _lastHeat = (AlertLevel)(-1);
        bool _lastHidden;
        float _heatPop = -9f, _relicPop = -9f, _catchPop = -9f, _shownAt;

        public bool Visible { get => _root.gameObject.activeSelf; set => _root.gameObject.SetActive(value); }

        void OnEnable() => Instance = this;
        void OnDisable() { if (Instance == this) Instance = null; }

        public void Build(RectTransform parent)
        {
            _root = UIKit.MakeRect("HUD", parent).Stretch();
            BuildRelics();
            BuildTimerAndHeat();
            BuildGadgets();
            BuildEye();
            _hint = UIKit.MakeLabel("ControlsHint", _root,
                "WASD move · Ctrl sneak · Shift run · Click coin · H hide · E EMP · F fuse box · Q/Tab rotate · Esc pause",
                16, UIKit.InkFaint, TextAnchor.LowerLeft);
            _hint.rectTransform.Place(new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(1200f, 24f));
            _shownAt = Time.time;
        }

        // ------------------------------------------------------------------ build

        void BuildRelics()
        {
            var panel = UIKit.MakePanel("Relics", _root).rectTransform.Place(new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(330f, 92f));
            _relicsText = UIKit.MakeLabel("Count", panel, "RELICS 0/3", 26, UIKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            _relicsText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(200f, 34f));
            _objective = UIKit.MakeLabel("Objective", panel, "Steal a relic", 17, UIKit.InkDim, TextAnchor.MiddleLeft);
            _objective.rectTransform.Place(new Vector2(0f, 0f), new Vector2(18f, 12f), new Vector2(300f, 26f));
        }

        void RebuildRelicPips(int total)
        {
            foreach (var p in _relicPips) if (p != null) Destroy(p.gameObject);
            var parent = _relicsText.rectTransform.parent;
            _relicPips = new Image[total];
            for (int i = 0; i < total; i++)
            {
                var pip = UIKit.MakeImage("Pip" + i, parent, UIKit.InkFaint, UIKit.Rounded, true);
                pip.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-24f - (total - 1 - i) * 30f, -20f), new Vector2(17f, 17f));
                pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                _relicPips[i] = pip;
            }
        }

        void BuildTimerAndHeat()
        {
            _timerChip = UIKit.MakePanel("Timer", _root).rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(250f, 54f));
            _timer = UIKit.MakeLabel("Text", _timerChip, "TIME 00:00", 28, UIKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            _timer.rectTransform.Stretch();

            _heatPanel = UIKit.MakePanel("Heat", _root).rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(340f, 58f));
            _heatLabel = UIKit.MakeLabel("Label", _heatPanel, "MUSEUM · CALM", 16, UIKit.Heat[0], TextAnchor.MiddleCenter, FontStyle.Bold);
            _heatLabel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(320f, 22f));
            _heatSegs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var seg = UIKit.MakeImage("Seg" + i, _heatPanel, UIKit.InkFaint, UIKit.Rounded, true);
                seg.rectTransform.Place(new Vector2(0f, 0f), new Vector2(14f + i * 80f, 16f), new Vector2(72f, 8f));
                _heatSegs[i] = seg;
            }
            _cooldownRow = UIKit.MakeRect("Cooldown", _heatPanel).Place(new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(312f, 3f));
            UIKit.MakeImage("Bg", _cooldownRow, new Color(1f, 1f, 1f, 0.1f)).rectTransform.Stretch();
            _cooldownFill = UIKit.MakeImage("Fill", _cooldownRow, UIKit.Moon);
            _cooldownFill.rectTransform.Stretch();
            _cooldownFill.type = Image.Type.Filled;
            _cooldownFill.fillMethod = Image.FillMethod.Horizontal;
            _cooldownFill.sprite = UIKit.Rounded; // Filled needs a sprite to show
        }

        void BuildGadgets()
        {
            var panel = UIKit.MakePanel("Gadgets", _root).rectTransform.Place(new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(260f, 54f));
            _gadgets = UIKit.MakeLabel("Text", panel, "", 24, UIKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            _gadgets.rectTransform.Stretch();

            _catchPanel = UIKit.MakePanel("Catches", _root, new Color(0.02f, 0.03f, 0.06f, 0.6f));
            _catchPanel.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-24f, -86f), new Vector2(260f, 40f));
            _catchesText = UIKit.MakeLabel("Text", _catchPanel.transform, "CATCHES LEFT", 15, UIKit.InkDim, TextAnchor.MiddleLeft);
            _catchesText.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(150f, 30f));
        }

        void RebuildCatchPips(int max)
        {
            foreach (var p in _catchPips) if (p != null) Destroy(p.gameObject);
            _catchPips = new Image[max];
            for (int i = 0; i < max; i++)
            {
                var pip = UIKit.MakeImage("Pip" + i, _catchPanel.transform, UIKit.Ink, UIKit.Disc);
                pip.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-14f - (max - 1 - i) * 26f, 0f), new Vector2(18f, 18f));
                _catchPips[i] = pip;
            }
        }

        void BuildEye()
        {
            _eyeBg = UIKit.MakePanel("Eye", _root);
            _eyeBg.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(200f, 44f));
            _eye = UIKit.MakeLabel("Text", _eyeBg.transform, "VISIBLE", 20, UIKit.Amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            _eye.rectTransform.Stretch();
        }

        // ------------------------------------------------------------------ update

        void Start() => _stealth = FindAnyObjectByType<StealthFeedback>();

        void Update()
        {
            if (_root == null) return;
            var info = RunInfo.Current;
            if (info != null) UpdateRun(info);
            UpdateHeat();
            UpdateEye();
            float hintAge = Time.time - _shownAt;
            var hc = UIKit.InkFaint; hc.a *= Mathf.Clamp01((_controlsHintSeconds - hintAge) / 2f);
            _hint.color = hc;
        }

        void UpdateRun(IRunInfo info)
        {
            float now = Time.unscaledTime;

            if (info.RelicsTotal != _lastTotal) { _lastTotal = info.RelicsTotal; RebuildRelicPips(Mathf.Clamp(info.RelicsTotal, 0, 6)); _lastRelics = -1; }
            if (info.RelicsCollected != _lastRelics)
            {
                if (_lastRelics >= 0 && info.RelicsCollected > _lastRelics) _relicPop = now;
                _lastRelics = info.RelicsCollected;
                _relicsText.text = $"RELICS {info.RelicsCollected}/{info.RelicsTotal}";
                _objective.text = info.RelicsCollected == 0 ? "Steal a relic. Stay in the shadows."
                                : info.RelicsCollected < info.RelicsTotal ? "More relics, or escape via the loading dock"
                                : "Escape via the loading dock!";
                for (int i = 0; i < _relicPips.Length; i++) _relicPips[i].color = i < info.RelicsCollected ? UIKit.Amber : UIKit.InkFaint;
            }
            _relicsText.rectTransform.localScale = Vector3.one * UIKit.Pop(now - _relicPop);

            // Timer: dawn countdown (GDD §4) or elapsed time.
            bool dawn = info.TimeLeft >= 0f;
            float shown = dawn ? info.TimeLeft : info.Elapsed;
            int sec = Mathf.CeilToInt(shown);
            if (sec != _lastSecond)
            {
                _lastSecond = sec;
                _timer.text = (dawn ? "DAWN " : "TIME ") + ScoreRules.Clock(shown);
            }
            Color tc = UIKit.Ink;
            if (dawn && info.TimeLeft <= _dawnWarning)
            {
                tc = info.TimeLeft <= 30f ? Color.Lerp(UIKit.Danger, UIKit.Ink, 0.5f + 0.5f * Mathf.Sin(now * 8f)) : UIKit.Amber;
            }
            _timer.color = tc;

            if (info.Coins != _lastCoins || info.Emps != _lastEmps)
            {
                _lastCoins = info.Coins; _lastEmps = info.Emps;
                string s = "";
                if (info.Coins >= 0) s += $"COINS {info.Coins}";
                if (info.Emps >= 0) s += (s.Length > 0 ? "    " : "") + $"EMP {info.Emps}";
                _gadgets.text = s;
                _gadgets.transform.parent.gameObject.SetActive(s.Length > 0);
            }

            if (info.MaxCatches != _lastMax) { _lastMax = info.MaxCatches; RebuildCatchPips(Mathf.Clamp(info.MaxCatches, 0, 6)); _lastCatches = -1; }
            if (info.Catches != _lastCatches)
            {
                if (_lastCatches >= 0 && info.Catches > _lastCatches) _catchPop = now;
                _lastCatches = info.Catches;
                if (info.MaxCatches > 0)
                {
                    int left = Mathf.Max(0, info.MaxCatches - info.Catches);
                    _catchesText.text = "CATCHES LEFT";
                    for (int i = 0; i < _catchPips.Length; i++) _catchPips[i].color = i < left ? UIKit.Ink : new Color(1f, 1f, 1f, 0.15f);
                }
                else _catchesText.text = $"CAUGHT  <b>{info.Catches}</b>     ALERTS  <b>{info.Alerts}</b>";
            }
            else if (info.MaxCatches <= 0) _catchesText.text = $"CAUGHT  <b>{info.Catches}</b>     ALERTS  <b>{info.Alerts}</b>";
            float cp = now - _catchPop;
            _catchPanel.color = cp < 0.6f ? Color.Lerp(UIKit.Danger, new Color(0.02f, 0.03f, 0.06f, 0.6f), cp / 0.6f) : new Color(0.02f, 0.03f, 0.06f, 0.6f);
        }

        void UpdateHeat()
        {
            bool hasDirector = AlertDirector.Instance != null;
            _heatPanel.gameObject.SetActive(hasDirector);
            if (!hasDirector) return;
            var lvl = AlertDirector.Level;
            int h = (int)lvl;
            if (lvl != _lastHeat)
            {
                if ((int)_lastHeat >= 0 && lvl > _lastHeat) _heatPop = Time.unscaledTime;
                _lastHeat = lvl;
                _heatLabel.text = "MUSEUM · " + HeatNames[h];
                _heatLabel.color = UIKit.Heat[h];
                for (int i = 0; i < 4; i++) _heatSegs[i].color = i <= h ? UIKit.Heat[h] : new Color(1f, 1f, 1f, 0.12f);
            }
            float pop = UIKit.Pop(Time.unscaledTime - _heatPop, 0.45f, 0.18f);
            _heatPanel.localScale = new Vector3(pop, pop, 1f);
            bool cooling = h > 0;
            _cooldownRow.gameObject.SetActive(cooling);
            if (cooling) _cooldownFill.fillAmount = AlertDirector.Instance.CooldownProgress;
        }

        void UpdateEye()
        {
            bool hidden;
            if (_stealth != null) hidden = _stealth.IsHidden;
            else
            {
                var t = GuardTarget.Current;
                hidden = t != null && (t.IsHidden || t.LightValue < 0.3f);
            }
            if (hidden == _lastHidden && _eye.text.Length > 0) return;
            _lastHidden = hidden;
            _eye.text = hidden ? "◐  IN SHADOW" : "●  IN LIGHT"; // playtest: light vs dark was hard to read
            _eye.color = hidden ? UIKit.Moon : UIKit.Danger;
        }
    }
}
