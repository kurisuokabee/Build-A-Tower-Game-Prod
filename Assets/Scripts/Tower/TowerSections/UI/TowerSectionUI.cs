using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class TowerSectionUI : MonoBehaviour
{
    [Header("Selected Section Slot")]
    [SerializeField, Range(0, 3)] private int slotIndex;

    [Header("Tower")]
    [SerializeField] private TowerBuilding tower;

    [Header("Section Display")]
    [SerializeField] private TMP_Text sectionNameText;
    [SerializeField] private Image sectionIcon;

    [Header("Stats Panel")]
    [SerializeField] private TMP_Text statsSectionNameText;
    [SerializeField] private TMP_Text statsLevelText;
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private TMP_Text attackSpeedText;

    [Header("Build UI")]
    [SerializeField] private Button sectionButton;
    [SerializeField] private TMP_Text blockCostText;
    [SerializeField] private TowerSectionTooltipTrigger buildTooltip;

    [Header("Upgrade UI")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private TMP_Text resourceCostText;
    [SerializeField] private TowerSectionTooltipTrigger upgradeTooltip;

    private TowerSectionData sectionData;
    private TowerUpgradeID upgradeID;

    public static bool IsHoldingSection { get; private set; }
    public static bool IgnoreRelocatorClick { get; private set; }

    private PlayerEconomy economy;
    private TowerSectionUpgrade upgradeManager;

    private bool IsCopySection => upgradeID == TowerUpgradeID.Copy;

    private void Start()
    {
        if (tower == null)
            tower = TowerBuilding.Instance;

        BindSelectedSection();

        if (sectionData == null)
            return;

        if (sectionButton != null)
            sectionButton.onClick.AddListener(OnSectionButtonClicked);

        if (upgradeButton != null)
            upgradeButton.onClick.AddListener(OnUpgradeClicked);

        if (tower != null)
            tower.OnTowerSectionsChanged += UpdateUI;

        BindEconomy();
        BindUpgradeManager();

        UpdateUI();
    }

    private void OnDestroy()
    {
        if (sectionButton != null)
            sectionButton.onClick.RemoveListener(OnSectionButtonClicked);

        if (upgradeButton != null)
            upgradeButton.onClick.RemoveListener(OnUpgradeClicked);

        if (economy != null)
            economy.OnResourcesChanged -= UpdateUI;

        if (upgradeManager != null)
            upgradeManager.OnUpgradesChanged -= UpdateUI;

        if (tower != null)
            tower.OnTowerSectionsChanged -= UpdateUI;
    }

    private void Update()
    {
        if (economy != PlayerEconomy.Instance)
            BindEconomy();

        if (upgradeManager != TowerSectionUpgrade.Instance)
            BindUpgradeManager();
    }

    public static Key GetSlotKey(int slotIndex)
    {
        switch (slotIndex)
        {
            case 0:
                return Key.Digit1;

            case 1:
                return Key.Digit2;

            case 2:
                return Key.Digit3;

            case 3:
                return Key.Digit4;

            default:
                return Key.None;
        }
    }

    private void BindSelectedSection()
    {
        if (tower == null)
        {
            Debug.LogError("TowerBuilding reference is missing!");
            return;
        }

        sectionData = tower.GetSelectedSectionData(slotIndex);

        if (sectionData == null)
        {
            Debug.LogError(
                $"No selected tower section found for slot {slotIndex + 1}."
            );

            return;
        }

        upgradeID = sectionData.towerUpgradeID;

        Key slotKey = GetSlotKey(slotIndex);

        if (sectionNameText != null)
            sectionNameText.text = $"{sectionData.sectionName}\nSection";

        if (sectionIcon != null)
            sectionIcon.sprite = sectionData.icon;

        if (statsSectionNameText != null)
            statsSectionNameText.text = sectionData.sectionName;

        if (buildTooltip != null)
            buildTooltip.SetSectionData(sectionData, slotKey);

        if (upgradeTooltip != null)
            upgradeTooltip.SetSectionData(sectionData, slotKey);
    }

    private void BindEconomy()
    {
        if (economy != null)
            economy.OnResourcesChanged -= UpdateUI;

        economy = PlayerEconomy.Instance;

        if (economy != null)
            economy.OnResourcesChanged += UpdateUI;

        UpdateUI();
    }

    private void BindUpgradeManager()
    {
        if (upgradeManager != null)
            upgradeManager.OnUpgradesChanged -= UpdateUI;

        upgradeManager = TowerSectionUpgrade.Instance;

        if (upgradeManager != null)
            upgradeManager.OnUpgradesChanged += UpdateUI;

        UpdateUI();
    }

    public void UpdateUI()
    {
        if (sectionData == null)
        {
            if (sectionButton != null)
                sectionButton.interactable = false;

            if (upgradeButton != null)
                upgradeButton.interactable = false;

            return;
        }

        int cost = tower != null
            ? tower.GetCurrentBuildCost(sectionData)
            : sectionData.cost;

        if (blockCostText != null)
            blockCostText.text = $"{cost} Mana";

        if (sectionButton != null)
        {
            bool belowBuildLimit =
                tower != null &&
                AbyssManager.Instance != null &&
                tower.Sections.Count <
                AbyssManager.Instance.CurrentBuildLimit;

            sectionButton.interactable =
                belowBuildLimit &&
                economy != null &&
                economy.Mana >= cost;
        }

        TowerSection builtSection = FindBuiltSection();

        if (upgradeManager != null)
        {
            int expCost = upgradeManager.GetExpCost(upgradeID);

            if (resourceCostText != null)
                resourceCostText.text = expCost >= 0 ? $"{expCost} EXP" : "--";

            if (upgradeButton != null)
            {
                upgradeButton.interactable =
                    builtSection != null &&
                    upgradeManager.CanUpgrade(upgradeID);
            }
        }
        else if (upgradeButton != null)
        {
            upgradeButton.interactable = false;
        }

        UpdateStatsUI(builtSection);
    }

    private TowerSection FindBuiltSection()
    {
        if (tower == null)
            return null;

        foreach (TowerSection section in tower.Sections)
        {
            if (section == null || section.Data == null)
                continue;

            if (section.UpgradeSourceID == upgradeID)
                return section;
        }

        return null;
    }

    private void UpdateStatsUI(TowerSection builtSection)
    {
        if (sectionData == null)
            return;

        int normalLevel = upgradeManager != null
            ? upgradeManager.GetLevel(upgradeID)
            : 0;

        int attunementLevel = AttunementManager.Instance != null
            ? AttunementManager.Instance.GetStartingLevel(upgradeID)
            : 0;

        int totalLevel = normalLevel + attunementLevel;

        if (statsLevelText != null)
            statsLevelText.text = $"LVL: {totalLevel}";

        if (IsCopySection)
        {
            if (damageText != null)
                damageText.text = "DMG: Random";

            if (attackSpeedText != null)
                attackSpeedText.text = "ATK SPD: Random";

            return;
        }

        float damage = sectionData.damage;
        float attackSpeed = sectionData.attacksPerSecond;

        if (builtSection != null)
        {
            damage = builtSection.EffectiveDamage;
            attackSpeed = builtSection.EffectiveAttacksPerSecond;
        }

        if (damageText != null)
            damageText.text = $"DMG: {damage:0.##}";

        if (attackSpeedText != null)
            attackSpeedText.text = $"ATK SPD: {attackSpeed:0.##}";
    }

    private void OnSectionButtonClicked()
    {
        if (sectionData == null ||
            tower == null ||
            economy == null)
            return;

        int cost = tower.GetCurrentBuildCost(sectionData);

        if (economy.Mana < cost)
        {
            Debug.Log("Not enough Mana!");
            return;
        }

        TowerSectionData dataToBuild =
            tower.ResolveSectionDataForBuild(sectionData);

        if (dataToBuild == null)
            return;

        TowerSection newSection =
            Instantiate(tower.SectionPrefab);

        if (newSection == null)
            return;

        newSection.InitializeData(dataToBuild);

        if (IsCopySection)
            newSection.MarkAsCreatedByCopy(true);

        if (!tower.BuildTowerSection(newSection, cost))
        {
            Destroy(newSection.gameObject);
            return;
        }

        newSection.PlayPlaceEffect();

        if (IsCopySection)
        {
            TextPopup.Instance?.ShowPopup(
                $"Copied {dataToBuild.sectionName}!"
            );
        }

        UpdateUI();
    }

    private void OnUpgradeClicked()
    {
        if (upgradeManager == null || FindBuiltSection() == null)
            return;

        int previousLevel = upgradeManager.GetLevel(upgradeID);

        upgradeManager.Upgrade(upgradeID);

        int newLevel = upgradeManager.GetLevel(upgradeID);

        if (newLevel > previousLevel)
        {
            SoundFXManager.Instance?.PlaySound(
                "UpgradeStat", 0.5f, 0.2f, 50
            );

            int attunementLevel = AttunementManager.Instance != null
                ? AttunementManager.Instance.GetStartingLevel(upgradeID)
                : 0;

            int totalLevel = newLevel + attunementLevel;
            string message = totalLevel % 5 == 0
                ? $"{GetUpgradeMessage()} (Bonus Upgrade!)"
                : GetUpgradeMessage();

            TextPopup.Instance?.ShowPopup(message);
        }

        UpdateUI();
    }

    private string GetUpgradeMessage()
    {
        switch (upgradeID)
        {
            case TowerUpgradeID.Arrow:
                return "+1 Level to Arrow!";

            case TowerUpgradeID.Spear:
                return "+1 Level to Spear!";

            case TowerUpgradeID.Trident:
                return "+1 Level to Trident!";

            case TowerUpgradeID.Cannon:
                return "+1 Level to Cannon!";

            case TowerUpgradeID.Flail:
                return "+1 Level to Flail!";

            case TowerUpgradeID.Knight:
                return "+1 Level to Knight!";

            case TowerUpgradeID.Whirlwind:
                return "+1 Level to Whirlwind!";

            case TowerUpgradeID.Copy:
                return "+1 Level to Copied Sections!";

            default:
                return "TOWER SECTION UPGRADED!";
        }
    }

    public static void ClearRelocatorClick()
    {
        IgnoreRelocatorClick = false;
    }

    public void HandleKeyboardInput()
    {
        if (Keyboard.current == null || sectionData == null)
            return;

        Key key = GetSlotKey(slotIndex);

        if (key == Key.None)
            return;

        if (!Keyboard.current[key].wasPressedThisFrame)
            return;

        bool altPressed =
            Keyboard.current.leftAltKey.isPressed ||
            Keyboard.current.rightAltKey.isPressed;

        if (altPressed)
            OnUpgradeClicked();
        else
            OnSectionButtonClicked();
    }
}