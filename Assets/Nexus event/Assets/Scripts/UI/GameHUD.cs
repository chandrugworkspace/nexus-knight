using UnityEngine;
using UnityEngine.UI;
using NexusKnight.Core;
using NexusKnight.Environment;
using NexusKnight.Player;

namespace NexusKnight.UI
{
    /// <summary>
    /// Displays Level (1-100), Credits, Earth Integrity, Hero/Spacecraft Health,
    /// and Game Over / Victory (Level 100) overlays.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public static GameHUD Instance { get; private set; }

        [Header("HUD Text & Bars")]
        [SerializeField] private Text levelText;
        [SerializeField] private Text areaText;
        [SerializeField] private Text creditsText;
        [SerializeField] private Slider earthIntegrityBar;
        [SerializeField] private Slider heroHealthBar;

        [Header("Panels")]
        [SerializeField] private GameObject upgradeShopPanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject pauseMenuPanel;

        [Header("Audio Settings")]
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Text feedbackStatusText;

        private LevelManager _levelManager;
        private EnvironmentAreaManager _areaManager;
        private HeroController _hero;
        private SpacecraftController _spacecraft;
        private Canvas _canvas;

        private void Awake()
        {
            Instance = this;
            _canvas = GetComponent<Canvas>();
        }

        private void Start()
        {
            _levelManager = FindFirstObjectByType<LevelManager>();
            _areaManager = FindFirstObjectByType<EnvironmentAreaManager>();
            _hero = FindFirstObjectByType<HeroController>();
            _spacecraft = FindFirstObjectByType<SpacecraftController>();

            if (_areaManager != null)
            {
                _areaManager.OnAreaChanged += UpdateArea;
                UpdateArea(_areaManager.CurrentAreaLabel);
            }

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnCreditsChanged += UpdateCredits;
                UpdateCredits(EconomyManager.Instance.Credits);
            }

            if (_levelManager != null)
            {
                _levelManager.OnLevelStarted += UpdateLevel;
                _levelManager.OnEarthIntegrityChanged += UpdateEarthIntegrity;
                UpdateLevel(_levelManager.CurrentLevel);
            }

            if (_areaManager != null)
                _areaManager.OnAreaChanged -= UpdateArea;

            if (_hero != null)
                _hero.OnHealthChanged += UpdateHeroHealth;

            if (_spacecraft != null)
                _spacecraft.OnHullChanged += UpdateHeroHealth;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
        }

        private void UpdateLevel(int level)
        {
            if (levelText == null) return;
            string tag = level >= LevelManager.MaxLevel ? "FINAL SPACE BOSS - LVL 100"
                : (level % LevelManager.BossInterval == 0 ? $"BOSS LEVEL {level}/100" : $"LEVEL {level}/100");
            levelText.text = tag;
        }

        private void UpdateArea(string label)
        {
            if (areaText != null)
                areaText.text = label;
        }

        private void UpdateCredits(float credits)
        {
            if (creditsText == null) return;
            creditsText.text = credits < 0f
                ? $"CREDITS: -${Mathf.Abs(credits):F2}"
                : $"CREDITS: ${credits:F2}";
            creditsText.color = credits < 0f ? new Color(1f, 0.25f, 0.25f, 1f) : Color.white;
        }

        public void SpawnHitCreditPopup(Vector3 worldPos, int amount)
        {
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            RectTransform targetRect = creditsText != null ? creditsText.rectTransform : null;
            if (amount < 0)
                FloatingCreditPopup.SpawnDeductionAtCredits($"-${Mathf.Abs(amount)}", targetRect, _canvas);
            else
                FloatingCreditPopup.Spawn(worldPos, amount, targetRect, _canvas);
        }

        private void UpdateEarthIntegrity(float current, float max)
        {
            if (earthIntegrityBar != null && max > 0f)
                earthIntegrityBar.value = current / max;
        }

        private void UpdateHeroHealth(float current, float max)
        {
            if (heroHealthBar != null && max > 0f)
                heroHealthBar.value = current / max;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (upgradeShopPanel != null)
                upgradeShopPanel.SetActive(state == GameState.UpgradeShop);

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(state == GameState.GameOverDefeat);
                if (state == GameState.GameOverDefeat)
                    SpawnHitCreditPopup(Vector3.zero, -50);
            }

            if (victoryPanel != null)
                victoryPanel.SetActive(state == GameState.VictoryLevel100);
        }

        public void OnPauseClicked()
        {
            SoundManager.Instance.PlayTriggerClick();
            Time.timeScale = 0f;
            if (musicVolumeSlider != null)
                musicVolumeSlider.SetValueWithoutNotify(SoundManager.Instance.MusicVolume);
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.SetValueWithoutNotify(SoundManager.Instance.SfxVolume);
            if (pauseMenuPanel != null)
                pauseMenuPanel.SetActive(true);
        }

        public void OnMusicVolumeChanged(float value) => SoundManager.Instance.SetMusicVolume(value);
        public void OnSfxVolumeChanged(float value) => SoundManager.Instance.SetSfxVolume(value);

        public void OnFeedbackClicked()
        {
            SoundManager.Instance.PlayTriggerClick();
            const string email = "nexusknightgamestudio@gmail.com";
            GUIUtility.systemCopyBuffer = email;
            if (feedbackStatusText != null)
                feedbackStatusText.text = $"Copied: {email}";
            Application.OpenURL($"mailto:{email}?subject=Nexus%20Knight%20Feedback");
        }

        public void OnResumeClicked()
        {
            SoundManager.Instance.PlayTriggerClick();
            Time.timeScale = 1f;
            if (pauseMenuPanel != null)
                pauseMenuPanel.SetActive(false);
        }

        public void OnRetryClicked()
        {
            SoundManager.Instance.PlayTriggerClick();
            Time.timeScale = 1f;
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
            EconomyManager.Instance?.DeductPenalty(200f);
            SpawnHitCreditPopup(Vector3.zero, -200);
            GameManager.Instance?.RetryCurrentLevel();
        }

        public void OnNextLevelClicked()
        {
            Time.timeScale = 1f;
            GameManager.Instance?.AdvanceToNextLevel();
        }

        public void OnMainMenuClicked()
        {
            Time.timeScale = 1f;
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
            EconomyManager.Instance?.DeductPenalty(200f);
            SpawnHitCreditPopup(Vector3.zero, -200);
            GameManager.Instance?.ReturnToIntro();
        }

        private void OnDestroy()
        {
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnCreditsChanged -= UpdateCredits;

            if (_levelManager != null)
            {
                _levelManager.OnLevelStarted -= UpdateLevel;
                _levelManager.OnEarthIntegrityChanged -= UpdateEarthIntegrity;
            }

            if (_areaManager != null)
                _areaManager.OnAreaChanged -= UpdateArea;

            if (_hero != null)
                _hero.OnHealthChanged -= UpdateHeroHealth;

            if (_spacecraft != null)
                _spacecraft.OnHullChanged -= UpdateHeroHealth;

            if (GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
        }
    }
}
