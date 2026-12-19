// Written with Claude; edited by Emrecan Garip: prompt, validation rules, fallback plan and metrics.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace Vaultlight.AI
{
    /// <summary>
    /// THE AI MODE (final brief A1–A7). When the player is spotted (a guard starts a chase) or a camera
    /// fires, the night dispatcher, a cloud LLM (Claude Haiku), reads the situation and orders one
    /// free guard to a room. That guard really walks there, so the reply changes where the danger is.
    ///
    ///  A1 runtime     triggered by the player being seen (chase start / camera alarm)
    ///  A2 changes play a guard is re-routed to search a room or block the loading-dock exit
    ///  A3 fallback    no key, no internet, timeout or bad reply → rule-based plan, game never waits
    ///  A4 code decides reply must be JSON with a known guard, action and room; the line is length/word checked
    ///  A5 async        UnityWebRequest coroutine; "DISPATCH thinking…" indicator and a radio line while waiting
    ///  A6 keys secret  key read from vaultlight_api_key.txt next to the .exe (git-ignored) or an env var
    ///  A7 measured     latency, tokens, cost estimate, success/fallback counts → CSV + F2 overlay
    /// </summary>
    public class LLMDispatcher : MonoBehaviour
    {
        public enum DispatchAction { search_room, guard_exit }

        [Serializable] public class Plan { public string guard; public string action; public string room; public string radio; }

        public struct Metrics
        {
            public int requests, accepted, rejected, fallbacks, inputTokens, outputTokens;
            public float totalLatencyMs, maxLatencyMs;
            public float AvgLatencyMs => accepted + rejected > 0 ? totalLatencyMs / (accepted + rejected) : 0f;
        }

        const string Endpoint = "https://api.anthropic.com/v1/messages";
        public const string KeyFileName = "vaultlight_api_key.txt";

        public static LLMDispatcher Instance { get; private set; }
        public static event Action<bool> ThinkingChanged;
        public static event Action<Plan, bool> PlanApplied; // plan, fromModel

        [SerializeField] bool _useModel = true;
        [SerializeField] string _model = "claude-haiku-5-5";
        [Tooltip("Used when the key file holds a Google AI Studio key (free tier) instead of an Anthropic key.")]
        [SerializeField] string _geminiModel = "gemini-3.8-flash";
        /// <summary>Anthropic keys start with sk-ant; anything else is treated as a Gemini (Google AI Studio) key.</summary>
        public bool UsesGemini => HasKey && !_apiKey.StartsWith("sk-ant");
        public string ModelName => UsesGemini ? _geminiModel : _model;
        [SerializeField] float _timeoutSeconds = 4f;
        [SerializeField] float _cooldownSeconds = 15f;
        [SerializeField] int _maxCallsPerRun = 20;
        [SerializeField] int _maxRadioWords = 12;
        [Tooltip("USD per million tokens, for the A7 cost estimate. Set to the current price of the model.")]
        [SerializeField] float _inputPricePerMTok = 1f, _outputPricePerMTok = 5f;
        [SerializeField] string[] _blockedWords = { "kill", "blood", "dead", "die", "gun", "shoot", "weapon" };

        string _apiKey;
        float _nextAllowed;
        bool _busy;
        Metrics _m;
        string _csvPath;

        public bool HasKey => !string.IsNullOrEmpty(_apiKey);
        public bool IsThinking => _busy;
        public Metrics Stats => _m;
        public float EstimatedCostUsd => _m.inputTokens / 1e6f * _inputPricePerMTok + _m.outputTokens / 1e6f * _outputPricePerMTok;
        public string LastSummary { get; private set; } = "";

        void Awake()
        {
            Instance = this;
            _apiKey = LoadKey();
            _csvPath = Path.Combine(Application.persistentDataPath, "vaultlight_ai_metrics.csv");
            if (!HasKey) Debug.Log($"[Dispatch] No API key ({KeyFileName}); using the rule-based dispatcher.");
        }

        void OnEnable()
        {
            AlertManager.RadioCalled += OnRadio;
            SecurityCamera.Triggered += OnCamera;
        }

        void OnDisable()
        {
            AlertManager.RadioCalled -= OnRadio;
            SecurityCamera.Triggered -= OnCamera;
            if (Instance == this) Instance = null;
        }

        void OnRadio(GuardBrain from, Vector3 seenAt) => Request(seenAt, from);
        void OnCamera(SecurityCamera cam) => Request(GuardTarget.Current != null ? GuardTarget.Current.Position : cam.transform.position, null);

        void Request(Vector3 seenAt, GuardBrain spotter)
        {
            if (_busy || Time.time < _nextAllowed) return;
            _nextAllowed = Time.time + _cooldownSeconds;
            StartCoroutine(Run(seenAt, spotter));
        }

        IEnumerator Run(Vector3 seenAt, GuardBrain spotter)
        {
            _busy = true;
            ThinkingChanged?.Invoke(true);
            if (spotter != null) spotter.Say("[Radio] Dispatch, intruder spotted!");

            Plan plan = null;
            bool fromModel = false;
            string why = "no key";
            var free = FreeGuards(spotter);
            if (free.Count == 0) { why = "no free guard"; }
            else if (_useModel && HasKey && _m.requests < _maxCallsPerRun)
            {
                _m.requests++;
                string raw = null; float ms = 0f; int inTok = 0, outTok = 0;
                yield return Call(BuildPrompt(seenAt, free), (r, t, i, o) => { raw = r; ms = t; inTok = i; outTok = o; });
                _m.inputTokens += inTok; _m.outputTokens += outTok;
                if (raw != null)
                {
                    _m.totalLatencyMs += ms; _m.maxLatencyMs = Mathf.Max(_m.maxLatencyMs, ms);
                    plan = Validate(raw, free, out why);
                    if (plan != null) { _m.accepted++; fromModel = true; } else _m.rejected++;
                }
                else why = "timeout / network";
                Log(ms, inTok, outTok, fromModel ? "accepted" : "rejected: " + why);
            }

            if (plan == null)
            {
                _m.fallbacks++;
                plan = Fallback(seenAt, free);
            }
            if (plan != null) Apply(plan, fromModel);
            LastSummary = plan == null ? $"no plan ({why})" : $"{(fromModel ? "LLM" : "fallback")}: {plan.guard} → {plan.action} {plan.room}";

            _busy = false;
            ThinkingChanged?.Invoke(false);
        }

        // ------------------------------------------------------------------ prompt

        string BuildPrompt(Vector3 seenAt, List<GuardBrain> free)
        {
            var sb = new StringBuilder();
            sb.Append("You are the night-shift radio dispatcher of a small museum in a stealth game. ");
            sb.Append("An intruder was just seen in room '").Append(MuseumRooms.IdAt(seenAt)).Append("'. ");
            int relics = AliveRelics();
            sb.Append(relics < 3 ? $"{3 - relics} relic(s) are already missing. " : "No relic is missing yet. ");
            sb.Append($"Museum alert level: {AlertDirector.Level}.\n");
            sb.Append("Guards you may command:\n");
            foreach (var g in free) sb.Append($"- {g.GuardName}, now in {MuseumRooms.IdAt(g.transform.position)}\n");
            sb.Append("Rooms: ");
            for (int i = 0; i < MuseumRooms.All.Length; i++) sb.Append(i > 0 ? ", " : "").Append(MuseumRooms.All[i].Id);
            sb.Append(".\nActions: search_room (guard searches the room) or guard_exit (guard blocks the loading_dock exit).\n");
            sb.Append("Pick ONE guard and ONE action that gives the intruder a hard time but stays fair. ");
            sb.Append($"Reply with JSON only, no other text: {{\"guard\":\"<name>\",\"action\":\"search_room|guard_exit\",\"room\":\"<room id>\",\"radio\":\"<radio line, max {_maxRadioWords} words, no violence>\"}}");
            return sb.ToString();
        }

        static int AliveRelics()
        {
            var spawner = FindAnyObjectByType<RelicSpawner>();
            if (spawner == null) return 3;
            int alive = 0;
            foreach (var go in spawner.Spawned) if (go != null) alive++;
            return alive;
        }

        // ------------------------------------------------------------------ model call (A5: async)

        /// <summary>Free-text request for other features (e.g. the morning paper). Null on no key / failure; logged to the A7 CSV.</summary>
        public void RequestText(string prompt, int maxTokens, Action<string> done)
        {
            if (!HasKey || _m.requests >= _maxCallsPerRun) { done(null); return; }
            _m.requests++;
            StartCoroutine(Call(prompt, (t, ms, i, o) => { Log(ms, i, o, t != null ? "text_ok" : "text_fail"); done(t); }, maxTokens));
        }

        IEnumerator Call(string prompt, Action<string, float, int, int> done, int maxTokens = 120)
        {
            bool gemini = UsesGemini;
            string url = gemini ? $"https://generativelanguage.googleapis.com/v1beta/models/{_geminiModel}:generateContent" : Endpoint;
            string body = gemini
                ? "{\"contents\":[{\"parts\":[{\"text\":\"" + Escape(prompt) + "\"}]}],\"generationConfig\":{\"maxOutputTokens\":" + (maxTokens * 8) + "}}" // headroom: Flash may spend tokens on thinking
                : "{\"model\":\"" + _model + "\",\"max_tokens\":" + maxTokens + ",\"messages\":[{\"role\":\"user\",\"content\":\"" + Escape(prompt) + "\"}]}";
            var sw = Stopwatch.StartNew();
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("content-type", "application/json");
                if (gemini) req.SetRequestHeader("x-goog-api-key", _apiKey);
                else { req.SetRequestHeader("x-api-key", _apiKey); req.SetRequestHeader("anthropic-version", "2023-06-01"); }
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    if (sw.Elapsed.TotalSeconds > _timeoutSeconds) { req.Abort(); done(null, 0f, 0, 0); yield break; }
                    yield return null;
                }
                float ms = (float)sw.Elapsed.TotalMilliseconds;
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[Dispatch] LLM call failed ({req.responseCode}); fallback.");
                    done(null, ms, 0, 0); yield break;
                }
                string text = null; int inTok = 0, outTok = 0;
                try
                {
                    if (gemini)
                    {
                        var g = JsonUtility.FromJson<GeminiResponse>(req.downloadHandler.text);
                        if (g?.candidates != null && g.candidates.Length > 0 && g.candidates[0].content?.parts != null && g.candidates[0].content.parts.Length > 0)
                            text = g.candidates[0].content.parts[0].text;
                        inTok = g?.usageMetadata?.promptTokenCount ?? 0; outTok = g?.usageMetadata?.candidatesTokenCount ?? 0;
                    }
                    else
                    {
                        var r = JsonUtility.FromJson<Response>(req.downloadHandler.text);
                        text = r?.content != null && r.content.Length > 0 ? r.content[0].text : null;
                        inTok = r?.usage?.input_tokens ?? 0; outTok = r?.usage?.output_tokens ?? 0;
                    }
                }
                catch { }
                done(text, ms, inTok, outTok);
            }
        }

        // ------------------------------------------------------------------ A4: the code decides

        /// <summary>Parses and checks a model reply. Null (with a reason) if anything is off. Public for tests.</summary>
        public Plan Validate(string raw, IList<GuardBrain> free, out string reason)
        {
            var names = new List<string>();
            foreach (var g in free) names.Add(g.GuardName);
            return ValidateReply(raw, names, _maxRadioWords, _blockedWords, out reason);
        }

        public static Plan ValidateReply(string raw, IList<string> allowedGuards, int maxWords, string[] blocked, out string reason)
        {
            reason = "";
            if (string.IsNullOrWhiteSpace(raw)) { reason = "empty"; return null; }
            int a = raw.IndexOf('{'), b = raw.LastIndexOf('}');
            if (a < 0 || b <= a) { reason = "no JSON"; return null; }
            Plan p;
            try { p = JsonUtility.FromJson<Plan>(raw.Substring(a, b - a + 1)); } catch { reason = "bad JSON"; return null; }
            if (p == null) { reason = "bad JSON"; return null; }

            string guard = null;
            foreach (var n in allowedGuards) if (string.Equals(n, p.guard?.Trim(), StringComparison.OrdinalIgnoreCase)) guard = n;
            if (guard == null) { reason = $"unknown guard '{p.guard}'"; return null; }
            p.guard = guard;

            if (p.action != nameof(DispatchAction.search_room) && p.action != nameof(DispatchAction.guard_exit)) { reason = $"unknown action '{p.action}'"; return null; }
            if (p.action == nameof(DispatchAction.guard_exit)) p.room = MuseumRooms.ExitRoom;
            if (!MuseumRooms.TryGet(p.room, out _)) { reason = $"unknown room '{p.room}'"; return null; }

            string line = (p.radio ?? "").Trim().Trim('"', '\'').Replace('\n', ' ');
            string lower = line.ToLowerInvariant();
            foreach (var w in blocked) if (!string.IsNullOrEmpty(w) && lower.Contains(w)) { reason = "blocked word"; return null; }
            var words = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) line = "";
            else if (words.Length > maxWords) line = string.Join(" ", words, 0, maxWords) + "...";
            p.radio = line;
            return p;
        }

        // ------------------------------------------------------------------ A3: fallback

        Plan Fallback(Vector3 seenAt, List<GuardBrain> free)
        {
            if (free.Count == 0) return null;
            bool carrying = AliveRelics() < 3;
            string room = carrying ? MuseumRooms.ExitRoom : MuseumRooms.IdAt(seenAt);
            var target = carrying && MuseumRooms.TryGet(room, out var r) ? r.Center : seenAt;
            GuardBrain best = null; float bestSqr = float.MaxValue;
            foreach (var g in free)
            {
                float d = (g.transform.position - target).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = g; }
            }
            return new Plan
            {
                guard = best.GuardName,
                action = carrying ? nameof(DispatchAction.guard_exit) : nameof(DispatchAction.search_room),
                room = room,
                radio = carrying ? "Something's missing. Cover the loading dock." : "Copy. Sweeping that room now."
            };
        }

        void Apply(Plan plan, bool fromModel)
        {
            GuardBrain g = null;
            foreach (var x in AlertManager.Guards) if (x != null && x.GuardName == plan.guard) g = x;
            if (g == null || !MuseumRooms.TryGetPoint(plan.room, out var point)) return;
            g.Investigate(point);
            if (!string.IsNullOrEmpty(plan.radio)) g.Say("[Radio] " + plan.radio);
            PlanApplied?.Invoke(plan, fromModel);
            Debug.Log($"[Dispatch] {(fromModel ? "LLM" : "fallback")} → {plan.guard} {plan.action} {plan.room}");
        }

        static List<GuardBrain> FreeGuards(GuardBrain except)
        {
            var list = new List<GuardBrain>();
            foreach (var g in AlertManager.Guards)
                if (g != null && g != except && g.enabled && g.StateId != GuardStateId.Chase) list.Add(g);
            return list;
        }

        // ------------------------------------------------------------------ A6 + A7

        static string LoadKey()
        {
            string env = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
            if (string.IsNullOrEmpty(env)) env = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (!string.IsNullOrEmpty(env)) return env.Trim();
            // Build: <Game>_Data/.. is the folder that holds the .exe. Editor: the project root.
            string path = Path.Combine(Application.dataPath, "..", KeyFileName);
            try { if (File.Exists(path)) return File.ReadAllText(path).Trim(); }
            catch (Exception e) { Debug.LogWarning("[Dispatch] key file unreadable: " + e.Message); }
            return null;
        }

        void Log(float ms, int inTok, int outTok, string result)
        {
            try
            {
                bool header = !File.Exists(_csvPath);
                using (var w = new StreamWriter(_csvPath, true))
                {
                    if (header) w.WriteLine("time_utc,model,latency_ms,input_tokens,output_tokens,result");
                    w.WriteLine($"{DateTime.UtcNow:o},{ModelName},{ms:0},{inTok},{outTok},{result.Replace(',', ';')}");
                }
            }
            catch { /* metrics must never break play */ }
        }

        void OnGUI()
        {
            if (!_busy) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            style.normal.textColor = new Color(0.55f, 0.75f, 1f, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
            string dots = new string('.', 1 + (int)(Time.unscaledTime * 3f) % 3);
            GUI.Label(new Rect(Screen.width - 380, Screen.height - 110, 360, 28), "DISPATCH thinking" + dots, style);
        }

        static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");

        [Serializable] class Response { public Block[] content; public Usage usage; }
        [Serializable] class Block { public string type; public string text; }
        [Serializable] class Usage { public int input_tokens; public int output_tokens; }
        [Serializable] class GeminiResponse { public GCandidate[] candidates; public GUsage usageMetadata; }
        [Serializable] class GCandidate { public GContent content; }
        [Serializable] class GContent { public GPart[] parts; }
        [Serializable] class GPart { public string text; }
        [Serializable] class GUsage { public int promptTokenCount; public int candidatesTokenCount; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; ThinkingChanged = null; PlanApplied = null; }
    }
}
