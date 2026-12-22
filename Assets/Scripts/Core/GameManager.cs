using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NexusKnight.Core
{
    public enum GameState
    {
        Intro,
        PlayingEarth,
        PlayingSpaceFinal,
        UpgradeShop,
        GameOverDefeat,
        VictoryLevel100
    }

    /// <summary>
    /// Central singleton orchestrating game state, persistence, level progression,
    /// and transitions between Intro, Earth Defense (1-99), Upgrade Shop, and Space Final Boss (100).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene Names")]
        [SerializeField] private string introSceneName = "IntroScene";
        [SerializeField] private string earthBattleSceneName = "EarthBattleScene";
        [SerializeField] private string spaceFinalSceneName = "SpaceFinalBossScene";

        [Header("Core References")]
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private LevelManager levelManager;

        public GameSaveData SaveData { get; private set; }
        public GameState CurrentState { get; private set; } = GameState.Intro;

        public event Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureManagers();
            LoadProgress();
        }

        private void EnsureManagers()
        {
            if (economyManager == null)
                economyManager = GetComponent<EconomyManager>() ?? gameObject.AddComponent<EconomyManager>();

            if (levelManager == null)
                levelManager = GetComponent<LevelManager>() ?? gameObject.AddComponent<LevelManager>();

            economyManager.OnCreditsChanged += HandleCreditsChanged;
            levelManager.OnLevelCompleted += HandleLevelCompleted;
            levelManager.OnEarthOccupied += HandleEarthOccupied;
        }

        public void LoadProgress()
        {
            SaveData = SaveSystem.Load();
            economyManager.Initialize(SaveData.credits);
        }

        public void SaveProgress()
        {
            if (SaveData == null) return;
            SaveData.credits = economyManager.Credits;
            SaveSystem.Save(SaveData);
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(newState);
        }

        public void StartGameFromIntro()
        {
            int targetLevel = Mathf.Clamp(SaveData.currentLevel, 1, LevelManager.MaxLevel);
            LaunchLevel(targetLevel);
        }

        public void LaunchLevel(int level)
        {
            level = Mathf.Clamp(level, 1, LevelManager.MaxLevel);
            SaveData.currentLevel = level;
            SaveProgress();

            if (levelManager.IsFinalSpaceLevel(level))
            {
                SetState(GameState.PlayingSpaceFinal);
                LoadSceneIfPresent(spaceFinalSceneName, () => levelManager.StartLevel(level));
            }
            else
            {
                SetState(GameState.PlayingEarth);
                LoadSceneIfPresent(earthBattleSceneName, () => levelManager.StartLevel(level));
            }
        }

        public void RetryCurrentLevel()
        {
            LaunchLevel(levelManager.CurrentLevel);
        }

        public void AdvanceToNextLevel()
        {
            if (levelManager.CurrentLevel >= LevelManager.MaxLevel)
            {
                SaveData.gameCompleted = true;
                SaveProgress();
                SetState(GameState.VictoryLevel100);
                return;
            }

            int next = levelManager.CurrentLevel + 1;
            if (next > SaveData.highestLevelUnlocked)
            {
                SaveData.highestLevelUnlocked = next;
            }

            LaunchLevel(next);
        }

        public void TriggerHeroDefeated()
        {
            if (economyManager != null)
                economyManager.DeductPenalty(50f);

            SaveProgress();
            SetState(GameState.GameOverDefeat);
        }

        public void ReturnToIntro()
        {
            SaveProgress();
            SetState(GameState.Intro);
            LoadSceneIfPresent(introSceneName, null);
        }

        private void HandleCreditsChanged(float newCredits)
        {
            if (SaveData != null)
            {
                SaveData.credits = newCredits;
                SaveSystem.Save(SaveData);
            }
        }

        private void HandleLevelCompleted(int completedLevel)
        {
            // Small level completion reward increasing by $0.15 every level
            float bonus = 1f + (completedLevel - 1) * 0.15f;
            economyManager.AddCredits(bonus);

            if (completedLevel >= LevelManager.MaxLevel)
            {
                SaveData.gameCompleted = true;
                SaveProgress();
                SetState(GameState.VictoryLevel100);
            }
            else
            {
                if (completedLevel + 1 > SaveData.highestLevelUnlocked)
                {
                    SaveData.highestLevelUnlocked = completedLevel + 1;
                }
                SaveData.currentLevel = completedLevel + 1;
                SaveProgress();
                SetState(GameState.UpgradeShop);
            }
        }

        private void HandleEarthOccupied()
        {
            TriggerHeroDefeated();
        }

        private void LoadSceneIfPresent(string sceneName, Action afterLoad)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                afterLoad?.Invoke();
                return;
            }

            if (SceneManager.GetActiveScene().name == sceneName)
            {
                afterLoad?.Invoke();
                return;
            }

            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.sceneLoaded += OnSceneLoadedOnce;
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                afterLoad?.Invoke();
            }

            void OnSceneLoadedOnce(Scene scene, LoadSceneMode mode)
            {
                if (scene.name != sceneName) return;
                SceneManager.sceneLoaded -= OnSceneLoadedOnce;
                afterLoad?.Invoke();
            }
        }
    }
}
