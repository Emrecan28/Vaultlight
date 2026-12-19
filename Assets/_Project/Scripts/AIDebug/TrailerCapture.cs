// AI-assisted: Claude, 2026-12-19; reviewed by Emrecan Garip
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>
    /// Trailer footage tool (editor only): F9 starts/stops recording the Game view as JPG frames at a fixed
    /// 20 fps (Time.captureFramerate keeps timing smooth however slow the disk is). On stop the frames are
    /// packed into TrailerCapture.zip in the project folder.
    /// </summary>
    public class TrailerCapture : MonoBehaviour
    {
        const int Fps = 20;
        bool _rec;
        int _frame;
        string _dir;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.f9Key.wasPressedThisFrame) return;
            if (_rec) Stop(); else Begin();
        }

        void Begin()
        {
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TrailerCapture"));
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            _frame = 0; _rec = true;
            Time.captureFramerate = Fps;
            StartCoroutine(Grab());
            Debug.Log("[Trailer] recording → " + _dir);
        }

        void Stop()
        {
            _rec = false;
            Time.captureFramerate = 0;
            string zip = _dir + ".zip";
            if (File.Exists(zip)) File.Delete(zip);
            System.IO.Compression.ZipFile.CreateFromDirectory(_dir, zip, System.IO.Compression.CompressionLevel.NoCompression, false);
            Debug.Log($"[Trailer] {_frame} frames → {zip}");
        }

        IEnumerator Grab()
        {
            var wait = new WaitForEndOfFrame();
            while (_rec)
            {
                yield return wait;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(_dir, $"f{_frame:00000}.jpg"), tex.EncodeToJPG(85));
                Destroy(tex);
                _frame++;
            }
        }

        void OnDisable() { if (_rec) Stop(); }
    }
}
