// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Vaultlight.Audio;

namespace Vaultlight.UI
{
    /// <summary>
    /// N6 · Menus (GDD §9 screen flow): Main menu (Play, Difficulty, Options, Controls, Credits, Quit) →
    /// Game → Pause (Resume, Restart, Options, Main menu). Esc / gamepad Start opens and closes pause,
    /// Esc / gamepad B goes back from a sub-screen. Works with mouse, keyboard and gamepad (first button is
    /// selected for navigation). While any menu is open the game is paused with Time.timeScale = 0.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        enum Page { None, Main, Pause, Options, Controls, Credits }

        public static MenuController Instance { get; private set; }
        /// <summary>True while a menu covers the game. Gameplay input should ignore clicks then.</summary>
        public static bool IsOpen => Instance != null && Instance._screen != Page.None;

        RectTransform _root;
        GameObject _main, _pause, _options, _controls, _credits;
        Button _mainFirst, _pauseFirst, _optionsFirst, _controlsFirst, _creditsFirst, _difficultyButton;
        Text _difficultyInfo;
        Page _screen = Page.None, _returnTo = Page.None;

        void OnEnable() => Instance = this;
        void OnDisable() { if (Instance == this) Instance = null; }

        public void Build(RectTransform parent, bool showMainMenu)
        {
            _root = UIKit.MakeRect("Menus", parent).Stretch();
            BuildMain();
            BuildPause();
            BuildOptions();
            BuildControls();
            BuildCredits();
            Show(showMainMenu ? Page.Main : Page.None);
        }

        // ------------------------------------------------------------------ screens

        RectTransform Overlay(string name, float dim, out GameObject go)
        {
            var overlay = UIKit.MakeImage(name, _root, new Color(0.01f, 0.015f, 0.03f, dim));
            overlay.raycastTarget = true; // block clicks to anything behind
            overlay.rectTransform.Stretch();
            go = overlay.gameObject;
            var col = UIKit.MakePanel("Panel", overlay.transform, UIKit.PanelSolid).rectTransform;
            col.anchorMin = col.anchorMax = col.pivot = new Vector2(0.5f, 0.5f);
            UIKit.VerticalList(col, 12f, 36);
            var fit = col.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            go.SetActive(false);
            return col;
        }

        static Text Title(RectTransform col, string text, int size, Color color)
        {
            var t = UIKit.MakeLabel("Title", col, text, size, color, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Size(t, 560f, size + 16f);
            return t;
        }

        static Text Body(RectTransform col, string text, int size = 18, Color? color = null, float height = -1f)
        {
            var t = UIKit.MakeLabel("Body", col, text, size, color ?? UIKit.InkDim, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.Size(t, 560f, height > 0f ? height : size + 12f);
            return t;
        }

        static void Gap(RectTransform col, float h) => UIKit.Size(UIKit.MakeRect("Gap", col), 10f, h);

        void BuildMain()
        {
            Overlay("MainMenu", 0.35f, out _main);
            var overlay = (RectTransform)_main.transform;
            var oldPanel = overlay.Find("Panel").gameObject; oldPanel.SetActive(false); Destroy(oldPanel); // replaced by the cinematic layout
            var amb = MenuAmbience.Build(overlay);
            _mainFirst = amb.AddItem(SceneFlow.Night > 1 ? $"Continue  ·  Night {SceneFlow.Night}" : "Begin the Heist", Play);
            _difficultyButton = amb.AddItem("", CycleDifficulty);
            _difficultyInfo = amb.AddCaption();
            amb.AddItem("Options", () => OpenSub(Page.Options));
            amb.AddItem("Controls", () => OpenSub(Page.Controls));
            amb.AddItem("Credits", () => OpenSub(Page.Credits));
            amb.AddItem("Quit", SceneFlow.Quit);
            RefreshDifficulty();
        }

        void BuildPause()
        {
            var col = Overlay("PauseMenu", 0.55f, out _pause);
            Title(col, "PAUSED", 46, UIKit.Ink);
            Body(col, "The guards will wait. The dawn will not.", 18);
            Gap(col, 8f);
            _pauseFirst = UIKit.MakeButton(col, "Resume", () => Show(Page.None));
            UIKit.MakeButton(col, "Restart", () => SceneFlow.Restart(false));
            UIKit.MakeButton(col, "Options", () => OpenSub(Page.Options));
            UIKit.MakeButton(col, "Controls", () => OpenSub(Page.Controls));
            UIKit.MakeButton(col, "Main Menu", () => SceneFlow.Restart(true));
            UIKit.MakeButton(col, "Quit Game", SceneFlow.Quit); // G8: quit from inside the game
        }

        void BuildOptions()
        {
            var col = Overlay("Options", 0.6f, out _options);
            Title(col, "OPTIONS", 42, UIKit.Ink);
            Gap(col, 6f);
            var first = UIKit.MakeSlider(col, "Master", VolumeSettings.Master, v => VolumeSettings.Master = v);
            UIKit.MakeSlider(col, "Music", VolumeSettings.Music, v => VolumeSettings.Music = v);
            UIKit.MakeSlider(col, "Effects", VolumeSettings.Sfx, v => VolumeSettings.Sfx = v);
            UIKit.MakeSlider(col, "Voices", VolumeSettings.Voice, v => VolumeSettings.Voice = v);
            Gap(col, 8f);
            _optionsFirst = UIKit.MakeButton(col, "Back", Back);
            // Select the first slider for gamepad users; the Back button is reachable by pressing down.
            _optionsFirstSlider = first;
        }

        Slider _optionsFirstSlider;

        void BuildControls()
        {
            var col = Overlay("Controls", 0.6f, out _controls);
            Title(col, "CONTROLS", 42, UIKit.Ink);
            string[,] rows =
            {
                { "Move", "W A S D", "Left stick" },
                { "Sneak (slow, silent)", "Hold Left Ctrl", "Hold B" },
                { "Run (fast, loud)", "Hold Left Shift", "Hold Left trigger" },
                { "Interact / hide", "E / H", "A" },
                { "Throw coin", "Aim with mouse, left click", "Right stick + Right trigger" },
                { "EMP / fuse box", "E / F (when near)", "—" },
                { "Rotate camera / zoom", "Q, Tab / Mouse wheel", "—" },
                { "Pause", "Esc", "Start" },
            };
            for (int r = 0; r < rows.GetLength(0); r++)
            {
                var row = UIKit.MakeRect("Row" + r, col);
                UIKit.Size(row, 760f, 30f);
                var a = UIKit.MakeLabel("Action", row, rows[r, 0], 18, UIKit.Ink);
                a.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(250f, 28f));
                var k = UIKit.MakeLabel("Keys", row, rows[r, 1], 18, UIKit.Amber);
                k.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(260f, 0f), new Vector2(260f, 28f));
                var p = UIKit.MakeLabel("Pad", row, rows[r, 2], 18, UIKit.InkDim);
                p.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(530f, 0f), new Vector2(230f, 28f));
            }
            Gap(col, 6f);
            Body(col, "Light is the tool: shadows hide you, lamps give you away. Every guard shows what it is thinking.", 16, UIKit.InkFaint, 44f);
            _controlsFirst = UIKit.MakeButton(col, "Back", Back);
        }

        void BuildCredits()
        {
            var col = Overlay("Credits", 0.6f, out _credits);
            Title(col, "CREDITS", 42, UIKit.Ink);
            Body(col, "Pixel Forge", 22, UIKit.Amber);
            Body(col, "Emrecan Garip · Producer, AI Programmer", 18, UIKit.Ink);
            Body(col, "Kartal Yavuz · Gameplay Programmer", 18, UIKit.Ink);
            Body(col, "Karahan Yüce · Level and Art Lead", 18, UIKit.Ink);
            Body(col, "Muhammed Nebil Arslan · UI, Audio and QA Lead", 18, UIKit.Ink);
            Gap(col, 6f);
            Body(col, "Game Studio: AI in Game Development · 2026", 16);
            Body(col, "AI in the game: Claude Haiku (Anthropic API) or Gemini Flash (Google AI Studio free tier) as the night dispatcher and the morning-paper headlines; rule-based fallback when offline.", 15, UIKit.InkFaint, 44f);
            Body(col, "AI tools used to build it: Claude (code, tests, docs, level tooling). Listed in the prompt log.", 15, UIKit.InkFaint, 44f);
            Body(col, "Music, sound, textures and models are made in code or by the team. Unity packages: URP, AI Navigation, Input System, uGUI (Unity Companion License). Full list: CREDITS.md.", 15, UIKit.InkFaint, 44f);
            _creditsFirst = UIKit.MakeButton(col, "Back", Back);
        }

        // ------------------------------------------------------------------ flow

        void Play()
        {
            Show(Page.None);
        }

        void CycleDifficulty()
        {
            GameSettings.Difficulty = GameSettings.Next(GameSettings.Difficulty);
            RefreshDifficulty();
        }

        void RefreshDifficulty()
        {
            UIKit.ButtonLabel(_difficultyButton).text = $"Difficulty: {GameSettings.Difficulty}";
            _difficultyInfo.text = GameSettings.Describe(GameSettings.Difficulty);
        }

        void OpenSub(Page s)
        {
            _returnTo = _screen == Page.Main || _screen == Page.Pause ? _screen : _returnTo;
            Show(s);
        }

        void Back() => Show(_returnTo == Page.None ? Page.Pause : _returnTo);

        void Show(Page s)
        {
            _screen = s;
            _main.SetActive(s == Page.Main);
            _pause.SetActive(s == Page.Pause);
            _options.SetActive(s == Page.Options);
            _controls.SetActive(s == Page.Controls);
            _credits.SetActive(s == Page.Credits);

            var hud = HUDController.Instance;
            bool overMainMenu = s == Page.Main || (s != Page.None && s != Page.Pause && _returnTo == Page.Main);
            if (hud != null) hud.Visible = !overMainMenu;

            Time.timeScale = s == Page.None ? 1f : 0f;

            GameObject first = s switch
            {
                Page.Main => _mainFirst.gameObject,
                Page.Pause => _pauseFirst.gameObject,
                Page.Options => _optionsFirstSlider != null ? _optionsFirstSlider.gameObject : _optionsFirst.gameObject,
                Page.Controls => _controlsFirst.gameObject,
                Page.Credits => _creditsFirst.gameObject,
                _ => null,
            };
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first);
            if (s == Page.None) _returnTo = Page.None;
        }

        void Update()
        {
            if (ResultsScreen.IsShowing) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool pausePressed = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            bool backPressed = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);

            switch (_screen)
            {
                case Page.None: if (pausePressed) Show(Page.Pause); break;
                case Page.Pause: if (pausePressed || (pad != null && pad.buttonEast.wasPressedThisFrame)) Show(Page.None); break;
                case Page.Options:
                case Page.Controls:
                case Page.Credits: if (backPressed) Back(); break;
            }
        }

        void LateUpdate()
        {
            // Other systems (e.g. the hit-stop in StealthFeedback) may reset timeScale; a menu keeps the game frozen.
            if (_screen != Page.None && Time.timeScale != 0f) Time.timeScale = 0f;
        }
    }
}
