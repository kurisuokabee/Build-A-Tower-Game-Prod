using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SakeroEmotionSelectionManager : MonoBehaviour
{
    [System.Serializable]
    public class EmotionOption
    {
        public SakeroEmotionData emotionData;
        public Button selectionButton;
        public GameObject selectionHighlight;
        public TooltipTrigger tooltipTrigger;
    }

    [Header("Available Sakero Emotions")]
    [SerializeField] private EmotionOption[] options;

    [Header("Optional UI")]
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text selectionCountText;

    private SakeroEmotionData[] selectedEmotions =
        new SakeroEmotionData[SakeroEmotionLoadout.SlotCount];

    public int SelectedCount
    {
        get
        {
            int count = 0;

            for (int i = 0; i < selectedEmotions.Length; i++)
            {
                if (selectedEmotions[i] != null)
                    count++;
            }

            return count;
        }
    }

    public bool HasValidSelection =>
        SelectedCount == SakeroEmotionLoadout.SlotCount;

    private void Awake()
    {
        if (options == null)
            return;

        for (int i = 0; i < options.Length; i++)
        {
            int capturedIndex = i;
            EmotionOption option = options[i];

            if (option == null)
                continue;

            if (option.selectionButton != null)
            {
                option.selectionButton.onClick.AddListener(
                    () => ToggleEmotion(capturedIndex)
                );

                if (option.tooltipTrigger == null)
                {
                    option.tooltipTrigger =
                        option.selectionButton.GetComponent<TooltipTrigger>();
                }
            }

            RefreshOptionTooltip(option);
        }
    }

    private void Start()
    {
        LoadSelection();
        UpdateAllOptionsUI();
    }

    private void OnEnable()
    {
        UpdateAllOptionsUI();
    }

    private void LoadSelection()
    {
        List<SakeroEmotionData> catalog = GetCatalog();

        if (SakeroEmotionLoadout.TryLoad(
            catalog,
            out SakeroEmotionData[] savedEmotions))
        {
            selectedEmotions = savedEmotions;
        }
        else
        {
            selectedEmotions =
                new SakeroEmotionData[SakeroEmotionLoadout.SlotCount];

            int count = 0;

            if (options != null)
            {
                foreach (EmotionOption option in options)
                {
                    if (option == null || option.emotionData == null)
                        continue;

                    if (ContainsEmotion(option.emotionData.emotionID))
                        continue;

                    selectedEmotions[count] = option.emotionData;
                    count++;

                    if (count >= SakeroEmotionLoadout.SlotCount)
                        break;
                }
            }
        }

        SaveLoadout();
    }

    public void ToggleEmotion(int optionIndex)
    {
        if (options == null ||
            optionIndex < 0 ||
            optionIndex >= options.Length)
        {
            return;
        }

        SakeroEmotionData emotion = options[optionIndex].emotionData;

        if (emotion == null)
            return;

        SakeroEmotionID id = emotion.emotionID;
        int selectedIndex = FindSelectedIndex(id);

        if (selectedIndex >= 0)
        {
            RemoveSelectedEmotion(selectedIndex);
        }
        else
        {
            int emptyIndex = FindEmptyIndex();

            if (emptyIndex < 0)
            {
                Debug.LogWarning(
                    $"You can only select {SakeroEmotionLoadout.SlotCount} emotions."
                );
                return;
            }

            selectedEmotions[emptyIndex] = emotion;
        }

        if (HasValidSelection)
            SaveLoadout();

        UpdateAllOptionsUI();
    }

    public bool SaveLoadout()
    {
        if (!HasValidSelection)
            return false;

        return SakeroEmotionLoadout.Save(selectedEmotions);
    }

    private void RemoveSelectedEmotion(int index)
    {
        for (int i = index; i < selectedEmotions.Length - 1; i++)
        {
            selectedEmotions[i] = selectedEmotions[i + 1];
        }

        selectedEmotions[selectedEmotions.Length - 1] = null;
    }

    private int FindSelectedIndex(SakeroEmotionID id)
    {
        for (int i = 0; i < selectedEmotions.Length; i++)
        {
            if (selectedEmotions[i] != null &&
                selectedEmotions[i].emotionID == id)
            {
                return i;
            }
        }

        return -1;
    }

    private int FindEmptyIndex()
    {
        for (int i = 0; i < selectedEmotions.Length; i++)
        {
            if (selectedEmotions[i] == null)
                return i;
        }

        return -1;
    }

    private bool ContainsEmotion(SakeroEmotionID id)
    {
        return FindSelectedIndex(id) >= 0;
    }

    private void RefreshOptionTooltip(EmotionOption option)
    {
        if (option == null ||
            option.tooltipTrigger == null ||
            option.emotionData == null)
        {
            return;
        }

        option.tooltipTrigger.SetContent(
            option.emotionData.emotionName,
            option.emotionData.description
        );
    }

    private void UpdateAllOptionsUI()
    {
        if (options != null)
        {
            foreach (EmotionOption option in options)
            {
                if (option == null)
                    continue;

                bool hasData = option.emotionData != null;

                if (option.selectionButton != null)
                    option.selectionButton.interactable = hasData;

                if (option.selectionHighlight != null)
                {
                    bool isSelected =
                        hasData &&
                        ContainsEmotion(option.emotionData.emotionID);

                    option.selectionHighlight.SetActive(isSelected);
                }

                RefreshOptionTooltip(option);
            }
        }

        if (nextButton != null)
            nextButton.interactable = HasValidSelection;

        if (selectionCountText != null)
        {
            selectionCountText.text =
                $"{SelectedCount} / {SakeroEmotionLoadout.SlotCount}";
        }
    }

    private List<SakeroEmotionData> GetCatalog()
    {
        List<SakeroEmotionData> catalog = new();

        if (options == null)
            return catalog;

        foreach (EmotionOption option in options)
        {
            if (option == null || option.emotionData == null)
                continue;

            if (!catalog.Exists(data =>
                data.emotionID == option.emotionData.emotionID))
            {
                catalog.Add(option.emotionData);
            }
        }

        return catalog;
    }
}