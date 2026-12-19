// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System.Collections.Generic;
using UnityEngine;
using Vaultlight.Presentation;

namespace Vaultlight.Player
{
    /// <summary>
    /// K6 carry: each stolen relic shows as a small glowing charm circling the player's back, so the player
    /// (and the video) can read what is being carried. Cleared on a new run.
    /// </summary>
    public class PlayerCarry : MonoBehaviour
    {
        static readonly Color[] s_colors = { new Color(1f, 0.72f, 0.2f), new Color(0.5f, 0.9f, 1f), new Color(0.85f, 0.5f, 0.25f) };
        readonly List<Transform> _charms = new List<Transform>();
        readonly List<string> _names = new List<string>();

        public IReadOnlyList<string> Carried => _names;

        void OnEnable() => RelicVisual.Collected += OnRelic;
        void OnDisable() => RelicVisual.Collected -= OnRelic;

        void OnRelic(RelicVisual r)
        {
            int index = _names.Count;
            _names.Add(r.relicName);
            var charm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            charm.name = "Carried_" + r.relicName;
            Destroy(charm.GetComponent<Collider>());
            charm.transform.SetParent(transform, false);
            charm.transform.localScale = Vector3.one * 0.16f;
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var c = s_colors[index % s_colors.Length];
            var m = new Material(lit) { color = c };
            m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 1.6f);
            var rend = charm.GetComponent<Renderer>();
            rend.sharedMaterial = m;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _charms.Add(charm.transform);
        }

        public void Clear()
        {
            foreach (var t in _charms) if (t != null) Destroy(t.gameObject);
            _charms.Clear();
            _names.Clear();
        }

        void LateUpdate()
        {
            for (int i = 0; i < _charms.Count; i++)
            {
                if (_charms[i] == null) continue;
                float a = Time.time * 1.6f + i * Mathf.PI * 2f / Mathf.Max(1, _charms.Count);
                _charms[i].localPosition = new Vector3(Mathf.Cos(a) * 0.32f, 0.35f + Mathf.Sin(Time.time * 3f + i) * 0.05f, -0.3f + Mathf.Sin(a) * 0.12f);
            }
        }
    }
}
