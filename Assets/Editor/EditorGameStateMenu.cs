#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class EditorGameStateMenu
{
    private const string NormalMenuPath = "Tools/Game State/Normal";
    private const string TestingMenuPath = "Tools/Game State/Testing (All Unlocked + Bonus Resources)";
    private const string TestingUnlockedNoResourcesMenuPath = "Tools/Game State/Testing (All Unlocked, No Bonus Resources)";
    private const string TestingLockedMenuPath = "Tools/Game State/Testing (All Locked + Bonus Resources)";
    private const string FreshStartMenuPath = "Tools/Game State/Fresh Start (Wipe Once)";
    private const string WipeNowMenuPath = "Tools/Game State/Wipe All Save Data Now";

    [MenuItem(NormalMenuPath, false, 1)]
    private static void SetNormalMode()
    {
        EditorGameState.CurrentMode = EditorGameStateMode.Normal;
        Debug.Log("[EditorGameState] Switched to Normal mode.");
    }

    [MenuItem(NormalMenuPath, true)]
    private static bool ValidateNormalMode()
    {
        Menu.SetChecked(
            NormalMenuPath,
            EditorGameState.CurrentMode == EditorGameStateMode.Normal
        );
        return true;
    }

    [MenuItem(TestingMenuPath, false, 2)]
    private static void SetTestingMode()
    {
        EditorGameState.CurrentMode = EditorGameStateMode.Testing;
        Debug.Log(
            $"[EditorGameState] Switched to Testing (All Unlocked + Bonus Resources) mode ({EditorGameState.TestingMana:N0} Mana & EXP, {EditorGameState.TestingGems:N0} Gems)."
        );
    }

    [MenuItem(TestingMenuPath, true)]
    private static bool ValidateTestingMode()
    {
        Menu.SetChecked(
            TestingMenuPath,
            EditorGameState.CurrentMode == EditorGameStateMode.Testing
        );
        return true;
    }

    [MenuItem(TestingUnlockedNoResourcesMenuPath, false, 3)]
    private static void SetTestingUnlockedNoResourcesMode()
    {
        EditorGameState.CurrentMode = EditorGameStateMode.TestingUnlockedNoResources;
        Debug.Log(
            "[EditorGameState] Switched to Testing (All Unlocked, No Bonus Resources) mode."
        );
    }

    [MenuItem(TestingUnlockedNoResourcesMenuPath, true)]
    private static bool ValidateTestingUnlockedNoResourcesMode()
    {
        Menu.SetChecked(
            TestingUnlockedNoResourcesMenuPath,
            EditorGameState.CurrentMode == EditorGameStateMode.TestingUnlockedNoResources
        );
        return true;
    }

    [MenuItem(TestingLockedMenuPath, false, 4)]
    private static void SetTestingLockedMode()
    {
        EditorGameState.CurrentMode = EditorGameStateMode.TestingLockedWithResources;
        Debug.Log(
            $"[EditorGameState] Switched to Testing (All Locked + Bonus Resources) mode ({EditorGameState.TestingMana:N0} Mana & EXP, {EditorGameState.TestingGems:N0} Gems)."
        );
    }

    [MenuItem(TestingLockedMenuPath, true)]
    private static bool ValidateTestingLockedMode()
    {
        Menu.SetChecked(
            TestingLockedMenuPath,
            EditorGameState.CurrentMode == EditorGameStateMode.TestingLockedWithResources
        );
        return true;
    }

    [MenuItem(FreshStartMenuPath, false, 5)]
    private static void SetFreshStartMode()
    {
        EditorGameState.CurrentMode = EditorGameStateMode.FreshStart;
        Debug.Log(
            "[EditorGameState] Armed Fresh Start mode: all save data will be wiped once on next Play, then revert to Normal."
        );
    }

    [MenuItem(FreshStartMenuPath, true)]
    private static bool ValidateFreshStartMode()
    {
        Menu.SetChecked(
            FreshStartMenuPath,
            EditorGameState.CurrentMode == EditorGameStateMode.FreshStart
        );
        return true;
    }

    [MenuItem(WipeNowMenuPath, false, 50)]
    private static void WipeSaveDataNow()
    {
        SaveSystem.ResetAllPlayerData();
        Debug.Log("[EditorGameState] All save data wiped immediately.");
    }
}
#endif
