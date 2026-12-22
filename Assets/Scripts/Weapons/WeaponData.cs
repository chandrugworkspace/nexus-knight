using System;
using UnityEngine;

namespace NexusKnight.Weapons
{
    public enum HighTechWeaponType
    {
        PulseRifle = 0,
        PlasmaBlaster = 1,
        Railgun = 2,
        IonCannon = 3,
        QuantumLaser = 4
    }

    /// <summary>
    /// Configuration and level-scaling formulas for each high-tech weapon.
    /// </summary>
    [Serializable]
    public class WeaponDefinition
    {
        public string weaponName;
        public HighTechWeaponType weaponType;
        public int unlockCost;
        public int baseUpgradeCost = 75;
        public float baseDamage = 18f;
        public float damagePerLevel = 7f;
        public float baseFireRate = 4.5f;
        public float fireRatePerLevel = 0.25f;
        public float projectileSpeed = 16f;
        public int baseProjectilesPerShot = 1;
        public float spreadAngle = 8f;
        public int maxLevel = 120;
        public Color beamColor = Color.cyan;
        public bool piercesTargets;

        public float GetDamage(int level)
        {
            int effectiveLevel = Mathf.Max(1, level);
            return baseDamage + (effectiveLevel - 1) * damagePerLevel;
        }

        public float GetFireRate(int level)
        {
            int effectiveLevel = Mathf.Max(1, level);
            return baseFireRate + (effectiveLevel - 1) * fireRatePerLevel;
        }

        public int GetProjectilesPerShot(int level)
        {
            if (level >= 10) return baseProjectilesPerShot + 2;
            if (level >= 5) return baseProjectilesPerShot + 1;
            return baseProjectilesPerShot;
        }

        public int GetUpgradeCost(int currentLevel)
        {
            if (currentLevel <= 0) return unlockCost;
            return Mathf.RoundToInt(baseUpgradeCost * Mathf.Pow(1.35f, currentLevel - 1));
        }
    }

    /// <summary>
    /// Default catalog of the 5 high-tech weapons available to the Hero and Spacecraft.
    /// </summary>
    public static class WeaponCatalog
    {
        public static WeaponDefinition[] CreateDefaults()
        {
            return new WeaponDefinition[]
            {
                new WeaponDefinition
                {
                    weaponName = "MK-I Pulse Rifle",
                    weaponType = HighTechWeaponType.PulseRifle,
                    unlockCost = 0,
                    baseUpgradeCost = 60,
                    baseDamage = 18f,
                    damagePerLevel = 6f,
                    baseFireRate = 4.5f,
                    fireRatePerLevel = 0.3f,
                    projectileSpeed = 17f,
                    baseProjectilesPerShot = 1,
                    spreadAngle = 6f,
                    beamColor = new Color(0.2f, 0.9f, 1f),
                    piercesTargets = false
                },
                new WeaponDefinition
                {
                    weaponName = "Plasma Scatter Blaster",
                    weaponType = HighTechWeaponType.PlasmaBlaster,
                    unlockCost = 200,
                    baseUpgradeCost = 100,
                    baseDamage = 15f,
                    damagePerLevel = 5.5f,
                    baseFireRate = 3.2f,
                    fireRatePerLevel = 0.25f,
                    projectileSpeed = 15f,
                    baseProjectilesPerShot = 3,
                    spreadAngle = 14f,
                    beamColor = new Color(0.4f, 1f, 0.4f),
                    piercesTargets = false
                },
                new WeaponDefinition
                {
                    weaponName = "Hyper-Velocity Railgun",
                    weaponType = HighTechWeaponType.Railgun,
                    unlockCost = 450,
                    baseUpgradeCost = 150,
                    baseDamage = 48f,
                    damagePerLevel = 14f,
                    baseFireRate = 1.8f,
                    fireRatePerLevel = 0.15f,
                    projectileSpeed = 26f,
                    baseProjectilesPerShot = 1,
                    spreadAngle = 2f,
                    beamColor = new Color(1f, 0.8f, 0.2f),
                    piercesTargets = true
                },
                new WeaponDefinition
                {
                    weaponName = "Cryo-Ion Cannon",
                    weaponType = HighTechWeaponType.IonCannon,
                    unlockCost = 800,
                    baseUpgradeCost = 210,
                    baseDamage = 34f,
                    damagePerLevel = 10f,
                    baseFireRate = 3.5f,
                    fireRatePerLevel = 0.22f,
                    projectileSpeed = 19f,
                    baseProjectilesPerShot = 2,
                    spreadAngle = 9f,
                    beamColor = new Color(0.6f, 0.4f, 1f),
                    piercesTargets = false
                },
                new WeaponDefinition
                {
                    weaponName = "Omega Quantum Laser",
                    weaponType = HighTechWeaponType.QuantumLaser,
                    unlockCost = 1400,
                    baseUpgradeCost = 300,
                    baseDamage = 65f,
                    damagePerLevel = 18f,
                    baseFireRate = 4.2f,
                    fireRatePerLevel = 0.25f,
                    projectileSpeed = 28f,
                    baseProjectilesPerShot = 2,
                    spreadAngle = 5f,
                    beamColor = new Color(1f, 0.25f, 0.45f),
                    piercesTargets = true
                }
            };
        }
    }
}
