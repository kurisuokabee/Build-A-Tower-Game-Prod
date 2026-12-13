using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TowerSectionSelectionManager : MonoBehaviour
{
    [System.Serializable]
    public class SectionOption
    {
        public TowerSectionData sectionData;
        public Button selectionButton;
        public GameObject selectionHighlight;
        public GameObject lockOverlay;
    }

    [Header("Available Tower Sections")]
    [SerializeField] private SectionOption[] options;

    [Header("Optional UI")]
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text selectionCountText;

    [Header("Testing")]
    [SerializeField] private bool unlockAllSectionsForTesting;

    private TowerSectionData[] selectedSections =
        new TowerSectionData[TowerSectionLoadout.SlotCount];

    public int SelectedCount
    {
        get
        {
            int count = 0;

            for (int i = 0; i < selectedSections.Length; i++)
            {
                if (selectedSections[i] != null)
                    count++;
            }

            return count;
        }
    }

    public bool HasValidSelection =>
        SelectedCount == TowerSectionLoadout.SlotCount;

    private void Awake()
    {
        ApplyTestingUnlockState();

        if (options == null)
            return;

        for (int i = 0; i < options.Length; i++)
        {
            int capturedIndex = i;

            if (options[i].selectionButton != null)
            {
                options[i].selectionButton.onClick.AddListener(
                    () => ToggleSection(capturedIndex)
                );
            }
        }
    }

    private void Start()
    {
        LoadSelection();
        UpdateAllOptionsUI();
    }

    private void OnEnable()
    {
        TowerSectionUnlockManager.OnUnlocksChanged += UpdateAllOptionsUI;
        UpdateAllOptionsUI();
    }

    private void OnDisable()
    {
        TowerSectionUnlockManager.OnUnlocksChanged -= UpdateAllOptionsUI;
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            return;

        ApplyTestingUnlockState();
    }

    private void ApplyTestingUnlockState()
    {
        bool unlockAll = unlockAllSectionsForTesting;
#if UNITY_EDITOR
        if (EditorGameState.ShouldUnlockAll)
            unlockAll = true;
        else if (EditorGameState.IsTestingLockedMode ||
                 EditorGameState.WasFreshStartThisSession)
            unlockAll = false;
#endif
        TowerSectionUnlockManager.SetUnlockAllForTesting(unlockAll);
    }

    [ContextMenu("Unlock All Sections (Save)")]
    private void UnlockAllSectionsSaved()
    {
        TowerSectionUnlockManager.UnlockAll();
    }

    [ContextMenu("Reset Section Unlocks")]
    private void ResetSectionUnlocks()
    {
        unlockAllSectionsForTesting = false;
        TowerSectionUnlockManager.SetUnlockAllForTesting(false);
        TowerSectionUnlockManager.ResetProgress();
        LoadSelection();
        UpdateAllOptionsUI();
    }

    private void LoadSelection()
    {
        List<TowerSectionData> catalog = GetCatalog();

        if (TowerSectionLoadout.TryLoad(
            catalog,
            out TowerSectionData[] savedSections) &&
            AreAllSectionsUnlocked(savedSections))
        {
            selectedSections = savedSections;
        }
        else
        {
            // Select the first four unlocked sections by default.
            selectedSections = new TowerSectionData[
                TowerSectionLoadout.SlotCount
            ];

            int selectedCount = 0;

            foreach (SectionOption option in options)
            {
                if (option == null ||
                    option.sectionData == null ||
                    !option.sectionData.IsUnlocked)
                {
                    continue;
                }

                if (ContainsSection(option.sectionData.towerUpgradeID))
                    continue;

                selectedSections[selectedCount] = option.sectionData;
                selectedCount++;

                if (selectedCount >= TowerSectionLoadout.SlotCount)
                    break;
            }
        }

        SaveLoadout();
    }

    private bool AreAllSectionsUnlocked(TowerSectionData[] sections)
    {
        if (sections == null)
            return false;

        foreach (TowerSectionData section in sections)
        {
            if (section == null || !section.IsUnlocked)
                return false;
        }

        return true;
    }

    public void ToggleSection(int optionIndex)
    {
        if (options == null ||
            optionIndex < 0 ||
            optionIndex >= options.Length)
            return;

        TowerSectionData section = options[optionIndex].sectionData;

        if (section == null || !section.IsUnlocked)
            return;

        TowerUpgradeID id = section.towerUpgradeID;

        // If already selected, remove it.
        int selectedIndex = FindSelectedIndex(id);

        if (selectedIndex >= 0)
        {
            RemoveSelectedSection(selectedIndex);
        }
        else
        {
            // Do not allow more than four selections.
            int emptyIndex = FindEmptyIndex();

            if (emptyIndex < 0)
            {
                Debug.LogWarning("You can only select 4 tower sections.");
                return;
            }

            selectedSections[emptyIndex] = section;
        }

        if (HasValidSelection)
            SaveLoadout();

        UpdateAllOptionsUI();
    }

    public bool SaveLoadout()
    {
        if (!HasValidSelection)
            return false;

        return TowerSectionLoadout.Save(selectedSections);
    }

    private void RemoveSelectedSection(int index)
    {
        for (int i = index; i < selectedSections.Length - 1; i++)
        {
            selectedSections[i] = selectedSections[i + 1];
        }

        selectedSections[selectedSections.Length - 1] = null;
    }

    private int FindSelectedIndex(TowerUpgradeID id)
    {
        for (int i = 0; i < selectedSections.Length; i++)
        {
            if (selectedSections[i] != null &&
                selectedSections[i].towerUpgradeID == id)
                return i;
        }

        return -1;
    }

    private int FindEmptyIndex()
    {
        for (int i = 0; i < selectedSections.Length; i++)
        {
            if (selectedSections[i] == null)
                return i;
        }

        return -1;
    }

    private bool ContainsSection(TowerUpgradeID id)
    {
        return FindSelectedIndex(id) >= 0;
    }

    private void UpdateAllOptionsUI()
    {
        if (options != null)
        {
            foreach (SectionOption option in options)
            {
                if (option == null)
                    continue;

                bool isUnlocked =
                    option.sectionData != null &&
                    option.sectionData.IsUnlocked;

                if (option.selectionButton != null)
                    option.selectionButton.interactable = isUnlocked;

                if (option.lockOverlay != null)
                    option.lockOverlay.SetActive(!isUnlocked);

                if (option.selectionHighlight != null)
                {
                    bool isSelected =
                        isUnlocked &&
                        ContainsSection(option.sectionData.towerUpgradeID);

                    option.selectionHighlight.SetActive(isSelected);
                }
            }
        }

        if (nextButton != null)
            nextButton.interactable = HasValidSelection;

        if (selectionCountText != null)
        {
            selectionCountText.text =
                $"{SelectedCount} / {TowerSectionLoadout.SlotCount}";
        }
    }

    private List<TowerSectionData> GetCatalog()
    {
        List<TowerSectionData> catalog = new List<TowerSectionData>();

        if (options == null)
            return catalog;

        foreach (SectionOption option in options)
        {
            if (option == null || option.sectionData == null)
                continue;

            if (!catalog.Exists(data =>
                data.towerUpgradeID == option.sectionData.towerUpgradeID))
            {
                catalog.Add(option.sectionData);
            }
        }

        return catalog;
    }
}