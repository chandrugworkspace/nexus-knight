using UnityEngine;
using NexusKnight.Core;
using NexusKnight.Enemies;
using NexusKnight.Environment;
using NexusKnight.Player;
using NexusKnight.UI;

namespace NexusKnight.Weapons
{
    /// <summary>
    /// High-tech projectile fired by the Hero, Spacecraft, Aliens, or Bosses.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float lifetime = 4f;

        private Vector2 _direction;
        private float _speed;
        private float _damage;
        private bool _isPlayerProjectile;
        private bool _pierce;
        private float _timer;
        private Projectile _poolPrefab;
        private SpriteRenderer _spriteRenderer;
        private static HeroController _cachedHero;

        public void SetPoolPrefab(Projectile prefab) => _poolPrefab = prefab;

        private void Despawn()
        {
            if (_poolPrefab != null && ProjectilePool.Instance != null)
                ProjectilePool.Instance.Return(_poolPrefab, this);
            else
                Destroy(gameObject);
        }

        private static HeroController GetHero()
        {
            if (_cachedHero == null)
                _cachedHero = FindFirstObjectByType<HeroController>();
            return _cachedHero;
        }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }

        public void Initialize(Vector2 direction, float speed, float damage, bool isPlayerProjectile, bool pierce, Color tint)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _isPlayerProjectile = isPlayerProjectile;
            _pierce = pierce;
            _timer = 0f;

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = tint;
            }

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void Update()
        {
            transform.position += (Vector3)(_direction * (_speed * Time.deltaTime));
            _timer += Time.deltaTime;
            if (_timer >= lifetime)
            {
                Despawn();
            }
        }

        private void AwardHitCredits(int amount)
        {
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.AddCredits(amount);

            if (GameHUD.Instance != null)
                GameHUD.Instance.SpawnHitCreditPopup(transform.position, amount);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isPlayerProjectile)
            {
                Obstacle obstacle = other.GetComponent<Obstacle>();
                if (obstacle != null)
                {
                    obstacle.TakeDamage(_damage);
                    AwardHitCredits(7);
                    SoundManager.Instance.PlaySatelliteHit();
                    if (!_pierce) Despawn();
                    return;
                }

                BossShield shield = other.GetComponent<BossShield>();
                if (shield != null && shield.IsActive)
                {
                    shield.DamageShield(_damage);
                    AwardHitCredits(12);
                    BossController parentBoss = shield.GetComponentInParent<BossController>();
                    SoundManager.Instance.PlayBossSound(parentBoss != null && parentBoss.IsMilestoneBoss);
                    GetHero()?.RegisterBossHit();
                    Despawn();
                    return;
                }

                BossController boss = other.GetComponent<BossController>();
                if (boss != null)
                {
                    boss.TakeDamage(_damage);
                    AwardHitCredits(12);
                    SoundManager.Instance.PlayBossSound(boss.IsMilestoneBoss);
                    GetHero()?.RegisterBossHit();
                    if (!_pierce) Despawn();
                    return;
                }

                AlienEnemy alien = other.GetComponent<AlienEnemy>();
                if (alien != null)
                {
                    alien.TakeDamage(_damage);
                    AwardHitCredits(5);
                    SoundManager.Instance.PlayAlienSound();
                    if (!_pierce) Despawn();
                    return;
                }

                UfoEnemy ufo = other.GetComponent<UfoEnemy>();
                if (ufo != null)
                {
                    ufo.TakeDamage(_damage);
                    AwardHitCredits(8);
                    SoundManager.Instance.PlayUfoSound();
                    if (!_pierce) Despawn();
                    return;
                }
            }
            else
            {
                Obstacle obstacle = other.GetComponent<Obstacle>();
                if (obstacle != null)
                {
                    obstacle.TakeDamage(_damage * 0.5f);
                    Despawn();
                    return;
                }

                HeroController hero = other.GetComponent<HeroController>();
                if (hero != null)
                {
                    hero.TakeDamage(_damage);
                    Despawn();
                    return;
                }

                SpacecraftController ship = other.GetComponent<SpacecraftController>();
                if (ship != null)
                {
                    ship.TakeDamage(_damage);
                    Despawn();
                }
            }
        }
    }
}
