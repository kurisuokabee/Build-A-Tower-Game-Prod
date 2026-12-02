
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class PrestigeUI : MonoBehaviour
{
    [Serializable]
    public class SectionRow
    {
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
        public UnityAction levelPlus;
        public UnityAction levelMinus;
        public UnityAction quantityPlus;
        public UnityAction quantityMinus;
    }

    [Header("Prestige Resources")]
    [SerializeField] private TMP_Text manaText;
    [SerializeField] private TMP_Text expText;

    [Header("Section Rows")]
    [SerializeField] private List<SectionRow> sectionRows = new();

    private readonly List<RowListeners> listeners = new();

    private void Awake()
    {
        RegisterButtonListeners();
    }

    private void Start()
    {
       RefreshUI(); 
    }
    
    private void OnEnable()
    {
        if (PrestigeManager.Instance != null)
            PrestigeManager.Instance.OnPrestigeChanged += RefreshUI;

        RefreshUI();
    }

    private void OnDisable()
    {
        if (PrestigeManager.Instance != null)
            PrestigeManager.Instance.OnPrestigeChanged -= RefreshUI;
    }

    private void OnDestroy()
    {
        RemoveButtonListeners();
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
        for (int i = 0; i < sectionRows.Count && i < listeners.Count; i++)
        {
            SectionRow row = sectionRows[i];
            RowListeners rowListeners = listeners[i];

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
    }

    private void RefreshUI()
    {
        PrestigeManager manager = PrestigeManager.Instance;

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
                    levelCost >= 0 && manager.Exp >= levelCost;

            if (row.levelMinusButton != null)
                row.levelMinusButton.interactable = level > 0;

            if (row.quantityPlusButton != null)
                row.quantityPlusButton.interactable =
                    quantityCost >= 0 && manager.Mana >= quantityCost;

            if (row.quantityMinusButton != null)
                row.quantityMinusButton.interactable = quantity > 0;
        }
    }

    private void PurchaseLevel(TowerUpgradeID id)
    {
        PrestigeManager.Instance?.PurchaseStartingLevel(id);
    }

    private void RemoveLevel(TowerUpgradeID id)
    {
        PrestigeManager.Instance?.RemoveStartingLevel(id);
    }

    private void PurchaseQuantity(TowerUpgradeID id)
    {
        PrestigeManager.Instance?.PurchaseStartingQuantity(id);
    }

    private void RemoveQuantity(TowerUpgradeID id)
    {
        PrestigeManager.Instance?.RemoveStartingQuantity(id);
    }
}
