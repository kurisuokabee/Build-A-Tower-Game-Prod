using UnityEngine;

public static class BossUnlockManager
{
    private const string HighestBossDefeatedKey = "HighestBossDefeated";

    // Enable this to unlock all features during testing.
    public static bool UnlockAllForTesting = false;

    public static int HighestBossDefeated =>
        UnlockAllForTesting
            ? 3
            : PlayerPrefs.GetInt(HighestBossDefeatedKey, 0);

    public static bool IsBossDefeated(int bossNumber)
    {
        return UnlockAllForTesting ||
               HighestBossDefeated >= bossNumber;
    }

    public static void UnlockBoss(int bossNumber)
    {
        if (bossNumber <= HighestBossDefeated)
            return;

        PlayerPrefs.SetInt(HighestBossDefeatedKey, bossNumber);
        PlayerPrefs.Save();

        Debug.Log($"Boss {bossNumber} unlock progress saved.");
    }

    public static void UnlockAll()
    {
        PlayerPrefs.SetInt(HighestBossDefeatedKey, 3);
        PlayerPrefs.Save();

        Debug.Log("All boss unlocks enabled!");
    }

    public static void ResetUnlocks()
    {
        PlayerPrefs.DeleteKey(HighestBossDefeatedKey);
        PlayerPrefs.Save();

        Debug.Log("Boss unlock progress reset.");
    }
}