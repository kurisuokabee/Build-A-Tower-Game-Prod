
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class AttunementManager : MonoBehaviour
{
    public static AttunementManager Instance { get; private set; }

    private const string SaveKey = "AttunementData";
    private const string LegacySaveKey = "PrestigeData";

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
    public class SectionAttunementData
    {
        public TowerUpgradeID sectionId;
        public int startingLevel;
        public int startingQuantity;

        // Stores the exact cost of every purchase.
        public List<int> levelCosts = new();
        public List<int> quantityCosts = new();
    }

    [Serializable]
    private class AttunementSaveData
    {
        public int mana;
        public int exp;
        [FormerlySerializedAs("prestigeLevel")]
        public int attunementLevel;
        public List<SectionAttunementData> sections = new();
    }

    [Header("Section Cost Settings")]
    [SerializeField] private List<SectionCostSettings> costSettings = new();

    public int Mana { get; private set; }
    public int Exp { get; private set; }
    public int AttunementLevel { get; private set; }

    public event Action OnAttunementChanged;

    private readonly Dictionary<TowerUpgradeID, SectionAttunementData>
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
        Mana = 0;
        Exp = 0;
        AttunementLevel = 0;
        sectionData.Clear();

        foreach (TowerUpgradeID id in Enum.GetValues(typeof(TowerUpgradeID)))
        {
            sectionData[id] = new SectionAttunementData
            {
                sectionId = id
            };
        }

        string activeKey = PlayerPrefs.HasKey(SaveKey)
            ? SaveKey
            : (PlayerPrefs.HasKey(LegacySaveKey) ? LegacySaveKey : null);

        if (string.IsNullOrEmpty(activeKey))
            return;

        string json = PlayerPrefs.GetString(activeKey);
        AttunementSaveData save = JsonUtility.FromJson<AttunementSaveData>(json);

        if (save == null)
            return;

        Mana = Mathf.Max(0, save.mana);
        Exp = Mathf.Max(0, save.exp);
        AttunementLevel = Mathf.Max(0, save.attunementLevel);

        if (save.sections != null)
        {
            foreach (SectionAttunementData savedSection in save.sections)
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

        OnAttunementChanged?.Invoke();
    }

    private void SaveData()
    {
        AttunementSaveData save = new AttunementSaveData
        {
            mana = Mana,
            exp = Exp,
            attunementLevel = AttunementLevel,
            sections = new List<SectionAttunementData>(sectionData.Values)
        };

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
        PlayerPrefs.Save();

        OnAttunementChanged?.Invoke();
    }

    public void ResetData()
    {
        Mana = 0;
        Exp = 0;
        AttunementLevel = 0;
        sectionData.Clear();

        foreach (TowerUpgradeID id in Enum.GetValues(typeof(TowerUpgradeID)))
        {
            sectionData[id] = new SectionAttunementData
            {
                sectionId = id
            };
        }

        OnAttunementChanged?.Invoke();
    }

    public void AddAttunementResources(int mana, int exp)
    {
        Mana += Mathf.Max(0, mana);
        Exp += Mathf.Max(0, exp);
        AttunementLevel++;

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

        double rawCost =
            settings.baseExpCost *
            Math.Pow(settings.expCostMultiplier, data.startingLevel);

        if (double.IsNaN(rawCost) || double.IsInfinity(rawCost) || rawCost >= int.MaxValue)
            return -1;

        return Mathf.Max(0, (int)Math.Round(rawCost));
    }

    public int GetNextQuantityCost(TowerUpgradeID id)
    {
        if (!sectionData.TryGetValue(id, out var data) ||
            !costLookup.TryGetValue(id, out var settings))
            return -1;

        double rawCost =
            settings.baseManaCost *
            Math.Pow(settings.manaCostMultiplier, data.startingQuantity);

        if (double.IsNaN(rawCost) || double.IsInfinity(rawCost) || rawCost >= int.MaxValue)
            return -1;

        return Mathf.Max(0, (int)Math.Round(rawCost));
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
