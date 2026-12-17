// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Vaultlight.AI;

namespace Vaultlight.Level.EditorTools
{
    /// <summary>Renders review screenshots of Museum.unity and the guard poses into Art/Previews (menu or batch).</summary>
    public static class MuseumPreview
    {
        const string Out = "Assets/_Project/Art/Previews";

        [MenuItem("Vaultlight/Karahan/Render Previews", priority = 20)]
        public static void Render()
        {
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene(MuseumSceneBuilder.MuseumScene, OpenSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            Physics.SyncTransforms();

            // overview + areas
            Shot("01_overview", new Vector3(30, 34, -30), new Vector3(0, 0, 0), 42);
            Shot("02_central_hall", new Vector3(10, 9, -14), new Vector3(0, 0.5f, 2), 55);
            Shot("03_west_wing", new Vector3(-6, 8, -2), new Vector3(-14, 0, 6), 55);
            Shot("04_east_wing", new Vector3(22, 8, -14), new Vector3(14, 0, -2), 55);
            Shot("05_loading_dock_exit", new Vector3(8, 6, 6), new Vector3(14, 0.5f, 12.5f), 55);

            // relics on pedestals
            var prefabs = new GameObject[3];
            for (int i = 0; i < 3; i++) prefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(RelicModelBuilder.Paths[i]);
            var spawned = new System.Collections.Generic.List<GameObject>();
            int[] peds = { 3, 1, 5 };
            for (int i = 0; i < 3; i++)
            {
                var ped = GameObject.Find($"Pedestal_P{peds[i]}"); var pt = ped.transform.Find("RelicPoint");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i]); go.transform.position = pt.position; spawned.Add(go);
                var p = pt.position;
                Shot($"06_relic_{i}", p + new Vector3(-0.9f, 0.55f, 1.3f), p + Vector3.up * 0.3f, 38);
            }

            // props
            var fuse = GameObject.Find("FuseBox").transform.position;
            Shot("07_fusebox", fuse + new Vector3(1.0f, 0.2f, -2.4f), fuse, 40);
            var swT = GameObject.Find("LightSwitch_Central Hall").transform; var sw = swT.position;
            Shot("08_switch", sw + swT.forward * 1.5f + swT.right * 0.45f + Vector3.up * 0.1f, sw, 35);
            var plate = GameObject.Find("PressurePlate").transform.position;
            Shot("09_plate", plate + new Vector3(1.6f, 1.6f, -1.6f), plate, 40);
            foreach (var s in spawned) Object.DestroyImmediate(s);

            // guards in play-ish view
            var g = GameObject.Find("Ilse"); if (g) { var gp = g.transform.position; Shot("10_guard_ingame", gp + new Vector3(3.5f, 2.5f, -3.5f), gp, 45); }

            GuardSheet();
            Debug.Log("[Vaultlight/Karahan] Previews written to " + Out);
        }

        static void GuardSheet()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.2f; sun.transform.rotation = Quaternion.Euler(40, -30, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.position = new Vector3(0, -0.05f, 0); floor.transform.localScale = new Vector3(14, 0.1f, 5);
            floor.GetComponent<Renderer>().sharedMaterial = Vaultlight.AI.EditorTools.VaultlightLook.Lit("PreviewFloor", new Color(0.25f, 0.25f, 0.3f), 0.2f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuardRigBuilder.PrefabPath);
            var clips = new[] { "Idle:0.0", "Walk:0.18", "Walk:0.43", "Run:0.12", "Run:0.37", "LookAround:0.25", "LookAround:0.75" };
            float x = -5.4f;
            foreach (var c in clips)
            {
                var parts = c.Split(':');
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"Assets/_Project/Art/Animation/Guard_{parts[0]}.anim");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = new Vector3(x, 0, 0); go.transform.rotation = Quaternion.Euler(0, 30, 0);
                clip.SampleAnimation(go, float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) * clip.length);
                x += 1.8f;
            }
            Shot("11_guard_poses", new Vector3(0, 1.3f, -9.5f), new Vector3(0, 0.95f, 0), 40, noPost: true);
        }

        static void Shot(string name, Vector3 pos, Vector3 look, float fov, bool noPost = false)
        {
            var go = new GameObject("PreviewCam");
            var cam = go.AddComponent<Camera>();
            cam.transform.position = pos; cam.transform.LookAt(look);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.015f, 0.02f, 0.04f);
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = !noPost;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
        }
    }
}
