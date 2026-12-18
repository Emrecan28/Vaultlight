// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vaultlight.UI
{
    /// <summary>Restart / back to menu / quit, used by the pause menu and the rank screen.
    /// Reloads the current scene, so it works in Museum.unity and in the test scene alike.</summary>
    public static class SceneFlow
    {
        /// <summary>Set before a reload: true = start the new run straight away (Retry / Restart).</summary>
        public static bool SkipMainMenuOnce { get; set; }

        public static void Restart(bool toMainMenu)
        {
            SkipMainMenuOnce = !toMainMenu;
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) { SceneManager.LoadScene(scene.buildIndex); return; }
#if UNITY_EDITOR
            // Scene not in Build Settings (e.g. a personal Test_<Name>.unity): load it by path in Play Mode.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.name);
#endif
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => SkipMainMenuOnce = false;
    }
}
