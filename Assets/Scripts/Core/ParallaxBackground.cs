using UnityEngine;

namespace Adventurer2D
{
    public class ParallaxBackground : MonoBehaviour
    {
        public Transform cam;
        [Range(0f, 1f)] public float parallaxFactor = 0.3f;

        private Vector3 _lastCamPos;

        private void Start()
        {
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (cam != null) _lastCamPos = cam.position;
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            Vector3 delta = cam.position - _lastCamPos;
            transform.position += new Vector3(delta.x * parallaxFactor, delta.y * parallaxFactor * 0.5f, 0f);
            _lastCamPos = cam.position;
        }
    }
}
