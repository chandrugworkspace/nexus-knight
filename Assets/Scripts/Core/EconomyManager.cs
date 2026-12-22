using System;
using UnityEngine;

namespace NexusKnight.Core
{
    /// <summary>
    /// Manages player credits (supports fractional $0.15 level scaling) earned from
    /// bullet hits, defeated enemies, and level completions.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        public event Action<float> OnCreditsChanged;

        public float Credits { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public void Initialize(float startingCredits)
        {
            Credits = Mathf.Max(0f, startingCredits);
            OnCreditsChanged?.Invoke(Credits);
        }

        public void AddCredits(float amount)
        {
            if (Mathf.Approximately(amount, 0f)) return;
            Credits = Mathf.Round((Credits + amount) * 100f) / 100f;
            OnCreditsChanged?.Invoke(Credits);
        }

        public void DeductPenalty(float amount)
        {
            if (amount <= 0f) return;
            Credits = Mathf.Round((Credits - amount) * 100f) / 100f;
            OnCreditsChanged?.Invoke(Credits);
        }

        public bool CanAfford(float cost) => Credits + 0.001f >= cost;

        public bool SpendCredits(float cost)
        {
            if (cost < 0f || !CanAfford(cost)) return false;
            Credits = Mathf.Max(0f, Mathf.Round((Credits - cost) * 100f) / 100f);
            OnCreditsChanged?.Invoke(Credits);
            return true;
        }
    }
}
