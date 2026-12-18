// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Vaultlight.Audio;

namespace Vaultlight.UI
{
    /// <summary>
    /// One component that brings the whole UI + audio layer into a scene: put it on an empty GameObject
    /// (menu: Vaultlight → Add UI + Audio to Open Scene). It builds the canvas and, back to front:
    /// guard widgets, HUD, subtitles/toasts, rank screen, menus. It also adds an EventSystem (Input System
    /// UI module, so mouse, keyboard and gamepad all work) and the music/SFX directors if they are missing.
    /// Does not touch game state: it reads RunInfo, AlertDirector and the AI events.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class VaultlightUI : MonoBehaviour
    {
        public static VaultlightUI Instance { get; private set; }

        [SerializeField] bool _showMainMenuOnStart = true;
        [SerializeField] bool _createAudioIfMissing = true;

        public HUDController Hud { get; private set; }
        public GuardWidgets Widgets { get; private set; }
        public SubtitleFeed Subtitles { get; private set; }
        public ResultsScreen Results { get; private set; }
        public MenuController Menus { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this) { Debug.LogWarning("[VaultlightUI] Second instance ignored."); Destroy(this); return; }
            Instance = this;

            var canvas = BuildCanvas();
            EnsureEventSystem();
            if (_createAudioIfMissing && FindAnyObjectByType<MusicDirector>() == null)
            {
                var audio = new GameObject("Audio");
                audio.AddComponent<MusicDirector>();
                audio.AddComponent<SfxDirector>();
            }

            gameObject.AddComponent<RunTracker>();
            Widgets = gameObject.AddComponent<GuardWidgets>(); Widgets.Build(canvas);
            Hud = gameObject.AddComponent<HUDController>(); Hud.Build(canvas);
            Subtitles = gameObject.AddComponent<SubtitleFeed>(); Subtitles.Build(canvas);
            Results = gameObject.AddComponent<ResultsScreen>(); Results.Build(canvas);
            Menus = gameObject.AddComponent<MenuController>();
            bool showMenu = _showMainMenuOnStart && !SceneFlow.SkipMainMenuOnce;
            SceneFlow.SkipMainMenuOnce = false;
            Menus.Build(canvas, showMenu);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        RectTransform BuildCanvas()
        {
            var go = new GameObject("VaultlightCanvas", typeof(RectTransform)) { layer = UIKit.UILayer };
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions(); // point, click, navigate, submit, cancel for mouse, keyboard and gamepad
        }
    }
}
