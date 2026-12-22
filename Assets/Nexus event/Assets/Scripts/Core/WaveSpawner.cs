using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NexusKnight.Enemies;
using NexusKnight.Environment;

namespace NexusKnight.Core
{
    /// <summary>
    /// Spawns alien waves, battlefield obstacles, and every-5-level Bosses (plus Level 100 Omega Boss).
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private AlienEnemy alienPrefab;
        [SerializeField] private UfoEnemy ufoPrefab;
        [SerializeField] private BossController bossPrefab;
        [SerializeField] private Obstacle obstaclePrefab;

        [Header("Spawn Area")]
        [SerializeField] private float spawnHalfWidth = 7.2f;
        [SerializeField] private float alienSpawnY = 4.6f;
        [SerializeField] private float bossSpawnY = 5.2f;
        [SerializeField] private float spawnInterval = 1.15f;

        private LevelManager _levelManager;
        private EnvironmentAreaManager _areaManager;
        private readonly List<AlienEnemy> _activeAliens = new List<AlienEnemy>();
        private readonly List<UfoEnemy> _activeUfos = new List<UfoEnemy>();
        private BossController _activeBoss;
        private int _aliensRemainingToSpawn;
        private bool _waveRunning;

        private void Awake()
        {
            _levelManager = FindFirstObjectByType<LevelManager>();
            _areaManager = FindFirstObjectByType<EnvironmentAreaManager>();
        }

        private void Start()
        {
            // Fallback if user presses Play directly in a BattleScene without going through IntroScene
            if (!_waveRunning && _levelManager != null)
            {
                bool isSpace = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SpaceFinalBossScene";
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SetState(isSpace ? GameState.PlayingSpaceFinal : GameState.PlayingEarth);
                }
                int targetLevel = isSpace ? LevelManager.MaxLevel : _levelManager.CurrentLevel;
                _levelManager.StartLevel(targetLevel);
            }
        }

        private void OnEnable()
        {
            if (_levelManager != null)
            {
                _levelManager.OnLevelStarted += HandleLevelStarted;
            }
        }

        private void OnDisable()
        {
            if (_levelManager != null)
            {
                _levelManager.OnLevelStarted -= HandleLevelStarted;
            }
        }

        private void Update()
        {
            if (!_waveRunning || _levelManager == null) return;

            _levelManager.TickPassiveOccupation(Time.deltaTime, _activeAliens.Count);

            if (_aliensRemainingToSpawn <= 0 && _activeAliens.Count == 0 && _activeUfos.Count == 0 && _activeBoss == null)
            {
                _waveRunning = false;
                _levelManager.CompleteCurrentLevel();
            }
        }

        private void HandleLevelStarted(int level)
        {
            StopAllCoroutines();
            ClearRemainingEntities();
            StartCoroutine(RunWaveRoutine(level));
        }

        private IEnumerator RunWaveRoutine(int level)
        {
            _waveRunning = true;
            float diff = _levelManager.GetDifficultyMultiplier(level);
            _aliensRemainingToSpawn = _levelManager.GetAliensCountForLevel(level);

            bool isBossLevel = _levelManager.IsBossLevel(level);
            bool isSpaceFinal = _levelManager.IsFinalSpaceLevel(level);

            if (!isSpaceFinal)
            {
                _areaManager?.ApplyAreaForLevel(level);
                SpawnObstacles(level, diff);
            }

            // Spawn Alien UFOs starting at Level 15+
            if (level >= 15 && ufoPrefab != null)
            {
                int ufoCount = Mathf.Min(4, 1 + (level - 15) / 10);
                for (int i = 0; i < ufoCount; i++)
                {
                    float ux = Random.Range(-spawnHalfWidth, spawnHalfWidth);
                    float uy = Random.Range(2.4f, 3.8f);
                    UfoEnemy ufo = Instantiate(ufoPrefab, new Vector3(ux, uy, 0f), Quaternion.identity);
                    ufo.Initialize(level, diff);
                    ufo.OnUfoDefeated += u => _activeUfos.Remove(u);
                    _activeUfos.Add(ufo);
                }
            }

            if (isBossLevel && bossPrefab != null)
            {
                _activeBoss = Instantiate(bossPrefab, new Vector3(0f, bossSpawnY, 0f), Quaternion.identity);
                _activeBoss.Initialize(level, diff, isSpaceFinal);
                _activeBoss.OnBossDefeated += boss => _activeBoss = null;
            }

            float dynamicInterval = Mathf.Max(0.35f, spawnInterval - level * 0.006f);
            while (_aliensRemainingToSpawn > 0)
            {
                SpawnSingleAlien(level, diff);
                _aliensRemainingToSpawn--;
                yield return new WaitForSeconds(dynamicInterval);
            }
        }

        private void SpawnSingleAlien(int level, float diff)
        {
            if (alienPrefab == null) return;
            float x = Random.Range(-spawnHalfWidth, spawnHalfWidth);
            AlienEnemy alien = Instantiate(alienPrefab, new Vector3(x, alienSpawnY, 0f), Quaternion.identity);
            alien.Initialize(level, diff);
            alien.OnAlienDefeated += a => _activeAliens.Remove(a);
            _activeAliens.Add(alien);
        }

        private void SpawnObstacles(int level, float diff)
        {
            if (obstaclePrefab == null) return;
            int obstacleCount = level >= 3 ? Mathf.Min(4, 1 + level / 15) : 0;
            for (int i = 0; i < obstacleCount; i++)
            {
                float x = Random.Range(-5.5f, 5.5f);
                float y = Random.Range(-1.8f, 0.8f);
                Obstacle obs = Instantiate(obstaclePrefab, new Vector3(x, y, 0f), Quaternion.identity);
                obs.Initialize(diff);
            }
        }

        private void ClearRemainingEntities()
        {
            foreach (AlienEnemy alien in _activeAliens)
            {
                if (alien != null) Destroy(alien.gameObject);
            }
            _activeAliens.Clear();

            foreach (UfoEnemy ufo in _activeUfos)
            {
                if (ufo != null) Destroy(ufo.gameObject);
            }
            _activeUfos.Clear();

            if (_activeBoss != null)
            {
                Destroy(_activeBoss.gameObject);
                _activeBoss = null;
            }
        }
    }
}
