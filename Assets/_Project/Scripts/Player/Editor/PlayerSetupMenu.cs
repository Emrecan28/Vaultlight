// AI-assisted: Claude (Claude Code), 2026-12-19; reviewed by Kartal Yavuz
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vaultlight.AI;
using Vaultlight.AI.DebugTools;

namespace Vaultlight.Player.EditorTools
{
    /// <summary>
    /// Integration helper for Emrecan: puts the real player on the GuardTarget object of the OPEN scene
    /// (removes DebugPlayerMover and SimpleLightSampler, adds the player components) and makes the FuseBox
    /// usable. It does not save anything: try it in Play mode, then save or revert yourself.
    /// </summary>
    public static class PlayerSetupMenu
    {
        const string PlayerConfigPath = "Assets/_Project/Config/PlayerConfig_Default.asset";

        [MenuItem("Vaultlight/Player/Use Real Player In Open Scene (not saved)")]
        public static void UseRealPlayer()
        {
            var target = Object.FindAnyObjectByType<GuardTarget>();
            if (target == null) { EditorUtility.DisplayDialog("Vaultlight", "No GuardTarget (player) in the open scene.", "OK"); return; }
            var player = target.gameObject;
            if (player.GetComponent<PlayerController>() != null) { Debug.Log("[PlayerSetupMenu] Player already set up."); return; }

            var cfg = AssetDatabase.LoadAssetAtPath<PlayerConfig>(PlayerConfigPath);
            int occ = LayerMask.NameToLayer("Occluders");

            Undo.SetCurrentGroupName("Use real player");
            var mover = player.GetComponent<DebugPlayerMover>();
            if (mover != null) Undo.DestroyObjectImmediate(mover);
            var sampler = player.GetComponent<SimpleLightSampler>();
            if (sampler != null) Undo.DestroyObjectImmediate(sampler);

            Undo.AddComponent<PlayerInputReader>(player);
            Undo.AddComponent<PlayerGadgets>(player);
            Undo.AddComponent<PlayerController>(player).Setup(cfg, player.transform.Find("Visual"));
            Undo.AddComponent<PlayerVisibility>(player).Setup(cfg, occ >= 0 ? 1 << occ : 1);
            Undo.AddComponent<PlayerNoise>(player);
            Undo.AddComponent<Interactor>(player);
            Undo.AddComponent<CoinThrower>(player);
            Undo.AddComponent<EmpGadget>(player);
            Undo.AddComponent<PlayerCarry>(player);

            var fuse = GameObject.Find("FuseBox");
            if (fuse != null && fuse.GetComponent<FuseBoxInteractable>() == null) Undo.AddComponent<FuseBoxInteractable>(fuse);

            EditorSceneManager.MarkSceneDirty(player.scene);
            Debug.Log($"[PlayerSetupMenu] Real player on '{player.name}'" + (fuse != null ? ", FuseBox usable" : "") +
                      ". Scene NOT saved: press Play to try it, Ctrl/Cmd+Z or reload the scene to undo.");
        }
    }
}
