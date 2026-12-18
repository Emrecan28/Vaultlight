// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI
{
    /// <summary>
    /// Readable guards (USP #2): "?" / "!" icon and a meter arc above the head, billboarded to the camera.
    /// No package dependency (TextMesh + LineRenderer), so it works before the final UI exists.
    /// Nebil can replace it with the final HUD widget; it only reads GuardBrain.StateId and Meter.
    /// </summary>
    [RequireComponent(typeof(GuardBrain))]
    public class GuardStateIndicator : MonoBehaviour
    {
        [SerializeField] float _height = 2.4f;
        [SerializeField] float _radius = 0.35f;
        [SerializeField, Range(8, 64)] int _segments = 32;
        [SerializeField] Color _calm = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] Color _suspicious = new Color(1f, 0.8f, 0.15f);
        [SerializeField] Color _chase = new Color(1f, 0.2f, 0.2f);

        GuardBrain _brain;
        Transform _root;
        TextMesh _icon;
        LineRenderer _arc;
        Camera _cam;

        void Awake()
        {
            _brain = GetComponent<GuardBrain>();
            _root = new GameObject("StateIndicator").transform;
            _root.SetParent(transform, false);

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(_root, false);
            _icon = iconGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _icon.font = font;
            iconGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            _icon.fontSize = 96;
            _icon.characterSize = 0.06f;
            _icon.anchor = TextAnchor.MiddleCenter;
            _icon.alignment = TextAlignment.Center;
            _icon.fontStyle = FontStyle.Bold;

            var arcGo = new GameObject("MeterArc");
            arcGo.transform.SetParent(_root, false);
            _arc = arcGo.AddComponent<LineRenderer>();
            _arc.useWorldSpace = false;
            _arc.widthMultiplier = 0.06f;
            _arc.numCapVertices = 2;
            _arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _arc.receiveShadows = false;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null) _arc.sharedMaterial = new Material(shader);
        }

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            _root.position = transform.position + Vector3.up * _height;
            if (_cam != null) _root.rotation = _cam.transform.rotation;

            var state = _brain.StateId;
            Color c;
            string icon;
            switch (state)
            {
                case GuardStateId.Chase: icon = "!"; c = _chase; break;
                case GuardStateId.Suspicious:
                case GuardStateId.Investigate:
                case GuardStateId.Search: icon = "?"; c = _suspicious; break;
                default: icon = ""; c = _calm; break;
            }
            _icon.text = icon;
            _icon.color = c;

            float meter = state == GuardStateId.Chase ? 1f : _brain.Meter;
            DrawArc(meter, Color.Lerp(_suspicious, _chase, meter));
        }

        void DrawArc(float fill, Color color)
        {
            if (fill <= 0.001f) { _arc.positionCount = 0; return; }
            int n = Mathf.Max(2, Mathf.CeilToInt(_segments * fill) + 1);
            _arc.positionCount = n;
            float total = Mathf.PI * fill; // half circle above the icon = full meter
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI - total * i / (n - 1);
                _arc.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.9f - 0.1f, 0f) * _radius);
            }
            _arc.startColor = _arc.endColor = color;
        }
    }
}
