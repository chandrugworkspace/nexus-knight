using System;
using UnityEngine;
using NexusKnight.Core;

namespace NexusKnight.Weapons
{
    /// <summary>
    /// Handles weapon selection, upgrades using earned money, and firing projectiles.
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        [Header("Setup")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform[] firePoints;
        [SerializeField] private SpriteRenderer heroGunRenderer;
        [SerializeField] private Sprite[] weaponSkins;

        private WeaponDefinition[] _definitions;
        private float _nextFireTime;

        public event Action OnWeaponsUpdated;

        public WeaponDefinition[] Definitions
        {
            get
            {
                if (_definitions == null || _definitions.Length == 0)
                    _definitions = WeaponCatalog.CreateDefaults();
                return _definitions;
            }
        }

        private void Awake()
        {
            _definitions = WeaponCatalog.CreateDefaults();
        }

        private void Start()
        {
            ApplyEquippedWeaponSkin();
        }

        public void ApplyEquippedWeaponSkin()
        {
            if (heroGunRenderer == null || weaponSkins == null || weaponSkins.Length == 0) return;
            int idx = SelectedWeaponIndex;
            int lvl = Mathf.Max(1, GetWeaponLevel(idx));
            int skinIndex = Mathf.Clamp((idx + (lvl - 1) / 3) % weaponSkins.Length, 0, weaponSkins.Length - 1);
            if (weaponSkins[skinIndex] != null)
            {
                heroGunRenderer.sprite = weaponSkins[skinIndex];
            }
        }

        public int SelectedWeaponIndex
        {
            get
            {
                if (GameManager.Instance == null || GameManager.Instance.SaveData == null) return 0;
                return Mathf.Clamp(GameManager.Instance.SaveData.selectedWeaponIndex, 0, Definitions.Length - 1);
            }
        }

        public int GetWeaponLevel(int index)
        {
            if (GameManager.Instance == null || GameManager.Instance.SaveData == null) return index == 0 ? 1 : 0;
            int[] levels = GameManager.Instance.SaveData.weaponLevels;
            if (index < 0 || index >= levels.Length) return 0;
            return levels[index];
        }

        public WeaponDefinition GetSelectedWeapon() => Definitions[SelectedWeaponIndex];

        public bool SelectWeapon(int index)
        {
            if (index < 0 || index >= Definitions.Length) return false;
            if (GetWeaponLevel(index) <= 0) return false;

            GameManager.Instance.SaveData.selectedWeaponIndex = index;
            GameManager.Instance.SaveProgress();
            ApplyEquippedWeaponSkin();
            SoundManager.Instance.PlayGunCocking();
            OnWeaponsUpdated?.Invoke();
            return true;
        }

        public bool TryUpgradeOrUnlockWeapon(int index)
        {
            if (index < 0 || index >= Definitions.Length) return false;
            if (GameManager.Instance == null || EconomyManager.Instance == null) return false;

            WeaponDefinition def = Definitions[index];
            int currentLevel = GetWeaponLevel(index);
            if (currentLevel >= def.maxLevel) return false;

            int cost = def.GetUpgradeCost(currentLevel);
            if (!EconomyManager.Instance.SpendCredits(cost)) return false;

            GameManager.Instance.SaveData.weaponLevels[index] = currentLevel + 1;
            if (currentLevel == 0)
            {
                GameManager.Instance.SaveData.selectedWeaponIndex = index;
            }

            GameManager.Instance.SaveProgress();
            ApplyEquippedWeaponSkin();
            SoundManager.Instance.PlayGunCocking();
            OnWeaponsUpdated?.Invoke();
            return true;
        }

        public void TryFire(Vector2 baseDirection, bool spacecraftBonus = false)
        {
            WeaponDefinition def = GetSelectedWeapon();
            int level = Mathf.Max(1, GetWeaponLevel(SelectedWeaponIndex));
            float fireRate = def.GetFireRate(level) * (spacecraftBonus ? 1.35f : 1f);

            if (Time.time < _nextFireTime) return;
            _nextFireTime = Time.time + (1f / Mathf.Max(0.2f, fireRate));
            SoundManager.Instance.PlayGunShot();

            int count = def.GetProjectilesPerShot(level) + (spacecraftBonus ? 1 : 0);
            float damage = def.GetDamage(level) * (spacecraftBonus ? 1.4f : 1f);

            if (firePoints != null && firePoints.Length > 0 && spacecraftBonus)
            {
                foreach (Transform fp in firePoints)
                {
                    if (fp != null)
                        SpawnBurst(fp.position, baseDirection, count, def, damage);
                }
            }
            else
            {
                Vector3 origin = (firePoints != null && firePoints.Length > 0 && firePoints[0] != null)
                    ? firePoints[0].position
                    : transform.position + Vector3.up * 0.6f;

                SpawnBurst(origin, baseDirection, count, def, damage);
            }
        }

        private void SpawnBurst(Vector3 origin, Vector2 baseDirection, int count, WeaponDefinition def, float damage)
        {
            if (projectilePrefab == null) return;

            float startAngle = -def.spreadAngle * (count - 1) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float angle = startAngle + i * def.spreadAngle;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * baseDirection;
                Projectile proj = ProjectilePool.Instance.Get(projectilePrefab, origin, Quaternion.identity);
                proj.Initialize(dir, def.projectileSpeed, damage, true, def.piercesTargets, def.beamColor);
            }
        }
    }
}
