// AI-assisted: Claude, 2026-12-13; reviewed by Emrecan Garip
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vaultlight.AI;

namespace Vaultlight.Presentation
{
    /// <summary>
    /// "Am I hidden?" must never be a guess (Mark of the Ninja, heresy one).
    ///  • Player rim/visor glows when lit, goes dim in shadow; a soft ring under the player shows it too.
    ///  • Screen vignette closes in and desaturates in shadow, heat level tints it red.
    ///  • Caught: hit-stop, camera shake, red flash.
    /// </summary>
    public class StealthFeedback : MonoBehaviour
    {
        [SerializeField] GuardTarget _player;
        [SerializeField] Renderer[] _glowRenderers;
        [SerializeField] Color _glowColor = new Color(0.2f, 0.9f, 1f);
        [SerializeField] Volume _volume;
        [SerializeField] float _hiddenThreshold = 0.35f;

        Vignette _vignette;
        ColorAdjustments _color;
        Transform _ring;
        Material _ringMat;
        MaterialPropertyBlock _mpb;
        float _vis, _flash;

        public bool IsHidden => _player != null && (_player.IsHidden || _player.LightValue < _hiddenThreshold);

        public void Setup(GuardTarget player, Renderer[] glow, Volume volume)
        {
            _player = player; _glowRenderers = glow; _volume = volume;
        }

        void Start()
        {
            _mpb = new MaterialPropertyBlock();
            if (_volume != null && _volume.profile != null)
            {
                _volume.profile.TryGet(out _vignette);
                _volume.profile.TryGet(out _color);
            }
            if (_player != null)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(ring.GetComponent<Collider>());
                ring.name = "StealthRing";
                _ring = ring.transform;
                _ring.rotation = Quaternion.Euler(90f, 0f, 0f);
                _ring.localScale = Vector3.one * 1.6f;
                _ringMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = RingTexture() };
                var r = ring.GetComponent<Renderer>();
                r.sharedMaterial = _ringMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        void OnEnable() => GuardEvents.PlayerCaught += OnCaught;
        void OnDisable() => GuardEvents.PlayerCaught -= OnCaught;

        void OnCaught(GuardBrain g)
        {
            _flash = 1f;
            if (IsoCameraRig.Instance != null) IsoCameraRig.Instance.Shake(1.2f);
            StartCoroutine(HitStop());
        }

        System.Collections.IEnumerator HitStop()
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(0.14f);
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (_player == null) return;
            float target = IsHidden ? 0f : 1f;
            _vis = Mathf.MoveTowards(_vis, target, Time.unscaledDeltaTime * 4f);
            _flash = Mathf.MoveTowards(_flash, 0f, Time.unscaledDeltaTime * 1.6f);

            if (_glowRenderers != null)
                foreach (var r in _glowRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor("_EmissionColor", _glowColor * Mathf.Lerp(0.15f, 3.5f, _vis));
                    _mpb.SetColor("_BaseColor", Color.Lerp(_glowColor * 0.3f, _glowColor, _vis));
                    r.SetPropertyBlock(_mpb);
                }

            if (_ring != null)
            {
                _ring.position = _player.Position + Vector3.up * 0.05f;
                _ringMat.color = Color.Lerp(new Color(0.3f, 0.4f, 1f, 0.25f), new Color(1f, 0.85f, 0.4f, 0.55f), _vis);
                _ring.gameObject.SetActive(!_player.IsHidden);
            }

            float heat = (int)AlertDirector.Level / 3f;
            if (_vignette != null)
            {
                _vignette.intensity.Override(Mathf.Lerp(0.48f, 0.3f, _vis) + _flash * 0.25f);
                _vignette.color.Override(Color.Lerp(Color.Lerp(new Color(0.02f, 0.03f, 0.08f), new Color(0.35f, 0f, 0f), heat), Color.red, _flash));
            }
            if (_color != null)
                _color.saturation.Override(Mathf.Lerp(-35f, -5f, _vis) + _flash * 30f);
        }

        static Texture2D RingTexture()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.18f) + Mathf.Clamp01(0.35f - d) * 0.6f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }
    }
}
