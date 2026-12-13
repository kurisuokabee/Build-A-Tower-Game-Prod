
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TowerSectionTooltipTrigger : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    public enum TooltipType
    {
        Build,
        Upgrade
    }

    [Header("Tooltip Settings")]
    [SerializeField] private TooltipType tooltipType;
    [SerializeField] private TowerSectionData sectionData;

    private Key slotKey = Key.None;
    private bool isHovered;
    private TowerSectionUpgrade subscribedUpgradeManager;

    public void SetSectionData(TowerSectionData data, Key key)
    {
        sectionData = data;
        slotKey = key;

        if (isHovered)
            UpdateTooltip();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        SubscribeUpgradeEvents();
        UpdateTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        UnsubscribeUpgradeEvents();

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);
    }

    private void SubscribeUpgradeEvents()
    {
        if (tooltipType != TooltipType.Upgrade)
            return;

        if (subscribedUpgradeManager == TowerSectionUpgrade.Instance)
            return;

        UnsubscribeUpgradeEvents();

        subscribedUpgradeManager = TowerSectionUpgrade.Instance;

        if (subscribedUpgradeManager != null)
            subscribedUpgradeManager.OnUpgradesChanged += HandleUpgradesChanged;
    }

    private void UnsubscribeUpgradeEvents()
    {
        if (subscribedUpgradeManager != null)
        {
            subscribedUpgradeManager.OnUpgradesChanged -= HandleUpgradesChanged;
            subscribedUpgradeManager = null;
        }
    }

    private void HandleUpgradesChanged()
    {
        if (isHovered)
            UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        if (sectionData == null || TooltipManager.Instance == null)
            return;

        string keyName = GetKeyDisplayName(slotKey);
        string title;
        string description;

        if (tooltipType == TooltipType.Build)
        {
            title = $"Conjure {sectionData.sectionName} ({keyName})";
            description = sectionData.sectionDescription;
        }
        else
        {
            title = $"Upgrade {sectionData.sectionName} (Alt + {keyName})";

            int normalLevel = TowerSectionUpgrade.Instance != null
                ? TowerSectionUpgrade.Instance.GetLevel(sectionData.towerUpgradeID)
                : 0;

            int attunementLevel = AttunementManager.Instance != null
                ? AttunementManager.Instance.GetStartingLevel(sectionData.towerUpgradeID)
                : 0;

            int nextTotalLevel = normalLevel + attunementLevel + 1;

            if (nextTotalLevel % 5 == 0)
            {
                description =
                    $"+{sectionData.fifthLevelMultiplier * 100f:F0}% Damage\n" +
                    $"+{sectionData.fifthLevelMultiplier * 100f:F0}% Attack Speed";
            }
            else
            {
                description =
                    $"+{sectionData.damageIncreasePerLevel:F1} Damage\n" +
                    $"+{sectionData.attackSpeedIncreasePerLevel:F2} Attack Speed";
            }
        }

        TooltipManager.Instance.ShowTooltip(
            title,
            description,
            this
        );
    }

    private string GetKeyDisplayName(Key key)
    {
        string keyName = key.ToString();

        if (keyName.StartsWith("Digit"))
            return keyName.Replace("Digit", "");

        return keyName;
    }

    private void OnDisable()
    {
        isHovered = false;
        UnsubscribeUpgradeEvents();

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);
    }
}
