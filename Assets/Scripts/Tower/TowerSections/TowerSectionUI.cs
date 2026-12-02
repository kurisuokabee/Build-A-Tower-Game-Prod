
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
public class TowerSectionUI : MonoBehaviour
{
    [Header("Section")]
    [SerializeField] private TowerSection sectionPrefab;
    [SerializeField] private TowerBuilding tower;
    [SerializeField] private TowerUpgradeID upgradeID;

    [Header("Build UI")]
    [SerializeField] private Button sectionButton;
    [SerializeField] private TMP_Text blockCostText;

    [Header("Upgrade UI")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private TMP_Text resourceCostText;

    [Header("Stats UI")]
    [SerializeField] private TMP_Text statsLevelText;
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private TMP_Text attackSpeedText;

    public static bool IsHoldingSection { get; private set; }
    public static bool IgnoreRelocatorClick { get; private set; }

    private PlayerEconomy economy;
    private TowerSectionUpgrade upgradeManager;

    private void Start()
    {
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
        // Detect manager replacement.
        if (economy != PlayerEconomy.Instance)
            BindEconomy();

        if (upgradeManager != TowerSectionUpgrade.Instance)
            BindUpgradeManager();

        HandleKeyboardInput();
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
        if (sectionPrefab != null)
        {
            int cost = tower != null
                ? tower.GetCurrentBuildCost(sectionPrefab)
                : sectionPrefab.BlockCost;

            if (blockCostText != null)
                blockCostText.text = $"{cost} Mana";

            if (sectionButton != null)
            {
                bool belowBuildLimit =
                    tower != null &&
                    AbyssManager.Instance != null &&
                    tower.Sections.Count < AbyssManager.Instance.CurrentBuildLimit;

                sectionButton.interactable =
                    belowBuildLimit &&
                    economy != null &&
                    economy.Mana >= cost;
            }
        }

        TowerSection builtSection = FindBuiltSection();

        if (upgradeManager != null)
        {
            int expCost = upgradeManager.GetExpCost(upgradeID);

            if (resourceCostText != null)
                resourceCostText.text = $"{expCost} EXP";

            if (upgradeButton != null)
            {
                upgradeButton.interactable =
                    builtSection != null &&
                    upgradeManager.CanUpgrade(upgradeID);
            }
        }
        else
        {
            if (upgradeButton != null)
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

            if (section.Data.towerUpgradeID == upgradeID)
                return section;
        }

        return null;
    }

    private void UpdateStatsUI(TowerSection builtSection)
    {
        if (sectionPrefab == null || sectionPrefab.Data == null)
            return;

        int normalLevel = upgradeManager != null
            ? upgradeManager.GetLevel(upgradeID)
            : 0;

        int prestigeLevel = PrestigeManager.Instance != null
            ? PrestigeManager.Instance.GetStartingLevel(upgradeID)
            : 0;

        int totalLevel = normalLevel + prestigeLevel;

        float damage = sectionPrefab.Data.damage;
        float attackSpeed = sectionPrefab.Data.attacksPerSecond;

        if (builtSection != null)
        {
            damage = builtSection.EffectiveDamage;
            attackSpeed = builtSection.EffectiveAttacksPerSecond;
        }

        if (statsLevelText != null)
            statsLevelText.text = $"LVL: {totalLevel}";

        if (damageText != null)
            damageText.text = $"DMG: {damage:0.##}";

        if (attackSpeedText != null)
            attackSpeedText.text = $"ATK SPD: {attackSpeed:0.##}";
    }

    private void OnSectionButtonClicked()
    {
        if (sectionPrefab == null || tower == null || economy == null)
            return;

        if (!sectionPrefab.CanAfford)
        {
            Debug.Log("Not enough Blocks!");
            return;
        }

        TowerSection newSection = Instantiate(sectionPrefab);

        if (!tower.BuildTowerSection(newSection))
        {
            Destroy(newSection.gameObject);
            return;
        }

        newSection.PlayPlaceEffect();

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
            SoundFXManager.Instance.PlaySound("UpgradeStat", 0.5f, 0.2f);
            TextPopup.Instance?.ShowPopup(GetUpgradeMessage());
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

            case TowerUpgradeID.Cannon:
                return "+1 Level to Cannon!";

            case TowerUpgradeID.Flail:
                return "+1 Level to Flail!";

            default:
                return "TOWER SECTION UPGRADED!";
        }
    }
    public static void ClearRelocatorClick()
    {
        IgnoreRelocatorClick = false;
    }

    private void HandleKeyboardInput()
    {
        if (Keyboard.current == null)
            return;

        bool altPressed =
            Keyboard.current.leftAltKey.isPressed ||
            Keyboard.current.rightAltKey.isPressed;

        Key key = GetKeyForUpgradeID();

        if (key == Key.None)
            return;

        bool pressed = IsKeyPressed(key);

        if (!pressed)
            return;

        if (altPressed)
            OnUpgradeClicked();
        else
            OnSectionButtonClicked();
    }

    private Key GetKeyForUpgradeID()
    {
        switch (upgradeID)
        {
            case TowerUpgradeID.Arrow:
                return Key.Digit3;

            case TowerUpgradeID.Spear:
                return Key.Digit1;

            case TowerUpgradeID.Cannon:
                return Key.Digit4;

            case TowerUpgradeID.Flail:
                return Key.Digit2;

            default:
                return Key.None;
        }
    }

    private bool IsKeyPressed(Key key)
    {
        return key switch
        {
            Key.Digit1 => Keyboard.current.digit1Key.wasPressedThisFrame,
            Key.Digit2 => Keyboard.current.digit2Key.wasPressedThisFrame,
            Key.Digit3 => Keyboard.current.digit3Key.wasPressedThisFrame,
            Key.Digit4 => Keyboard.current.digit4Key.wasPressedThisFrame,
            _ => false
        };
    }
}
