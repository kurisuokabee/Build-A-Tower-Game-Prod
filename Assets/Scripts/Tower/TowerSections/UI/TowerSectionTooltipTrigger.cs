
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

    public void SetSectionData(TowerSectionData data, Key key)
    {
        sectionData = data;
        slotKey = key;

        if (isHovered)
            UpdateTooltip();
    }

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

            description =
                $"+{sectionData.damageIncreasePerLevel:F1} Damage\n" +
                $"+{sectionData.attackSpeedIncreasePerLevel:F2} Attack Speed";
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

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);
    }
}
