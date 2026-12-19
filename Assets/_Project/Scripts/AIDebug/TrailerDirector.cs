// AI-assisted: Claude, 2026-12-19; reviewed by Emrecan Garip
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Vaultlight.Presentation;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>
    /// Editor-only cinematic shots for the trailer (F10): slow orbits around every relic, chase and low-angle
    /// shots on every guard, and a crane over the museum. Renders the game camera only (no HUD) to
    /// 1280x720 JPGs at a fixed 24 fps, then packs them into TrailerCinematic.zip in the project folder.
    /// </summary>
    public class TrailerDirector : MonoBehaviour
    {
        const int Fps = 24, W = 1280, H = 720;
        bool _busy;
        string _dir;
        int _frame;
        RenderTexture _rt;
        Texture2D _read;

        void Update()
        {
            var kb = Keyboard.current;
            if (_busy || kb == null) return;
            if (kb.f10Key.wasPressedThisFrame) StartCoroutine(Run(false));
            else if (kb.f11Key.wasPressedThisFrame) StartCoroutine(Run(true)); // F11: thief close-ups only
        }

        IEnumerator Run(bool thiefOnly)
        {
            var cam = Camera.main;
            if (cam == null) yield break;
            _busy = true;
            var rig = cam.GetComponentInParent<IsoCameraRig>() ?? FindAnyObjectByType<IsoCameraRig>();
            if (rig != null) rig.enabled = false;
            Transform ct = cam.transform;
            Vector3 p0 = ct.position; Quaternion r0 = ct.rotation; float fov0 = cam.fieldOfView;
            cam.fieldOfView = 38f;

            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TrailerCinematic"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _rt = new RenderTexture(W, H, 24); _read = new Texture2D(W, H, TextureFormat.RGB24, false);
            _frame = 0;
            Time.captureFramerate = Fps;
            Time.timeScale = 1f;

            var relics = new List<RelicVisual>(FindObjectsByType<RelicVisual>(FindObjectsSortMode.None));
            var guards = new List<GuardBrain>(FindObjectsByType<GuardBrain>(FindObjectsSortMode.None));

            var thief = GuardTarget.Current != null ? GuardTarget.Current.transform : null;
            if (thief != null)
            {
                // temporary key + rim light so the thief reads clearly in the dark start room
                var key = new GameObject("TrailerKey").AddComponent<Light>();
                key.type = LightType.Point; key.range = 6f; key.intensity = 6f; key.color = new Color(1f, 0.85f, 0.65f);
                var rim = new GameObject("TrailerRim").AddComponent<Light>();
                rim.type = LightType.Point; rim.range = 5f; rim.intensity = 5f; rim.color = new Color(0.45f, 0.65f, 1f);
                Vector3 c = thief.position + Vector3.up * 0.9f;
                yield return Shot(4.5f, t =>
                {
                    float a = (180f + 160f * t) * Mathf.Deg2Rad, d = Mathf.Lerp(3.4f, 2.4f, Ease(t));
                    ct.position = c + new Vector3(Mathf.Cos(a) * d, Mathf.Lerp(2.6f, 1.6f, t), Mathf.Sin(a) * d);
                    ct.LookAt(c);
                    key.transform.position = ct.position + Vector3.up * 0.8f + ct.right * 0.8f;
                    rim.transform.position = c - (ct.position - c).normalized * 1.6f + Vector3.up * 1.2f;
                });
                yield return Shot(2.5f, t =>
                {
                    ct.position = c + new Vector3(0f, Mathf.Lerp(4.5f, 2.2f, Ease(t)), -Mathf.Lerp(2.5f, 1.6f, t));
                    ct.LookAt(c);
                    key.transform.position = ct.position + Vector3.up * 0.5f;
                    rim.transform.position = c + new Vector3(0f, 1.4f, 1.5f);
                });
                Destroy(key.gameObject); Destroy(rim.gameObject);
            }
            if (thiefOnly) { relics.Clear(); guards.Clear(); }

            // 1. crane down over the museum
            Bounds b = new Bounds(Vector3.zero, Vector3.one);
            foreach (var g in guards) b.Encapsulate(g.transform.position);
            foreach (var r in relics) b.Encapsulate(r.transform.position);
            if (!thiefOnly) yield return Shot(5f, t =>
            {
                float a = Mathf.Lerp(20f, 80f, t) * Mathf.Deg2Rad, h = Mathf.Lerp(30f, 14f, Ease(t)), d = Mathf.Lerp(26f, 18f, t);
                ct.position = b.center + new Vector3(Mathf.Cos(a) * d, h, Mathf.Sin(a) * d);
                ct.LookAt(b.center);
            });

            // 2. each relic: slow low orbit, close
            foreach (var r in relics)
            {
                if (r == null) continue;
                Vector3 c = r.transform.position + Vector3.up * 0.35f;
                float start = Random.Range(0f, 360f);
                yield return Shot(3.6f, t =>
                {
                    float a = (start + 100f * t) * Mathf.Deg2Rad, d = Mathf.Lerp(2.6f, 1.5f, Ease(t));
                    ct.position = c + new Vector3(Mathf.Cos(a) * d, Mathf.Lerp(0.9f, 0.35f, t), Mathf.Sin(a) * d);
                    ct.LookAt(c);
                });
            }

            // 3. each guard: chase from behind, then low-angle orbit
            foreach (var g in guards)
            {
                if (g == null) continue;
                Transform gt = g.transform;
                yield return Shot(3f, t =>
                {
                    Vector3 back = -gt.forward * Mathf.Lerp(4f, 2.6f, t) + Vector3.up * 1.8f + gt.right * 0.7f;
                    ct.position = Vector3.Lerp(ct.position, gt.position + back, 0.25f);
                    ct.LookAt(gt.position + gt.forward * 2f + Vector3.up * 1.2f);
                });
                float s = Random.Range(0f, 360f);
                yield return Shot(2.6f, t =>
                {
                    float a = (s + 70f * t) * Mathf.Deg2Rad;
                    ct.position = gt.position + new Vector3(Mathf.Cos(a) * 2.4f, 0.45f, Mathf.Sin(a) * 2.4f);
                    ct.LookAt(gt.position + Vector3.up * 1.4f);
                });
            }

            // 4. pull back to the game view
            Vector3 pe = ct.position; Quaternion re = ct.rotation;
            yield return Shot(2.2f, t => { ct.position = Vector3.Lerp(pe, p0, Ease(t)); ct.rotation = Quaternion.Slerp(re, r0, Ease(t)); });

            Time.captureFramerate = 0;
            cam.fieldOfView = fov0;
            if (rig != null) rig.enabled = true;
            Destroy(_rt); Destroy(_read);
            string zip = _dir + ".zip";
            if (File.Exists(zip)) File.Delete(zip);
            System.IO.Compression.ZipFile.CreateFromDirectory(_dir, zip, System.IO.Compression.CompressionLevel.NoCompression, false);
            Debug.Log($"[TrailerDirector] {_frame} frames → {zip}");
            _busy = false;
        }

        IEnumerator Shot(float seconds, System.Action<float> pose)
        {
            int n = Mathf.RoundToInt(seconds * Fps);
            var cam = Camera.main;
            for (int i = 0; i < n; i++)
            {
                Time.timeScale = 1f;
                pose(i / (float)(n - 1));
                cam.targetTexture = _rt;
                cam.Render();
                cam.targetTexture = null;
                var prev = RenderTexture.active; RenderTexture.active = _rt;
                _read.ReadPixels(new Rect(0, 0, W, H), 0, 0); _read.Apply(false);
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(_dir, $"c{_frame:00000}.jpg"), _read.EncodeToJPG(90));
                _frame++;
                yield return null;
            }
        }

        static float Ease(float x) => x * x * (3f - 2f * x);
    }
}
