// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Vaultlight.AI
{
    /// <summary>
    /// Nice-to-have (Week 12, "LLM-Powered NPCs"): when a guard radios, it speaks a short LLM line.
    /// Rules from AI Tool Plan: 1.5 s timeout, max 12 words, word filter, 20 calls per run,
    /// written fallback lines always ready, key read at runtime (env var or git-ignored secrets.json).
    /// The game never waits for it and plays fully offline.
    /// </summary>
    public class RadioChatter : MonoBehaviour
    {
        const string Endpoint = "https://api.anthropic.com/v1/messages";

        [SerializeField] bool _useLlm = true;
        [SerializeField] string _model = "claude-haiku-5-5";
        [SerializeField] float _timeoutSeconds = 1.5f;
        [SerializeField] int _maxCallsPerRun = 20;
        [SerializeField] int _maxWords = 12;
        [SerializeField] string[] _fallbackLines =
        {
            "All units, movement in the {wing}.",
            "Heads up, someone's in the {wing}.",
            "I see something. {wing}, now.",
            "Intruder near me. Need eyes here.",
        };
        [SerializeField] string[] _blockedWords = { "kill", "blood", "dead", "die", "gun", "shoot", "weapon" };

        string _apiKey;
        int _callsThisRun;

        public int CallsThisRun => _callsThisRun;
        public bool HasKey => !string.IsNullOrEmpty(_apiKey);

        void Awake() => _apiKey = LoadKey();
        void OnEnable() => AlertManager.RadioCalled += OnRadio;
        void OnDisable() => AlertManager.RadioCalled -= OnRadio;

        /// <summary>GameManager calls this on restart.</summary>
        public void ResetForNewRun() => _callsThisRun = 0;

        void OnRadio(GuardBrain guard, Vector3 point) => StartCoroutine(Speak(guard));

        IEnumerator Speak(GuardBrain guard)
        {
            string line = null;
            if (_useLlm && HasKey && _callsThisRun < _maxCallsPerRun)
            {
                _callsThisRun++;
                yield return Request(guard, r => line = r);
            }
            line = Sanitize(line) ?? Fallback(guard);
            if (guard != null) guard.Say("[Radio] " + line);
        }

        IEnumerator Request(GuardBrain guard, Action<string> done)
        {
            string prompt =
                $"You are {guard.GuardName}, a night guard at a quiet Art Deco museum. " +
                "You just noticed an intruder and speak into your radio to the other guards. " +
                $"Reply with ONE short radio line, at most {_maxWords} words, light and non-violent, no quotes, no emojis.";
            string body = "{\"model\":\"" + _model + "\",\"max_tokens\":40," +
                          "\"messages\":[{\"role\":\"user\",\"content\":\"" + Escape(prompt) + "\"}]}";

            using (var req = new UnityWebRequest(Endpoint, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("content-type", "application/json");
                req.SetRequestHeader("x-api-key", _apiKey);
                req.SetRequestHeader("anthropic-version", "2023-06-01");

                var op = req.SendWebRequest();
                float t = 0f;
                while (!op.isDone)
                {
                    t += Time.unscaledDeltaTime;
                    if (t > _timeoutSeconds) { req.Abort(); done(null); yield break; }
                    yield return null;
                }
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[RadioChatter] LLM failed ({req.responseCode}), using fallback.");
                    done(null); yield break;
                }
                var resp = JsonUtility.FromJson<Response>(req.downloadHandler.text);
                done(resp?.content != null && resp.content.Length > 0 ? resp.content[0].text : null);
            }
        }

        /// <summary>Public for tests: trims, cuts to max words, rejects blocked words.</summary>
        public string Sanitize(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim().Trim('"', '\'', '“', '”').Replace('\n', ' ');
            string lower = s.ToLowerInvariant();
            foreach (var w in _blockedWords)
                if (!string.IsNullOrEmpty(w) && lower.Contains(w)) return null;
            var words = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > _maxWords) s = string.Join(" ", words, 0, _maxWords) + "...";
            return s;
        }

        string Fallback(GuardBrain guard)
        {
            if (_fallbackLines == null || _fallbackLines.Length == 0) return "Heads up!";
            string wing = guard != null && guard.transform.position.x < -7f ? "west wing"
                        : guard != null && guard.transform.position.x > 7f ? "east wing" : "central hall";
            return _fallbackLines[UnityEngine.Random.Range(0, _fallbackLines.Length)].Replace("{wing}", wing);
        }

        static string LoadKey()
        {
            string env = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
            if (!string.IsNullOrEmpty(env)) return env;
            string path = Application.isEditor
                ? Path.Combine(Application.dataPath, "..", "secrets.json")
                : Path.Combine(Application.persistentDataPath, "secrets.json");
            try
            {
                if (File.Exists(path)) return JsonUtility.FromJson<Secrets>(File.ReadAllText(path))?.anthropicApiKey;
            }
            catch (Exception e) { Debug.LogWarning("[RadioChatter] secrets.json unreadable: " + e.Message); }
            return null;
        }

        static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");

        [Serializable] class Secrets { public string anthropicApiKey; }
        [Serializable] class Response { public Block[] content; }
        [Serializable] class Block { public string type; public string text; }
    }
}
