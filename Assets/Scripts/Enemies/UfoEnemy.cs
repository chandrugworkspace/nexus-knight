using System;
using UnityEngine;
using NexusKnight.Core;
using NexusKnight.UI;
using NexusKnight.Weapons;

namespace NexusKnight.Enemies
{
    /// <summary>
    /// Alien UFO scout/gunship that appears starting at Level 15+.
    /// Sweeps across the sky with thrusters and fires plasma bolts at the Hero.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class UfoEnemy : MonoBehaviour
    {
        [Header("UFO Stats")]
        [SerializeField] private float baseHealth = 70f;
        [SerializeField] private float horizontalSpeed = 4.2f;
        [SerializeField] private float hoverBoundsX = 7.6f;
        [SerializeField] private int baseCreditReward = 45;

        [Header("Attack")]
        [SerializeField] private Projectile enemyProjectilePrefab;
        [SerializeField] private float baseFireInterval = 1.85f;
        [SerializeField] private float projectileDamage = 14f;

        public event Action<UfoEnemy> OnUfoDefeated;

        private float _health;
        private float _maxHealth;
        private float _speed;
        private float _fireInterval;
        private float _scaledDamage;
        private float _nextFireTime;
        private int _creditReward;
        private float _direction = 1f;
        private float _baseY;
        private WorldHealthBar _healthBar;
        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _healthBar = GetComponent<WorldHealthBar>() ?? gameObject.AddComponent<WorldHealthBar>();
            _healthBar.Configure(new Vector3(0f, 0.72f, 0f), new Vector2(1.25f, 0.12f), new Color(0.75f, 0.25f, 1f));
        }

        public void Initialize(int level, float difficultyMultiplier)
        {
            _maxHealth = baseHealth * difficultyMultiplier;
            _health = _maxHealth;
            _speed = horizontalSpeed * (1f + (level - 15) * 0.018f);
            _fireInterval = Mathf.Max(0.55f, baseFireInterval / (1f + (level - 15) * 0.02f));
            _scaledDamage = projectileDamage * (1f + level * 0.035f);
            _creditReward = Mathf.RoundToInt(baseCreditReward * (1f + level * 0.05f));
            _direction = UnityEngine.Random.value > 0.5f ? 1f : -1f;
            _baseY = transform.position.y;
            _nextFireTime = Time.time + UnityEngine.Random.Range(0.5f, _fireInterval);

            _healthBar?.SetProgress(_health, _maxHealth);
        }

        private void Update()
        {
            Vector3 pos = transform.position;
            pos.x += _direction * _speed * Time.deltaTime;
            if (pos.x >= hoverBoundsX) _direction = -1f;
            else if (pos.x <= -hoverBoundsX) _direction = 1f;

            pos.y = _baseY + Mathf.Sin(Time.time * 2.5f) * 0.35f;
            transform.position = pos;

            if (Time.time >= _nextFireTime)
            {
                FirePlasma();
                _nextFireTime = Time.time + _fireInterval;
            }
        }

        private void FirePlasma()
        {
            if (enemyProjectilePrefab == null) return;
            SoundManager.Instance.PlayUfoSound();
            Projectile proj = ProjectilePool.Instance.Get(enemyProjectilePrefab, transform.position + Vector3.down * 0.45f, Quaternion.identity);
            proj.Initialize(Vector2.down, 9.5f, _scaledDamage, false, false, new Color(0.85f, 0.35f, 1f));
        }

        public void TakeDamage(float amount)
        {
            _health -= amount;
            _healthBar?.SetProgress(_health, _maxHealth);

            if (_spriteRenderer != null)
            {
                float ratio = Mathf.Clamp01(_health / _maxHealth);
                _spriteRenderer.color = Color.Lerp(new Color(1f, 0.4f, 0.4f), Color.white, ratio);
            }

            if (_health <= 0f)
            {
                if (EconomyManager.Instance != null)
                    EconomyManager.Instance.AddCredits(_creditReward);

                SoundManager.Instance.PlayBombBlast();
                OnUfoDefeated?.Invoke(this);
                Destroy(gameObject);
            }
        }
    }
}
