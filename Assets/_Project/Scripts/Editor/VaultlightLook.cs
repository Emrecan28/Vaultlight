// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Vaultlight.AI.EditorTools
{
    /// <summary>
    /// Art direction in code until Karahan's assets land: URP pipeline + post-processing profile
    /// ("night museum": ACES, warm bloom on lamps, cold shadows, vignette, light grain) and a library of
    /// procedural materials (marble, parquet, plaster, carpet, brass, glass, paintings).
    /// Everything is saved under Assets/_Project/Art/Generated so scenes keep their references.
    /// </summary>
    public static class VaultlightLook
    {
        const string Dir = "Assets/_Project/Art/Generated";

        // ---------------- pipeline ----------------

        public static VolumeProfile EnsurePipeline()
        {
            Directory.CreateDirectory(Dir);
            AssetDatabase.Refresh();

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"{Dir}/Vaultlight_URP.asset");
            if (asset == null)
            {
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, $"{Dir}/Vaultlight_URP_Renderer.asset");
                asset = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(asset, $"{Dir}/Vaultlight_URP.asset");
            }
            asset.supportsHDR = true;
            asset.msaaSampleCount = 4;
            asset.shadowDistance = 60f;
            var so = new SerializedObject(asset);
            SetBool(so, "m_AdditionalLightShadowsSupported", true);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 8);
            SetInt(so, "m_MainLightShadowmapResolution", 4096);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 4096);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            if (GraphicsSettings.defaultRenderPipeline != asset)
            {
                GraphicsSettings.defaultRenderPipeline = asset;
                Debug.Log("[Vaultlight] URP enabled.");
            }
            int q = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null; // use the default (ours) on every level
            }
            QualitySettings.SetQualityLevel(q, false);

            var profilePath = $"{Dir}/Vaultlight_Night.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);

                var tm = profile.Add<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
                var bloom = profile.Add<Bloom>();
                bloom.threshold.Override(0.95f); bloom.intensity.Override(1.1f); bloom.scatter.Override(0.7f);
                bloom.tint.Override(new Color(1f, 0.9f, 0.75f));
                var vig = profile.Add<Vignette>();
                vig.intensity.Override(0.32f); vig.smoothness.Override(0.5f); vig.color.Override(new Color(0.02f, 0.03f, 0.08f));
                var ca = profile.Add<ColorAdjustments>();
                ca.postExposure.Override(0.45f); ca.contrast.Override(18f); ca.saturation.Override(-5f);
                ca.colorFilter.Override(new Color(0.94f, 0.96f, 1.04f));
                var smh = profile.Add<ShadowsMidtonesHighlights>();
                smh.shadows.Override(new Vector4(0.85f, 0.92f, 1.15f, 0f));
                smh.highlights.Override(new Vector4(1.1f, 1.0f, 0.88f, 0f));
                var grain = profile.Add<FilmGrain>(); grain.intensity.Override(0.15f); grain.response.Override(0.8f);
                var chrom = profile.Add<ChromaticAberration>(); chrom.intensity.Override(0.06f);
                foreach (var c in profile.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, profile); }
                EditorUtility.SetDirty(profile);
            }
            AssetDatabase.SaveAssets();
            return profile;
        }

        static void SetBool(SerializedObject so, string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
        static void SetInt(SerializedObject so, string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }

        // ---------------- materials ----------------

        public static Material Lit(string name, Color color, float smooth = 0.4f, float metal = 0f,
                                   Texture2D tex = null, Vector2? tiling = null, Color? emission = null)
        {
            string path = $"{Dir}/M_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Glass()
        {
            var m = Lit("Glass", new Color(0.75f, 0.9f, 1f, 0.18f), 0.95f, 0f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        public static Material Unlit(string name, Color color)
        {
            string path = $"{Dir}/M_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color);
            return m;
        }

        // ---------------- procedural textures ----------------

        public static Texture2D Tex(string name, int size, System.Func<float, float, Color> f)
        {
            string path = $"{Dir}/T_{name}.asset";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = f((float)x / size, (float)y / size);
            t.SetPixels(px);
            t.Apply(true);
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        static float N(float x, float y, float s) => Mathf.PerlinNoise(x * s + 13.1f, y * s + 7.7f);
        static float Fbm(float x, float y, float s) => N(x, y, s) * 0.5f + N(x, y, s * 2f) * 0.3f + N(x, y, s * 4f) * 0.2f;

        public static Texture2D Marble() => Tex("MarbleChecker", 512, (u, v) =>
        {
            bool dark = ((int)(u * 2) + (int)(v * 2)) % 2 == 1;
            float vein = Mathf.Pow(Mathf.Abs(Mathf.Sin((u + v * 0.6f + Fbm(u, v, 6f) * 0.9f) * 18f)), 10f);
            Color a = dark ? new Color(0.13f, 0.15f, 0.14f) : new Color(0.86f, 0.84f, 0.79f);
            Color veinC = dark ? new Color(0.45f, 0.45f, 0.42f) : new Color(0.55f, 0.53f, 0.5f);
            float grout = (Mathf.Min(u * 2 % 1f, v * 2 % 1f) < 0.006f) ? 0.6f : 1f;
            return Color.Lerp(a, veinC, vein * 0.55f) * (0.92f + Fbm(u, v, 20f) * 0.12f) * grout;
        });

        public static Texture2D Parquet() => Tex("Parquet", 512, (u, v) =>
        {
            int row = (int)(v * 16);
            float off = (row % 2) * 0.25f;
            int plank = (int)((u + off) * 4);
            float h = Mathf.Repeat(Mathf.Sin(plank * 12.9898f + row * 78.233f) * 43758.5453f, 1f);
            float grain = Mathf.Sin((u * 4 + off) * 220f + N(u, v, 8f) * 6f) * 0.5f + 0.5f;
            Color baseC = Color.Lerp(new Color(0.28f, 0.16f, 0.08f), new Color(0.45f, 0.27f, 0.13f), h);
            float seam = ((v * 16) % 1f < 0.04f || ((u + off) * 4) % 1f < 0.01f) ? 0.55f : 1f;
            return baseC * (0.88f + grain * 0.12f) * seam;
        });

        public static Texture2D Plaster() => Tex("Plaster", 256, (u, v) =>
            new Color(0.78f, 0.72f, 0.62f) * (0.9f + Fbm(u, v, 12f) * 0.15f));

        public static Texture2D Carpet() => Tex("Carpet", 256, (u, v) =>
        {
            float border = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
            Color c = new Color(0.36f, 0.05f, 0.07f);
            if (border < 0.08f) c = new Color(0.55f, 0.38f, 0.12f);
            float d = Mathf.Abs(Mathf.Repeat(u * 6, 1) - 0.5f) + Mathf.Abs(Mathf.Repeat(v * 6, 1) - 0.5f);
            if (border >= 0.08f && Mathf.Abs(d - 0.35f) < 0.03f) c = new Color(0.5f, 0.12f, 0.1f);
            return c * (0.9f + N(u, v, 60f) * 0.15f);
        });

        public static Texture2D Concrete() => Tex("Concrete", 256, (u, v) =>
            new Color(0.32f, 0.33f, 0.34f) * (0.8f + Fbm(u, v, 9f) * 0.35f));

        public static Texture2D Hazard() => Tex("Hazard", 128, (u, v) =>
            Mathf.Repeat((u + v) * 4f, 1f) < 0.5f ? new Color(0.95f, 0.75f, 0.1f) : new Color(0.05f, 0.05f, 0.05f));

        /// <summary>Abstract "paintings": six seeded landscapes / compositions.</summary>
        public static Texture2D Painting(int seed) => Tex("Painting" + seed, 128, (u, v) =>
        {
            var rnd = new System.Random(seed * 977);
            Color sky = Color.HSVToRGB((float)rnd.NextDouble(), 0.45f, 0.75f);
            Color land = Color.HSVToRGB((float)rnd.NextDouble(), 0.55f, 0.35f);
            Color sun = Color.HSVToRGB((float)rnd.NextDouble(), 0.6f, 1f);
            float horizon = 0.35f + (float)rnd.NextDouble() * 0.25f + Mathf.Sin(u * 7f + seed) * 0.04f;
            float sx = 0.2f + (float)rnd.NextDouble() * 0.6f, sy = 0.6f + (float)rnd.NextDouble() * 0.25f;
            Color c = v > horizon ? Color.Lerp(sky * 0.7f, sky, v) : Color.Lerp(land * 0.6f, land, v / horizon);
            if (Vector2.Distance(new Vector2(u, v), new Vector2(sx, sy)) < 0.09f) c = sun;
            return c * (0.85f + N(u, v, 40f) * 0.2f);
        });
    }
}
