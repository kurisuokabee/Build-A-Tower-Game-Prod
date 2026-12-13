using UnityEngine;
using UnityEngine.EventSystems;

public class RelocationTooltipTrigger : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    private bool isHovered;
    private TowerRelocationMode subscribedMode;

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        SubscribeModeChanged();

        if (TowerRelocationMode.Instance != null)
            TowerRelocationMode.Instance.ShowRelocationTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        UnsubscribeModeChanged();

        if (TowerRelocationMode.Instance != null)
            TowerRelocationMode.Instance.HideRelocationTooltip();
    }

    private void OnDisable()
    {
        isHovered = false;
        UnsubscribeModeChanged();

        if (TowerRelocationMode.Instance != null)
            TowerRelocationMode.Instance.HideRelocationTooltip();
    }

    private void SubscribeModeChanged()
    {
        if (subscribedMode == TowerRelocationMode.Instance)
            return;

        UnsubscribeModeChanged();

        subscribedMode = TowerRelocationMode.Instance;

        if (subscribedMode != null)
            subscribedMode.OnModeChanged += HandleModeChanged;
    }

    private void UnsubscribeModeChanged()
    {
        if (subscribedMode != null)
        {
            subscribedMode.OnModeChanged -= HandleModeChanged;
            subscribedMode = null;
        }
    }

    private void HandleModeChanged(bool enabled)
    {
        if (isHovered && TowerRelocationMode.Instance != null)
            TowerRelocationMode.Instance.ShowRelocationTooltip();
    }
}