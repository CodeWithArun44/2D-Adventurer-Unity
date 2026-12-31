using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Adventurer2D
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class BossController : MonoBehaviour
    {
        [Header("Boss Tuning (All Editable)")]
        public int maxHealth = 126;
        public float characterScale = 1.2f;
        public float arenaMinX = 422f;
        public float arenaMaxX = 463f;
        public float groundY = 1.5f;
        public float patrolSpeed = 6f;
        public float reducedDamageMultiplier = 0.25f;
        public float vulnerableWindowDuration = 3f;
        public float campRadius = 2f;
        public float campTimeLimit = 2f;
        public int shieldDamageThreshold = 40;
        public float shieldDuration = 3f;

        [Header("Prefabs")]
        public GameObject projectilePrefab;
        public GameObject minionPrefab;

        public int CurrentHealth { get; private set; }
        public int CurrentPhase { get; private set; } = 1;
        public bool IsActive { get; private set; }
        public bool IsInvulnerable { get; private set; }

        public event Action<int, int, int> OnBossHealthChanged;
        public event Action<bool> OnBossActiveChanged;

        private Rigidbody2D _rb;
        private SpriteRenderer[] _visualRenderers;
        private SpumAnimatorDriver _animDriver;
        private Vector3 _spawnPos;
        private Vector3 _baseScale;
        private Coroutine _aiRoutine;
        private readonly List<GameObject> _spawnedMinions = new List<GameObject>();
        private float _flashTimer;
        private int _patrolDir = -1;
        private bool _isAttacking;
        private Transform _visual;
        private float _stuckTimer;
        private float _lastX;
        private float _vulnerableTimer;
        private float _bossShieldTimer;
        private int _damageSinceShield;
        private Vector3 _campAnchor;
        private float _campTimer;
        private float _minionWaveTimer;
        private int _lastAttackId = -1;
        private int _sameAttackCount;
        private bool _didPhase2Transition;
        private bool _didPhase3Transition;
        private bool _didEnrage10;
        private int _nextHeartThreshold = 75;
        private Color _originalSky = new Color(110f / 255f, 198f / 255f, 255f / 255f, 1f);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 3.5f;
            _rb.freezeRotation = true;
            var noFriction = new PhysicsMaterial2D("BossNoFriction") { friction = 0f, bounciness = 0f };
            _rb.sharedMaterial = noFriction;
            var bCol = GetComponent<BoxCollider2D>();
            if (bCol != null) bCol.sharedMaterial = noFriction;
            _visual = transform.Find("SPUM_Visual");
            if (_visual != null)
            {
                _visual.localScale *= characterScale;
                _visual.localPosition = new Vector3(_visual.localPosition.x, _visual.localPosition.y * characterScale, _visual.localPosition.z);
            }
            if (bCol != null) bCol.size *= characterScale;
            _visualRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _animDriver = GetComponent<SpumAnimatorDriver>();
            _spawnPos = transform.position;
            _baseScale = transform.localScale;
            CurrentHealth = maxHealth;
        }

        private void Update()
        {
            if (_vulnerableTimer > 0f) _vulnerableTimer -= Time.deltaTime;
            if (_bossShieldTimer > 0f) _bossShieldTimer -= Time.deltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                Color baseCol = _bossShieldTimer > 0f ? new Color(0.35f, 0.85f, 1f)
                    : _vulnerableTimer > 0f ? new Color(1f, 0.95f, 0.35f)
                    : CurrentPhase == 2 ? new Color(0.85f, 0.55f, 1f)
                    : CurrentPhase == 3 ? new Color(1f, 0.65f, 0.55f) : Color.white;
                SetVisualColor(_flashTimer > 0f ? new Color(1f, 0.35f, 0.35f, 1f) : baseCol);
            }

            if (IsActive && CurrentHealth > 0 && CurrentPhase >= 2)
            {
                _minionWaveTimer -= Time.deltaTime;
                if (_minionWaveTimer <= 0f)
                {
                    _minionWaveTimer = 60f;
                    StartCoroutine(Phase2SummonMinions());
                }
            }
            if (IsActive && CurrentHealth > 0)
            {
                var p = FindFirstObjectByType<PlayerController>();
                if (p != null)
                {
                    if (Vector2.Distance(p.transform.position, _campAnchor) <= campRadius)
                    {
                        _campTimer += Time.deltaTime;
                        if (_campTimer >= campTimeLimit)
                        {
                            _campTimer = 0f;
                            StartCoroutine(MissileStrikeRoutine(Mathf.Clamp(p.transform.position.x, arenaMinX + 1.5f, arenaMaxX - 1.5f), 0.7f));
                        }
                    }
                    else
                    {
                        _campAnchor = p.transform.position;
                        _campTimer = 0f;
                    }
                }
            }

            if (IsActive && !_isAttacking && !IsInvulnerable && CurrentHealth > 0)
            {
                var player = FindFirstObjectByType<PlayerController>();
                if (player != null)
                {
                    bool faceRight = player.transform.position.x > transform.position.x;
                    if (_visual != null)
                    {
                        Vector3 s = _visual.localScale;
                        s.x = Mathf.Abs(s.x) * (faceRight ? -1f : 1f);
                        _visual.localScale = s;
                    }
                    _patrolDir = faceRight ? 1 : -1;
                }
                if (transform.position.x <= arenaMinX + 2f) _patrolDir = 1;
                else if (transform.position.x >= arenaMaxX - 2f) _patrolDir = -1;

                _rb.linearVelocity = new Vector2(_patrolDir * patrolSpeed, _rb.linearVelocity.y);

                // Safety check: if trying to move but hasn't moved for 0.5s, free it
                if (Mathf.Abs(transform.position.x - _lastX) < 0.02f)
                {
                    _stuckTimer += Time.deltaTime;
                    if (_stuckTimer >= 0.5f)
                    {
                        _stuckTimer = 0f;
                        _patrolDir = -_patrolDir;
                        transform.position = new Vector3(Mathf.Clamp(transform.position.x + _patrolDir * 1.2f, arenaMinX + 2f, arenaMaxX - 2f), groundY + 1.1f, 0f);
                        _rb.linearVelocity = new Vector2(_patrolDir * patrolSpeed, 6f);
                    }
                }
                else
                {
                    _stuckTimer = 0f;
                }
                _lastX = transform.position.x;
            }
        }

        public void ActivateBoss()
        {
            if (IsActive) return;
            gameObject.SetActive(true);
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, arenaMinX + 2f, arenaMaxX - 2f), groundY + 1.5f, 0f);
            _rb.linearVelocity = Vector2.zero;
            IsActive = true;
            if (Camera.main != null)
            {
                _originalSky = Camera.main.backgroundColor;
                Camera.main.orthographicSize = 6.2f; // Zoom out to show the whole arena
            }
            OnBossActiveChanged?.Invoke(true);
            OnBossHealthChanged?.Invoke(CurrentHealth, maxHealth, CurrentPhase);
            AudioManager.Instance?.PlayMusic(AudioManager.MusicTrack.Boss);
            _aiRoutine = StartCoroutine(BossLoop());
        }

        public void ResetBoss()
        {
            if (_aiRoutine != null) StopCoroutine(_aiRoutine);
            IsActive = false;
            IsInvulnerable = false;
            _isAttacking = false;
            CurrentHealth = maxHealth;
            CurrentPhase = 1;
            _didPhase2Transition = false;
            _didPhase3Transition = false;
            _didEnrage10 = false;
            _nextHeartThreshold = 75;
            transform.position = _spawnPos;
            transform.localScale = _baseScale;
            _rb.linearVelocity = Vector2.zero;
            SetVisualColor(Color.white);
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = _originalSky;
                Camera.main.orthographicSize = 4.5f;
            }
            ClearMinionsAndProjectiles();
            OnBossActiveChanged?.Invoke(false);
            OnBossHealthChanged?.Invoke(CurrentHealth, maxHealth, CurrentPhase);
            gameObject.SetActive(true);
        }

        public void TakeDamage(int amount, bool bypassReducedDamage = false)
        {
            if (!IsActive || IsInvulnerable || CurrentHealth <= 0) return;

            int finalDmg = amount;
            if (_bossShieldTimer > 0f)
            {
                finalDmg = 0;
            }
            else if (!bypassReducedDamage && _vulnerableTimer <= 0f)
            {
                finalDmg = Mathf.Max(1, Mathf.RoundToInt(amount * reducedDamageMultiplier));
            }

            CurrentHealth = Mathf.Max(0, CurrentHealth - finalDmg);
            if (finalDmg > 0) GameManager.Instance?.AddPowerKill();
            _damageSinceShield += finalDmg;
            if (_damageSinceShield >= shieldDamageThreshold && _bossShieldTimer <= 0f && CurrentHealth > 0)
            {
                _damageSinceShield = 0;
                _bossShieldTimer = shieldDuration;
                SetVisualColor(new Color(0.35f, 0.85f, 1f));
            }
            _flashTimer = 0.08f;
            AudioManager.Instance?.PlayHit();

            float ratio = (float)CurrentHealth / maxHealth;
            int pct = Mathf.CeilToInt(ratio * 100f);
            if (_nextHeartThreshold > 0 && pct <= _nextHeartThreshold && CurrentHealth > 0)
            {
                _nextHeartThreshold -= 25;
                SpawnBossHeartDrop();
            }
            if (ratio <= 0.33f && !_didPhase3Transition)
            {
                _didPhase3Transition = true;
                CurrentPhase = 3;
                StartCoroutine(PhaseTransitionRoutine(3));
            }
            else if (ratio <= 0.66f && !_didPhase2Transition)
            {
                _didPhase2Transition = true;
                CurrentPhase = 2;
                StartCoroutine(PhaseTransitionRoutine(2));
            }

            OnBossHealthChanged?.Invoke(CurrentHealth, maxHealth, CurrentPhase);

            if (CurrentHealth <= 0)
            {
                _animDriver?.PlayDeath();
                StartCoroutine(VictoryEndingRoutine());
            }
            else
            {
                _animDriver?.PlayHurt(0.12f);
            }
        }

        private IEnumerator PhaseTransitionRoutine(int newPhase)
        {
            IsInvulnerable = true;
            _isAttacking = false;
            _rb.linearVelocity = Vector2.zero;
            ClearMinionsAndProjectiles();
            Camera.main?.GetComponent<CameraFollow2D>()?.Shake(0.35f, 0.5f);

            if (newPhase == 2)
            {
                SetVisualColor(new Color(0.85f, 0.45f, 1f));
                _minionWaveTimer = 60f;
                StartCoroutine(Phase2SummonMinions()); // First wave immediately on Phase 2 start
            }
            else if (newPhase == 3)
            {
                transform.localScale = _baseScale * 1.2f;
                if (Camera.main != null) Camera.main.backgroundColor = new Color(0.45f, 0.12f, 0.12f, 1f);
                SetVisualColor(new Color(1f, 0.45f, 0.35f));
            }

            OnBossHealthChanged?.Invoke(CurrentHealth, maxHealth, CurrentPhase);
            yield return new WaitForSeconds(2f);
            IsInvulnerable = false;
        }

        private IEnumerator VictoryEndingRoutine()
        {
            IsActive = false;
            IsInvulnerable = true;
            ClearMinionsAndProjectiles();
            if (Camera.main != null) Camera.main.backgroundColor = _originalSky;
            yield return new WaitForSecondsRealtime(0.4f);
            OnBossActiveChanged?.Invoke(false);
            GameManager.Instance?.TriggerVictory();
            gameObject.SetActive(false);
        }

        private IEnumerator BossLoop()
        {
            yield return new WaitForSeconds(1f);

            while (CurrentHealth > 0 && IsActive)
            {
                if (IsInvulnerable) { yield return null; continue; }

                // At 10% HP: rapid fireball volleys then exhausted 3s
                if (CurrentPhase == 3 && !_didEnrage10 && (float)CurrentHealth / maxHealth <= 0.1f)
                {
                    _didEnrage10 = true;
                    _isAttacking = true;
                    for (int v = 0; v < 3; v++)
                    {
                        yield return StartCoroutine(Phase1FireFan(5, 9.5f));
                        yield return new WaitForSeconds(0.25f);
                    }
                    SetVisualColor(Color.gray);
                    yield return new WaitForSeconds(3f);
                    SetVisualColor(Color.white);
                    _isAttacking = false;
                    continue;
                }

                _isAttacking = true;
                int attackId = PickNextAttack(CurrentPhase == 2 ? 4 : 3);

                if (CurrentPhase == 1)
                {
                    if (attackId == 0) yield return StartCoroutine(Phase1Charge());
                    else if (attackId == 1) yield return StartCoroutine(Phase1FireFan(3, 8.5f));
                    else yield return StartCoroutine(Phase1JumpSlam());
                }
                else if (CurrentPhase == 2)
                {
                    if (attackId == 0) yield return StartCoroutine(Phase2Teleport());
                    else if (attackId == 1) yield return StartCoroutine(Phase2MeteorRain());
                    else if (attackId == 2) yield return StartCoroutine(Phase2SummonMinions());
                    else yield return StartCoroutine(Phase2HomingOrbs());
                }
                else
                {
                    if (attackId == 0) yield return StartCoroutine(Phase3FloorFire());
                    else if (attackId == 1) yield return StartCoroutine(Phase3FireRing());
                    else yield return StartCoroutine(Phase3SweepingBeam());
                }

                _isAttacking = false;
                _vulnerableTimer = vulnerableWindowDuration; // 2s yellow-glow full-damage window after each attack
                SetVisualColor(new Color(1f, 0.95f, 0.35f));
                float rest = CurrentPhase == 1 ? 0.8f : (CurrentPhase == 2 ? 0.6f : 0.4f);
                yield return new WaitForSeconds(rest);
            }
        }

        private int PickNextAttack(int count)
        {
            int choice = UnityEngine.Random.Range(0, count);
            if (choice == _lastAttackId && _sameAttackCount >= 2)
            {
                choice = (choice + 1) % count;
            }
            if (choice == _lastAttackId) _sameAttackCount++;
            else { _lastAttackId = choice; _sameAttackCount = 1; }
            return choice;
        }

        // --- PHASE 1: THE HUNTER ---
        private IEnumerator Phase1Charge()
        {
            SetVisualColor(Color.red);
            yield return new WaitForSeconds(0.7f);
            SetVisualColor(Color.white);

            var player = FindFirstObjectByType<PlayerController>();
            float dir = (player != null && player.transform.position.x < transform.position.x) ? -1f : 1f;
            float timer = 0.7f;
            while (timer > 0f && IsActive && !IsInvulnerable)
            {
                _rb.linearVelocity = new Vector2(dir * 14f, _rb.linearVelocity.y);
                if (transform.position.x <= arenaMinX + 1f && dir < 0) break;
                if (transform.position.x >= arenaMaxX - 1f && dir > 0) break;
                timer -= Time.deltaTime;
                yield return null;
            }
            _rb.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(1.5f); // stunned at wall
        }

        private IEnumerator Phase1FireFan(int count, float speed)
        {
            var player = FindFirstObjectByType<PlayerController>();
            if (projectilePrefab == null || player == null) yield break;

            SetVisualColor(Color.yellow);
            yield return new WaitForSeconds(0.45f);
            SetVisualColor(Color.white);

            Vector2 aim = (player.transform.position - transform.position).normalized;
            float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            int half = count / 2;
            for (int i = -half; i <= half; i++)
            {
                float a = (baseAngle + i * 20f) * Mathf.Deg2Rad;
                var go = Instantiate(projectilePrefab, transform.position + Vector3.up * 0.2f, Quaternion.identity);
                go.GetComponent<Projectile>()?.Init(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), false, false, speed, true);
            }
        }

        private IEnumerator Phase1JumpSlam()
        {
            var player = FindFirstObjectByType<PlayerController>();
            float targetX = player != null ? Mathf.Clamp(player.transform.position.x, arenaMinX + 2f, arenaMaxX - 2f) : transform.position.x;
            float vx = (targetX - transform.position.x) * 1.3f;
            _rb.linearVelocity = new Vector2(vx, 14f);

            yield return new WaitForSeconds(0.2f);
            float wait = 0f;
            while (transform.position.y > groundY + 1.0f && wait < 2.2f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            _rb.linearVelocity = Vector2.zero;
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, arenaMinX + 1.5f, arenaMaxX - 1.5f), groundY + 0.9f, 0f);
            Camera.main?.GetComponent<CameraFollow2D>()?.Shake(0.22f, 0.2f);

            if (projectilePrefab != null)
            {
                var left = Instantiate(projectilePrefab, transform.position + Vector3.down * 0.35f, Quaternion.identity);
                left.GetComponent<Projectile>()?.Init(Vector2.left, false, false, 9.5f, true);
                var right = Instantiate(projectilePrefab, transform.position + Vector3.down * 0.35f, Quaternion.identity);
                right.GetComponent<Projectile>()?.Init(Vector2.right, false, false, 9.5f, true);
            }
        }

        // --- PHASE 2: THE SUMMONER ---
        private IEnumerator Phase2Teleport()
        {
            float destX = UnityEngine.Random.Range(arenaMinX + 3f, arenaMaxX - 3f);
            var glow = CreateBoxEffect(new Vector3(destX, groundY + 1.2f, 0f), new Vector3(1.6f, 2.4f, 1f), new Color(0.8f, 0.3f, 1f, 0.65f), 0.6f);
            yield return new WaitForSeconds(0.6f);
            if (glow != null) Destroy(glow);
            transform.position = new Vector3(destX, groundY + 1.0f, 0f);
        }

        private IEnumerator Phase2MeteorRain()
        {
            for (int i = 0; i < 3; i++)
            {
                float mx = UnityEngine.Random.Range(arenaMinX + 2f, arenaMaxX - 2f);
                StartCoroutine(MissileStrikeRoutine(mx, 1.5f));
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator Phase2SummonMinions()
        {
            if (minionPrefab == null) yield break;

            // Remove previous wave so there are never more than 6
            foreach (var old in _spawnedMinions)
            {
                if (old != null) Destroy(old);
            }
            _spawnedMinions.Clear();

            float leftX = arenaMinX + 2.5f;
            float rightX = arenaMaxX - 2.5f;
            CreateBoxEffect(new Vector3(leftX, groundY + 1.2f, 0f), new Vector3(1.5f, 2.5f, 1f), new Color(0.7f, 0.25f, 1f, 0.75f), 1.0f);
            CreateBoxEffect(new Vector3(rightX, groundY + 1.2f, 0f), new Vector3(1.5f, 2.5f, 1f), new Color(0.7f, 0.25f, 1f, 0.75f), 1.0f);
            yield return new WaitForSeconds(1.0f);

            if (!IsActive || CurrentHealth <= 0) yield break;
            var player = FindFirstObjectByType<PlayerController>();
            float playerX = player != null ? player.transform.position.x : -999f;

            // 3 from left, 3 from right, spaced out and never within 4 units of player
            float[] spawns = { leftX, leftX + 1.6f, leftX + 3.2f, rightX - 3.2f, rightX - 1.6f, rightX };
            foreach (float sx in spawns)
            {
                float x = sx;
                if (Mathf.Abs(x - playerX) < 4f)
                {
                    x = x < playerX ? Mathf.Max(arenaMinX + 1.5f, playerX - 4.2f) : Mathf.Min(arenaMaxX - 1.5f, playerX + 4.2f);
                }
                var m = Instantiate(minionPrefab, new Vector3(x, groundY + 1f, 0f), Quaternion.identity);
                if (m.TryGetComponent<EnemyBase>(out var eb))
                {
                    eb.AreaIndex = 4;
                    eb.maxHealth = 2;
                    eb.shootCooldown = 4.5f;
                }
                _spawnedMinions.Add(m);
            }
        }

        private IEnumerator Phase2HomingOrbs()
        {
            var player = FindFirstObjectByType<PlayerController>();
            if (projectilePrefab == null || player == null) yield break;
            for (int i = 0; i < 2; i++)
            {
                Vector2 dir = (player.transform.position - transform.position).normalized;
                var go = Instantiate(projectilePrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);
                go.GetComponent<Projectile>()?.Init(dir, false, false, 4.5f, true);
                yield return new WaitForSeconds(0.35f);
            }
        }

        // --- PHASE 3: THE INFERNO ---
        private IEnumerator Phase3FloorFire()
        {
            float startX = arenaMinX + 2f;
            float safeCenter = UnityEngine.Random.Range(arenaMinX + 6f, arenaMaxX - 6f);
            var fires = new List<GameObject>();
            for (float x = startX; x < arenaMaxX - 2f; x += 4f)
            {
                if (Mathf.Abs(x - safeCenter) < 3.5f) continue; // clear safe spot
                fires.Add(CreateBoxEffect(new Vector3(x, groundY - 0.1f, 0f), new Vector3(2.8f, 0.45f, 1f), new Color(1f, 0.45f, 0.1f, 0.55f), 2.2f));
            }
            yield return new WaitForSeconds(1f);
            var player = FindFirstObjectByType<PlayerController>();
            foreach (var f in fires)
            {
                if (f != null) f.GetComponent<SpriteRenderer>().color = new Color(1f, 0.1f, 0.05f, 0.95f);
                if (player != null && f != null && Mathf.Abs(player.transform.position.x - f.transform.position.x) < 1.5f && player.transform.position.y < groundY + 0.8f)
                {
                    player.TakeDamage(1);
                }
            }
            yield return new WaitForSeconds(1.2f);
        }

        private IEnumerator Phase3FireRing()
        {
            if (projectilePrefab == null) yield break;
            int gap = UnityEngine.Random.Range(0, 8);
            for (int i = 0; i < 8; i++)
            {
                if (i == gap) continue;
                float a = i * 45f * Mathf.Deg2Rad;
                var go = Instantiate(projectilePrefab, transform.position + Vector3.up * 0.4f, Quaternion.identity);
                go.GetComponent<Projectile>()?.Init(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), false, false, 7.5f, true);
            }
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator Phase3SweepingBeam()
        {
            bool lowBeam = UnityEngine.Random.value > 0.5f;
            float beamY = lowBeam ? groundY + 0.45f : groundY + 2.3f;
            var warn = CreateBoxEffect(new Vector3((arenaMinX + arenaMaxX) * 0.5f, beamY, 0f), new Vector3(arenaMaxX - arenaMinX, 0.25f, 1f), new Color(1f, 0.2f, 0.2f, 0.5f), 1.4f);
            yield return new WaitForSeconds(0.9f);
            if (warn != null)
            {
                warn.transform.localScale = new Vector3(arenaMaxX - arenaMinX, 0.85f, 1f);
                warn.GetComponent<SpriteRenderer>().color = new Color(1f, 0.05f, 0.05f, 0.95f);
            }
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null && Mathf.Abs(player.transform.position.y - beamY) < 0.7f)
            {
                player.TakeDamage(1);
            }
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator MissileStrikeRoutine(float targetX, float warnTime)
        {
            var marker = CreateBoxEffect(new Vector3(targetX, groundY - 0.1f, 0f), new Vector3(2.2f, 0.35f, 1f), new Color(1f, 0.1f, 0.1f, 0.85f), warnTime);
            yield return new WaitForSeconds(warnTime);
            if (marker != null) Destroy(marker);
            if (projectilePrefab != null && IsActive && CurrentHealth > 0)
            {
                var missile = Instantiate(projectilePrefab, new Vector3(targetX, groundY + 10f, 0f), Quaternion.identity);
                missile.GetComponent<Projectile>()?.Init(Vector2.down, false, false, 15f, true);
            }
        }

        private GameObject CreateBoxEffect(Vector3 pos, Vector3 scale, Color col, float lifetime)
        {
            var go = new GameObject("BossEffect");
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            sr.color = col;
            sr.sortingOrder = 11;
            Destroy(go, lifetime);
            return go;
        }

        private void SpawnBossHeartDrop()
        {
            var heart = new GameObject("BossHeartDrop");
            heart.transform.position = new Vector3(UnityEngine.Random.Range(arenaMinX + 4f, arenaMaxX - 4f), groundY + 0.6f, 0f);
            var sr = heart.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 12, 12), new Vector2(0.5f, 0.5f), 16f);
            sr.color = new Color(1f, 0.2f, 0.35f, 1f);
            sr.sortingOrder = 10;
            var col = heart.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;
            heart.AddComponent<HealthPickup>();
        }

        private void ClearMinionsAndProjectiles()
        {
            foreach (var m in _spawnedMinions)
            {
                if (m != null) Destroy(m);
            }
            _spawnedMinions.Clear();
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (p != null) Destroy(p.gameObject);
            }
        }

        private void SetVisualColor(Color c)
        {
            if (_visualRenderers == null) return;
            foreach (var r in _visualRenderers)
            {
                if (r != null) r.color = c;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.TryGetComponent<PlayerController>(out var player))
            {
                player.TakeDamage(1);
            }
        }
    }
}
