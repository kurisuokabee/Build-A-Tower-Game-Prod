
using System;
using System.Collections.Generic;
using UnityEngine;

public class PrestigeManager : MonoBehaviour
{
    public static PrestigeManager Instance { get; private set; }

    private const string SaveKey = "PrestigeData";

    [Serializable]
    public class SectionCostSettings
    {
        public TowerUpgradeID sectionId;

        [Header("Starting Level Cost")]
        public int baseExpCost = 100;
        public float expCostMultiplier = 1.5f;

        [Header("Starting Quantity Cost")]
        public int baseManaCost = 100;
        public float manaCostMultiplier = 1.5f;
    }

    [Serializable]
    public class SectionPrestigeData
    {
        public TowerUpgradeID sectionId;
        public int startingLevel;
        public int startingQuantity;

        // Stores the exact cost of every purchase.
        public List<int> levelCosts = new();
        public List<int> quantityCosts = new();
    }

    [Serializable]
    private class PrestigeSaveData
    {
        public int mana;
        public int exp;
        public List<SectionPrestigeData> sections = new();
    }

    [Header("Section Cost Settings")]
    [SerializeField] private List<SectionCostSettings> costSettings = new();

    public int Mana { get; private set; }
    public int Exp { get; private set; }

    public event Action OnPrestigeChanged;

    private readonly Dictionary<TowerUpgradeID, SectionPrestigeData>
        sectionData = new();

    private readonly Dictionary<TowerUpgradeID, SectionCostSettings>
        costLookup = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        foreach (SectionCostSettings settings in costSettings)
        {
            costLookup[settings.sectionId] = settings;
        }

        LoadData();
    }

    private void LoadData()
    {
        sectionData.Clear();

        foreach (TowerUpgradeID id in Enum.GetValues(typeof(TowerUpgradeID)))
        {
            sectionData[id] = new SectionPrestigeData
            {
                sectionId = id
            };
        }

        if (!PlayerPrefs.HasKey(SaveKey))
            return;

        string json = PlayerPrefs.GetString(SaveKey);
        PrestigeSaveData save = JsonUtility.FromJson<PrestigeSaveData>(json);

        if (save == null)
            return;

        Mana = Mathf.Max(0, save.mana);
        Exp = Mathf.Max(0, save.exp);

        if (save.sections != null)
        {
            foreach (SectionPrestigeData savedSection in save.sections)
            {
                if (savedSection == null)
                    continue;

                savedSection.startingLevel =
                    Mathf.Max(0, savedSection.startingLevel);

                savedSection.startingQuantity =
                    Mathf.Max(0, savedSection.startingQuantity);

                savedSection.levelCosts ??= new List<int>();
                savedSection.quantityCosts ??= new List<int>();

                sectionData[savedSection.sectionId] = savedSection;
            }
        }

        OnPrestigeChanged?.Invoke();
    }

    private void SaveData()
    {
        PrestigeSaveData save = new PrestigeSaveData
        {
            mana = Mana,
            exp = Exp,
            sections = new List<SectionPrestigeData>(sectionData.Values)
        };

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
        PlayerPrefs.Save();

        OnPrestigeChanged?.Invoke();
    }

    public void AddPrestigeResources(int mana, int exp)
    {
        Mana += Mathf.Max(0, mana);
        Exp += Mathf.Max(0, exp);

        SaveData();
    }

    public int GetStartingLevel(TowerUpgradeID id)
    {
        return sectionData.TryGetValue(id, out var data)
            ? data.startingLevel
            : 0;
    }

    public int GetStartingQuantity(TowerUpgradeID id)
    {
        return sectionData.TryGetValue(id, out var data)
            ? data.startingQuantity
            : 0;
    }

    public int GetNextLevelCost(TowerUpgradeID id)
    {
        if (!sectionData.TryGetValue(id, out var data) ||
            !costLookup.TryGetValue(id, out var settings))
            return -1;

        return Mathf.Max(0, Mathf.RoundToInt(
            settings.baseExpCost *
            Mathf.Pow(settings.expCostMultiplier, data.startingLevel)
        ));
    }

    public int GetNextQuantityCost(TowerUpgradeID id)
    {
        if (!sectionData.TryGetValue(id, out var data) ||
            !costLookup.TryGetValue(id, out var settings))
            return -1;

        return Mathf.Max(0, Mathf.RoundToInt(
            settings.baseManaCost *
            Mathf.Pow(settings.manaCostMultiplier, data.startingQuantity)
        ));
    }

    public bool PurchaseStartingLevel(TowerUpgradeID id)
    {
        if (!sectionData.TryGetValue(id, out var data))
            return false;

        int cost = GetNextLevelCost(id);

        if (cost < 0 || Exp < cost)
            return false;

        Exp -= cost;
        data.startingLevel++;
        data.levelCosts.Add(cost);

        SaveData();
        return true;
    }

    public bool RemoveStartingLevel(TowerUpgradeID id)
    {
        if (!sectionData.TryGetValue(id, out var data) ||
            data.startingLevel <= 0 ||
            data.levelCosts.Count == 0)
            return false;

        int lastIndex = data.levelCosts.Count - 1;
        int refund = data.levelCosts[lastIndex];

        data.levelCosts.RemoveAt(lastIndex);
        data.startingLevel--;

        Exp += refund;

        SaveData();
        return true;
    }

    public bool PurchaseStartingQuantity(TowerUpgradeID id)
    {
        if (!sectionData.TryGetValue(id, out var data))
            return false;

        int cost = GetNextQuantityCost(id);

        if (cost < 0 || Mana < cost)
            return false;

        Mana -= cost;
        data.startingQuantity++;
        data.quantityCosts.Add(cost);

        SaveData();
        return true;
    }

    public bool RemoveStartingQuantity(TowerUpgradeID id)
    {
        if (!sectionData.TryGetValue(id, out var data) ||
            data.startingQuantity <= 0 ||
            data.quantityCosts.Count == 0)
            return false;

        int lastIndex = data.quantityCosts.Count - 1;
        int refund = data.quantityCosts[lastIndex];

        data.quantityCosts.RemoveAt(lastIndex);
        data.startingQuantity--;

        Mana += refund;

        SaveData();
        return true;
    }
}
