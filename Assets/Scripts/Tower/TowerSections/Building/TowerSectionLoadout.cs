using System.Collections.Generic;
using UnityEngine;

public static class TowerSectionLoadout
{
    public const int SlotCount = 4;

    private const string SlotKeyPrefix = "SelectedTowerSection_";

    // Lower index means higher priority.
    // Add future tower sections here in their desired order.
    private static readonly TowerUpgradeID[] SectionOrder =
    {
        TowerUpgradeID.Spear,
        TowerUpgradeID.Trident,
        TowerUpgradeID.Flail,
        TowerUpgradeID.Knight,
        TowerUpgradeID.Arrow,
        TowerUpgradeID.Cannon,
        TowerUpgradeID.Whirlwind,
        TowerUpgradeID.Copy
    };

    public static bool Save(TowerSectionData[] sections)
    {
        if (sections == null || sections.Length != SlotCount)
        {
            Debug.LogWarning("Exactly 4 tower sections are required.");
            return false;
        }

        HashSet<TowerUpgradeID> selectedIDs = new();

        for (int i = 0; i < SlotCount; i++)
        {
            if (sections[i] == null)
            {
                Debug.LogWarning($"Tower section {i + 1} is empty.");
                return false;
            }

            TowerUpgradeID id = sections[i].towerUpgradeID;

            if (!selectedIDs.Add(id))
            {
                Debug.LogWarning(
                    $"{sections[i].sectionName} has been selected more than once."
                );
                return false;
            }
        }

        // Sort selected sections by priority.
        System.Array.Sort(sections, (a, b) =>
            GetPriority(a.towerUpgradeID).CompareTo(
                GetPriority(b.towerUpgradeID)
            )
        );

        for (int i = 0; i < SlotCount; i++)
        {
            PlayerPrefs.SetInt(
                SlotKeyPrefix + i,
                (int)sections[i].towerUpgradeID
            );
        }

        PlayerPrefs.Save();
        return true;
    }

    public static bool TryLoad(
        List<TowerSectionData> catalog,
        out TowerSectionData[] sections)
    {
        sections = new TowerSectionData[SlotCount];

        if (catalog == null || catalog.Count == 0)
            return false;

        if (SaveSystem.LoadedData != null &&
            SaveSystem.LoadedData.selectedTowerSections != null &&
            SaveSystem.LoadedData.selectedTowerSections.Count == SlotCount)
        {
            HashSet<TowerUpgradeID> savedIDs = new();
            bool validSavedLoadout = true;

            for (int i = 0; i < SlotCount; i++)
            {
                TowerUpgradeID id = SaveSystem.LoadedData.selectedTowerSections[i];

                if (!savedIDs.Add(id))
                {
                    validSavedLoadout = false;
                    break;
                }

                sections[i] = FindByID(id, catalog);

                if (sections[i] == null)
                {
                    validSavedLoadout = false;
                    break;
                }
            }

            if (validSavedLoadout)
            {
                System.Array.Sort(sections, (a, b) =>
                    GetPriority(a.towerUpgradeID).CompareTo(
                        GetPriority(b.towerUpgradeID)
                    )
                );

                return true;
            }
        }

        HashSet<TowerUpgradeID> selectedIDs = new();

        for (int i = 0; i < SlotCount; i++)
        {
            string key = SlotKeyPrefix + i;

            if (!PlayerPrefs.HasKey(key))
                return false;

            TowerUpgradeID id =
                (TowerUpgradeID)PlayerPrefs.GetInt(key);

            if (!selectedIDs.Add(id))
                return false;

            sections[i] = FindByID(id, catalog);

            if (sections[i] == null)
                return false;
        }

        // Keep the loaded sections in priority order.
        System.Array.Sort(sections, (a, b) =>
            GetPriority(a.towerUpgradeID).CompareTo(
                GetPriority(b.towerUpgradeID)
            )
        );

        return true;
    }

    public static List<TowerUpgradeID> GetActiveOrSavedIDs()
    {
        if (SaveSystem.LoadedData != null &&
            SaveSystem.LoadedData.selectedTowerSections != null &&
            SaveSystem.LoadedData.selectedTowerSections.Count == SlotCount)
        {
            return new List<TowerUpgradeID>(SaveSystem.LoadedData.selectedTowerSections);
        }

        List<TowerUpgradeID> ids = new List<TowerUpgradeID>(SlotCount);

        for (int i = 0; i < SlotCount; i++)
        {
            string key = SlotKeyPrefix + i;

            if (!PlayerPrefs.HasKey(key))
                return new List<TowerUpgradeID>();

            ids.Add((TowerUpgradeID)PlayerPrefs.GetInt(key));
        }

        return ids;
    }

    private static int GetPriority(TowerUpgradeID id)
    {
        for (int i = 0; i < SectionOrder.Length; i++)
        {
            if (SectionOrder[i] == id)
                return i;
        }

        return int.MaxValue;
    }

    public static TowerSectionData FindByID(
        TowerUpgradeID id,
        List<TowerSectionData> catalog)
    {
        if (catalog == null)
            return null;

        foreach (TowerSectionData data in catalog)
        {
            if (data != null && data.towerUpgradeID == id)
                return data;
        }

        return null;
    }

    public static void Clear()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            PlayerPrefs.DeleteKey(SlotKeyPrefix + i);
        }

        PlayerPrefs.Save();
    }
}