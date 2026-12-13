using System;
using UnityEngine;

public static class TowerSectionUnlockManager
{
    private const string KillCountKeyPrefix = "TowerSectionKills_";
    private const float SaveIntervalSeconds = 5f;

    public const int TridentRequiredSpearKills = 50;
    public const int KnightRequiredFlailKills = 75;
    public const int WhirlwindRequiredArrowCannonKills = 175;
    public const int CopyRequiredAdvancedKills = 250;

    // Enable this to unlock all tower sections during testing.
    public static bool UnlockAllForTesting = false;
    public static bool ForceAllLockedForTesting = false;

    public static event Action<TowerUpgradeID> OnSectionUnlocked;
    public static event Action OnUnlocksChanged;

    private static float lastSaveTime = -SaveIntervalSeconds;
    private static bool hasUnsavedChanges;

    public static void SetUnlockAllForTesting(bool enabled)
    {
        if (UnlockAllForTesting == enabled)
            return;

        UnlockAllForTesting = enabled;
        OnUnlocksChanged?.Invoke();
    }

    public static void SetForceAllLockedForTesting(bool enabled)
    {
        if (ForceAllLockedForTesting == enabled)
            return;

        ForceAllLockedForTesting = enabled;
        OnUnlocksChanged?.Invoke();
    }

    public static int GetKillCount(TowerUpgradeID sectionId)
    {
        if (ForceAllLockedForTesting)
            return 0;

        return PlayerPrefs.GetInt(KillCountKeyPrefix + sectionId, 0);
    }

    public static bool IsUnlocked(TowerUpgradeID sectionId)
    {
        if (UnlockAllForTesting)
            return true;

        switch (sectionId)
        {
            case TowerUpgradeID.Spear:
            case TowerUpgradeID.Flail:
            case TowerUpgradeID.Arrow:
            case TowerUpgradeID.Cannon:
                return true;

            case TowerUpgradeID.Trident:
                return GetKillCount(TowerUpgradeID.Spear) >= TridentRequiredSpearKills;

            case TowerUpgradeID.Knight:
                return GetKillCount(TowerUpgradeID.Flail) >= KnightRequiredFlailKills;

            case TowerUpgradeID.Whirlwind:
                return GetKillCount(TowerUpgradeID.Arrow) +
                    GetKillCount(TowerUpgradeID.Cannon) >= WhirlwindRequiredArrowCannonKills;

            case TowerUpgradeID.Copy:
                return GetKillCount(TowerUpgradeID.Trident) +
                    GetKillCount(TowerUpgradeID.Knight) +
                    GetKillCount(TowerUpgradeID.Whirlwind) >= CopyRequiredAdvancedKills;

            default:
                return false;
        }
    }

    public static void RecordEnemyKill(TowerUpgradeID killerSectionId)
    {
        bool tridentWasUnlocked = IsUnlocked(TowerUpgradeID.Trident);
        bool knightWasUnlocked = IsUnlocked(TowerUpgradeID.Knight);
        bool whirlwindWasUnlocked = IsUnlocked(TowerUpgradeID.Whirlwind);
        bool copyWasUnlocked = IsUnlocked(TowerUpgradeID.Copy);

        int newCount = GetKillCount(killerSectionId) + 1;
        PlayerPrefs.SetInt(KillCountKeyPrefix + killerSectionId, newCount);
        hasUnsavedChanges = true;

        bool unlockedAny =
            CheckNewlyUnlocked(TowerUpgradeID.Trident, tridentWasUnlocked) |
            CheckNewlyUnlocked(TowerUpgradeID.Knight, knightWasUnlocked) |
            CheckNewlyUnlocked(TowerUpgradeID.Whirlwind, whirlwindWasUnlocked) |
            CheckNewlyUnlocked(TowerUpgradeID.Copy, copyWasUnlocked);

        if (unlockedAny || Time.unscaledTime - lastSaveTime >= SaveIntervalSeconds)
            Flush();
    }

    public static void Flush()
    {
        if (!hasUnsavedChanges)
            return;

        PlayerPrefs.Save();
        hasUnsavedChanges = false;
        lastSaveTime = Time.unscaledTime;
    }

    private static bool CheckNewlyUnlocked(
        TowerUpgradeID sectionId,
        bool wasUnlocked)
    {
        if (wasUnlocked || !IsUnlocked(sectionId))
            return false;

        Debug.Log($"{sectionId} Section unlocked!");
        TextPopup.Instance?.ShowPopup($"{sectionId} Section Unlocked!");
        OnSectionUnlocked?.Invoke(sectionId);
        OnUnlocksChanged?.Invoke();
        return true;
    }

    public static (int current, int required) GetUnlockProgress(
        TowerUpgradeID sectionId)
    {
        switch (sectionId)
        {
            case TowerUpgradeID.Trident:
                return (
                    Mathf.Min(GetKillCount(TowerUpgradeID.Spear), TridentRequiredSpearKills),
                    TridentRequiredSpearKills
                );

            case TowerUpgradeID.Knight:
                return (
                    Mathf.Min(GetKillCount(TowerUpgradeID.Flail), KnightRequiredFlailKills),
                    KnightRequiredFlailKills
                );

            case TowerUpgradeID.Whirlwind:
                return (
                    Mathf.Min(
                        GetKillCount(TowerUpgradeID.Arrow) +
                        GetKillCount(TowerUpgradeID.Cannon),
                        WhirlwindRequiredArrowCannonKills
                    ),
                    WhirlwindRequiredArrowCannonKills
                );

            case TowerUpgradeID.Copy:
                return (
                    Mathf.Min(
                        GetKillCount(TowerUpgradeID.Trident) +
                        GetKillCount(TowerUpgradeID.Knight) +
                        GetKillCount(TowerUpgradeID.Whirlwind),
                        CopyRequiredAdvancedKills
                    ),
                    CopyRequiredAdvancedKills
                );

            default:
                return (0, 0);
        }
    }

    public static string GetUnlockRequirementText(TowerUpgradeID sectionId)
    {
        if (IsUnlocked(sectionId))
            return "Unlocked";

        var (current, required) = GetUnlockProgress(sectionId);

        switch (sectionId)
        {
            case TowerUpgradeID.Trident:
                return $"Spear Kills: {current} / {required}";

            case TowerUpgradeID.Knight:
                return $"Flail Kills: {current} / {required}";

            case TowerUpgradeID.Whirlwind:
                return $"Arrow & Cannon Kills: {current} / {required}";

            case TowerUpgradeID.Copy:
                return $"Trident, Knights & Whirlwind Kills: {current} / {required}";

            default:
                return "";
        }
    }

    public static void UnlockAll()
    {
        PlayerPrefs.SetInt(
            KillCountKeyPrefix + TowerUpgradeID.Spear,
            Mathf.Max(GetKillCount(TowerUpgradeID.Spear), TridentRequiredSpearKills)
        );
        PlayerPrefs.SetInt(
            KillCountKeyPrefix + TowerUpgradeID.Flail,
            Mathf.Max(GetKillCount(TowerUpgradeID.Flail), KnightRequiredFlailKills)
        );
        PlayerPrefs.SetInt(
            KillCountKeyPrefix + TowerUpgradeID.Arrow,
            Mathf.Max(GetKillCount(TowerUpgradeID.Arrow), WhirlwindRequiredArrowCannonKills)
        );
        PlayerPrefs.SetInt(
            KillCountKeyPrefix + TowerUpgradeID.Trident,
            Mathf.Max(GetKillCount(TowerUpgradeID.Trident), CopyRequiredAdvancedKills)
        );
        hasUnsavedChanges = true;
        Flush();

        Debug.Log("All tower section unlocks enabled!");
        OnUnlocksChanged?.Invoke();
    }

    public static void ResetProgress()
    {
        foreach (TowerUpgradeID id in Enum.GetValues(typeof(TowerUpgradeID)))
        {
            PlayerPrefs.DeleteKey(KillCountKeyPrefix + id);
        }

        hasUnsavedChanges = true;
        Flush();
        Debug.Log("Tower section kill unlock progress reset.");
        OnUnlocksChanged?.Invoke();
    }
}