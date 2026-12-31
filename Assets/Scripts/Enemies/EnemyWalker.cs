using UnityEngine;

namespace Adventurer2D
{
    public class EnemyWalker : EnemyBase
    {
        public float moveSpeed = 2.5f;
        public float patrolDistance = 3f;

        private int _dir = 1;

        protected override void Update()
        {
            base.Update();
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            if (transform.position.x > SpawnPos.x + patrolDistance) _dir = -1;
            else if (transform.position.x < SpawnPos.x - patrolDistance) _dir = 1;

            // Edge detection: turn around if no ground ahead
            Vector2 ahead = new Vector2(transform.position.x + _dir * 0.6f, transform.position.y);
            if (!Physics2D.Raycast(ahead, Vector2.down, 1.2f, 1 << 6))
            {
                _dir = -_dir;
            }

            Rb.linearVelocity = new Vector2(_dir * moveSpeed, Rb.linearVelocity.y);
            SetFacing(_dir > 0);
        }
    }
}
