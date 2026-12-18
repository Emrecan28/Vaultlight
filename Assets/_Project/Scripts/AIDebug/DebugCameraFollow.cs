// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using UnityEngine;

namespace Vaultlight.AI.DebugTools
{
    /// <summary>Test-scene camera: fixed ~55° top-down follow (Cinemachine replaces it in Museum.unity).</summary>
    public class DebugCameraFollow : MonoBehaviour
    {
        public Transform target;
        [SerializeField] float _pitch = 55f, _distance = 22f, _smooth = 8f;

        void LateUpdate()
        {
            if (target == null) return;
            var rot = Quaternion.Euler(_pitch, 0f, 0f);
            Vector3 goal = target.position - rot * Vector3.forward * _distance;
            transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-_smooth * Time.deltaTime));
            transform.rotation = rot;
        }
    }
}
