// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Presentation
{
    /// <summary>
    /// Floor-projected vision cone (Shadow Tactics "viewcone"): shows exactly what a guard can see,
    /// clipped by walls. Two zones: the near zone (fast detection) is brighter. Colour follows the
    /// guard state: calm white/blue, suspicious amber, chase red. Fill shows the suspicion meter.
    /// </summary>
    [RequireComponent(typeof(GuardBrain))]
    public class VisionConeRenderer : MonoBehaviour
    {
        [SerializeField, Range(12, 80)] int _rays = 48;
        [SerializeField] float _height = 0.04f;
        [SerializeField] float _alpha = 0.3f;
        [SerializeField] Color _calm = new Color(0.55f, 0.8f, 1f);
        [SerializeField] Color _suspicious = new Color(1f, 0.72f, 0.15f);
        [SerializeField] Color _chase = new Color(1f, 0.18f, 0.15f);

        GuardBrain _brain;
        Mesh _mesh;
        Vector3[] _verts;
        Color[] _cols;
        int[] _tris;
        Transform _root;

        void Awake()
        {
            _brain = GetComponent<GuardBrain>();
            _root = new GameObject("VisionCone").transform;
            _root.SetParent(null, false); // world space mesh, not rotated with the guard
            var mf = _root.gameObject.AddComponent<MeshFilter>();
            var mr = _root.gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var shader = Shader.Find("Sprites/Default");
            mr.sharedMaterial = new Material(shader) { renderQueue = 3001 };
            _mesh = new Mesh { name = "VisionCone" };
            _mesh.MarkDynamic();
            mf.sharedMesh = _mesh;

            // vertices: centre + near ring + far ring
            int n = _rays + 1;
            _verts = new Vector3[1 + n * 2];
            _cols = new Color[_verts.Length];
            _tris = new int[(_rays * 3) + (_rays * 6)];
            int t = 0;
            for (int i = 0; i < _rays; i++)
            {
                int a = 1 + i, b = 1 + i + 1;            // near ring
                int c = 1 + n + i, d = 1 + n + i + 1;    // far ring
                _tris[t++] = 0; _tris[t++] = a; _tris[t++] = b;
                _tris[t++] = a; _tris[t++] = c; _tris[t++] = d;
                _tris[t++] = a; _tris[t++] = d; _tris[t++] = b;
            }
        }

        void OnDestroy() { if (_root != null) Destroy(_root.gameObject); }
        void OnDisable() { if (_root != null) _root.gameObject.SetActive(false); }
        void OnEnable() { if (_root != null) _root.gameObject.SetActive(true); }

        void LateUpdate()
        {
            var cfg = _brain.Config;
            if (cfg == null) return;

            float angle = cfg.viewAngle;
            float far = cfg.viewDistance * AlertDirector.ViewMultiplier;
            float near = Mathf.Min(cfg.closeDistance, far);
            Vector3 origin = transform.position + Vector3.up * cfg.eyeHeight;
            Vector3 floor = new Vector3(transform.position.x, _height, transform.position.z);

            Color baseCol = _brain.StateId switch
            {
                GuardStateId.Chase => _chase,
                GuardStateId.Suspicious or GuardStateId.Investigate or GuardStateId.Search => _suspicious,
                _ => Color.Lerp(_calm, _suspicious, _brain.Meter)
            };
            float pulse = _brain.StateId == GuardStateId.Chase ? 0.75f + 0.25f * Mathf.Sin(Time.time * 14f) : 1f;

            _verts[0] = floor;
            _cols[0] = WithA(baseCol, _alpha * 1.6f * pulse);
            int n = _rays + 1;
            float yaw0 = transform.eulerAngles.y - angle * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float yaw = yaw0 + angle * i / _rays;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float d = far;
                if (Physics.Raycast(origin, dir, out var hit, far, cfg.occluderMask, QueryTriggerInteraction.Ignore))
                    d = hit.distance;
                float dn = Mathf.Min(near, d);
                _verts[1 + i] = floor + dir * dn;
                _verts[1 + n + i] = floor + dir * d;
                _cols[1 + i] = WithA(baseCol, _alpha * 1.3f * pulse);
                _cols[1 + n + i] = WithA(baseCol, _alpha * 0.25f * pulse);
            }
            _mesh.Clear();
            _mesh.vertices = _verts;
            _mesh.colors = _cols;
            _mesh.triangles = _tris;
            _mesh.RecalculateBounds();
        }

        static Color WithA(Color c, float a) { c.a = a; return c; }
    }
}
