using UnityEngine;
using UnityEngine.UI;
using NexusKnight.Core;
using NexusKnight.Weapons;

namespace NexusKnight.UI
{
    /// <summary>
    /// Between-level High-Tech Weapon Upgrade Shop where players spend
    /// credits earned from previous plays to unlock or upgrade weapons.
    /// </summary>
    public class UpgradeShopUI : MonoBehaviour
    {
        [SerializeField] private Text[] weaponStatusTexts;
        [SerializeField] private Button[] weaponActionButtons;
        [SerializeField] private Text armorStatusText;
        [SerializeField] private Button armorUpgradeButton;
        [SerializeField] private Text speedStatusText;
        [SerializeField] private Button speedUpgradeButton;
        [SerializeField] private Text creditsHeaderText;

        private WeaponSystem _weaponSystem;

        private void OnEnable()
        {
            _weaponSystem = FindFirstObjectByType<WeaponSystem>();
            if (_weaponSystem != null)
                _weaponSystem.OnWeaponsUpdated += RefreshUI;

            RefreshUI();
        }

        private void OnDisable()
        {
            if (_weaponSystem != null)
                _weaponSystem.OnWeaponsUpdated -= RefreshUI;
        }

        public void RefreshUI()
        {
            if (_weaponSystem == null)
                _weaponSystem = FindFirstObjectByType<WeaponSystem>();

            if (creditsHeaderText != null && EconomyManager.Instance != null)
                creditsHeaderText.text = $"AVAILABLE CREDITS: ${EconomyManager.Instance.Credits:F2}";

            RefreshGearUpgrades();
            if (_weaponSystem == null) return;

            WeaponDefinition[] defs = _weaponSystem.Definitions;
            for (int i = 0; i < defs.Length; i++)
            {
                int lvl = _weaponSystem.GetWeaponLevel(i);
                int cost = defs[i].GetUpgradeCost(lvl);
                bool selected = _weaponSystem.SelectedWeaponIndex == i;

                if (weaponStatusTexts != null && i < weaponStatusTexts.Length && weaponStatusTexts[i] != null)
                {
                    string stateLabel = lvl == 0
                        ? $"LOCKED (${cost})"
                        : (lvl >= defs[i].maxLevel ? "MAX LEVEL" : $"LVL {lvl} -> Upgrade ${cost}");
                    string equippedTag = selected ? " [EQUIPPED]" : "";
                    weaponStatusTexts[i].text = $"{defs[i].weaponName}{equippedTag}\n{stateLabel}";
                }

                if (weaponActionButtons != null && i < weaponActionButtons.Length && weaponActionButtons[i] != null)
                {
                    int indexCopy = i;
                    weaponActionButtons[i].onClick.RemoveAllListeners();
                    weaponActionButtons[i].onClick.AddListener(() => OnWeaponButtonClicked(indexCopy));
                }
            }
        }

        private void RefreshGearUpgrades()
        {
            if (GameManager.Instance == null || GameManager.Instance.SaveData == null) return;
            var save = GameManager.Instance.SaveData;

            int armorCost = Mathf.RoundToInt(40f * Mathf.Pow(1.25f, save.heroArmorLevel - 1));
            if (armorStatusText != null)
                armorStatusText.text = $"Hero Armor Suit (LVL {save.heroArmorLevel}) -> +25 HP (${armorCost})";
            if (armorUpgradeButton != null)
            {
                armorUpgradeButton.onClick.RemoveAllListeners();
                armorUpgradeButton.onClick.AddListener(() =>
                {
                    if (EconomyManager.Instance != null && EconomyManager.Instance.SpendCredits(armorCost))
                    {
                        save.heroArmorLevel++;
                        save.spacecraftArmorLevel++;
                        GameManager.Instance.SaveProgress();
                        RefreshUI();
                    }
                });
            }

            int speedCost = Mathf.RoundToInt(45f * Mathf.Pow(1.25f, save.heroSpeedLevel - 1));
            if (speedStatusText != null)
                speedStatusText.text = $"Thruster Mobility (LVL {save.heroSpeedLevel}) -> +Speed (${speedCost})";
            if (speedUpgradeButton != null)
            {
                speedUpgradeButton.onClick.RemoveAllListeners();
                speedUpgradeButton.onClick.AddListener(() =>
                {
                    if (EconomyManager.Instance != null && EconomyManager.Instance.SpendCredits(speedCost))
                    {
                        save.heroSpeedLevel++;
                        save.spacecraftThrusterLevel++;
                        GameManager.Instance.SaveProgress();
                        RefreshUI();
                    }
                });
            }
        }

        private void OnWeaponButtonClicked(int index)
        {
            if (_weaponSystem == null) return;

            if (!_weaponSystem.TryUpgradeOrUnlockWeapon(index))
            {
                _weaponSystem.SelectWeapon(index);
            }
            RefreshUI();
        }

        public void OnContinueToNextLevel()
        {
            GameManager.Instance?.AdvanceToNextLevel();
        }
    }
}
