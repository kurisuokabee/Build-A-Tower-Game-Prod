
using System;
using System.IO;
using UnityEngine;

public static class SaveSystem
{
    public const int CurrentVersion = 1;

    private const string FileName = "save.json";

    public static SaveData LoadedData { get; private set; }

    public static string SavePath =>
        Path.Combine(Application.persistentDataPath, FileName);

    public static bool HasSave()
    {
        return TryReadFile(out _);
    }

    public static bool Save()
    {
        if (PlayerEconomy.Instance == null ||
            TowerBuilding.Instance == null ||
            TowerSectionUpgrade.Instance == null ||
            AbyssManager.Instance == null)
        {
            Debug.LogError(
                "SaveSystem: One or more required game systems are missing."
            );

            return false;
        }

        SaveData data = new SaveData
        {
            version = CurrentVersion,
            savedAtUtc = DateTime.UtcNow.ToString("o"),

            economy = PlayerEconomy.Instance.CreateSaveData(),

            towerSections = TowerBuilding.Instance.CreateSaveData(),

            sectionUpgrades = TowerSectionUpgrade.Instance.CreateSaveData(),

            successfulBuilds = TowerBuilding.Instance.SuccessfulBuilds,

            currentAbyssLevel = AbyssManager.Instance.GetCurrentAbyssLevel(),

            utilityCooldowns = TowerUtilities.Instance.CreateSaveData(),
            
            hordeEnemies = EnemySpawner.Instance.CreateSaveData()
        };

        SakeroCombatUpgrade combatUpgrade =
            UnityEngine.Object.FindAnyObjectByType<SakeroCombatUpgrade>();

        if (combatUpgrade != null)
            data.sakeroCombatUpgradeLevel = combatUpgrade.UpgradeLevel;

        string tempPath = SavePath + ".tmp";

        try
        {
            File.WriteAllText(
                tempPath,
                JsonUtility.ToJson(data, true)
            );

            if (File.Exists(SavePath))
                File.Replace(tempPath, SavePath, null);
            else
                File.Move(tempPath, SavePath);

            Debug.Log($"SaveSystem: saved to {SavePath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"SaveSystem: failed to save. {e.Message}");

            if (File.Exists(tempPath))
                File.Delete(tempPath);

            return false;
        }
    }

    public static bool LoadForContinue()
    {
        if (!TryReadFile(out SaveData data))
        {
            LoadedData = null;
            return false;
        }

        LoadedData = data;
        return true;
    }

    public static void ClearLoaded()
    {
        LoadedData = null;
    }

    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"SaveSystem: failed to delete save. {e.Message}");
        }

        LoadedData = null;
    }

    private static bool TryReadFile(out SaveData data)
    {
        data = null;

        try
        {
            if (!File.Exists(SavePath))
                return false;

            data = JsonUtility.FromJson<SaveData>(
                File.ReadAllText(SavePath)
            );
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: save file could not be read. {e.Message}");
            data = null;
            return false;
        }

        if (data == null || data.economy == null)
            return false;

        if (data.version < 1 || data.version > CurrentVersion)
        {
            Debug.LogWarning(
                $"SaveSystem: unsupported save version {data.version}."
            );

            data = null;
            return false;
        }

        return true;
    }

    public static void ResetAllPlayerData()
    {
        // Delete the current run save
        DeleteSave();

        // Clear all saved player preferences
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // Clear any loaded save data
        ClearLoaded();

        Debug.Log("All player data has been reset.");
    }
}
