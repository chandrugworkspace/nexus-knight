using System;
using UnityEngine;

namespace NexusKnight.Core
{
    /// <summary>
    /// Computes level progression (1 to 100), boss milestones (every 5 levels),
    /// alien difficulty scaling, and Earth-to-Space transition at Level 100.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public const int MaxLevel = 100;
        public const int BossInterval = 5;

        [Header("Earth Occupation Settings")]
        [SerializeField] private float maxEarthIntegrity = 100f;
        [SerializeField] private float passiveOccupationRatePerSecond = 0.25f;

        public event Action<int> OnLevelStarted;
        public event Action<int> OnLevelCompleted;
        public event Action<float, float> OnEarthIntegrityChanged;
        public event Action OnEarthOccupied;
        public event Action OnFinalBossLevelReached;

        public int CurrentLevel { get; private set; } = 1;
        public float EarthIntegrity { get; private set; }

        public bool IsBossLevel(int level) => level > 0 && level % BossInterval == 0;
        public bool IsFinalSpaceLevel(int level) => level >= MaxLevel;

        /// <summary>
        /// Difficulty multiplier that scales smoothly from 1.0 at level 1 up to ~12.0 at level 100.
        /// </summary>
        public float GetDifficultyMultiplier(int level)
        {
            float clamped = Mathf.Clamp(level, 1, MaxLevel);
            return 1f + (clamped - 1f) * 0.08f + Mathf.Pow(clamped / 25f, 1.5f);
        }

        public int GetAliensCountForLevel(int level)
        {
            if (IsFinalSpaceLevel(level)) return 10; // Final Omega Boss + space escorts
            if (IsBossLevel(level)) return 6 + (level / BossInterval) * 2;
            return 8 + Mathf.RoundToInt(level * 0.45f);
        }

        public void StartLevel(int level)
        {
            CurrentLevel = Mathf.Clamp(level, 1, MaxLevel);
            EarthIntegrity = maxEarthIntegrity;
            OnEarthIntegrityChanged?.Invoke(EarthIntegrity, maxEarthIntegrity);
            OnLevelStarted?.Invoke(CurrentLevel);

            if (IsFinalSpaceLevel(CurrentLevel))
            {
                OnFinalBossLevelReached?.Invoke();
            }
        }

        public void ApplyEarthOccupationDamage(float amount)
        {
            if (EarthIntegrity <= 0f) return;
            EarthIntegrity = Mathf.Max(0f, EarthIntegrity - amount);
            OnEarthIntegrityChanged?.Invoke(EarthIntegrity, maxEarthIntegrity);

            if (EarthIntegrity <= 0f)
            {
                OnEarthOccupied?.Invoke();
            }
        }

        public void TickPassiveOccupation(float deltaTime, int activeAliensCount)
        {
            if (IsFinalSpaceLevel(CurrentLevel) || activeAliensCount <= 0) return;
            float drain = passiveOccupationRatePerSecond * (1f + activeAliensCount * 0.1f) * deltaTime;
            ApplyEarthOccupationDamage(drain);
        }

        public void CompleteCurrentLevel()
        {
            OnLevelCompleted?.Invoke(CurrentLevel);
        }
    }
}
