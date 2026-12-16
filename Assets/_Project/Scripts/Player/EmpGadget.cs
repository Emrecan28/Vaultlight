// AI-assisted: Claude (Claude Code), 2026-12-16; reviewed by Kartal Yavuz
using System.Collections;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.Core;

namespace Vaultlight.Player
{
    /// <summary>
    /// K4: EMP (G / gamepad Y). Blinds the nearest security camera within 6 m for 12 s (FINAL_DESIGN 5.4).
    /// Does nothing (and keeps the charge) when no camera is in range.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerGadgets))]
    public class EmpGadget : MonoBehaviour
    {
        PlayerController _pc;
        PlayerGadgets _gadgets;
        Material _mat;

        public static event System.Action<SecurityCamera> Fired;

        void Awake()
        {
            _pc = GetComponent<PlayerController>();
            _gadgets = GetComponent<PlayerGadgets>();
            _mat = new Material(Shader.Find("Sprites/Default"));
        }

        void Update()
        {
            if (!_pc.ControlsEnabled || _pc.IsHiding || !GameManager.IsPlaying) return;
            if (_pc.Input.EmpPressed) TryFire();
        }

        /// <summary>Returns the disabled camera, or null.</summary>
        public SecurityCamera TryFire()
        {
            if (_gadgets.Emps <= 0) { GameEvents.RaiseToast("No EMP charges left."); return null; }
            var cam = FindTarget(transform.position, _pc.Config.empRadius);
            if (cam == null) { GameEvents.RaiseToast($"No camera within {_pc.Config.empRadius:0} m."); return null; }
            _gadgets.TryUseEmp();
            cam.Disable(_pc.Config.empDuration);
            GameEvents.RaiseToast($"Camera disabled for {_pc.Config.empDuration:0} s.");
            Fired?.Invoke(cam);
            StartCoroutine(Pulse());
            return cam;
        }

        public static SecurityCamera FindTarget(Vector3 from, float radius)
        {
            SecurityCamera best = null;
            float bestSqr = radius * radius;
            foreach (var c in FindObjectsByType<SecurityCamera>(FindObjectsSortMode.None))
            {
                if (c.State == SecurityCamera.CamState.Disabled) continue;
                float d = (c.transform.position - from).sqrMagnitude;
                if (d <= bestSqr) { bestSqr = d; best = c; }
            }
            return best;
        }

        IEnumerator Pulse()
        {
            var go = new GameObject("EmpPulse");
            var lr = go.AddComponent<LineRenderer>();
            lr.loop = true; lr.useWorldSpace = true; lr.sharedMaterial = _mat; lr.widthMultiplier = 0.08f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            const int n = 48;
            lr.positionCount = n;
            Vector3 c = transform.position + Vector3.down * 0.9f;
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                float k = t / 0.45f, r = Mathf.Lerp(0.3f, _pc.Config.empRadius, k);
                lr.startColor = lr.endColor = new Color(0.4f, 0.8f, 1f, 1f - k);
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f;
                    lr.SetPosition(i, c + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r));
                }
                yield return null;
            }
            Destroy(go);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Fired = null;
    }
}
