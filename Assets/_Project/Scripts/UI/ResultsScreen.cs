// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Vaultlight.UI
{
    /// <summary>
    /// N6 · Rank screen (GDD §9 Results, final design §7): opens by itself when <see cref="IRunInfo.Phase"/>
    /// leaves Playing. Shows rank S/A/B/C, the score breakdown line by line, time, relics, alerts and the
    /// relic seed (so a night can be replayed or shared), then Retry / Main menu.
    /// </summary>
    public class ResultsScreen : MonoBehaviour
    {
        public static bool IsShowing { get; private set; }

        [SerializeField] float _lineInterval = 0.12f;

        RectTransform _root, _list;
        GameObject _overlay;
        Text _title, _subtitle, _rank, _total, _stats;
        Button _retry, _next;
        float _shownAt;
        int _lineCount;

        public void Build(RectTransform parent)
        {
            _root = UIKit.MakeRect("Results", parent).Stretch();
            var overlay = UIKit.MakeImage("Overlay", _root, new Color(0.01f, 0.015f, 0.03f, 0.7f));
            overlay.raycastTarget = true;
            overlay.rectTransform.Stretch();
            _overlay = overlay.gameObject;

            var col = UIKit.MakePanel("Panel", overlay.transform, UIKit.PanelSolid).rectTransform;
            col.anchorMin = col.anchorMax = col.pivot = new Vector2(0.5f, 0.5f);
            UIKit.VerticalList(col, 8f, 36);
            var fit = col.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _title = UIKit.MakeLabel("Title", col, "ESCAPED", 54, UIKit.Amber, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Size(_title, 620f, 70f);
            _subtitle = UIKit.MakeLabel("Subtitle", col, "", 18, UIKit.InkDim, TextAnchor.MiddleCenter);
            UIKit.Size(_subtitle, 620f, 26f);
            _rank = UIKit.MakeLabel("Rank", col, "S", 120, UIKit.Amber, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Size(_rank, 620f, 140f);

            _list = UIKit.MakeRect("Breakdown", col);
            UIKit.VerticalList(_list, 2f, 0);
            UIKit.Size(_list, 620f, -1f);

            _total = UIKit.MakeLabel("Total", col, "", 30, UIKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Size(_total, 620f, 46f);
            _stats = UIKit.MakeLabel("Stats", col, "", 16, UIKit.InkFaint, TextAnchor.MiddleCenter);
            UIKit.Size(_stats, 620f, 26f);

            var buttons = UIKit.MakeRect("Buttons", col);
            var h = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 16f; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            UIKit.Size(buttons, 620f, 66f);
            _next = UIKit.MakeButton(buttons, "Next Night", SceneFlow.NextNight, 200f);
            _retry = UIKit.MakeButton(buttons, "Retry", () => SceneFlow.Restart(false), 200f);
            UIKit.MakeButton(buttons, "Main Menu", () => SceneFlow.Restart(true), 200f);

            _root.gameObject.SetActive(false);
        }

        void OnDisable() => IsShowing = false;

        void Update()
        {
            if (_root == null) return;
            var info = RunInfo.Current;
            if (!IsShowing)
            {
                if (info != null && info.Phase != RunPhase.Playing) Show(info);
                return;
            }
            Animate();
        }

        void Show(IRunInfo info)
        {
            IsShowing = true;
            _root.gameObject.SetActive(true);
            _shownAt = Time.unscaledTime;
            Time.timeScale = 0f;
            if (HUDController.Instance != null) HUDController.Instance.Visible = false;

            bool escaped = info.Phase == RunPhase.Escaped;
            int night = SceneFlow.Night;
            bool more = escaped && night < SceneFlow.MaxNights;
            _next.gameObject.SetActive(more);
            _title.text = !escaped ? "THE NIGHT IS OVER" : more ? $"NIGHT {night} CLEARED" : "THE HEIST IS COMPLETE";
            _title.color = escaped ? UIKit.Amber : UIKit.Danger;
            _subtitle.text = escaped
                ? $"{info.RelicsCollected} of {info.RelicsTotal} relics reached the press before dawn."
                : info.TimeLeft == 0f ? "Dawn broke before you reached the loading dock." : "The guards caught you one time too many.";

            string rank = info.Rank;
            _rank.text = rank;
            _rank.color = rank == "S" ? UIKit.Amber : rank == "A" ? new Color(0.85f, 0.9f, 1f) : rank == "B" ? UIKit.Moon : UIKit.InkDim;

            for (int i = _list.childCount - 1; i >= 0; i--) Destroy(_list.GetChild(i).gameObject);
            var lines = info.ScoreBreakdown;
            _lineCount = lines != null ? lines.Count : 0;
            for (int i = 0; i < _lineCount; i++) AddLine(lines[i]);

            _total.text = $"SCORE  {info.Score}";
            string seed = info.Seed != 0 ? $"   ·   Seed {info.Seed}" : "";
            _stats.text = $"Time {ScoreRules.Clock(info.Elapsed)}   ·   Relics {info.RelicsCollected}/{info.RelicsTotal}   ·   Alerts {info.Alerts}   ·   Caught {info.Catches}{seed}";

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject((more ? _next : _retry).gameObject);
        }

        void AddLine(ScoreLine l)
        {
            var row = UIKit.MakeRect("Line", _list);
            UIKit.Size(row, 560f, 30f);
            var group = row.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var a = UIKit.MakeLabel("Label", row, l.Label, 20, UIKit.Ink);
            a.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(230f, 28f));
            var d = UIKit.MakeLabel("Detail", row, l.Detail, 18, UIKit.InkDim);
            d.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(230f, 0f), new Vector2(200f, 28f));
            var p = UIKit.MakeLabel("Points", row, l.Points > 0 ? "+" + l.Points : l.Points.ToString(), 20,
                l.Points > 0 ? UIKit.Amber : l.Points < 0 ? UIKit.Danger : UIKit.InkFaint, TextAnchor.MiddleRight, FontStyle.Bold);
            p.rectTransform.Place(new Vector2(1f, 0.5f), Vector2.zero, new Vector2(120f, 28f));
        }

        void Animate()
        {
            // Lines appear one by one, then the total and the rank "stamp".
            float t = Time.unscaledTime - _shownAt;
            for (int i = 0; i < _list.childCount; i++)
            {
                var g = _list.GetChild(i).GetComponent<CanvasGroup>();
                if (g != null) g.alpha = Mathf.Clamp01((t - 0.25f - i * _lineInterval) / 0.15f);
            }
            float after = 0.25f + _lineCount * _lineInterval;
            _total.color = new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, Mathf.Clamp01((t - after) / 0.2f));
            float rt = t - after - 0.2f;
            var rc = _rank.color; rc.a = Mathf.Clamp01(rt / 0.1f); _rank.color = rc;
            float s = rt < 0f ? 1.6f : Mathf.Lerp(1.6f, 1f, Mathf.Clamp01(rt / 0.18f)) * UIKit.Pop(rt - 0.18f, 0.3f, 0.12f);
            _rank.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }
}
