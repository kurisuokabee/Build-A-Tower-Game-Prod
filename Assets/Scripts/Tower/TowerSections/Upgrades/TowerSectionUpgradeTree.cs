
using System;
using System.Collections.Generic;
using UnityEngine;

public class TowerSectionUpgradeTree : MonoBehaviour
{
    public enum UpgradeChoice
    {
        None,
        Left,
        Right,
        Left1,
        Left2,
        Right1,
        Right2
    }

    [Serializable]
    public class UpgradeInfo
    {
        public UpgradeChoice choice;

        [Header("Upgrade Information")]
        public string upgradeName;
        [TextArea] public string description;

        [Header("Upgrade Cost")]
        [Min(0)] public int upgradePointCost = 1;

        [Header("Visuals (Optional)")]
        public Sprite upgradedSprite;
    }

    [Header("Upgrade State")]
    [SerializeField] private UpgradeChoice selectedBranch =
        UpgradeChoice.None;

    [SerializeField] private UpgradeChoice selectedSpecialization =
        UpgradeChoice.None;

    [Header("Upgrade Indicator")]
    [SerializeField] private TowerSectionUpgradeIndicator upgradeIndicator;

    private readonly Dictionary<UpgradeChoice, UpgradeInfo> upgradeLookup = new();
    private readonly List<UpgradeChoice> availableChoices = new(2);
    private TowerSection cachedTowerSection;

    private TowerSection TowerSection =>
        cachedTowerSection != null
            ? cachedTowerSection
            : (cachedTowerSection = GetComponent<TowerSection>());

    public bool HasChosenBranch =>
        selectedBranch != UpgradeChoice.None;

    public bool HasChosenSpecialization =>
        selectedSpecialization != UpgradeChoice.None;

    public UpgradeChoice SelectedBranch => selectedBranch;
    public UpgradeChoice SelectedSpecialization => selectedSpecialization;

    private void OnEnable()
    {
        if (PlayerEconomy.Instance != null)
            PlayerEconomy.Instance.OnResourcesChanged += HandleResourcesChanged;

        RefreshUpgradeIndicator();
    }

    private void OnDisable()
    {
        if (PlayerEconomy.Instance != null)
            PlayerEconomy.Instance.OnResourcesChanged -= HandleResourcesChanged;
    }

    public void Initialize(TowerSectionData data)
    {
        upgradeLookup.Clear();

        if (data != null && data.upgrades != null)
        {
            foreach (UpgradeInfo info in data.upgrades)
            {
                if (info == null)
                    continue;

                if (!upgradeLookup.ContainsKey(info.choice))
                    upgradeLookup.Add(info.choice, info);
            }
        }

        RefreshUpgradeIndicator();
    }

    private void HandleResourcesChanged()
    {
        RefreshUpgradeIndicator();
    }

    public string GetUpgradeName(UpgradeChoice choice)
    {
        if (!upgradeLookup.TryGetValue(choice, out UpgradeInfo info) ||
            string.IsNullOrWhiteSpace(info.upgradeName))
        {
            return choice.ToString();
        }

        return info.upgradeName;
    }

    public string GetUpgradeDescription(UpgradeChoice choice)
    {
        return upgradeLookup.TryGetValue(choice, out UpgradeInfo info)
            ? info.description
            : "";
    }

    public int GetUpgradeCost(UpgradeChoice choice)
    {
        return upgradeLookup.TryGetValue(choice, out UpgradeInfo info)
            ? info.upgradePointCost
            : 0;
    }

    public Sprite GetUpgradeSprite(UpgradeChoice choice)
    {
        return upgradeLookup.TryGetValue(choice, out UpgradeInfo info)
            ? info.upgradedSprite
            : null;
    }

    public bool CanAffordUpgrade(UpgradeChoice choice)
    {
        PlayerEconomy economy = PlayerEconomy.Instance;

        if (economy == null)
            return false;

        return economy.UpgradePoints >= GetUpgradeCost(choice);
    }

    private void RefreshUpgradeIndicator()
    {
        if (upgradeIndicator == null)
            return;

        GetAvailableChoices();

        bool hasAffordableUpgrade = false;

        foreach (UpgradeChoice choice in availableChoices)
        {
            if (CanAffordUpgrade(choice))
            {
                hasAffordableUpgrade = true;
                break;
            }
        }

        upgradeIndicator.SetUpgradeAvailable(hasAffordableUpgrade);
    }

    public List<UpgradeChoice> GetAvailableChoices()
    {
        availableChoices.Clear();

        if (!HasChosenBranch)
        {
            availableChoices.Add(UpgradeChoice.Left);
            availableChoices.Add(UpgradeChoice.Right);
        }
        else if (!HasChosenSpecialization)
        {
            if (selectedBranch == UpgradeChoice.Left)
            {
                availableChoices.Add(UpgradeChoice.Left1);
                availableChoices.Add(UpgradeChoice.Left2);
            }
            else if (selectedBranch == UpgradeChoice.Right)
            {
                availableChoices.Add(UpgradeChoice.Right1);
                availableChoices.Add(UpgradeChoice.Right2);
            }
        }

        return availableChoices;
    }

    public bool ChooseUpgrade(UpgradeChoice choice)
    {
        GetAvailableChoices();

        if (!availableChoices.Contains(choice))
        {
            Debug.LogWarning(
                $"[{name}] Cannot choose {choice}. " +
                "This upgrade is unavailable or already chosen."
            );

            return false;
        }

        int cost = GetUpgradeCost(choice);

        PlayerEconomy economy = PlayerEconomy.Instance;

        if (economy == null)
        {
            Debug.LogWarning(
                $"[{name}] Cannot purchase upgrade. PlayerEconomy is missing."
            );

            return false;
        }

        if (!economy.SpendUpgradePoints(cost))
        {
            Debug.Log(
                $"[{name}] Not enough Gems for {GetUpgradeName(choice)}. " +
                $"Required: {cost}, Available: {economy.UpgradePoints}."
            );

            return false;
        }

        if (!HasChosenBranch)
            selectedBranch = choice;
        else
            selectedSpecialization = choice;

        TowerSection?.OnTreeUpgraded();

        TowerBuilding.Instance?.RefreshTemporaryUpgrades();

        RefreshUpgradeIndicator();

        Debug.Log(
            $"[{name}] Purchased {GetUpgradeName(choice)} " +
            $"for {cost} Gems."
        );

        return true;
    }

    public void RestoreUpgradeChoices(
        UpgradeChoice branch,
        UpgradeChoice specialization,
        bool refreshTower = true)
    {
        selectedBranch = branch;
        selectedSpecialization = specialization;

        TowerSection?.RefreshBaseSprite();

        RefreshUpgradeIndicator();

        if (refreshTower)
            TowerBuilding.Instance?.RefreshTemporaryUpgrades();
    }
}
