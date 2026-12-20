// AI-assisted: Claude, 2026-12-19; reviewed by Emrecan Garip
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>
    /// Safety net for the build: if the scene has no baked NavMesh (the baked asset is not in the repository),
    /// bake one at load from the level's colliders, then restart every NavMeshAgent so guards can walk.
    /// Does nothing when a NavMesh already exists.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public class NavMeshBootstrap : MonoBehaviour
    {
        void Awake()
        {
            if (NavMesh.CalculateTriangulation().vertices.Length > 0) return;
            foreach (var t in FindObjectsByType<GuardTarget>(FindObjectsSortMode.None)) Ignore(t.gameObject);
            foreach (var g in FindObjectsByType<GuardBrain>(FindObjectsSortMode.None)) Ignore(g.gameObject);

            var surface = gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.ignoreNavMeshAgent = true;
            surface.ignoreNavMeshObstacle = true;
            surface.BuildNavMesh();

            int n = 0;
            foreach (var a in FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
            {
                if (!a.enabled) continue;
                a.enabled = false; a.enabled = true;
                if (NavMesh.SamplePosition(a.transform.position, out var hit, 3f, NavMesh.AllAreas)) a.Warp(hit.position);
                n++;
            }
            StartCoroutine(RestartPatrols());
            Debug.Log($"[NavMeshBootstrap] No baked NavMesh; built one at runtime, restarted {n} agents.");
        }

        System.Collections.IEnumerator RestartPatrols()
        {
            yield return null; // after every guard's Start
            foreach (var g in FindObjectsByType<GuardBrain>(FindObjectsSortMode.None)) g.ResetToStart();
        }

        static void Ignore(GameObject go)
        {
            if (go.GetComponent<NavMeshModifier>() == null) go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }
    }
}
