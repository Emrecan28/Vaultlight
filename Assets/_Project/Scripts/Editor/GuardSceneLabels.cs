// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEditor;
using UnityEngine;
using Vaultlight.AI;

namespace Vaultlight.AI.EditorTools
{
    /// <summary>Scene view: name, state and meter above every guard while playing.</summary>
    static class GuardSceneLabels
    {
        static GUIStyle s_style;

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        static void Draw(GuardBrain g, GizmoType type)
        {
            if (!Application.isPlaying || !g.isActiveAndEnabled) return;
            s_style ??= new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = Color.white } };
            Handles.Label(g.transform.position + Vector3.up * 3f,
                $"{g.GuardName}\n{g.StateId}  {g.Meter:0.00}", s_style);
            if (g.Perception != null && g.Perception.TimeSinceSeen < 30f)
            {
                Handles.color = Color.red;
                Handles.DrawDottedLine(g.transform.position, g.Perception.LastSeenPosition, 3f);
            }
        }
    }
}
