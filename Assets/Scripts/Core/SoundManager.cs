using UnityEngine;

namespace NexusKnight.Core
{
    /// <summary>
    /// Manages all game Music (Common Menu vs. Gameplay Metal) and Sound Effects
    /// (Guns, Aliens, UFOs, Bosses, Level 50/100 Boss, Bomb Blast) with player-adjustable
    /// volume controls persisted in SaveSystem.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        private static SoundManager _instance;
        public static SoundManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<SoundManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("SoundManager");
                        _instance = go.AddComponent<SoundManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        [Header("Background Music Clips")]
        [SerializeField] private AudioClip gameplayActionMusic;     // strawberry_candy-action-music-powerful-metal-651391

        [Header("Weapon SFX")]
        [SerializeField] private AudioClip machineGunClip;          // machine-gun-01
        [SerializeField] private AudioClip gunCockingClip;          // gun-cocking-03
        [SerializeField] private AudioClip triggerClickClip;        // gun-trigger-click-01
        [SerializeField] private AudioClip shellFallClip;           // empty-bullet-shell-fall-01

        [Header("Enemy & Explosion SFX")]
        [SerializeField] private AudioClip alienClip;               // alien
        [SerializeField] private AudioClip ufoClip;                 // 11325622-ufo-sound-effect-240256
        [SerializeField] private AudioClip bossClip;                // boss_sound
        [SerializeField] private AudioClip milestoneBossClip;       // lv50_lv100_boss_sound
        [SerializeField] private AudioClip bombBlastClip;           // bomb blast

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private AudioClip _fallbackShieldClip;
        private AudioClip _currentMusicClip;

        // Per-category cooldowns so overlapping hits never sound noisy or clip
        private float _nextGunTime;
        private float _nextAlienTime;
        private float _nextUfoTime;
        private float _nextBossTime;
        private float _nextBlastTime;

        public float MusicVolume { get; private set; } = 0.35f;
        public float SfxVolume { get; private set; } = 0.65f;
        public bool MusicMuted { get; private set; }
        public bool SfxMuted { get; private set; }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                // Transfer serialized clips to the persistent instance if needed
                _instance.AdoptClipsIfMissing(this);
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            _fallbackShieldClip = CreateSweepClip("ShieldSFX", 0.25f, 340f, 880f, 0.45f);
            LoadAudioSettings();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
        }

        private void AdoptClipsIfMissing(SoundManager other)
        {
            if (gameplayActionMusic == null) gameplayActionMusic = other.gameplayActionMusic;
            if (machineGunClip == null) machineGunClip = other.machineGunClip;
            if (gunCockingClip == null) gunCockingClip = other.gunCockingClip;
            if (triggerClickClip == null) triggerClickClip = other.triggerClickClip;
            if (shellFallClip == null) shellFallClip = other.shellFallClip;
            if (alienClip == null) alienClip = other.alienClip;
            if (ufoClip == null) ufoClip = other.ufoClip;
            if (bossClip == null) bossClip = other.bossClip;
            if (milestoneBossClip == null) milestoneBossClip = other.milestoneBossClip;
            if (bombBlastClip == null) bombBlastClip = other.bombBlastClip;
        }

        private void LoadAudioSettings()
        {
            if (GameManager.Instance != null && GameManager.Instance.SaveData != null)
            {
                var s = GameManager.Instance.SaveData;
                MusicVolume = Mathf.Clamp01(s.musicVolume);
                SfxVolume = Mathf.Clamp01(s.sfxVolume);
                MusicMuted = s.musicMuted;
                SfxMuted = s.sfxMuted;
            }
            ApplyVolumes();
        }

        public void SetMusicVolume(float vol)
        {
            MusicVolume = Mathf.Clamp01(vol);
            if (GameManager.Instance?.SaveData != null)
            {
                GameManager.Instance.SaveData.musicVolume = MusicVolume;
                GameManager.Instance.SaveProgress();
            }
            ApplyVolumes();
        }

        public void SetSfxVolume(float vol)
        {
            SfxVolume = Mathf.Clamp01(vol);
            if (GameManager.Instance?.SaveData != null)
            {
                GameManager.Instance.SaveData.sfxVolume = SfxVolume;
                GameManager.Instance.SaveProgress();
            }
            ApplyVolumes();
        }

        public void SetMusicMuted(bool muted)
        {
            MusicMuted = muted;
            if (GameManager.Instance?.SaveData != null)
            {
                GameManager.Instance.SaveData.musicMuted = muted;
                GameManager.Instance.SaveProgress();
            }
            ApplyVolumes();
        }

        public void SetSfxMuted(bool muted)
        {
            SfxMuted = muted;
            if (GameManager.Instance?.SaveData != null)
            {
                GameManager.Instance.SaveData.sfxMuted = muted;
                GameManager.Instance.SaveProgress();
            }
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_musicSource != null)
            {
                _musicSource.volume = MusicMuted ? 0f : MusicVolume;
                _musicSource.mute = MusicMuted;
            }
            if (_sfxSource != null)
            {
                _sfxSource.volume = SfxMuted ? 0f : SfxVolume;
                _sfxSource.mute = SfxMuted;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.PlayingEarth || state == GameState.PlayingSpaceFinal)
                PlayGameplayMusic();
            else
                StopMusic();
        }

        public void PlayGameplayMusic() => SwitchMusic(gameplayActionMusic);

        public void StopMusic()
        {
            if (_musicSource != null && _musicSource.isPlaying)
                _musicSource.Stop();
            _currentMusicClip = null;
        }

        private void SwitchMusic(AudioClip clip)
        {
            if (_musicSource == null || clip == null) return;
            if (_currentMusicClip == clip && _musicSource.isPlaying) return;

            _currentMusicClip = clip;
            _musicSource.clip = clip;
            _musicSource.Play();
        }

        public void PlayGunShot()
        {
            if (Time.unscaledTime < _nextGunTime) return;
            _nextGunTime = Time.unscaledTime + 0.11f;
            PlaySfx(machineGunClip, 0.32f);
            if (shellFallClip != null && Random.value < 0.25f)
                PlaySfx(shellFallClip, 0.16f);
        }

        public void PlayGunCocking() => PlaySfx(gunCockingClip, 0.5f);
        public void PlayTriggerClick() => PlaySfx(triggerClickClip, 0.45f);

        public void PlayAlienSound()
        {
            if (Time.unscaledTime < _nextAlienTime) return;
            _nextAlienTime = Time.unscaledTime + 0.28f;
            PlaySfx(alienClip, 0.36f);
        }

        public void PlayUfoSound()
        {
            if (Time.unscaledTime < _nextUfoTime) return;
            _nextUfoTime = Time.unscaledTime + 0.32f;
            PlaySfx(ufoClip, 0.38f);
        }

        public void PlayBossSound(bool isLevel50Or100 = false)
        {
            if (Time.unscaledTime < _nextBossTime) return;
            _nextBossTime = Time.unscaledTime + 0.45f;
            AudioClip clip = (isLevel50Or100 && milestoneBossClip != null) ? milestoneBossClip : bossClip;
            PlaySfx(clip, 0.50f);
        }

        public void PlaySatelliteHit() => PlayBombBlast();

        public void PlayBombBlast()
        {
            if (Time.unscaledTime < _nextBlastTime) return;
            _nextBlastTime = Time.unscaledTime + 0.22f;
            PlaySfx(bombBlastClip, 0.48f);
        }

        public void PlayShieldActivate() => PlaySfx(_fallbackShieldClip, 0.48f);

        private void PlaySfx(AudioClip clip, float scale)
        {
            if (_sfxSource != null && clip != null && !SfxMuted)
                _sfxSource.PlayOneShot(clip, scale);
        }

        private static AudioClip CreateSweepClip(string name, float duration, float startFreq, float endFreq, float amp)
        {
            const int sampleRate = 22050;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = (1f - t) * (1f - t);
                data[i] = Mathf.Sin(phase) * env * amp;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
        }
    }
}
