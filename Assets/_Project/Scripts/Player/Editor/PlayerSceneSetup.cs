// AI-assisted: Claude, 2026-12-19; reviewed by Emrecan Garip
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vaultlight.AI;
using Vaultlight.AI.DebugTools;

namespace Vaultlight.Player.Editor
{
    /// <summary>
    /// Integration pass (Play Mode + build): swaps the debug mover for Kartal's real player on the
    /// GuardTarget, makes the FuseBox usable and turns lockers/crates into hiding spots.
    /// Same steps as "Vaultlight/Player/Use Real Player", but applied to the processed scene, so Museum.unity stays untouched.
    /// </summary>
    public class PlayerSceneSetup : IProcessSceneWithReport
    {
        const string ConfigPath = "Assets/_Project/Config/PlayerConfig_Default.asset";
        public int callbackOrder => 10; // after GameSceneSetup

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            GuardTarget target = null;
            foreach (var root in scene.GetRootGameObjects())
                if ((target = root.GetComponentInChildren<GuardTarget>(true)) != null) break;
            if (target == null || target.GetComponent<PlayerController>() != null) return;

            var p = target.gameObject;
            var cfg = AssetDatabase.LoadAssetAtPath<PlayerConfig>(ConfigPath);
            int occ = LayerMask.NameToLayer("Occluders");
            var mover = p.GetComponent<DebugPlayerMover>(); if (mover != null) Object.DestroyImmediate(mover);
            var sampler = p.GetComponent<SimpleLightSampler>(); if (sampler != null) Object.DestroyImmediate(sampler);

            p.AddComponent<PlayerInputReader>();
            p.AddComponent<PlayerGadgets>();
            p.AddComponent<PlayerController>().Setup(cfg, p.transform.Find("Visual"));
            p.AddComponent<PlayerVisibility>().Setup(cfg, occ >= 0 ? 1 << occ : 1);
            p.AddComponent<PlayerNoise>();
            p.AddComponent<Interactor>();
            p.AddComponent<CoinThrower>();
            p.AddComponent<EmpGadget>();
            p.AddComponent<PlayerCarry>();

            int hides = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n == "fusebox" && t.GetComponent<FuseBoxInteractable>() == null) t.gameObject.AddComponent<FuseBoxInteractable>();
                if ((n.StartsWith("locker") || n.StartsWith("crate")) && t.GetComponent<Collider>() != null && t.GetComponent<HidingSpot>() == null)
                { t.gameObject.AddComponent<HidingSpot>(); hides++; }
            }
            Debug.Log($"[PlayerSceneSetup] Real player on '{p.name}', {hides} hiding spots.");
        }
    }
}
