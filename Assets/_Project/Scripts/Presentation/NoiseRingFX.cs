// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.Presentation
{
    /// <summary>
    /// Mark of the Ninja's rule: every noise a guard can hear draws an expanding ring that shows
    /// exactly how far it travels. Pooled LineRenderers, no allocations after warm-up.
    /// </summary>
    public class NoiseRingFX : MonoBehaviour
    {
        [SerializeField] int _segments = 48;
        [SerializeField] float _duration = 0.6f;
        [SerializeField] float _width = 0.07f;

        class Ring { public LineRenderer lr; public Vector3 pos; public float radius, t; public Color col; }
        readonly List<Ring> _active = new List<Ring>();
        readonly Stack<Ring> _pool = new Stack<Ring>();
        Material _mat;

        void Awake() => _mat = new Material(Shader.Find("Sprites/Default"));
        void OnEnable() => NoiseSystem.NoiseEmitted += OnNoise;
        void OnDisable() => NoiseSystem.NoiseEmitted -= OnNoise;

        void OnNoise(NoiseEvent n)
        {
            var r = _pool.Count > 0 ? _pool.Pop() : Create();
            r.pos = new Vector3(n.Position.x, 0.06f, n.Position.z);
            r.radius = n.Radius;
            r.t = 0f;
            r.col = n.Type switch
            {
                NoiseType.Run => new Color(1f, 0.6f, 0.2f),
                NoiseType.Coin => new Color(0.3f, 0.9f, 1f),
                NoiseType.Switch => new Color(0.8f, 0.5f, 1f),
                _ => new Color(0.85f, 0.9f, 1f)
            };
            r.lr.gameObject.SetActive(true);
            _active.Add(r);
        }

        Ring Create()
        {
            var go = new GameObject("NoiseRing");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.loop = true;
            lr.useWorldSpace = true;
            lr.positionCount = _segments;
            lr.widthMultiplier = _width;
            lr.sharedMaterial = _mat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return new Ring { lr = lr };
        }

        void Update()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var r = _active[i];
                r.t += Time.deltaTime / _duration;
                if (r.t >= 1f)
                {
                    r.lr.gameObject.SetActive(false);
                    _active.RemoveAt(i);
                    _pool.Push(r);
                    continue;
                }
                float e = 1f - (1f - r.t) * (1f - r.t); // ease-out
                float rad = r.radius * e;
                for (int s = 0; s < _segments; s++)
                {
                    float a = s * Mathf.PI * 2f / _segments;
                    r.lr.SetPosition(s, r.pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad);
                }
                var c = r.col; c.a = 1f - r.t;
                r.lr.startColor = r.lr.endColor = c;
            }
        }
    }
}
