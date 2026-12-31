using UnityEngine;
using UnityEngine.UI;

namespace Adventurer2D
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class EnemyBase : MonoBehaviour
    {
        [Header("Enemy Stats")]
        public int maxHealth = 3;
        public int AreaIndex = 1;
        public float knockbackForce = 5f;
        public bool canBeKnockedBack = true;
        public float characterScale = 1.2f;

        [Header("Ranged Attack")]
        public bool canShoot = true;
        public GameObject projectilePrefab;
        public float shootRange = 10f;
        public float shootCooldown = 2.5f;
        public float warnDuration = 0.5f;
        public float projectileSpeed = 6f;

        private float _shootCooldownTimer;
        private bool _isWarning;

        protected int CurrentHealth;
        protected Rigidbody2D Rb;
        protected Transform Visual;
        protected SpriteRenderer[] VisualRenderers;
        protected SpumAnimatorDriver AnimDriver;
        protected Vector3 SpawnPos;

        private float _flashTimer;
        private Image _hpFill;
        private GameObject _hpCanvas;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Visual = transform.Find("SPUM_Visual");
            if (Visual != null)
            {
                Visual.localScale *= characterScale;
                Visual.localPosition = new Vector3(Visual.localPosition.x, Visual.localPosition.y * characterScale, Visual.localPosition.z);
            }
            if (TryGetComponent<BoxCollider2D>(out var ecol))
            {
                ecol.size *= characterScale;
            }
            VisualRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            AnimDriver = GetComponent<SpumAnimatorDriver>();
            SpawnPos = transform.position;
            CurrentHealth = maxHealth;
            CreateWorldHealthBar();
        }

        private void CreateWorldHealthBar()
        {
            _hpCanvas = new GameObject("HPBar");
            _hpCanvas.transform.SetParent(transform);
            _hpCanvas.transform.localPosition = new Vector3(0f, 0.9f * characterScale, 0f);

            var canvas = _hpCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 20;
            var rt = _hpCanvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1.2f, 0.18f);
            rt.localScale = Vector3.one;

            var bgObj = new GameObject("BG");
            bgObj.transform.SetParent(_hpCanvas.transform, false);
            var bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
            bgImg.rectTransform.anchorMin = Vector2.zero;
            bgImg.rectTransform.anchorMax = Vector2.one;
            bgImg.rectTransform.offsetMin = Vector2.zero;
            bgImg.rectTransform.offsetMax = Vector2.zero;

            var fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(_hpCanvas.transform, false);
            _hpFill = fillObj.AddComponent<Image>();
            _hpFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            _hpFill.color = new Color(0.95f, 0.25f, 0.25f, 1f);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpFill.rectTransform.anchorMin = Vector2.zero;
            _hpFill.rectTransform.anchorMax = Vector2.one;
            _hpFill.rectTransform.offsetMin = new Vector2(0.03f, 0.03f);
            _hpFill.rectTransform.offsetMax = new Vector2(-0.03f, -0.03f);

            _hpCanvas.SetActive(false);
        }

        protected virtual void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                SetVisualColor(_flashTimer > 0f ? new Color(1f, 0.4f, 0.4f, 1f) : Color.white);
            }

            UpdateRangedAttack();
        }

        private void UpdateRangedAttack()
        {
            if (!canShoot || AreaIndex == 0 || projectilePrefab == null || _isWarning) return;
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsVictory)) return;

            _shootCooldownTimer -= Time.deltaTime;
            if (_shootCooldownTimer > 0f) return;

            var player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;

            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist > shootRange) return;

            if (Camera.main != null)
            {
                Vector3 vp = Camera.main.WorldToViewportPoint(transform.position);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return;
            }

            foreach (var cp in FindObjectsByType<CheckpointFlag>(FindObjectsSortMode.None))
            {
                if (Vector2.Distance(transform.position, cp.transform.position) <= 3f) return;
            }

            Vector2 from = (Vector2)transform.position + Vector2.up * 0.35f;
            Vector2 to = (Vector2)player.transform.position + Vector2.up * 0.35f;
            if (Physics2D.Linecast(from, to, 1 << 6).collider != null) return;

            StartCoroutine(WarnAndShoot(player));
        }

        private System.Collections.IEnumerator WarnAndShoot(PlayerController player)
        {
            _isWarning = true;
            SetFacing(player.transform.position.x > transform.position.x);
            SetVisualColor(new Color(1f, 0.25f, 0.25f, 1f));
            yield return new WaitForSeconds(warnDuration);
            SetVisualColor(Color.white);

            if (gameObject.activeInHierarchy && player != null)
            {
                for (int b = 0; b < 3; b++)
                {
                    if (!gameObject.activeInHierarchy || player == null) break;
                    AnimDriver?.PlayAttack();
                    Vector2 dir = (player.transform.position - transform.position).normalized;
                    var go = Instantiate(projectilePrefab, transform.position + (Vector3)(dir * 0.8f), Quaternion.identity);
                    var myCol = GetComponent<Collider2D>();
                    var projCol = go.GetComponent<Collider2D>();
                    if (myCol != null && projCol != null) Physics2D.IgnoreCollision(projCol, myCol);
                    var proj = go.GetComponent<Projectile>();
                    if (proj != null)
                    {
                        proj.lifetime = 3f;
                        proj.Init(dir, false, false, projectileSpeed);
                    }
                    if (b < 2) yield return new WaitForSeconds(0.2f);
                }
            }
            _shootCooldownTimer = shootCooldown;
            _isWarning = false;
        }

        public virtual void TakeDamage(int amount, Vector2 hitDir)
        {
            CurrentHealth -= amount;
            _flashTimer = 0.12f;
            AudioManager.Instance?.PlayHit();

            if (_hpCanvas != null)
            {
                _hpCanvas.SetActive(true);
                _hpFill.fillAmount = Mathf.Clamp01((float)CurrentHealth / maxHealth);
            }

            if (canBeKnockedBack && Rb != null)
            {
                Rb.linearVelocity = new Vector2(hitDir.normalized.x * knockbackForce, Rb.linearVelocity.y + 1.5f);
            }

            if (CurrentHealth <= 0)
            {
                AnimDriver?.PlayDeath();
                Die();
            }
            else
            {
                AnimDriver?.PlayHurt();
            }
        }

        protected virtual void Die()
        {
            if (_hpCanvas != null) _hpCanvas.SetActive(false);
            if (!(this is TargetDummy)) GameManager.Instance?.AddPowerKill();
            SpawnDeathBurst();
            gameObject.SetActive(false);
        }

        protected void SpawnDeathBurst()
        {
            for (int i = 0; i < 6; i++)
            {
                var p = new GameObject("DeathPuff");
                p.transform.position = transform.position;
                var sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = (VisualRenderers != null && VisualRenderers.Length > 0 && VisualRenderers[0] != null) ? VisualRenderers[0].sprite : null;
                sr.color = new Color(1f, 0.8f, 0.3f, 0.9f);
                sr.sortingOrder = 15;
                p.transform.localScale = Vector3.one * 0.35f;
                var rb = p.AddComponent<Rigidbody2D>();
                rb.gravityScale = 1.5f;
                rb.linearVelocity = Random.insideUnitCircle.normalized * Random.Range(3f, 6f);
                Destroy(p, 0.45f);
            }
        }

        protected virtual void OnDisable()
        {
            _isWarning = false;
            StopAllCoroutines();
        }

        public virtual void ResetEnemy()
        {
            transform.position = SpawnPos;
            CurrentHealth = maxHealth;
            if (Rb != null) Rb.linearVelocity = Vector2.zero;
            if (_hpCanvas != null) _hpCanvas.SetActive(false);
            SetVisualColor(Color.white);
            gameObject.SetActive(true);
        }

        protected void SetFacing(bool faceRight)
        {
            if (Visual == null) return;
            Vector3 s = Visual.localScale;
            s.x = Mathf.Abs(s.x) * (faceRight ? -1f : 1f);
            Visual.localScale = s;
        }

        protected void SetVisualColor(Color c)
        {
            if (VisualRenderers == null) return;
            foreach (var r in VisualRenderers)
            {
                if (r != null) r.color = c;
            }
        }

        protected virtual void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.TryGetComponent<PlayerController>(out var player))
            {
                player.TakeDamage(1);
            }
        }
    }
}
