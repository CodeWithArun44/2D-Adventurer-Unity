using UnityEngine;
using UnityEngine.InputSystem;

namespace Adventurer2D
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement (Editable)")]
        public float runSpeed = 7f;
        public float jumpHeight = 3f;
        public float timeToApex = 0.38f;
        public float coyoteTime = 0.1f;
        public float jumpBufferTime = 0.12f;
        [Range(0.1f, 1f)] public float earlyJumpReleaseMultiplier = 0.45f;

        [Header("Dash (Editable)")]
        public float dashDistance = 4f;
        public float dashDuration = 0.15f;
        public float dashCooldown = 0.6f;

        [Header("Combat & Health (Editable)")]
        public int maxHealth = 5;
        public float invincibilityDuration = 1f;
        public float fireRate = 0.25f;
        public float parryRadius = 1.9f;
        public float shieldDuration = 3f;
        public float shieldRefillDuration = 3f;
        public bool IsShieldActive => _shieldActive;
        public float ShieldEnergyRatio => shieldDuration > 0f ? Mathf.Clamp01(_shieldEnergy / shieldDuration) : 0f;

        [Header("Debug / Test")]
        public bool spawnAtBossForTest = false;
        public float characterScale = 1.2f;

        [Header("References")]
        public GameObject projectilePrefab;
        public Transform firePoint;
        public LayerMask groundLayer;

        public int CurrentHealth { get; private set; }
        public bool FacingRight { get; private set; } = true;

        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private Transform _visual;
        private SpriteRenderer[] _visualRenderers;
        private SpumAnimatorDriver _animDriver;

        private float _gravity;
        private float _jumpVelocity;

        private bool _isGrounded;
        private bool _wasGrounded;
        private bool _groundReady;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private int _airJumpsLeft = 1;

        private bool _isDashing;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _dashSpeed;

        private float _invincibilityTimer;
        private float _fireTimer;
        private float _powerTimer;
        private float _parryFlashTimer;
        private bool _showDebug;
        private string _lastEvent = "Spawn";
        private float _shieldEnergy = 3f;
        private bool _shieldActive;
        private bool _shieldBroken;
        private GameObject _shieldBubble;
        private TMPro.TextMeshPro _shieldLabel;

        private Vector3 _lastSafePos;
        private float _moveInput;
        private bool _jumpHeld;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            if (groundLayer.value == 0) groundLayer = 1 << 6;
            _rb = GetComponent<Rigidbody2D>();
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            _col = GetComponent<BoxCollider2D>();
            var noFriction = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
            _col.sharedMaterial = noFriction;
            _rb.sharedMaterial = noFriction;
            _visual = transform.Find("SPUM_Visual");
            if (_visual != null)
            {
                _visual.localScale *= characterScale;
                _visual.localPosition = new Vector3(_visual.localPosition.x, _visual.localPosition.y * characterScale, _visual.localPosition.z);
            }
            if (_col != null)
            {
                _col.size *= characterScale;
            }
            _visualRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _animDriver = GetComponent<SpumAnimatorDriver>();
            ApplyFacing();

            RecalculateJumpPhysics();
            CurrentHealth = maxHealth;
        }

        private void Start()
        {
            if (GameState.HasCheckpoint)
            {
                RespawnAt(GameState.CheckpointPos);
                _lastEvent = "CheckpointRespawn";
            }
            else if (spawnAtBossForTest)
            {
                transform.position = new Vector3(422f, 2f, 0f);
                _lastEvent = "BossTestSpawn";
            }
            else
            {
                float topY = GroundColliders.FirstGroundTopY;
                float extY = _col != null ? _col.bounds.extents.y : 0.7f;
                transform.position = new Vector3(transform.position.x, topY + extY + 0.05f, 0f);
                _rb.linearVelocity = Vector2.zero;
                _lastEvent = "FreshSpawn";
            }
            GameManager.Instance?.NotifyHealthChanged(CurrentHealth, maxHealth);

            if (System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-falltest"))
            {
                StartCoroutine(FallTestRoutine());
            }
        }

        private System.Collections.IEnumerator FallTestRoutine()
        {
            float t = 0f;
            while (t < 10f)
            {
                var hit = Physics2D.Raycast(transform.position, Vector2.down, 4f, groundLayer);
                Debug.Log($"[FALLTEST] t={t:F1}s pos={transform.position} vel={_rb.linearVelocity} grounded={_isGrounded} ts={Time.timeScale} below={(hit.collider != null ? hit.collider.name : "NONE")}");
                yield return new WaitForSecondsRealtime(0.5f);
                t += 0.5f;
            }
            float walkT = 0f;
            while (walkT < 3f)
            {
                _moveInput = 1f;
                var hit = Physics2D.Raycast(transform.position, Vector2.down, 4f, groundLayer);
                Debug.Log($"[FALLTEST-WALK] t={t + walkT:F1}s pos={transform.position} vel={_rb.linearVelocity} grounded={_isGrounded} ts={Time.timeScale} below={(hit.collider != null ? hit.collider.name : "NONE")}");
                yield return new WaitForSecondsRealtime(0.5f);
                walkT += 0.5f;
            }
            Application.Quit();
        }

        public void RecalculateJumpPhysics()
        {
            _gravity = -(2f * jumpHeight) / (timeToApex * timeToApex);
            _jumpVelocity = (2f * jumpHeight) / timeToApex;
            _rb.gravityScale = 0f; // We apply custom gravity for exact apex timing
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            if (kb.f1Key.wasPressedThisFrame) _showDebug = !_showDebug;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                GameManager.Instance?.TogglePause();
                return;
            }

            // Quick test warp to Boss Arena (press B)
            if (kb.bKey.wasPressedThisFrame)
            {
                transform.position = new Vector3(422f, 2f, 0f);
                _rb.linearVelocity = Vector2.zero;
                _lastSafePos = transform.position;
                return;
            }

            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsVictory))
                return;

            // Single fall check: > 5 units below lowest ground tile
            if (transform.position.y < GroundColliders.LowestGroundY - 5f)
            {
                _lastEvent = "FallBelowLevel";
                TakeDamage(1);
                if (CurrentHealth > 0)
                {
                    transform.position = GameState.HasCheckpoint ? GameState.CheckpointPos : new Vector3(2f, GroundColliders.FirstGroundTopY + 0.8f, 0f);
                    _rb.linearVelocity = Vector2.zero;
                }
                return;
            }

            // Movement input
            float x = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            _moveInput = x;

            if (x > 0.01f && !FacingRight) Flip();
            else if (x < -0.01f && FacingRight) Flip();

            if (Mathf.Abs(x) > 0.01f) _animDriver?.PlayMove();
            else _animDriver?.PlayIdle();

            // Jump input
            if (kb.spaceKey.wasPressedThisFrame)
                _jumpBufferTimer = jumpBufferTime;
            else
                _jumpBufferTimer -= Time.deltaTime;

            _jumpHeld = kb.spaceKey.isPressed;
            if (kb.spaceKey.wasReleasedThisFrame && _rb.linearVelocity.y > 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * earlyJumpReleaseMultiplier);
            }

            // Dash input
            _dashCooldownTimer -= Time.deltaTime;
            if ((kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame) && _dashCooldownTimer <= 0f && !_isDashing)
            {
                StartDash();
            }

            // Shoot input (J or Left Click, hold to repeat)
            _fireTimer -= Time.deltaTime;
            _powerTimer -= Time.deltaTime;
            bool shootHeld = kb.jKey.isPressed || (mouse != null && mouse.leftButton.isPressed);
            if (shootHeld && _fireTimer <= 0f)
            {
                Shoot();
                _fireTimer = fireRate;
            }
            if (mouse != null && mouse.rightButton.wasPressedThisFrame && _powerTimer <= 0f)
            {
                TryPowerAttack();
            }

            // Shield input (Q): instant on hold, off on release, refills over 3s
            bool holdingQ = kb.qKey.isPressed;
            if (holdingQ && !_shieldBroken && _shieldEnergy > 0f)
            {
                if (!_shieldActive)
                {
                    _shieldActive = true;
                    EnsureShieldVisuals();
                    _shieldBubble.SetActive(true);
                    AudioManager.Instance?.PlayCheckpoint();
                    TutorialManager.Instance?.NotifyAction(TutorialManager.TutorialStep.UseShield);
                }
                _shieldEnergy = Mathf.Max(0f, _shieldEnergy - Time.deltaTime);
                if (_shieldLabel != null)
                {
                    _shieldLabel.gameObject.SetActive(true);
                    _shieldLabel.text = $"{_shieldEnergy:F1}s";
                }
                if (_shieldEnergy <= 0f)
                {
                    _shieldBroken = true;
                    _shieldActive = false;
                    if (_shieldBubble != null) _shieldBubble.SetActive(false);
                }
            }
            else
            {
                if (_shieldActive)
                {
                    _shieldActive = false;
                    if (_shieldBubble != null) _shieldBubble.SetActive(false);
                }
                if (_shieldEnergy < shieldDuration)
                {
                    float refillRate = shieldDuration / Mathf.Max(0.1f, shieldRefillDuration);
                    _shieldEnergy = Mathf.Min(shieldDuration, _shieldEnergy + refillRate * Time.deltaTime);
                    if (_shieldBroken && _shieldEnergy >= shieldDuration)
                    {
                        _shieldBroken = false;
                    }
                }
                if (_shieldLabel != null)
                {
                    _shieldLabel.gameObject.SetActive(false);
                }
            }

            // Timers
            if (_invincibilityTimer > 0f)
            {
                _invincibilityTimer -= Time.deltaTime;
                SetVisualColor(Mathf.PingPong(Time.time * 18f, 1f) > 0.5f ? new Color(1f, 1f, 1f, 0.35f) : Color.white);
            }
            else if (_parryFlashTimer > 0f)
            {
                _parryFlashTimer -= Time.deltaTime;
                SetVisualColor(new Color(1f, 0.6f, 0.95f, 1f));
            }
            else
            {
                SetVisualColor(Color.white);
            }
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsVictory))
                return;

            // Single fall check: > 5 units below lowest ground tile
            if (transform.position.y < GroundColliders.LowestGroundY - 5f)
            {
                _lastEvent = "FallBelowLevel";
                TakeDamage(1);
                if (CurrentHealth > 0)
                {
                    transform.position = GameState.HasCheckpoint ? GameState.CheckpointPos : new Vector3(2f, GroundColliders.FirstGroundTopY + 0.8f, 0f);
                    _rb.linearVelocity = Vector2.zero;
                }
                return;
            }

            CheckGround();

            if (_isDashing)
            {
                _dashTimer -= Time.fixedDeltaTime;
                _rb.linearVelocity = new Vector2((FacingRight ? 1f : -1f) * _dashSpeed, 0f);
                if (_dashTimer <= 0f)
                {
                    _isDashing = false;
                }
                return;
            }

            // Horizontal movement
            float vx = _moveInput * runSpeed;
            float vy = _rb.linearVelocity.y;

            // Coyote & Jump Buffer + Double Jump
            if (_isGrounded)
            {
                _coyoteTimer = coyoteTime;
                _airJumpsLeft = 1;
            }
            else
            {
                _coyoteTimer -= Time.fixedDeltaTime;
            }

            if (_jumpBufferTimer > 0f)
            {
                if (_coyoteTimer > 0f)
                {
                    vy = _jumpVelocity;
                    _jumpBufferTimer = 0f;
                    _coyoteTimer = 0f;
                    AudioManager.Instance?.PlayJump();
                }
                else if (_airJumpsLeft > 0)
                {
                    vy = _jumpVelocity * 0.92f;
                    _airJumpsLeft--;
                    _jumpBufferTimer = 0f;
                    AudioManager.Instance?.PlayJump();
                    SpawnPuff(transform.position + Vector3.down * 0.4f, new Color(1f, 1f, 1f, 0.8f));
                    TutorialManager.Instance?.NotifyAction(TutorialManager.TutorialStep.DoubleJump);
                }
            }

            // Apply custom gravity
            vy += _gravity * Time.fixedDeltaTime;
            if (vy < -25f) vy = -25f;

            _rb.linearVelocity = new Vector2(vx, vy);
        }

        private void CheckGround()
        {
            _wasGrounded = _isGrounded;
            Bounds b = _col.bounds;
            Vector2 origin = new Vector2(b.center.x, b.min.y + 0.05f);
            Vector2 size = new Vector2(b.size.x * 0.85f, 0.1f);
            RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.down, 0.1f, groundLayer);
            _isGrounded = hit.collider != null;

            if (_isGrounded && !_wasGrounded)
            {
                SpawnPuff(new Vector3(b.center.x, b.min.y, 0f), new Color(0.85f, 0.8f, 0.7f, 0.75f));
            }

            if (_isGrounded && hit.collider.GetComponent<FallingPlatform>() == null)
            {
                _lastSafePos = transform.position;
            }
        }

        private void StartDash()
        {
            _isDashing = true;
            _dashTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            _dashSpeed = dashDistance / dashDuration;
            AudioManager.Instance?.PlayDash();
            TutorialManager.Instance?.NotifyAction(TutorialManager.TutorialStep.Dash);
        }

        private void Shoot()
        {
            if (projectilePrefab == null) return;
            Vector2 shootDir = FacingRight ? Vector2.right : Vector2.left;
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + (Vector3)(shootDir * (0.65f * characterScale));
            GameObject go = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            var proj = go.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Init(shootDir, true, false);
            }
            AudioManager.Instance?.PlayShoot();
            _animDriver?.PlayAttack();
        }

        private void TryPowerAttack()
        {
            if (projectilePrefab == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.TryConsumePowerCharge()) return;

            _powerTimer = 1.0f;
            Vector2 shootDir = FacingRight ? Vector2.right : Vector2.left;
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + (Vector3)(shootDir * (0.75f * characterScale));
            GameObject go = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            var proj = go.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Init(shootDir, true, false, -1f, false, true);
            }
            Camera.main?.GetComponent<CameraFollow2D>()?.Shake(0.18f, 0.12f);
            AudioManager.Instance?.PlayDash();
            _animDriver?.PlayAttack();
        }

        private void EnsureShieldVisuals()
        {
            if (_shieldBubble == null)
            {
                _shieldBubble = new GameObject("ShieldBubble");
                _shieldBubble.transform.SetParent(transform, false);
                _shieldBubble.transform.localScale = Vector3.one * characterScale;
                var sr = _shieldBubble.AddComponent<SpriteRenderer>();
                var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                Vector2 c = new Vector2(16f, 16f);
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                        if (d > 15.5f) tex.SetPixel(x, y, Color.clear);
                        else if (d > 12.5f) tex.SetPixel(x, y, new Color(0.35f, 0.85f, 1f, 0.85f));
                        else tex.SetPixel(x, y, new Color(0.25f, 0.7f, 1f, 0.28f));
                    }
                }
                tex.Apply();
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 20f);
                sr.sortingOrder = 14;
            }
            if (_shieldLabel == null)
            {
                var lblGo = new GameObject("ShieldDurationLabel");
                lblGo.transform.SetParent(transform, false);
                lblGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                _shieldLabel = lblGo.AddComponent<TMPro.TextMeshPro>();
                _shieldLabel.alignment = TMPro.TextAlignmentOptions.Center;
                _shieldLabel.fontSize = 4f;
                _shieldLabel.color = new Color(0.45f, 0.9f, 1f, 1f);
                _shieldLabel.sortingOrder = 25;
                _shieldLabel.gameObject.SetActive(false);
            }
        }

        public void Heal(int amount)
        {
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            GameManager.Instance?.NotifyHealthChanged(CurrentHealth, maxHealth);
        }

        public void TakeDamage(int amount)
        {
            if (_shieldActive || _invincibilityTimer > 0f || (GameManager.Instance != null && GameManager.Instance.IsGameOver))
                return;

            _lastEvent = $"Damage({amount})";

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            _invincibilityTimer = invincibilityDuration;
            AudioManager.Instance?.PlayHurt();
            Camera.main?.GetComponent<CameraFollow2D>()?.Shake(0.22f, 0.15f);
            GameManager.Instance?.NotifyHealthChanged(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0)
            {
                _animDriver?.PlayDeath();
                GameManager.Instance?.TriggerPlayerDeath();
            }
            else
            {
                _animDriver?.PlayHurt();
            }
        }

        public void RespawnAt(Vector3 pos)
        {
            transform.position = pos;
            _rb.linearVelocity = Vector2.zero;
            CurrentHealth = maxHealth;
            _invincibilityTimer = 0.5f;
            _fireTimer = 0f;
            _isDashing = false;
            _shieldEnergy = shieldDuration;
            _shieldActive = false;
            _shieldBroken = false;
            if (_shieldBubble != null) _shieldBubble.SetActive(false);
            if (_shieldLabel != null) _shieldLabel.gameObject.SetActive(false);
            _lastEvent = "RespawnAt";
            GameManager.Instance?.NotifyHealthChanged(CurrentHealth, maxHealth);
        }

        private void OnGUI()
        {
            if (!_showDebug) return;
            GUI.Box(new Rect(15, 15, 360, 130), "DEBUG (F1)");
            GUI.Label(new Rect(25, 40, 340, 22), $"Pos: {transform.position:F2}  Vel: {_rb.linearVelocity:F2}");
            GUI.Label(new Rect(25, 65, 340, 22), $"Grounded: {_isGrounded}  HP: {CurrentHealth}/{maxHealth}");
            GUI.Label(new Rect(25, 90, 340, 22), $"Last: {_lastEvent}");
        }

        private void Flip()
        {
            FacingRight = !FacingRight;
            ApplyFacing();
        }

        private void ApplyFacing()
        {
            if (_visual == null) return;
            Vector3 s = _visual.localScale;
            // SPUM sprites face left by default, so negative X faces right
            s.x = Mathf.Abs(s.x) * (FacingRight ? -1f : 1f);
            _visual.localScale = s;
        }

        private void SetVisualColor(Color c)
        {
            if (_visualRenderers == null) return;
            foreach (var r in _visualRenderers)
            {
                if (r != null) r.color = c;
            }
        }

        private void SpawnPuff(Vector3 pos, Color col)
        {
            var puff = new GameObject("Puff");
            puff.transform.position = pos;
            var sr = puff.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            sr.color = col;
            sr.sortingOrder = 12;
            puff.transform.localScale = Vector3.one * 0.35f;
            Destroy(puff, 0.18f);
        }
    }
}
