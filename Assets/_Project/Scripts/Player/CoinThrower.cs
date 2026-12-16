// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Core;
using Vaultlight.Presentation;

namespace Vaultlight.Player
{
    /// <summary>
    /// K4: coin throw. Hold LMB (or push the right stick) to see the arc and the landing ring, release LMB (or RT)
    /// to throw. Range 10 m; the coin makes a 7 m noise where it lands, so guards investigate (GDD 4).
    /// The arc stops at walls: the coin drops where it hits.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerGadgets))]
    public class CoinThrower : MonoBehaviour
    {
        const int ArcPoints = 24;

        PlayerController _pc;
        PlayerGadgets _gadgets;
        LineRenderer _arc, _ring, _noiseRing;
        readonly List<Vector3> _path = new List<Vector3>();
        Material _lineMat, _coinMat;
        bool _aiming;
        Vector3 _landing;

        public bool IsAiming => _aiming;
        public Vector3 Landing => _landing;
        /// <summary>(landing position) after the coin hits the ground.</summary>
        public static event System.Action<Vector3> CoinLanded;

        void Awake()
        {
            _pc = GetComponent<PlayerController>();
            _gadgets = GetComponent<PlayerGadgets>();
            _lineMat = new Material(Shader.Find("Sprites/Default"));
            _arc = MakeLine("CoinArc", 0.06f, new Color(1f, 0.85f, 0.35f, 0.9f), false);
            _ring = MakeLine("CoinRing", 0.05f, new Color(1f, 0.85f, 0.35f, 0.95f), true);
            _noiseRing = MakeLine("CoinNoiseRing", 0.03f, new Color(1f, 0.85f, 0.35f, 0.25f), true);
            ShowPreview(false);
        }

        LineRenderer MakeLine(string n, float width, Color c, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.loop = loop;
            lr.widthMultiplier = width;
            lr.sharedMaterial = _lineMat;
            lr.startColor = lr.endColor = c;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            return lr;
        }

        void Update()
        {
            var input = _pc.Input;
            bool canAim = _pc.ControlsEnabled && !_pc.IsHiding && GameManager.IsPlaying;
            Vector3? target = canAim ? AimTarget(input) : null;
            _aiming = target.HasValue;

            if (_aiming)
            {
                Vector3 start = HandPosition();
                Vector3 end = ClampToRange(start, target.Value);
                _landing = TraceArc(start, end, _path);
                DrawPreview();
            }
            ShowPreview(_aiming);

            if (_aiming && input.ThrowReleased)
            {
                if (_gadgets.TryUseCoin()) StartCoroutine(Fly(new List<Vector3>(_path), _landing));
                else GameEvents.RaiseToast("No coins left.");
            }
        }

        Vector3? AimTarget(PlayerInputReader input)
        {
            if (input.BotAim.HasValue) return input.ThrowHeld || input.ThrowReleased ? input.BotAim : null;

            if (input.UsingGamepad)
            {
                Vector2 s = input.AimStick;
                if (s.sqrMagnitude < 0.06f) return null;
                float yaw = IsoCameraRig.Instance != null ? IsoCameraRig.Instance.Yaw : 0f;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(s.x, 0f, s.y);
                return transform.position + dir * _pc.Config.coinRange;
            }

            if (!input.ThrowHeld && !input.ThrowReleased) return null;
            var cam = Camera.main;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (cam == null || mouse == null) return null;
            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            float floorY = FeetY();
            if (!new Plane(Vector3.up, new Vector3(0f, floorY, 0f)).Raycast(ray, out float d)) return null;
            return ray.GetPoint(d);
        }

        float FeetY() => transform.position.y - 0.95f;
        Vector3 HandPosition() => transform.position + Vector3.up * 0.35f + transform.forward * 0.2f;

        Vector3 ClampToRange(Vector3 start, Vector3 target)
        {
            Vector3 flat = target - start; flat.y = 0f;
            flat = Vector3.ClampMagnitude(flat, _pc.Config.coinRange);
            Vector3 end = start + flat;
            end.y = FloorHeight(end, FeetY());
            return end;
        }

        static float FloorHeight(Vector3 p, float fallback)
        {
            if (Physics.Raycast(new Vector3(p.x, fallback + 3f, p.z), Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return fallback;
        }

        /// <summary>Pure math (unit tested): parabola from start to end with the given apex height above the higher end.</summary>
        public static Vector3[] ComputeArc(Vector3 start, Vector3 end, float apexHeight, int points)
        {
            var result = new Vector3[Mathf.Max(2, points)];
            for (int i = 0; i < result.Length; i++)
            {
                float t = i / (float)(result.Length - 1);
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y += 4f * apexHeight * t * (1f - t);
                result[i] = p;
            }
            return result;
        }

        /// <summary>Fills path with the visible arc; returns the landing point (stops at the first wall/prop).</summary>
        Vector3 TraceArc(Vector3 start, Vector3 end, List<Vector3> path)
        {
            float dist = Vector3.Distance(new Vector3(start.x, 0, start.z), new Vector3(end.x, 0, end.z));
            var arc = ComputeArc(start, end, _pc.Config.coinArcHeight + dist * 0.08f, ArcPoints);
            path.Clear();
            path.Add(arc[0]);
            for (int i = 1; i < arc.Length; i++)
            {
                if (Linecast(arc[i - 1], arc[i], out var hit))
                {
                    Vector3 drop = hit.point + hit.normal * 0.15f;
                    path.Add(drop);
                    var landing = new Vector3(drop.x, FloorHeight(drop, FeetY()), drop.z);
                    path.Add(landing);
                    return landing;
                }
                path.Add(arc[i]);
            }
            return end;
        }

        bool Linecast(Vector3 a, Vector3 b, out RaycastHit result)
        {
            result = default;
            Vector3 d = b - a; float len = d.magnitude;
            if (len < 0.0001f) return false;
            foreach (var h in Physics.RaycastAll(a, d / len, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (result.collider == null || h.distance < result.distance) result = h;
            }
            return result.collider != null;
        }

        void DrawPreview()
        {
            _arc.positionCount = _path.Count;
            for (int i = 0; i < _path.Count; i++) _arc.SetPosition(i, _path[i]);
            Circle(_ring, _landing, 0.35f);
            Circle(_noiseRing, _landing, _pc.Config.coinNoise);
        }

        static void Circle(LineRenderer lr, Vector3 c, float r)
        {
            const int n = 40;
            lr.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                lr.SetPosition(i, c + new Vector3(Mathf.Cos(a) * r, 0.04f, Mathf.Sin(a) * r));
            }
        }

        void ShowPreview(bool on)
        {
            if (_arc.enabled == on) return;
            _arc.enabled = _ring.enabled = _noiseRing.enabled = on;
        }

        IEnumerator Fly(List<Vector3> path, Vector3 landing)
        {
            var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.name = "ThrownCoin";
            Destroy(coin.GetComponent<Collider>());
            coin.transform.localScale = new Vector3(0.12f, 0.01f, 0.12f);
            if (_coinMat == null)
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _coinMat = new Material(lit) { color = new Color(1f, 0.8f, 0.3f) };
                _coinMat.SetColor("_BaseColor", new Color(1f, 0.8f, 0.3f));
                _coinMat.SetFloat("_Metallic", 1f);
                _coinMat.EnableKeyword("_EMISSION");
                _coinMat.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.2f) * 1.5f);
            }
            coin.GetComponent<Renderer>().sharedMaterial = _coinMat;

            float time = _pc.Config.coinFlightTime;
            float t = 0f;
            int segs = path.Count - 1;
            while (t < time && segs > 0)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / time) * segs;
                int i = Mathf.Min(segs - 1, (int)u);
                coin.transform.position = Vector3.Lerp(path[i], path[i + 1], u - i);
                coin.transform.Rotate(720f * Time.deltaTime, 0f, 0f);
                yield return null;
            }
            coin.transform.position = landing + Vector3.up * 0.02f;
            coin.transform.rotation = Quaternion.identity;
            NoiseSystem.Emit(landing, _pc.Config.coinNoise, NoiseType.Coin, coin);
            CoinLanded?.Invoke(landing);
            Destroy(coin, 6f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => CoinLanded = null;
    }
}
