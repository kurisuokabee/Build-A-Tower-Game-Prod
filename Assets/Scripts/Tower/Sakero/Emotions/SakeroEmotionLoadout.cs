using System.Collections.Generic;
using UnityEngine;

public static class SakeroEmotionLoadout
{
    public const int SlotCount = 3;

    private const string SlotKeyPrefix = "SelectedSakeroEmotion_";

    public static bool Save(SakeroEmotionData[] emotions)
    {
        if (emotions == null || emotions.Length != SlotCount)
        {
            Debug.LogWarning($"Exactly {SlotCount} Sakero emotions are required.");
            return false;
        }

        HashSet<SakeroEmotionID> selectedIDs = new();

        for (int i = 0; i < SlotCount; i++)
        {
            if (emotions[i] == null)
            {
                Debug.LogWarning($"Sakero emotion slot {i + 1} is empty.");
                return false;
            }

            SakeroEmotionID id = emotions[i].emotionID;

            if (!selectedIDs.Add(id))
            {
                Debug.LogWarning(
                    $"{emotions[i].emotionName} has been selected more than once."
                );
                return false;
            }
        }

        for (int i = 0; i < SlotCount; i++)
        {
            PlayerPrefs.SetInt(
                SlotKeyPrefix + i,
                (int)emotions[i].emotionID
            );
        }

        PlayerPrefs.Save();
        return true;
    }

    public static bool TryLoad(
        List<SakeroEmotionData> catalog,
        out SakeroEmotionData[] emotions)
    {
        emotions = new SakeroEmotionData[SlotCount];

        if (catalog == null || catalog.Count == 0)
            return false;

        HashSet<SakeroEmotionID> selectedIDs = new();

        for (int i = 0; i < SlotCount; i++)
        {
            string key = SlotKeyPrefix + i;

            if (!PlayerPrefs.HasKey(key))
                return false;

            SakeroEmotionID id =
                (SakeroEmotionID)PlayerPrefs.GetInt(key);

            if (!selectedIDs.Add(id))
                return false;

            emotions[i] = FindByID(id, catalog);

            if (emotions[i] == null)
                return false;
        }

        return true;
    }

    public static SakeroEmotionData FindByID(
        SakeroEmotionID id,
        List<SakeroEmotionData> catalog)
    {
        if (catalog == null)
            return null;

        for (int i = 0; i < catalog.Count; i++)
        {
            SakeroEmotionData data = catalog[i];

            if (data != null && data.emotionID == id)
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