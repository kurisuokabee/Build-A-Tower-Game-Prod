
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class AttunementUI : MonoBehaviour
{
    [Serializable]
    public class SectionRow
    {
        [Header("Selected Section")]
        public TMP_Text sectionNameText;
        public Image sectionIcon;

        [HideInInspector]
        public TowerUpgradeID sectionId;

        [Header("Starting Level")]
        public TMP_Text levelText;
        public TMP_Text levelCostText;
        public Button levelPlusButton;
        public Button levelMinusButton;

        [Header("Starting Quantity")]
        public TMP_Text quantityText;
        public TMP_Text quantityCostText;
        public Button quantityPlusButton;
        public Button quantityMinusButton;
    }

    private class RowListeners
    {
        public SectionRow row;
        public UnityAction levelPlus;
        public UnityAction levelMinus;
        public UnityAction quantityPlus;
        public UnityAction quantityMinus;
    }

    [Header("Attunement Resources")]
    [SerializeField] private TMP_Text manaText;
    [SerializeField] private TMP_Text expText;

    [Header("Lock Overlay")]
    [SerializeField] private GameObject lockedPanel;

    [Header("Section Catalog")]
    [SerializeField] private List<TowerSectionData> sectionCatalog = new();

    [Header("Section Rows")]
    [SerializeField] private List<SectionRow> sectionRows = new();

    private readonly List<RowListeners> listeners = new();

    private void OnEnable()
    {
        RemoveButtonListeners();
        UpdateLockedState();

        if (AttunementManager.Instance != null)
            AttunementManager.Instance.OnAttunementChanged += RefreshUI;

        if (!BindSelectedSections())
            return;

        RegisterButtonListeners();
        RefreshUI();
    }

    private void UpdateLockedState()
    {
        if (lockedPanel != null)
            lockedPanel.SetActive(!BossUnlockManager.IsBossDefeated(1));
    }

    private void OnDisable()
    {
        if (AttunementManager.Instance != null)
            AttunementManager.Instance.OnAttunementChanged -= RefreshUI;

        RemoveButtonListeners();
    }

    private void OnDestroy()
    {
        RemoveButtonListeners();
    }

    private bool BindSelectedSections()
    {
        if (sectionRows.Count != TowerSectionLoadout.SlotCount)
        {
            Debug.LogError("AttunementUI requires exactly four section rows.");
            return false;
        }

        if (!TowerSectionLoadout.TryLoad(
            sectionCatalog,
            out TowerSectionData[] selectedSections))
        {
            Debug.LogError("Could not load the selected tower sections.");
            return false;
        }

        for (int i = 0; i < TowerSectionLoadout.SlotCount; i++)
        {
            SectionRow row = sectionRows[i];
            TowerSectionData data = selectedSections[i];

            if (row == null || data == null)
                continue;

            row.sectionId = data.towerUpgradeID;

            if (row.sectionNameText != null)
                row.sectionNameText.text = data.sectionName;

            if (row.sectionIcon != null)
                row.sectionIcon.sprite = data.icon;
        }

        return true;
    }

    private void RegisterButtonListeners()
    {
        foreach (SectionRow row in sectionRows)
        {
            if (row == null)
                continue;

            TowerUpgradeID id = row.sectionId;

            RowListeners rowListeners = new RowListeners
            {
                row = row,
                levelPlus = () => PurchaseLevel(id),
                levelMinus = () => RemoveLevel(id),
                quantityPlus = () => PurchaseQuantity(id),
                quantityMinus = () => RemoveQuantity(id)
            };

            if (row.levelPlusButton != null)
                row.levelPlusButton.onClick.AddListener(rowListeners.levelPlus);

            if (row.levelMinusButton != null)
                row.levelMinusButton.onClick.AddListener(rowListeners.levelMinus);

            if (row.quantityPlusButton != null)
                row.quantityPlusButton.onClick.AddListener(rowListeners.quantityPlus);

            if (row.quantityMinusButton != null)
                row.quantityMinusButton.onClick.AddListener(rowListeners.quantityMinus);

            listeners.Add(rowListeners);
        }
    }

    private void RemoveButtonListeners()
    {
        for (int i = 0; i < listeners.Count; i++)
        {
            RowListeners rowListeners = listeners[i];
            SectionRow row = rowListeners?.row;

            if (row == null)
                continue;

            if (row.levelPlusButton != null)
                row.levelPlusButton.onClick.RemoveListener(rowListeners.levelPlus);

            if (row.levelMinusButton != null)
                row.levelMinusButton.onClick.RemoveListener(rowListeners.levelMinus);

            if (row.quantityPlusButton != null)
                row.quantityPlusButton.onClick.RemoveListener(rowListeners.quantityPlus);

            if (row.quantityMinusButton != null)
                row.quantityMinusButton.onClick.RemoveListener(rowListeners.quantityMinus);
        }

        listeners.Clear();
    }

    private void RefreshUI()
    {
        bool isUnlocked = BossUnlockManager.IsBossDefeated(1);

        if (lockedPanel != null)
            lockedPanel.SetActive(!isUnlocked);

        AttunementManager manager = AttunementManager.Instance;

        if (manager == null)
            return;

        if (manaText != null)
            manaText.text = manager.Mana.ToString();

        if (expText != null)
            expText.text = manager.Exp.ToString();

        foreach (SectionRow row in sectionRows)
        {
            if (row == null)
                continue;

            int level = manager.GetStartingLevel(row.sectionId);
            int quantity = manager.GetStartingQuantity(row.sectionId);

            int levelCost = manager.GetNextLevelCost(row.sectionId);
            int quantityCost = manager.GetNextQuantityCost(row.sectionId);

            if (row.levelText != null)
                row.levelText.text = "Level\n" + level;

            if (row.quantityText != null)
                row.quantityText.text = "Quantity\n" + quantity;

            if (row.levelCostText != null)
                row.levelCostText.text = levelCost >= 0
                    ? levelCost + " EXP"
                    : "Unavailable";

            if (row.quantityCostText != null)
                row.quantityCostText.text = quantityCost >= 0
                    ? quantityCost + " Mana"
                    : "Unavailable";

            if (row.levelPlusButton != null)
                row.levelPlusButton.interactable =
                    isUnlocked && levelCost >= 0 && manager.Exp >= levelCost;

            if (row.levelMinusButton != null)
                row.levelMinusButton.interactable = isUnlocked && level > 0;

            if (row.quantityPlusButton != null)
                row.quantityPlusButton.interactable =
                    isUnlocked && quantityCost >= 0 && manager.Mana >= quantityCost;

            if (row.quantityMinusButton != null)
                row.quantityMinusButton.interactable = isUnlocked && quantity > 0;
        }
    }

    private void PurchaseLevel(TowerUpgradeID id)
    {
        AttunementManager.Instance?.PurchaseStartingLevel(id);
    }

    private void RemoveLevel(TowerUpgradeID id)
    {
        AttunementManager.Instance?.RemoveStartingLevel(id);
    }

    private void PurchaseQuantity(TowerUpgradeID id)
    {
        AttunementManager.Instance?.PurchaseStartingQuantity(id);
    }

    private void RemoveQuantity(TowerUpgradeID id)
    {
        AttunementManager.Instance?.RemoveStartingQuantity(id);
    }
}
