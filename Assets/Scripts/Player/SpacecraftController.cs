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
    /// Advanced Spacecraft piloted by the Hero during the Level 100 Final Boss battle in Space.
    /// Features boosted mobility, twin/multi-cannon high-tech fire, and energy boost.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class SpacecraftController : MonoBehaviour
    {
        [Header("Spacecraft Stats")]
        [SerializeField] private float maxHull = 250f;
        [SerializeField] private float flightSpeed = 10.5f;
        [SerializeField] private float boostMultiplier = 1.75f;
        [SerializeField] private Vector2 spaceBounds = new Vector2(8.5f, 4.3f);
        [SerializeField] private WeaponSystem weaponSystem;

        public event Action<float, float> OnHullChanged;

        public float CurrentHull { get; private set; }
        private WorldHealthBar _healthBar;
        private LevelManager _levelManager;

        private void Awake()
        {
            _levelManager = FindFirstObjectByType<LevelManager>();
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            _healthBar = GetComponent<WorldHealthBar>() ?? gameObject.AddComponent<WorldHealthBar>();
            _healthBar.Configure(new Vector3(0f, 0.95f, 0f), new Vector2(1.4f, 0.15f), new Color(0.25f, 0.85f, 1f));

            if (weaponSystem == null)
                weaponSystem = GetComponent<WeaponSystem>() ?? gameObject.AddComponent<WeaponSystem>();
        }

        private void OnEnable()
        {
            if (_levelManager != null)
                _levelManager.OnLevelStarted += HandleLevelStarted;
            ResetHull();
        }

        private void OnDisable()
        {
            if (_levelManager != null)
                _levelManager.OnLevelStarted -= HandleLevelStarted;
        }

        private void HandleLevelStarted(int level) => ResetHull();

        public void ResetHull()
        {
            CurrentHull = maxHull;
            _healthBar?.SetProgress(CurrentHull, maxHull);
            OnHullChanged?.Invoke(CurrentHull, maxHull);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.PlayingSpaceFinal)
                return;

            HandleFlight();
            HandleSpaceWeapons();
        }

        private void HandleFlight()
        {
            Vector2 input = ReadMoveInput(out bool boostHeld);
            if (MobileTouchControls.Instance != null)
            {
                if (MobileTouchControls.Instance.MoveInput.sqrMagnitude > 0.01f)
                    input = MobileTouchControls.Instance.MoveInput;
                if (MobileTouchControls.Instance.IsBoosting)
                    boostHeld = true;
            }
            float boost = boostHeld ? boostMultiplier : 1f;

            float maxX = Camera.main != null ? Mathf.Max(3.5f, Camera.main.orthographicSize * Camera.main.aspect - 0.7f) : spaceBounds.x;
            Vector2 move = input.normalized * (flightSpeed * boost * Time.deltaTime);
            Vector3 pos = transform.position + (Vector3)move;
            pos.x = Mathf.Clamp(pos.x, -maxX, maxX);
            pos.y = Mathf.Clamp(pos.y, -spaceBounds.y, spaceBounds.y);
            transform.position = pos;

            float targetTilt = -input.x * 14f;
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, targetTilt), Time.deltaTime * 10f);
        }

        private void HandleSpaceWeapons()
        {
            if (IsFireHeld())
            {
                weaponSystem.TryFire(Vector2.up, spacecraftBonus: true);
            }
        }

        private Vector2 ReadMoveInput(out bool boostHeld)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                boostHeld = false;
                return Vector2.zero;
            }
            boostHeld = kb.leftShiftKey.isPressed;
            float h = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                    - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            float v = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                    - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(h, v);
#else
            boostHeld = Input.GetKey(KeyCode.LeftShift);
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        private bool IsFireHeld()
        {
            if (MobileTouchControls.Instance != null && MobileTouchControls.Instance.IsFiring)
                return true;
#if ENABLE_INPUT_SYSTEM
            bool space = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            bool mouse = Mouse.current != null && Mouse.current.leftButton.isPressed;
            return space || mouse;
#else
            return Input.GetButton("Fire1") || Input.GetKey(KeyCode.Space);
#endif
        }

        public void TakeDamage(float amount)
        {
            if (CurrentHull <= 0f) return;
            CurrentHull = Mathf.Max(0f, CurrentHull - amount);
            _healthBar?.SetProgress(CurrentHull, maxHull);
            OnHullChanged?.Invoke(CurrentHull, maxHull);

            if (CurrentHull <= 0f && GameManager.Instance != null)
            {
                GameManager.Instance.TriggerHeroDefeated();
            }
        }
    }
}
