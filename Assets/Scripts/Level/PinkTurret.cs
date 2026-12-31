using UnityEngine;

namespace Adventurer2D
{
    public class PinkTurret : MonoBehaviour
    {
        public GameObject projectilePrefab;
        public float interval = 2.0f;
        private float _timer;

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            _timer -= Time.deltaTime;
            if (_timer <= 0f && projectilePrefab != null)
            {
                _timer = interval;
                var go = Instantiate(projectilePrefab, transform.position + Vector3.left * 0.6f, Quaternion.identity);
                go.GetComponent<Projectile>()?.Init(Vector2.left, false, true, 5.5f);
            }
        }
    }
}
