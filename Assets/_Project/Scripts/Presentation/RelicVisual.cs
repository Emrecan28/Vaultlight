// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.Presentation
{
    /// <summary>A relic: slowly turning, floating, glowing, with its own warm light (it lights the player
    /// who steals it — a deliberate risk). Collected by touch through <see cref="Collected"/>.</summary>
    public class RelicVisual : MonoBehaviour
    {
        public string relicName = "Relic";
        public int value = 1000;
        public static event System.Action<RelicVisual> Collected;

        Vector3 _base;
        float _seed;

        void Start() { _base = transform.position; _seed = Random.value * 10f; }

        void Update()
        {
            transform.position = _base + Vector3.up * Mathf.Sin(Time.time * 1.8f + _seed) * 0.08f;
            transform.Rotate(0f, 50f * Time.deltaTime, 0f, Space.World);
        }

        public void Collect()
        {
            Collected?.Invoke(this);
            Destroy(gameObject);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Collected = null;

        /// <summary>Builds a procedural relic (no art yet). index 0 Sun Disk, 1 Glass Crown, 2 Bronze Owl.</summary>
        public static GameObject Build(int index, Vector3 pos)
        {
            string[] names = { "Sun Disk", "Glass Crown", "Bronze Owl" };
            Color[] cols = { new Color(1f, 0.72f, 0.2f), new Color(0.5f, 0.9f, 1f), new Color(0.85f, 0.5f, 0.25f) };
            int i = Mathf.Abs(index) % 3;
            var root = new GameObject("Relic_" + names[i]);
            root.transform.position = pos;
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(lit);
            mat.SetColor("_BaseColor", cols[i]);
            mat.color = cols[i];
            mat.SetFloat("_Metallic", 0.9f);
            mat.SetFloat("_Smoothness", 0.85f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", cols[i] * 2.2f);

            void Part(PrimitiveType t, Vector3 lp, Vector3 ls, Vector3 le)
            {
                var p = GameObject.CreatePrimitive(t);
                Object.Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(root.transform, false);
                p.transform.localPosition = lp; p.transform.localScale = ls; p.transform.localEulerAngles = le;
                p.GetComponent<Renderer>().sharedMaterial = mat;
            }
            switch (i)
            {
                case 0: Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.55f, 0.03f, 0.55f), new Vector3(90, 0, 0));
                        Part(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.22f, Vector3.zero); break;
                case 1: for (int k = 0; k < 6; k++)
                            Part(PrimitiveType.Cube, Quaternion.Euler(0, k * 60, 0) * new Vector3(0, 0, 0.18f),
                                 new Vector3(0.07f, 0.25f, 0.07f), new Vector3(0, k * 60, 0));
                        Part(PrimitiveType.Cylinder, new Vector3(0, -0.1f, 0), new Vector3(0.42f, 0.03f, 0.42f), Vector3.zero); break;
                default: Part(PrimitiveType.Sphere, new Vector3(0, -0.05f, 0), new Vector3(0.3f, 0.36f, 0.28f), Vector3.zero);
                         Part(PrimitiveType.Sphere, new Vector3(0, 0.18f, 0), Vector3.one * 0.22f, Vector3.zero); break;
            }
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.type = LightType.Point; light.range = 3.2f; light.intensity = 2.2f; light.color = cols[i];

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = 0.9f;
            var rv = root.AddComponent<RelicVisual>();
            rv.relicName = names[i];
            return root;
        }
    }
}
