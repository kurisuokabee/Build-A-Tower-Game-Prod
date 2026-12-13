#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public enum EditorGameStateMode
{
    Normal = 0,
    Testing = 1,
    FreshStart = 2,
    TestingLockedWithResources = 3,
    TestingUnlockedNoResources = 4
}

public static class EditorGameState
{
    private const string ModePrefKey = "BuildATower_EditorGameStateMode";

    public const int TestingMana = 100000;
    public const int TestingExp = 100000;
    public const int TestingGems = 1000;

    public static bool WasFreshStartThisSession { get; private set; }

    public static EditorGameStateMode CurrentMode
    {
        get => (EditorGameStateMode)EditorPrefs.GetInt(
            ModePrefKey,
            (int)EditorGameStateMode.Normal
        );
        set => EditorPrefs.SetInt(ModePrefKey, (int)value);
    }

    public static bool IsTestingMode =>
        CurrentMode == EditorGameStateMode.Testing;

    public static bool IsTestingLockedMode =>
        CurrentMode == EditorGameStateMode.TestingLockedWithResources;

    public static bool IsTestingUnlockedNoResourcesMode =>
        CurrentMode == EditorGameStateMode.TestingUnlockedNoResources;

    public static bool ShouldUnlockAll =>
        IsTestingMode || IsTestingUnlockedNoResourcesMode;

    public static bool IsAnyTestingMode =>
        IsTestingMode || IsTestingLockedMode || IsTestingUnlockedNoResourcesMode;

    public static bool HasTestingBonusResources =>
        IsTestingMode || IsTestingLockedMode;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyOnPlayModeStart()
    {
        WasFreshStartThisSession = false;

        switch (CurrentMode)
        {
            case EditorGameStateMode.FreshStart:
                WasFreshStartThisSession = true;
                SaveSystem.ResetAllPlayerData();

                BossUnlockManager.UnlockAllForTesting = false;
                BossUnlockManager.SetForceAllLockedForTesting(false);
                WandUnlockManager.SetUnlockAllForTesting(false);
                WandUnlockManager.SetForceAllLockedForTesting(false);
                TowerSectionUnlockManager.SetUnlockAllForTesting(false);
                TowerSectionUnlockManager.SetForceAllLockedForTesting(false);

                // Wipe only once, then return to Normal for subsequent Play sessions.
                CurrentMode = EditorGameStateMode.Normal;

                Debug.Log(
                    "[EditorGameState] Fresh Start applied: all save data wiped once and state reverted to Normal."
                );
                break;

            case EditorGameStateMode.Testing:
                BossUnlockManager.SetForceAllLockedForTesting(false);
                BossUnlockManager.UnlockAllForTesting = true;
                WandUnlockManager.SetForceAllLockedForTesting(false);
                WandUnlockManager.SetUnlockAllForTesting(true);
                TowerSectionUnlockManager.SetForceAllLockedForTesting(false);
                TowerSectionUnlockManager.SetUnlockAllForTesting(true);

                Debug.Log(
                    $"[EditorGameState] Testing (All Unlocked + Bonus Resources) active: all unlocks enabled, {TestingMana:N0} Mana, {TestingExp:N0} EXP, {TestingGems:N0} Gems (starting level unchanged)."
                );
                break;

            case EditorGameStateMode.TestingUnlockedNoResources:
                BossUnlockManager.SetForceAllLockedForTesting(false);
                BossUnlockManager.UnlockAllForTesting = true;
                WandUnlockManager.SetForceAllLockedForTesting(false);
                WandUnlockManager.SetUnlockAllForTesting(true);
                TowerSectionUnlockManager.SetForceAllLockedForTesting(false);
                TowerSectionUnlockManager.SetUnlockAllForTesting(true);

                Debug.Log(
                    "[EditorGameState] Testing (All Unlocked, No Bonus Resources) active: all unlocks enabled, normal starting resources."
                );
                break;

            case EditorGameStateMode.TestingLockedWithResources:
                BossUnlockManager.UnlockAllForTesting = false;
                BossUnlockManager.SetForceAllLockedForTesting(true);
                WandUnlockManager.SetUnlockAllForTesting(false);
                WandUnlockManager.SetForceAllLockedForTesting(true);
                TowerSectionUnlockManager.SetUnlockAllForTesting(false);
                TowerSectionUnlockManager.SetForceAllLockedForTesting(true);

                Debug.Log(
                    $"[EditorGameState] Testing (All Locked + Bonus Resources) active: unlockables forced locked, {TestingMana:N0} Mana, {TestingExp:N0} EXP, {TestingGems:N0} Gems (starting level unchanged)."
                );
                break;

            default:
                BossUnlockManager.UnlockAllForTesting = false;
                BossUnlockManager.SetForceAllLockedForTesting(false);
                WandUnlockManager.SetUnlockAllForTesting(false);
                WandUnlockManager.SetForceAllLockedForTesting(false);
                TowerSectionUnlockManager.SetUnlockAllForTesting(false);
                TowerSectionUnlockManager.SetForceAllLockedForTesting(false);
                break;
        }
    }
}
#endif
