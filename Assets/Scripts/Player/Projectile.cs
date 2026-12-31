using UnityEngine;

namespace Adventurer2D
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Projectile : MonoBehaviour
    {
        public float speed = 16f;
        public int damage = 1;
        public float lifetime = 1.5f;
        public bool isPlayerBullet = true;
        public bool isPinkParryable = false;
        public bool isBossFireball = false;
        public bool isPowerAttack = false;

        private Vector2 _direction = Vector2.right;
        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private float _timer;
        private float _animTimer;
        private int _frame;
        private float _emberTimer;

        private static Sprite[] _playerFrames;
        private static Sprite[] _enemyFrames;
        private static Sprite _particleSprite;

        private static Sprite GetParticleSprite()
        {
            if (_particleSprite == null)
            {
                _particleSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            }
            return _particleSprite;
        }

        public void Init(Vector2 dir, bool fromPlayer, bool pinkParryable = false, float customSpeed = -1f, bool bossShot = false, bool powerAttack = false)
        {
            _direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            isPlayerBullet = fromPlayer;
            isPinkParryable = pinkParryable;
            isBossFireball = bossShot;
            isPowerAttack = powerAttack;
            if (isPowerAttack) damage = 6;
            if (customSpeed > 0f) speed = customSpeed;

            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.linearVelocity = _direction * speed;
            _timer = lifetime;

            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null)
            {
                EnsureFrames();
                _sr.sortingOrder = 12;
                _sr.color = isPowerAttack ? new Color(0.25f, 0.78f, 1f, 1f) : (isPinkParryable ? new Color(1f, 0.5f, 0.9f, 1f) : Color.white);
                _sr.sprite = GetCurrentFrames()[0];
            }

            // Rotate so tail (on the left of the sprite) points opposite to travel direction
            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            float scale = isPowerAttack ? 2.0f : (isBossFireball ? 1.55f : 1.0f);
            transform.localScale = Vector3.one * scale;

            // Keep collider matched to the fireball core
            var col = GetComponent<CircleCollider2D>();
            if (col != null)
            {
                col.radius = 0.22f;
                col.offset = new Vector2(0.12f, 0f);
            }

            AudioManager.Instance?.PlayWhoosh();
        }

        private Sprite[] GetCurrentFrames() => isPlayerBullet ? _playerFrames : _enemyFrames;

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            // 4-frame animation
            _animTimer += Time.deltaTime;
            if (_animTimer >= 0.06f)
            {
                _animTimer = 0f;
                var frames = GetCurrentFrames();
                _frame = (_frame + 1) % frames.Length;
                if (_sr != null) _sr.sprite = frames[_frame];
            }

            // Small ember trail
            _emberTimer -= Time.deltaTime;
            if (_emberTimer <= 0f)
            {
                _emberTimer = 0.05f;
                SpawnEmber();
            }
        }

        private void SpawnEmber()
        {
            var e = new GameObject("Ember");
            e.transform.position = transform.position - (Vector3)(_direction * 0.25f) + (Vector3)(Random.insideUnitCircle * 0.1f);
            var sr = e.AddComponent<SpriteRenderer>();
            sr.sprite = GetParticleSprite();
            sr.color = isPlayerBullet ? new Color(1f, 0.65f, 0.15f, 0.85f) : new Color(0.78f, 0.3f, 1f, 0.85f);
            sr.sortingOrder = 11;
            e.transform.localScale = Vector3.one * (isBossFireball ? 0.22f : 0.14f);
            Destroy(e, 0.18f);
        }

        private void SpawnImpactBurst()
        {
            AudioManager.Instance?.PlayImpact();
            for (int i = 0; i < 6; i++)
            {
                var p = new GameObject("FireBurst");
                p.transform.position = transform.position;
                var sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = GetParticleSprite();
                sr.color = isPlayerBullet
                    ? (i % 2 == 0 ? new Color(1f, 0.9f, 0.3f) : new Color(1f, 0.35f, 0.05f))
                    : (i % 2 == 0 ? new Color(0.9f, 0.6f, 1f) : new Color(0.55f, 0.15f, 0.9f));
                sr.sortingOrder = 13;
                p.transform.localScale = Vector3.one * (isBossFireball ? 0.32f : 0.2f);
                var rb = p.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.linearVelocity = Random.insideUnitCircle.normalized * Random.Range(2.5f, 5.5f);
                Destroy(p, 0.22f);
            }
        }

        public void Parried()
        {
            AudioManager.Instance?.PlayParry();
            SpawnImpactBurst();
            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.isTrigger && !other.CompareTag("Enemy") && !other.CompareTag("Player"))
                return;

            if (isPlayerBullet)
            {
                var enemy = other.GetComponentInParent<EnemyBase>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage, _direction);
                    SpawnImpactBurst();
                    if (!isPowerAttack) Destroy(gameObject); // Power attack pierces normal minions
                    return;
                }
                var boss = other.GetComponentInParent<BossController>();
                if (boss != null)
                {
                    boss.TakeDamage(damage, isPowerAttack);
                    SpawnImpactBurst();
                    Destroy(gameObject);
                    return;
                }
                if (!other.CompareTag("Player") && !other.isTrigger)
                {
                    SpawnImpactBurst();
                    Destroy(gameObject);
                }
            }
            else
            {
                if (other.TryGetComponent<PlayerController>(out var player))
                {
                    player.TakeDamage(damage);
                    SpawnImpactBurst();
                    Destroy(gameObject);
                    return;
                }
                if (!other.CompareTag("Enemy") && !other.isTrigger)
                {
                    SpawnImpactBurst();
                    Destroy(gameObject);
                }
            }
        }

        private static void EnsureFrames()
        {
            bool valid = _playerFrames != null && _playerFrames.Length == 4 && _playerFrames[0] != null
                      && _enemyFrames != null && _enemyFrames.Length == 4 && _enemyFrames[0] != null;
            if (valid) return;
            _playerFrames = new Sprite[4];
            _enemyFrames = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                _playerFrames[i] = BuildFireballSprite(i, true);
                _enemyFrames[i] = BuildFireballSprite(i, false);
            }
        }

        private static Sprite BuildFireballSprite(int frame, bool isPlayer)
        {
            int w = 24, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color core = isPlayer ? new Color(1f, 0.98f, 0.65f) : new Color(0.95f, 0.78f, 1f);
            Color mid = isPlayer ? new Color(1f, 0.52f, 0.08f) : new Color(0.68f, 0.2f, 0.95f);
            Color edge = isPlayer ? new Color(0.85f, 0.14f, 0.05f) : new Color(0.35f, 0.06f, 0.58f);

            float cx = 15f, cy = 8f;
            float flicker = Mathf.Sin(frame * 1.57f) * 1.2f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = (y - cy) * 1.15f;

                    // Short tail pointing left (negative X)
                    float dist;
                    if (dx < 0f)
                    {
                        float tailWidth = Mathf.Clamp01(1f + dx / 13f);
                        float wave = Mathf.Sin(dx * 0.6f + frame * 1.4f) * 0.7f;
                        dist = Mathf.Abs(dy + wave) / Mathf.Max(0.25f, tailWidth) + Mathf.Abs(dx) * 0.28f;
                    }
                    else
                    {
                        dist = Mathf.Sqrt(dx * dx + dy * dy);
                    }

                    if (dist < 2.6f) tex.SetPixel(x, y, core);
                    else if (dist < 4.8f + flicker * 0.35f) tex.SetPixel(x, y, mid);
                    else if (dist < 6.4f + flicker * 0.45f) tex.SetPixel(x, y, edge);
                    else tex.SetPixel(x, y, Color.clear);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
        }
    }
}
