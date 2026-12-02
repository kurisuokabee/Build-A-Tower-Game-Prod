
using UnityEngine;

public class SakeroPlatformTooltip : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Collider2D sakeroCollider;
    [SerializeField] private Camera mainCamera;

    [Header("Tooltip Settings")]
    [SerializeField] private float showDelay = 0.5f;

    [Header("Tooltip Messages")]
    [TextArea(2, 5)] [SerializeField] private string defaultMessage;
    [TextArea(2, 5)] [SerializeField] private string iceMessage;
    [TextArea(2, 5)] [SerializeField] private string electricMessage;
    [TextArea(2, 5)] [SerializeField] private string meteorMessage;
    [TextArea(2, 5)] [SerializeField] private string vortexMessage;

    private SakeroWand sakeroWand;
    private float hoverTimer;
    private bool isHovered;
    private bool tooltipShown;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    public void Initialize(SakeroWand wand)
    {
        sakeroWand = wand;
    }

    private void Update()
    {
        if (sakeroWand == null ||
            sakeroCollider == null ||
            mainCamera == null)
            return;

        Vector2 mousePosition =
            mainCamera.ScreenToWorldPoint(Input.mousePosition);

        bool hovering = sakeroCollider.OverlapPoint(mousePosition);

        if (hovering)
        {
            if (!isHovered)
            {
                isHovered = true;
                hoverTimer = 0f;
            }

            if (!tooltipShown)
            {
                hoverTimer += Time.deltaTime;

                if (hoverTimer >= showDelay)
                {
                    tooltipShown = true;

                    if (TooltipManager.Instance != null)
                    {
                        TooltipManager.Instance.ShowTooltip(
                            "Sakero Platform",
                            GetWandMessage(),
                            this
                        );
                    }
                }
            }
        }
        else
        {
            ResetTooltip();
        }
    }

    private string GetWandMessage()
    {
        if (sakeroWand is IceWand)
            return iceMessage;

        if (sakeroWand is ElectricWand)
            return electricMessage;

        if (sakeroWand is MeteorWand)
            return meteorMessage;

        if (sakeroWand is VortexWand)
            return vortexMessage;

        return defaultMessage;
    }

    private void ResetTooltip()
    {
        isHovered = false;
        tooltipShown = false;
        hoverTimer = 0f;

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);
    }

    private void OnDisable()
    {
        ResetTooltip();
    }
}
