using System;
using UnityEngine;

public enum WandUnlockCondition
{
    None,
    DefeatBoss1,
    DefeatBoss2,
    DefeatBoss3,
    IceWandMana,
    ElectricWandExp,
    StoneCannonWandGems,
    VortexWandKills
}

public static class WandUnlockManager
{
    private const string IceManaKey = "WandUnlock_IceMana";
    private const string ElectricExpKey = "WandUnlock_ElectricExp";
    private const string StoneCannonGemsKey = "WandUnlock_StoneCannonGems";
    private const string VortexKillsKey = "WandUnlock_VortexKills";
    private const float SaveIntervalSeconds = 5f;

    public const int IceManaRequired = 25000;
    public const int ElectricExpRequired = 40000;
    public const int StoneCannonGemsRequired = 125;
    public const int VortexKillsRequired = 200;

    // Enable this to unlock all wands during testing.
    public static bool UnlockAllForTesting = false;
    public static bool ForceAllLockedForTesting = false;

    public static event Action<WandUnlockCondition> OnConditionUnlocked;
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

    public static int IceManaCollected => ForceAllLockedForTesting ? 0 : PlayerPrefs.GetInt(IceManaKey, 0);
    public static int ElectricExpCollected => ForceAllLockedForTesting ? 0 : PlayerPrefs.GetInt(ElectricExpKey, 0);
    public static int StoneCannonGemsCollected => ForceAllLockedForTesting ? 0 : PlayerPrefs.GetInt(StoneCannonGemsKey, 0);
    public static int VortexEnemiesKilled => ForceAllLockedForTesting ? 0 : PlayerPrefs.GetInt(VortexKillsKey, 0);

    public static bool IsConditionMet(WandUnlockCondition condition)
    {
        if (UnlockAllForTesting)
            return true;

        switch (condition)
        {
            case WandUnlockCondition.None:
                return true;

            case WandUnlockCondition.DefeatBoss1:
                return BossUnlockManager.IsBossDefeated(1);

            case WandUnlockCondition.DefeatBoss2:
                return BossUnlockManager.IsBossDefeated(2);

            case WandUnlockCondition.DefeatBoss3:
                return BossUnlockManager.IsBossDefeated(3);

            case WandUnlockCondition.IceWandMana:
                return IceManaCollected >= IceManaRequired;

            case WandUnlockCondition.ElectricWandExp:
                return ElectricExpCollected >= ElectricExpRequired;

            case WandUnlockCondition.StoneCannonWandGems:
                return StoneCannonGemsCollected >= StoneCannonGemsRequired;

            case WandUnlockCondition.VortexWandKills:
                return VortexEnemiesKilled >= VortexKillsRequired;

            default:
                return false;
        }
    }

    public static void RecordManaCollected(int amount)
    {
        if (amount <= 0 || !IsActiveWand(WandID.Ice))
            return;

        AddProgress(
            IceManaKey,
            amount,
            WandUnlockCondition.IceWandMana
        );
    }

    public static void RecordExpCollected(int amount)
    {
        if (amount <= 0 || !IsActiveWand(WandID.Electric))
            return;

        AddProgress(
            ElectricExpKey,
            amount,
            WandUnlockCondition.ElectricWandExp
        );
    }

    public static void RecordGemsCollected(int amount)
    {
        if (amount <= 0 || !IsActiveWand(WandID.StoneCannon))
            return;

        AddProgress(
            StoneCannonGemsKey,
            amount,
            WandUnlockCondition.StoneCannonWandGems
        );
    }

    public static void RecordEnemyKill()
    {
        if (!IsActiveWand(WandID.Vortex))
            return;

        AddProgress(
            VortexKillsKey,
            1,
            WandUnlockCondition.VortexWandKills
        );
    }

    private static bool IsActiveWand(WandID wandId)
    {
        return SakeroWand.ActiveWand != null &&
            SakeroWand.ActiveWand.Data != null &&
            SakeroWand.ActiveWand.Data.WandId == wandId;
    }

    private static void AddProgress(
        string prefsKey,
        int amount,
        WandUnlockCondition condition)
    {
        bool wasMet = IsConditionMet(condition);

        int current = PlayerPrefs.GetInt(prefsKey, 0);
        int updated = current + amount;

        PlayerPrefs.SetInt(prefsKey, updated);
        hasUnsavedChanges = true;

        bool newlyUnlocked = !wasMet && IsConditionMet(condition);

        if (newlyUnlocked)
        {
            Flush();
            Debug.Log($"New Wand unlocked ({condition})!");
            TextPopup.Instance?.ShowPopup("New Wand Unlocked!");
            OnConditionUnlocked?.Invoke(condition);
            OnUnlocksChanged?.Invoke();
        }
        else if (Time.unscaledTime - lastSaveTime >= SaveIntervalSeconds)
        {
            Flush();
        }
    }

    public static void Flush()
    {
        if (!hasUnsavedChanges)
            return;

        PlayerPrefs.Save();
        hasUnsavedChanges = false;
        lastSaveTime = Time.unscaledTime;
    }

    public static (int current, int required) GetProgress(
        WandUnlockCondition condition)
    {
        switch (condition)
        {
            case WandUnlockCondition.DefeatBoss1:
                return (BossUnlockManager.IsBossDefeated(1) ? 1 : 0, 1);

            case WandUnlockCondition.DefeatBoss2:
                return (BossUnlockManager.IsBossDefeated(2) ? 1 : 0, 1);

            case WandUnlockCondition.DefeatBoss3:
                return (BossUnlockManager.IsBossDefeated(3) ? 1 : 0, 1);

            case WandUnlockCondition.IceWandMana:
                return (Mathf.Min(IceManaCollected, IceManaRequired), IceManaRequired);

            case WandUnlockCondition.ElectricWandExp:
                return (Mathf.Min(ElectricExpCollected, ElectricExpRequired), ElectricExpRequired);

            case WandUnlockCondition.StoneCannonWandGems:
                return (Mathf.Min(StoneCannonGemsCollected, StoneCannonGemsRequired), StoneCannonGemsRequired);

            case WandUnlockCondition.VortexWandKills:
                return (Mathf.Min(VortexEnemiesKilled, VortexKillsRequired), VortexKillsRequired);

            default:
                return (0, 0);
        }
    }

    public static string GetRequirementText(WandUnlockCondition condition)
    {
        if (IsConditionMet(condition))
            return "Unlocked";

        var (current, required) = GetProgress(condition);

        switch (condition)
        {
            case WandUnlockCondition.DefeatBoss1:
                return "Defeat Abyss Boss 1";

            case WandUnlockCondition.DefeatBoss2:
                return "Defeat Abyss Boss 2";

            case WandUnlockCondition.DefeatBoss3:
                return "Defeat Abyss Boss 3";

            case WandUnlockCondition.IceWandMana:
                return $"Ice Wand Mana: {current:N0} / {required:N0}";

            case WandUnlockCondition.ElectricWandExp:
                return $"Electric Wand EXP: {current:N0} / {required:N0}";

            case WandUnlockCondition.StoneCannonWandGems:
                return $"Stone Cannon Gems: {current:N0} / {required:N0}";

            case WandUnlockCondition.VortexWandKills:
                return $"Vortex Wand Kills: {current:N0} / {required:N0}";

            default:
                return "";
        }
    }

    public static void UnlockAll()
    {
        BossUnlockManager.UnlockAll();

        PlayerPrefs.SetInt(IceManaKey, Mathf.Max(IceManaCollected, IceManaRequired));
        PlayerPrefs.SetInt(ElectricExpKey, Mathf.Max(ElectricExpCollected, ElectricExpRequired));
        PlayerPrefs.SetInt(StoneCannonGemsKey, Mathf.Max(StoneCannonGemsCollected, StoneCannonGemsRequired));
        PlayerPrefs.SetInt(VortexKillsKey, Mathf.Max(VortexEnemiesKilled, VortexKillsRequired));
        hasUnsavedChanges = true;
        Flush();

        Debug.Log("All wand unlocks enabled!");
        OnUnlocksChanged?.Invoke();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(IceManaKey);
        PlayerPrefs.DeleteKey(ElectricExpKey);
        PlayerPrefs.DeleteKey(StoneCannonGemsKey);
        PlayerPrefs.DeleteKey(VortexKillsKey);
        hasUnsavedChanges = true;
        Flush();

        Debug.Log("Wand unlock progress reset.");
        OnUnlocksChanged?.Invoke();
    }
}