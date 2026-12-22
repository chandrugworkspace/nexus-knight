using UnityEngine;
using NexusKnight.Player;

namespace NexusKnight.Environment
{
    /// <summary>
    /// Battlefield obstacle (energy barricade / alien stasis pylon / debris)
    /// that temporarily blocks hero fire and slows the hero until destroyed or expired.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Obstacle : MonoBehaviour
    {
        [Header("Obstacle Stats")]
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private float autoDespawnSeconds = 14f;
        [SerializeField] private float heroSlowMultiplier = 0.45f;

        private float _currentHealth;
        private float _timer;
        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Initialize(float difficultyMultiplier)
        {
            _currentHealth = maxHealth * Mathf.Max(1f, difficultyMultiplier * 0.6f);
            _timer = 0f;
        }

        private void OnEnable()
        {
            if (_currentHealth <= 0f)
                _currentHealth = maxHealth;
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= autoDespawnSeconds)
            {
                Destroy(gameObject);
            }
        }

        public void TakeDamage(float amount)
        {
            _currentHealth -= amount;
            if (_spriteRenderer != null)
            {
                float ratio = Mathf.Clamp01(_currentHealth / maxHealth);
                _spriteRenderer.color = Color.Lerp(Color.red, new Color(0.75f, 0.5f, 0.2f), ratio);
            }

            if (_currentHealth <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HeroController hero = other.GetComponent<HeroController>();
            if (hero != null)
            {
                hero.ApplyTemporarySlow(heroSlowMultiplier, 0.35f);
            }
        }
    }
}
