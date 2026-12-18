// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Vaultlight.Presentation;
using L = Vaultlight.AI.EditorTools.VaultlightLook;

namespace Vaultlight.Level.EditorTools
{
    /// <summary>Y5: the three relics as prefabs (Sun Disk, Glass Crown, Bronze Owl). Origin = bottom of the relic,
    /// so RelicSpawner can place them straight onto a pedestal's RelicPoint. Each has a pickup trigger for Kartal's RelicPickup.</summary>
    public static class RelicModelBuilder
    {
        public const string Dir = "Assets/_Project/Art/Prefabs/Relics";
        public static readonly string[] Paths = { Dir + "/Relic_SunDisk.prefab", Dir + "/Relic_GlassCrown.prefab", Dir + "/Relic_BronzeOwl.prefab" };

        static GameObject P(Transform parent, string name, PrimitiveType t, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(t);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        static GameObject Root(string name, string displayName, out Transform model, Color glow, float glowIntensity)
        {
            var root = new GameObject(name);
            model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            // RelicVisual (presentation layer) already floats and turns the relic and is what the heist loop collects.
            var rv = root.AddComponent<RelicVisual>();
            rv.relicName = displayName; rv.value = 1000;
            var trig = root.AddComponent<SphereCollider>(); trig.isTrigger = true; trig.radius = 0.7f; trig.center = new Vector3(0, 0.35f, 0);
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0, 0.45f, 0);
            l.type = LightType.Point; l.range = 2.4f; l.intensity = glowIntensity; l.color = glow; l.shadows = LightShadows.None;
            return root;
        }

        [MenuItem("Vaultlight/Karahan/Build Relic Prefabs (Y5)")]
        public static void Build()
        {
            Directory.CreateDirectory(Dir);
            Save(SunDisk(), Paths[0]);
            Save(GlassCrown(), Paths[1]);
            Save(BronzeOwl(), Paths[2]);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vaultlight/Karahan] Relic prefabs built in " + Dir);
        }

        static void Save(GameObject go, string path) { PrefabUtility.SaveAsPrefabAsset(go, path); Object.DestroyImmediate(go); }

        static GameObject SunDisk()
        {
            var gold = L.Lit("RelicGold", new Color(0.95f, 0.72f, 0.22f), 0.85f, 1f, null, null, new Color(0.35f, 0.22f, 0.04f));
            var core = L.Lit("RelicSunCore", new Color(1f, 0.6f, 0.15f), 0.6f, 0f, null, null, new Color(2.6f, 1.2f, 0.25f));
            var root = Root("Relic_SunDisk", "Sun Disk", out var m, new Color(1f, 0.75f, 0.35f), 1.1f);
            var disc = new GameObject("Disc").transform; disc.SetParent(m, false); disc.localPosition = new Vector3(0, 0.34f, 0);
            P(disc, "Face", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.46f, 0.018f, 0.46f), gold, new Vector3(90, 0, 0));
            P(disc, "Rim", PrimitiveType.Cylinder, new Vector3(0, 0, 0.0f), new Vector3(0.5f, 0.012f, 0.5f), gold, new Vector3(90, 0, 0));
            P(disc, "Core", PrimitiveType.Sphere, new Vector3(0, 0, 0.012f), new Vector3(0.18f, 0.18f, 0.06f), core);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f;
                bool big = i % 2 == 0;
                var ray = P(disc, "Ray" + i, PrimitiveType.Cube, Vector3.zero, new Vector3(0.055f, big ? 0.17f : 0.11f, 0.02f), gold);
                ray.transform.localRotation = Quaternion.Euler(0, 0, a);
                ray.transform.localPosition = Quaternion.Euler(0, 0, a) * new Vector3(0, big ? 0.36f : 0.33f, 0);
            }
            P(m, "Stand", PrimitiveType.Cylinder, new Vector3(0, 0.07f, 0), new Vector3(0.12f, 0.07f, 0.12f), gold);
            P(m, "StandBase", PrimitiveType.Cylinder, new Vector3(0, 0.015f, 0), new Vector3(0.3f, 0.015f, 0.3f), gold);
            return root;
        }

        static GameObject GlassCrown()
        {
            var glass = L.Lit("RelicCrownGlass", new Color(0.35f, 0.72f, 0.95f), 0.95f, 0.1f, null, null, new Color(0.04f, 0.25f, 0.4f));
            var gem = L.Lit("RelicCrownGem", new Color(0.5f, 0.95f, 1f), 0.95f, 0f, null, null, new Color(0.25f, 1.1f, 1.5f));
            var band = L.Lit("RelicCrownBand", new Color(0.55f, 0.7f, 0.85f), 0.9f, 0.6f);
            var root = Root("Relic_GlassCrown", "Glass Crown", out var m, new Color(0.45f, 0.85f, 1f), 1.0f);
            P(m, "Band", PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.36f, 0.06f, 0.36f), band);
            P(m, "BandInner", PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.31f, 0.065f, 0.31f), glass);
            const int N = 9;
            for (int i = 0; i < N; i++)
            {
                float a = i * 360f / N * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                bool tall = i % 2 == 0;
                float h = tall ? 0.3f : 0.2f;
                var spike = P(m, "Spike" + i, PrimitiveType.Cube, dir * 0.17f + new Vector3(0, 0.15f + h * 0.5f, 0), new Vector3(0.045f, h, 0.045f), glass);
                spike.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(-7f, 0, 0) * Quaternion.AngleAxis(45f, Vector3.up);
                P(m, "Gem" + i, PrimitiveType.Sphere, dir * 0.185f + new Vector3(0, 0.15f + h + 0.02f, 0), Vector3.one * (tall ? 0.065f : 0.05f), gem);
            }
            P(m, "StandBase", PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0), new Vector3(0.3f, 0.02f, 0.3f), band);
            return root;
        }

        static GameObject BronzeOwl()
        {
            var bronze = L.Lit("RelicBronze", new Color(0.62f, 0.36f, 0.16f), 0.65f, 0.9f, null, null, new Color(0.12f, 0.06f, 0.02f));
            var dark = L.Lit("RelicBronzeDark", new Color(0.3f, 0.17f, 0.08f), 0.5f, 0.9f);
            var eye = L.Lit("RelicOwlEye", new Color(1f, 0.8f, 0.2f), 0.9f, 0f, null, null, new Color(2.6f, 1.7f, 0.2f));
            var pupil = L.Lit("RelicOwlPupil", new Color(0.03f, 0.02f, 0.01f), 0.9f);
            var root = Root("Relic_BronzeOwl", "Bronze Owl", out var m, new Color(1f, 0.7f, 0.3f), 0.9f);
            P(m, "Base", PrimitiveType.Cylinder, new Vector3(0, 0.025f, 0), new Vector3(0.3f, 0.025f, 0.3f), dark);
            P(m, "Body", PrimitiveType.Sphere, new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.42f, 0.28f), bronze);
            P(m, "Chest", PrimitiveType.Sphere, new Vector3(0, 0.22f, 0.07f), new Vector3(0.2f, 0.28f, 0.14f), dark);
            P(m, "Head", PrimitiveType.Sphere, new Vector3(0, 0.5f, 0.01f), new Vector3(0.28f, 0.22f, 0.24f), bronze);
            foreach (float s in new[] { -1f, 1f })
            {
                P(m, "EyeRing", PrimitiveType.Cylinder, new Vector3(0.062f * s, 0.51f, 0.115f), new Vector3(0.088f, 0.012f, 0.088f), dark, new Vector3(90, 0, 0));
                P(m, "Eye", PrimitiveType.Cylinder, new Vector3(0.062f * s, 0.51f, 0.125f), new Vector3(0.07f, 0.01f, 0.07f), eye, new Vector3(90, 0, 0));
                P(m, "Pupil", PrimitiveType.Sphere, new Vector3(0.062f * s, 0.51f, 0.132f), Vector3.one * 0.032f, pupil);
                var ear = P(m, "EarTuft", PrimitiveType.Cube, new Vector3(0.085f * s, 0.63f, -0.005f), new Vector3(0.05f, 0.1f, 0.04f), bronze);
                ear.transform.localRotation = Quaternion.Euler(0, 0, -18f * s);
                var wing = P(m, "Wing", PrimitiveType.Sphere, new Vector3(0.15f * s, 0.25f, -0.03f), new Vector3(0.09f, 0.34f, 0.2f), dark);
                wing.transform.localRotation = Quaternion.Euler(0, 0, -6f * s);
                P(m, "Foot", PrimitiveType.Cube, new Vector3(0.06f * s, 0.06f, 0.09f), new Vector3(0.07f, 0.04f, 0.1f), dark);
            }
            var beak = P(m, "Beak", PrimitiveType.Cube, new Vector3(0, 0.465f, 0.135f), new Vector3(0.05f, 0.06f, 0.05f), dark);
            beak.transform.localRotation = Quaternion.Euler(30, 0, 45);
            return root;
        }
    }
}
