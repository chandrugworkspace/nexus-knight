using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using NexusKnight.Core;
using NexusKnight.UI;
using NexusKnight.Weapons;

namespace NexusKnight.Player
{
    /// <summary>
    /// Ground-combat Hero (character look: 3rd image) defending Earth from Levels 1-99.
    /// Supports Unity Input System (and legacy Input), high-tech weapon firing, and obstacle slowdowns.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class HeroController : MonoBehaviour
    {
        [Header("Hero Stats")]
        [SerializeField] private float maxHealth = 120f;
        [SerializeField] private float moveSpeed = 7.5f;
        [SerializeField] private float earthGroundY = -3.4f;
        [SerializeField] private Vector2 movementBounds = new Vector2(8f, 4.2f);
        [SerializeField] private WeaponSystem weaponSystem;
        [SerializeField] private Transform heroGunTransform;
        [SerializeField] private Transform leftLegTransform;
        [SerializeField] private Transform rightLegTransform;
        [SerializeField] private GameObject thrusterSuitObject;

        public event Action<float, float> OnHealthChanged;

        public float CurrentHealth { get; private set; }

        private float _slowMultiplier = 1f;
        private float _slowTimer;
        private Camera _mainCam;
        private WorldHealthBar _healthBar;
        private LevelManager _levelManager;
        private int _bossHitsTowardShield;
        private float _shieldTimer;
        private GameObject _heroShieldVisual;
        private float _walkCycle;

        private void Awake()
        {
            _mainCam = Camera.main;
            _levelManager = FindFirstObjectByType<LevelManager>();
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            _healthBar = GetComponent<WorldHealthBar>() ?? gameObject.AddComponent<WorldHealthBar>();
            _healthBar.Configure(new Vector3(0f, 0.85f, 0f), new Vector2(1.2f, 0.14f), new Color(0.2f, 0.95f, 0.45f));

            if (weaponSystem == null)
                weaponSystem = GetComponent<WeaponSystem>() ?? gameObject.AddComponent<WeaponSystem>();
        }

        private void OnEnable()
        {
            if (_levelManager != null)
                _levelManager.OnLevelStarted += HandleLevelStarted;
            HealFull();
        }

        private void OnDisable()
        {
            if (_levelManager != null)
                _levelManager.OnLevelStarted -= HandleLevelStarted;
        }

        private void HandleLevelStarted(int level)
        {
            _slowMultiplier = 1f;
            _slowTimer = 0f;
            _bossHitsTowardShield = 0;
            _shieldTimer = 0f;
            if (_heroShieldVisual != null) _heroShieldVisual.SetActive(false);
            HealFull();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.PlayingEarth)
                return;

            HandleSlowTimer();
            HandleShieldTimer();
            HandleMovement();
            HandleFiring();
        }

        private void HandleShieldTimer()
        {
            if (_shieldTimer > 0f)
            {
                _shieldTimer -= Time.deltaTime;
                if (_shieldTimer <= 0f && _heroShieldVisual != null)
                {
                    _heroShieldVisual.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Called when Hero's bullet hits a Boss. After 2 hits, enables the Hero's protective shield.
        /// </summary>
        public void RegisterBossHit()
        {
            if (_shieldTimer > 0f) return;
            _bossHitsTowardShield++;
            if (_bossHitsTowardShield >= 2)
            {
                _bossHitsTowardShield = 0;
                ActivateHeroShield(5f);
            }
        }

        private void ActivateHeroShield(float duration)
        {
            _shieldTimer = duration;
            EnsureShieldVisual();
            if (_heroShieldVisual != null)
                _heroShieldVisual.SetActive(true);
            SoundManager.Instance.PlayShieldActivate();
        }

        private void EnsureShieldVisual()
        {
            if (_heroShieldVisual != null) return;
            GameObject shieldGo = new GameObject("HeroShieldRing");
            shieldGo.transform.SetParent(transform, false);
            SpriteRenderer sr = shieldGo.AddComponent<SpriteRenderer>();
            Texture2D tex = new Texture2D(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    bool ring = dist >= 25f && dist <= 30f;
                    bool inner = dist < 25f;
                    tex.SetPixel(x, y, ring ? new Color(0.25f, 0.9f, 1f, 0.85f) : (inner ? new Color(0.25f, 0.9f, 1f, 0.18f) : Color.clear));
                }
            }
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 40f);
            sr.sortingOrder = 7;
            _heroShieldVisual = shieldGo;
        }

        private void HandleSlowTimer()
        {
            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0f)
                    _slowMultiplier = 1f;
            }
        }

        private float GetEffectiveMaxHealth()
        {
            int armorLvl = GameManager.Instance?.SaveData != null ? Mathf.Max(1, GameManager.Instance.SaveData.heroArmorLevel) : 1;
            return maxHealth + (armorLvl - 1) * 25f;
        }

        private float GetEffectiveMoveSpeed()
        {
            int speedLvl = GameManager.Instance?.SaveData != null ? Mathf.Max(1, GameManager.Instance.SaveData.heroSpeedLevel) : 1;
            return moveSpeed + (speedLvl - 1) * 0.55f;
        }

        private void HandleMovement()
        {
            Vector2 input = ReadMoveInput();
            if (MobileTouchControls.Instance != null && MobileTouchControls.Instance.MoveInput.sqrMagnitude > 0.01f)
                input = MobileTouchControls.Instance.MoveInput;

            Vector2 move = input.normalized * (GetEffectiveMoveSpeed() * _slowMultiplier * Time.deltaTime);

            float maxX = _mainCam != null ? Mathf.Max(3.5f, _mainCam.orthographicSize * _mainCam.aspect - 0.65f) : movementBounds.x;
            Vector3 pos = transform.position + (Vector3)move;
            pos.x = Mathf.Clamp(pos.x, -maxX, maxX);
            pos.y = Mathf.Clamp(pos.y, earthGroundY, 0.5f);
            transform.position = pos;

            bool isFlying = pos.y > earthGroundY + 0.1f;
            if (thrusterSuitObject != null && thrusterSuitObject.activeSelf != isFlying)
            {
                thrusterSuitObject.SetActive(isFlying);
            }

            UpdateLegAnimation(input.x, isFlying);
        }

        private void UpdateLegAnimation(float horizontalInput, bool isFlying)
        {
            if (leftLegTransform == null || rightLegTransform == null) return;

            if (!isFlying && Mathf.Abs(horizontalInput) > 0.05f)
            {
                _walkCycle += Time.deltaTime * 14f;
                float swing = Mathf.Sin(_walkCycle) * 28f;
                leftLegTransform.localRotation = Quaternion.Euler(0f, 0f, swing);
                rightLegTransform.localRotation = Quaternion.Euler(0f, 0f, -swing);
            }
            else
            {
                _walkCycle = 0f;
                float targetAngle = isFlying ? -12f : 0f;
                leftLegTransform.localRotation = Quaternion.Lerp(leftLegTransform.localRotation, Quaternion.Euler(0f, 0f, targetAngle), Time.deltaTime * 12f);
                rightLegTransform.localRotation = Quaternion.Lerp(rightLegTransform.localRotation, Quaternion.Euler(0f, 0f, -targetAngle), Time.deltaTime * 12f);
            }
        }

        private void HandleFiring()
        {
            Vector2 aimDir = GetCurrentAimDirection();
            UpdateGunRotation(aimDir);

            if (!IsFirePressed()) return;
            weaponSystem.TryFire(aimDir, spacecraftBonus: false);
        }

        private Vector2 ReadMoveInput()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            float h = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                    - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            float v = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                    - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(h, v);
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        private Vector2 GetCurrentAimDirection()
        {
#if ENABLE_INPUT_SYSTEM
            if (_mainCam != null && Mouse.current != null)
            {
                Vector2 screenPos = Mouse.current.position.ReadValue();
                Vector3 worldMouse = _mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
                worldMouse.z = 0f;
                Vector2 diff = (Vector2)(worldMouse - transform.position);
                if (diff.sqrMagnitude > 0.05f && diff.y > -0.2f)
                    return diff.normalized;
            }
#else
            if (_mainCam != null)
            {
                Vector3 worldMouse = _mainCam.ScreenToWorldPoint(Input.mousePosition);
                worldMouse.z = 0f;
                Vector2 diff = (Vector2)(worldMouse - transform.position);
                if (diff.sqrMagnitude > 0.05f && diff.y > -0.2f)
                    return diff.normalized;
            }
#endif
            return Vector2.up;
        }

        private void UpdateGunRotation(Vector2 aimDir)
        {
            if (heroGunTransform == null) return;
            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            heroGunTransform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private bool IsFirePressed()
        {
            if (MobileTouchControls.Instance != null && MobileTouchControls.Instance.IsFiring)
                return true;
#if ENABLE_INPUT_SYSTEM
            bool spaceHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            bool mouseHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
            return spaceHeld || mouseHeld;
#else
            return Input.GetButton("Fire1") || Input.GetKey(KeyCode.Space);
#endif
        }

        public void ApplyTemporarySlow(float multiplier, float duration)
        {
            _slowMultiplier = Mathf.Min(_slowMultiplier, multiplier);
            _slowTimer = Mathf.Max(_slowTimer, duration);
        }

        public void TakeDamage(float amount)
        {
            if (CurrentHealth <= 0f || _shieldTimer > 0f) return;
            float effMax = GetEffectiveMaxHealth();
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            _healthBar?.SetProgress(CurrentHealth, effMax);
            OnHealthChanged?.Invoke(CurrentHealth, effMax);

            if (CurrentHealth <= 0f && GameManager.Instance != null)
            {
                GameManager.Instance.TriggerHeroDefeated();
            }
        }

        public void HealFull()
        {
            float effMax = GetEffectiveMaxHealth();
            CurrentHealth = effMax;
            _healthBar?.SetProgress(CurrentHealth, effMax);
            OnHealthChanged?.Invoke(CurrentHealth, effMax);
        }
    }
}
