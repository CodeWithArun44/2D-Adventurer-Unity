using UnityEngine;

namespace Adventurer2D
{
    public class EnemyFlyer : EnemyBase
    {
        public float hoverAmplitude = 0.6f;
        public float hoverSpeed = 2.5f;
        public float shootInterval = 2.2f;
        public float aggroRange = 12f;

        private float _shootTimer;
        private int _shotCount;

        protected override void Awake()
        {
            base.Awake();
            Rb.gravityScale = 0f;
            _shootTimer = Random.Range(0.5f, shootInterval);
        }

        protected override void Update()
        {
            base.Update();
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            float y = SpawnPos.y + Mathf.Sin(Time.time * hoverSpeed) * hoverAmplitude;
            transform.position = new Vector3(transform.position.x, y, transform.position.z);

            var player = FindFirstObjectByType<PlayerController>();
            if (player == null || projectilePrefab == null) return;

            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist <= aggroRange)
            {
                _shootTimer -= Time.deltaTime;
                if (_shootTimer <= 0f)
                {
                    _shootTimer = shootInterval;
                    _shotCount++;
                    bool isPink = (_shotCount % 3 == 0);
                    Vector2 dir = (player.transform.position - transform.position).normalized;
                    var go = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
                    go.GetComponent<Projectile>()?.Init(dir, false, isPink, 8f);
                }
            }
        }
    }
}
