
using System;
using System.Collections.Generic;
using UnityEngine;

public class TowerSectionUpgrade : MonoBehaviour
{
    public static TowerSectionUpgrade Instance { get; private set; }

    [Serializable]
    public class UpgradeData
    {
        public TowerUpgradeID sectionId;

        [Header("Build Cost")]
        public int buildCostIncreasePerUpgrade = 10;

        [Header("EXP Cost")]
        public int baseExpCost = 50;
        public float expCostMultiplier = 1.5f;

        [NonSerialized] public int level;
    }

    [SerializeField] private List<UpgradeData> upgrades = new();

    public event Action OnUpgradesChanged;

    private readonly Dictionary<TowerUpgradeID, UpgradeData> upgradeLookup = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        foreach (UpgradeData data in upgrades)
        {
            if (data != null)
                upgradeLookup.TryAdd(data.sectionId, data);
        }

        if (SaveSystem.LoadedData != null)
        {
            ApplySaveData(SaveSystem.LoadedData.sectionUpgrades);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public int GetLevel(TowerUpgradeID sectionId)
    {
        return upgradeLookup.TryGetValue(sectionId, out UpgradeData data)
            ? data.level
            : 0;
    }

    public int GetExpCost(TowerUpgradeID sectionId)
    {
        if (!upgradeLookup.TryGetValue(sectionId, out UpgradeData data))
            return -1;

        return Mathf.RoundToInt(
            data.baseExpCost *
            Mathf.Pow(data.expCostMultiplier, data.level)
        );
    }

    public bool CanUpgrade(TowerUpgradeID sectionId)
    {
        if (!upgradeLookup.ContainsKey(sectionId) ||
            PlayerEconomy.Instance == null)
        {
            return false;
        }

        return PlayerEconomy.Instance.Exp >= GetExpCost(sectionId);
    }

    public bool Upgrade(TowerUpgradeID sectionId)
    {
        if (!upgradeLookup.TryGetValue(sectionId, out UpgradeData data))
            return false;

        PlayerEconomy economy = PlayerEconomy.Instance;

        if (economy == null)
            return false;

        int expCost = GetExpCost(sectionId);

        if (economy.Exp < expCost || !economy.SpendExp(expCost))
            return false;

        data.level++;

        if (TowerBuilding.Instance != null)
        {
            foreach (TowerSection section in TowerBuilding.Instance.Sections)
            {
                if (section != null &&
                    section.Data != null &&
                    section.Data.towerUpgradeID == sectionId)
                {
                    section.ApplyUpgrade();
                }
            }
        }

        OnUpgradesChanged?.Invoke();
        return true;
    }

    public int GetBuildCost(TowerUpgradeID sectionId, int baseCost)
    {
        if (!upgradeLookup.TryGetValue(sectionId, out UpgradeData data))
            return baseCost;

        return baseCost +
            data.buildCostIncreasePerUpgrade * data.level;
    }

    public List<SectionUpgradeSaveData> CreateSaveData()
    {
        List<SectionUpgradeSaveData> saveData = new();

        foreach (UpgradeData data in upgrades)
        {
            if (data == null)
                continue;

            saveData.Add(new SectionUpgradeSaveData
            {
                sectionId = data.sectionId,
                level = data.level
            });
        }

        return saveData;
    }

    public void ApplySaveData(List<SectionUpgradeSaveData> saveData)
    {
        if (saveData == null)
            return;

        foreach (UpgradeData data in upgrades)
        {
            if (data != null)
                data.level = 0;
        }

        foreach (SectionUpgradeSaveData savedUpgrade in saveData)
        {
            if (upgradeLookup.TryGetValue(
                savedUpgrade.sectionId,
                out UpgradeData data))
            {
                data.level = Mathf.Max(0, savedUpgrade.level);
            }
        }

        OnUpgradesChanged?.Invoke();
    }
}
