using System;
using UnityEngine;
using NexusKnight.Core;
using NexusKnight.UI;
using NexusKnight.Weapons;

namespace NexusKnight.Enemies
{
    /// <summary>
    /// Standard Alien invader (arcade look).
    /// Uses thrusters to descend and land on Earth's surface, then occupies Earth until defeated.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class AlienEnemy : MonoBehaviour
    {
        [Header("Base Alien Stats")]
        [SerializeField] private float baseHealth = 35f;
        [SerializeField] private float baseDescendSpeed = 0.85f;
        [SerializeField] private float swayAmplitude = 1.1f;
        [SerializeField] private float swayFrequency = 1.5f;
        [SerializeField] private float earthSurfaceY = -3.1f;
        [SerializeField] private float occupationDamagePerSecond = 2.2f;
        [SerializeField] private int baseCreditReward = 15;

        [Header("Thrusters & Attack")]
        [SerializeField] private GameObject thrusterFlame;
        [SerializeField] private Projectile enemyProjectilePrefab;
        [SerializeField] private float baseFireInterval = 2.6f;
        [SerializeField] private float projectileDamage = 10f;

        public event Action<AlienEnemy> OnAlienDefeated;

        private float _health;
        private float _maxHealth;
        private float _descendSpeed;
        private float _fireInterval;
        private float _scaledDamage;
        private float _nextFireTime;
        private float _spawnX;
        private float _timeAlive;
        private int _creditReward;
        private bool _hasLandedOnEarth;
        private SpriteRenderer _spriteRenderer;
        private WorldHealthBar _healthBar;
        private LevelManager _levelManager;
        private Transform _cachedHeroTransform;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _levelManager = FindFirstObjectByType<LevelManager>();
            var hero = FindFirstObjectByType<NexusKnight.Player.HeroController>();
            if (hero != null) _cachedHeroTransform = hero.transform;
            _healthBar = GetComponent<WorldHealthBar>() ?? gameObject.AddComponent<WorldHealthBar>();
            _healthBar.Configure(new Vector3(0f, 0.78f, 0f), new Vector2(1.0f, 0.12f), new Color(1f, 0.25f, 0.25f));
        }

        public void Initialize(int level, float difficultyMultiplier)
        {
            _maxHealth = baseHealth * difficultyMultiplier;
            _health = _maxHealth;
            _healthBar?.SetProgress(_health, _maxHealth);

            _descendSpeed = baseDescendSpeed * (1f + level * 0.02f);
            _fireInterval = Mathf.Max(0.6f, baseFireInterval / (1f + level * 0.025f));
            _scaledDamage = projectileDamage * (1f + level * 0.03f);
            _creditReward = Mathf.RoundToInt(baseCreditReward * (1f + level * 0.08f));

            _spawnX = transform.position.x;
            _timeAlive = 0f;
            _hasLandedOnEarth = false;
            _nextFireTime = Time.time + UnityEngine.Random.Range(0.8f, _fireInterval);

            if (thrusterFlame != null)
                thrusterFlame.SetActive(true);
        }

        private void Update()
        {
            _timeAlive += Time.deltaTime;
            Vector3 pos = transform.position;

            if (!_hasLandedOnEarth)
            {
                // Descend with thrusters toward Earth's surface
                float xOffset = Mathf.Sin(_timeAlive * swayFrequency) * swayAmplitude;
                pos.x = Mathf.Clamp(_spawnX + xOffset, -8f, 8f);
                pos.y -= _descendSpeed * Time.deltaTime;

                if (pos.y <= earthSurfaceY)
                {
                    pos.y = earthSurfaceY;
                    _hasLandedOnEarth = true;
                    if (thrusterFlame != null)
                        thrusterFlame.SetActive(false);
                }
            }
            else
            {
                // Landed on Earth: patrol ground and occupy Earth
                pos.x = Mathf.Clamp(_spawnX + Mathf.Sin(_timeAlive * 1.2f) * 0.9f, -8f, 8f);
                if (_levelManager != null)
                {
                    _levelManager.ApplyEarthOccupationDamage(occupationDamagePerSecond * Time.deltaTime);
                }
            }

            transform.position = pos;

            if (Time.time >= _nextFireTime)
            {
                FireAtHero();
                _nextFireTime = Time.time + _fireInterval;
            }
        }

        private void FireAtHero()
        {
            if (enemyProjectilePrefab == null) return;
            Vector2 dir = _hasLandedOnEarth ? Vector2.left : Vector2.down;
            if (_hasLandedOnEarth && _cachedHeroTransform != null)
            {
                dir = ((Vector2)(_cachedHeroTransform.position - transform.position)).normalized;
            }

            Projectile proj = ProjectilePool.Instance.Get(enemyProjectilePrefab, transform.position + Vector3.down * 0.35f, Quaternion.identity);
            proj.Initialize(dir, 7.5f, _scaledDamage, false, false, new Color(0.55f, 1f, 0.25f));
        }

        public void TakeDamage(float amount)
        {
            _health -= amount;
            _healthBar?.SetProgress(_health, _maxHealth);

            if (_spriteRenderer != null)
            {
                float ratio = Mathf.Clamp01(_health / _maxHealth);
                _spriteRenderer.color = Color.Lerp(new Color(1f, 0.45f, 0.45f), Color.white, ratio);
            }

            if (_health <= 0f)
            {
                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCredits(_creditReward);
                }
                SoundManager.Instance.PlayBombBlast();
                OnAlienDefeated?.Invoke(this);
                Destroy(gameObject);
            }
        }
    }
}
