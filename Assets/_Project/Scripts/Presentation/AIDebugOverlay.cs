// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Vaultlight.AI;

namespace Vaultlight.Presentation
{
    /// <summary>
    /// F2: "see what the AI thinks" overlay for play-tests and the presentation.
    /// Per guard: current NavMesh path, dotted line to the last known player position, memory hotspots
    /// (ring size = strength) and a label with state, meter, last utility decision with its scores and
    /// recent false alarms. Top-right: the DDA value.
    /// </summary>
    public class AIDebugOverlay : MonoBehaviour
    {
        [SerializeField] bool _visible;

        class View
        {
            public LineRenderer path, lastSeen;
            public LineRenderer[] spots;
            public TextMesh label;
        }

        readonly Dictionary<GuardBrain, View> _views = new Dictionary<GuardBrain, View>();
        Material _mat;
        Font _font;
        GUIStyle _style;

        void Awake()
        {
            _mat = new Material(Shader.Find("Sprites/Default"));
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame) _visible = !_visible;

            foreach (var g in AlertManager.Guards)
            {
                if (g == null) continue;
                if (!_views.TryGetValue(g, out var v)) _views[g] = v = Create(g);
                SetActive(v, _visible);
                if (_visible) Draw(g, v);
            }
        }

        View Create(GuardBrain g)
        {
            var root = new GameObject($"AIDebug_{g.GuardName}").transform;
            root.SetParent(transform, false);
            var v = new View
            {
                path = Line(root, "Path", 0.06f),
                lastSeen = Line(root, "LastSeen", 0.04f),
                spots = new LineRenderer[6]
            };
            for (int i = 0; i < v.spots.Length; i++) { v.spots[i] = Line(root, "Hotspot", 0.05f); v.spots[i].loop = true; v.spots[i].positionCount = 24; }
            var lg = new GameObject("Label");
            lg.transform.SetParent(root, false);
            v.label = lg.AddComponent<TextMesh>();
            v.label.font = _font;
            lg.GetComponent<MeshRenderer>().sharedMaterial = _font.material;
            v.label.fontSize = 48; v.label.characterSize = 0.05f;
            v.label.anchor = TextAnchor.LowerCenter; v.label.alignment = TextAlignment.Center;
            return v;
        }

        LineRenderer Line(Transform parent, string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = _mat;
            lr.widthMultiplier = width;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        static void SetActive(View v, bool on)
        {
            var root = v.path.transform.parent.gameObject;
            if (root.activeSelf != on) root.SetActive(on);
        }

        void Draw(GuardBrain g, View v)
        {
            // Path
            var corners = g.Agent != null && g.Agent.hasPath ? g.Agent.path.corners : null;
            if (corners != null && corners.Length > 1)
            {
                v.path.positionCount = corners.Length;
                for (int i = 0; i < corners.Length; i++) v.path.SetPosition(i, corners[i] + Vector3.up * 0.08f);
                v.path.startColor = v.path.endColor = new Color(0.4f, 1f, 0.6f, 0.9f);
            }
            else v.path.positionCount = 0;

            // Last known position
            var p = g.Perception;
            if (p != null && p.TimeSinceSeen < 20f)
            {
                v.lastSeen.positionCount = 2;
                v.lastSeen.SetPosition(0, g.transform.position + Vector3.up * 0.1f);
                v.lastSeen.SetPosition(1, p.LastSeenPosition + Vector3.up * 0.1f);
                v.lastSeen.startColor = v.lastSeen.endColor = new Color(1f, 0.3f, 0.3f, 0.9f);
            }
            else v.lastSeen.positionCount = 0;

            // Memory hotspots
            var spots = g.Memory.Hotspots;
            for (int i = 0; i < v.spots.Length; i++)
            {
                var lr = v.spots[i];
                if (i >= spots.Count) { lr.gameObject.SetActive(false); continue; }
                lr.gameObject.SetActive(true);
                float r = 0.4f + spots[i].strength * 1.6f;
                for (int s = 0; s < 24; s++)
                {
                    float a = s * Mathf.PI * 2f / 24f;
                    lr.SetPosition(s, spots[i].position + new Vector3(Mathf.Cos(a) * r, 0.1f, Mathf.Sin(a) * r));
                }
                lr.startColor = lr.endColor = new Color(1f, 0.55f, 1f, 0.35f + spots[i].strength * 0.6f);
            }

            // Label
            var cam = Camera.main;
            v.label.transform.position = g.transform.position + Vector3.up * 3.3f;
            if (cam != null) v.label.transform.rotation = cam.transform.rotation;
            string decision = Time.time - g.LastNoiseDecisionTime < 6f ? $"\n{g.LastNoiseDecision}" : "";
            int fa = g.Memory.RecentFalseAlarms(Time.time);
            v.label.text = $"{g.GuardName} · {g.StateId} · {g.Meter:0.00}{decision}\nmemory {spots.Count}  false alarms {fa}";
            v.label.color = new Color(1f, 1f, 1f, 0.9f);
        }

        void OnGUI()
        {
            if (!_visible) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, alignment = TextAnchor.UpperRight };
            GUI.Label(new Rect(Screen.width - 420, 16, 400, 60),
                $"<b>AI DEBUG (F2)</b>\nDifficulty (DDA) {AdaptiveDifficulty.Scale:0.00}   Heat {AlertDirector.Level}", _style);
        }
    }
}
