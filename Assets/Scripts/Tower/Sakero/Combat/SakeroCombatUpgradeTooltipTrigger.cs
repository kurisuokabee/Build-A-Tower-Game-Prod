using UnityEngine;
using UnityEngine.EventSystems;

public class SakeroCombatUpgradeTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private bool isHovered;
    private SakeroCombatUpgrade cachedUpgrade;

    private void OnEnable()
    {
        SakeroCombatUpgrade.OnUpgradesChanged += HandleUpgradesChanged;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);
    }

    private void HandleUpgradesChanged()
    {
        if (isHovered)
            UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        if (cachedUpgrade == null)
            cachedUpgrade = FindAnyObjectByType<SakeroCombatUpgrade>();

        if (cachedUpgrade == null || TooltipManager.Instance == null)
            return;

        string description;

        if ((cachedUpgrade.UpgradeLevel + 1) % 5 == 0)
        {
            description =
                $"+{cachedUpgrade.FifthLevelMultiplier * 100f:F0}% Damage\n" +
                $"+{cachedUpgrade.FifthLevelMultiplier * 100f:F0}% Attack Speed";
        }
        else
        {
            description =
                $"+{cachedUpgrade.DamagePerUpgrade:F1} Damage\n" +
                $"+{cachedUpgrade.AttacksPerSecondPerUpgrade:F2} Attack Speed";
        }

        TooltipManager.Instance.ShowTooltip(
            "Upgrade Sakero Wand (Space)",
            description,
            this
        );
    }

    private void OnDisable()
    {
        SakeroCombatUpgrade.OnUpgradesChanged -= HandleUpgradesChanged;
        isHovered = false;

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);
    }
}