// AI-assisted: Claude, 2026-12-17; reviewed by Karahan Yüce
using UnityEngine;
using UnityEngine.InputSystem;

namespace Vaultlight.Level
{
    /// <summary>Put on the player. Shows a "Press E" prompt for the nearest usable level object and triggers it on E.
    /// Replace or call <see cref="LevelInteractable.Interact"/> from the final PlayerController if preferred.</summary>
    public class LevelInteractor : MonoBehaviour
    {
        [SerializeField] Key _key = Key.E;
        LevelInteractable _near;
        GUIStyle _style;

        void Update()
        {
            _near = null;
            float best = float.MaxValue;
            foreach (var i in LevelInteractable.All)
            {
                if (i == null || !i.CanInteract) continue;
                float d = (i.transform.position - transform.position).sqrMagnitude;
                if (d < i.Range * i.Range && d < best) { best = d; _near = i; }
            }
            var kb = Keyboard.current;
            if (_near != null && kb != null && kb[_key].wasPressedThisFrame) _near.Interact(gameObject);
        }

        void OnGUI()
        {
            if (_near == null) return;
            if (_style == null)
                _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold };
            var r = new Rect(Screen.width * 0.5f - 160, Screen.height * 0.78f, 320, 36);
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white; GUI.Label(r, $"Press {_key}: {_near.Prompt}", _style);
        }
    }
}
