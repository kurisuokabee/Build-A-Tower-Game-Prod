using UnityEngine;
using UnityEngine.EventSystems;

public class RelocationTooltipTrigger : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    private bool isHovered;

    private void Update()
    {
        if (isHovered && TowerRelocationMode.Instance != null)
        {
            TowerRelocationMode.Instance.ShowRelocationTooltip();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;

        if (TowerRelocationMode.Instance != null)
            TowerRelocationMode.Instance.ShowRelocationTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;

        if (TowerRelocationMode.Instance != null)
            TowerRelocationMode.Instance.HideRelocationTooltip();
    }

    private void OnDisable()
    {
        isHovered = false;

        if (TowerRelocationMode.Instance != null)
            TowerRelocationMode.Instance.HideRelocationTooltip();
    }
}