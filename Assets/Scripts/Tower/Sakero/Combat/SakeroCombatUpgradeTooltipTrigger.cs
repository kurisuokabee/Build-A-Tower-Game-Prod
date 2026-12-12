using UnityEngine;
using UnityEngine.EventSystems;

public class SakeroCombatUpgradeTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private bool isHovered;

    private void Update()
    {
        if (isHovered)
            UpdateTooltip();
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

    private void UpdateTooltip()
    {
        SakeroCombatUpgrade upgrade = FindAnyObjectByType<SakeroCombatUpgrade>();

        if (upgrade == null || TooltipManager.Instance == null)
            return;

        string description;

        if ((upgrade.UpgradeLevel + 1) % 5 == 0)
        {
            description =
                $"+{upgrade.FifthLevelMultiplier * 100f:F0}% Damage\n" +
                $"+{upgrade.FifthLevelMultiplier * 100f:F0}% Attack Speed";
        }
        else
        {
            description =
                $"+{upgrade.DamagePerUpgrade:F1} Damage\n" +
                $"+{upgrade.AttacksPerSecondPerUpgrade:F2} Attacks Speed";
        }

        TooltipManager.Instance.ShowTooltip(
            "Upgrade Sakero Wand (Space)",
            description,
            this
        );
    }

    private void OnDisable()
    {
        isHovered = false;

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);
    }
}