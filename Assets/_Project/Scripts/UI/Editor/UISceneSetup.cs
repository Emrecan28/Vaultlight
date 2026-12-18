// AI-assisted: Claude, 2026-12-17; reviewed by Muhammed Nebil Arslan
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vaultlight.UI.EditorTools
{
    /// <summary>Menu item for Museum.unity and personal test scenes: adds the UI + audio layer in one click.</summary>
    public static class UISceneSetup
    {
        [MenuItem("Vaultlight/Add UI + Audio to Open Scene", priority = 20)]
        public static void AddToOpenScene()
        {
            if (Object.FindAnyObjectByType<VaultlightUI>() != null)
            {
                Debug.Log("[Vaultlight] This scene already has a VaultlightUI.");
                return;
            }
            var go = new GameObject("VaultlightUI");
            go.AddComponent<VaultlightUI>();
            Undo.RegisterCreatedObjectUndo(go, "Add Vaultlight UI");
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[Vaultlight] Added VaultlightUI (HUD, guard widgets, subtitles, menus, rank screen, music, SFX). Press Play.");
        }
    }
}
