using UnityEngine;

namespace Adventurer2D
{
    public class EnemyJumper : EnemyBase
    {
        public float jumpForce = 10f;
        public float jumpInterval = 1.8f;
        public float horizontalSpeed = 2.5f;

        private float _timer;

        protected override void Awake()
        {
            base.Awake();
            _timer = Random.Range(0.2f, jumpInterval);
        }

        protected override void Update()
        {
            base.Update();
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            _timer -= Time.deltaTime;
            if (_timer <= 0f && Mathf.Abs(Rb.linearVelocity.y) < 0.05f)
            {
                _timer = jumpInterval;
                var player = FindFirstObjectByType<PlayerController>();
                float dir = 1f;
                if (player != null)
                {
                    dir = player.transform.position.x >= transform.position.x ? 1f : -1f;
                }
                Rb.linearVelocity = new Vector2(dir * horizontalSpeed, jumpForce);
            }
        }
    }
}
