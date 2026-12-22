using System;
using UnityEngine;

namespace NexusKnight.Enemies
{
    /// <summary>
    /// Short-duration starting energy shield used by Boss Aliens at the beginning of a boss fight.
    /// The Hero can break the shield during this opening window to stun and expose the boss.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BossShield : MonoBehaviour
    {
        [Header("Starting Shield Settings")]
        [SerializeField] private float baseShieldHealth = 120f;
        [SerializeField] private float startingShieldDuration = 6.5f;

        public event Action<bool> OnShieldEnded; // true = broken by hero, false = expired naturally

        public bool IsActive { get; private set; }
        public float CurrentShieldHealth { get; private set; }
        public float MaxShieldHealth { get; private set; }
        public float RemainingTime { get; private set; }

        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void ActivateStartingShield(float difficultyMultiplier)
        {
            MaxShieldHealth = baseShieldHealth * Mathf.Max(1f, difficultyMultiplier * 0.7f);
            CurrentShieldHealth = MaxShieldHealth;
            RemainingTime = startingShieldDuration;
            IsActive = true;
            gameObject.SetActive(true);
            UpdateVisuals();
        }

        private void Update()
        {
            if (!IsActive) return;

            RemainingTime -= Time.deltaTime;
            if (RemainingTime <= 0f)
            {
                Deactivate(brokenByHero: false);
            }
        }

        public void DamageShield(float damage)
        {
            if (!IsActive) return;

            CurrentShieldHealth -= damage;
            UpdateVisuals();

            if (CurrentShieldHealth <= 0f)
            {
                Deactivate(brokenByHero: true);
            }
        }

        private void UpdateVisuals()
        {
            if (_spriteRenderer == null || MaxShieldHealth <= 0f) return;
            float ratio = Mathf.Clamp01(CurrentShieldHealth / MaxShieldHealth);
            Color c = Color.Lerp(new Color(1f, 0.35f, 0.2f, 0.45f), new Color(0.25f, 0.85f, 1f, 0.65f), ratio);
            _spriteRenderer.color = c;
        }

        private void Deactivate(bool brokenByHero)
        {
            IsActive = false;
            gameObject.SetActive(false);
            OnShieldEnded?.Invoke(brokenByHero);
        }
    }
}
