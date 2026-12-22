using System;
using UnityEngine;
using NexusKnight.Core;
using NexusKnight.UI;
using NexusKnight.Weapons;

namespace NexusKnight.Enemies
{
    /// <summary>
    /// Strong Boss Alien (character look: 2nd image) appearing every 5 levels,
    /// with the Omega Boss at Level 100 in Space.
    /// Uses a short-duration starting shield that the hero can break, and engages actively.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BossController : MonoBehaviour
    {
        [Header("Boss Stats")]
        [SerializeField] private float baseHealth = 350f;
        [SerializeField] private float moveSpeed = 2.6f;
        [SerializeField] private float patrolWidth = 5.5f;
        [SerializeField] private int baseCreditReward = 220;

        [Header("Combat & Shield")]
        [SerializeField] private BossShield startingShield;
        [SerializeField] private GameObject thrusterFlame;
        [SerializeField] private Projectile bossProjectilePrefab;
        [SerializeField] private float baseAttackInterval = 1.6f;
        [SerializeField] private float stunDurationOnShieldBreak = 2.2f;
        [SerializeField] private float battleHoverY = 2.1f;
        [SerializeField] private float earthLandingY = -2.9f;

        public event Action<BossController> OnBossDefeated;
        public event Action<float, float> OnBossHealthChanged;

        public float CurrentHealth { get; private set; }
        public float MaxHealth { get; private set; }
        public bool IsMilestoneBoss => _bossLevel == 50 || _isFinalSpaceBoss;

        private float _attackInterval;
        private float _nextAttackTime;
        private float _stunTimer;
        private float _patrolTime;
        private int _bossLevel;
        private int _creditReward;
        private bool _isFinalSpaceBoss;
        private bool _landingOnEarthAfterHeroDeath;
        private bool _hasLandedOnEarth;
        private SpriteRenderer _spriteRenderer;
        private WorldHealthBar _healthBar;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _healthBar = GetComponent<WorldHealthBar>() ?? gameObject.AddComponent<WorldHealthBar>();
            _healthBar.Configure(new Vector3(0f, 1.35f, 0f), new Vector2(2.1f, 0.18f), new Color(0.95f, 0.15f, 0.35f));

            if (startingShield == null)
                startingShield = GetComponentInChildren<BossShield>(true);

            if (startingShield != null)
                startingShield.OnShieldEnded += HandleStartingShieldEnded;

            if (GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.GameOverDefeat && !_isFinalSpaceBoss)
            {
                // Hero died: Boss fires thrusters and lands directly on Earth's surface
                _landingOnEarthAfterHeroDeath = true;
                if (thrusterFlame != null)
                    thrusterFlame.SetActive(true);
            }
        }

        public void Initialize(int level, float difficultyMultiplier, bool isFinalSpaceBoss)
        {
            _bossLevel = level;
            _isFinalSpaceBoss = isFinalSpaceBoss;

            float bossTier = Mathf.Max(1f, level / (float)LevelManager.BossInterval);
            bool isMilestone50 = level == 50;
            float milestoneMultiplier = isFinalSpaceBoss ? 3.5f : (isMilestone50 ? 2.2f : 1f);

            MaxHealth = baseHealth * difficultyMultiplier * (1f + bossTier * 0.25f) * milestoneMultiplier;
            CurrentHealth = MaxHealth;

            _attackInterval = Mathf.Max(0.42f, baseAttackInterval / (1f + bossTier * 0.09f) / (isMilestone50 || isFinalSpaceBoss ? 1.3f : 1f));
            _creditReward = Mathf.RoundToInt(baseCreditReward * (1f + bossTier * 0.35f));
            _nextAttackTime = Time.time + 1.2f;

            _healthBar?.SetProgress(CurrentHealth, MaxHealth);
            OnBossHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            // Bosses activate their shield ONLY at the start for a short time
            if (startingShield != null)
            {
                startingShield.ActivateStartingShield(difficultyMultiplier * (isMilestone50 || isFinalSpaceBoss ? 1.6f : 1f));
            }
        }

        private void Update()
        {
            Vector3 pos = transform.position;

            if (_landingOnEarthAfterHeroDeath)
            {
                if (!_hasLandedOnEarth)
                {
                    pos.y -= 3.2f * Time.deltaTime;
                    if (pos.y <= earthLandingY)
                    {
                        pos.y = earthLandingY;
                        _hasLandedOnEarth = true;
                        if (thrusterFlame != null)
                            thrusterFlame.SetActive(false);
                    }
                    transform.position = pos;
                }
                return;
            }

            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                return;
            }

            // Descend into battle altitude using thrusters
            if (pos.y > battleHoverY)
            {
                if (thrusterFlame != null) thrusterFlame.SetActive(true);
                pos.y = Mathf.Max(battleHoverY, pos.y - 2.2f * Time.deltaTime);
            }
            else if (thrusterFlame != null && thrusterFlame.activeSelf && !_isFinalSpaceBoss)
            {
                thrusterFlame.SetActive(false);
            }

            _patrolTime += Time.deltaTime * moveSpeed;
            pos.x = Mathf.Sin(_patrolTime * 0.65f) * patrolWidth;
            transform.position = pos;

            if (Time.time >= _nextAttackTime)
            {
                PerformEngagedAttack();
                _nextAttackTime = Time.time + _attackInterval;
            }
        }

        private void PerformEngagedAttack()
        {
            if (bossProjectilePrefab == null) return;
            SoundManager.Instance.PlayBossSound(IsMilestoneBoss);

            int burstCount = _isFinalSpaceBoss ? 8 : (_bossLevel == 50 ? 6 : 3 + (_bossLevel / 25));
            float spread = _isFinalSpaceBoss ? 18f : (_bossLevel == 50 ? 16f : 14f);
            float startAngle = -spread * (burstCount - 1) * 0.5f;
            float damage = (14f + _bossLevel * 0.4f) * (_bossLevel == 50 || _isFinalSpaceBoss ? 1.35f : 1f);

            for (int i = 0; i < burstCount; i++)
            {
                float angle = startAngle + i * spread;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
                Projectile proj = ProjectilePool.Instance.Get(bossProjectilePrefab, transform.position + Vector3.down * 0.8f, Quaternion.identity);
                proj.Initialize(dir, 9f, damage, false, false, new Color(1f, 0.2f, 0.35f));
            }
        }

        private void HandleStartingShieldEnded(bool brokenByHero)
        {
            if (brokenByHero)
            {
                // Hero broke the starting shield: stun boss briefly and reward bonus credits
                _stunTimer = stunDurationOnShieldBreak;
                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCredits(50 + _bossLevel * 2);
                }
            }
        }

        public void TakeDamage(float amount)
        {
            // While the short starting shield is active, damage goes to the shield instead
            if (startingShield != null && startingShield.IsActive)
            {
                startingShield.DamageShield(amount);
                return;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            _healthBar?.SetProgress(CurrentHealth, MaxHealth);
            OnBossHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (_spriteRenderer != null)
            {
                float ratio = Mathf.Clamp01(CurrentHealth / MaxHealth);
                _spriteRenderer.color = Color.Lerp(new Color(1f, 0.35f, 0.35f), Color.white, ratio);
            }

            if (CurrentHealth <= 0f)
            {
                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCredits(_creditReward);
                }
                SoundManager.Instance.PlayBombBlast();
                OnBossDefeated?.Invoke(this);
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (startingShield != null)
                startingShield.OnShieldEnded -= HandleStartingShieldEnded;

            if (GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
        }
    }
}
