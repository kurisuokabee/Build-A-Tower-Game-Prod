using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TooltipManager : MonoBehaviour
{
    public static TooltipManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private GameObject tooltipPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private RectTransform tooltipRect;
    [SerializeField] private LayoutElement layoutElement;
    [SerializeField] private Canvas canvas;

    [Header("Settings")]
    [SerializeField] private float maxWidth = 300f;
    [SerializeField] private Vector2 offset = new Vector2(15f, -15f);
    [SerializeField, Min(0f)] private float showDelay = 0.08f;

    private Vector3 originalPosition;
    private object currentTooltipOwner;
    private RectTransform canvasRect;
    private CanvasGroup tooltipCanvasGroup;
    private string lastTitle;
    private string lastDescription;
    private Vector3 lastMousePosition = new Vector3(float.NaN, float.NaN, float.NaN);
    private bool positionDirty = true;
    private bool layoutDirty;
    private bool isVisible;

    private bool hasPendingTooltip;
    private float pendingShowTime;
    private string pendingTitle;
    private string pendingDescription;
    private object pendingOwner;
    private bool pendingIsUpgradeTooltip;

    public bool IsUpgradeTooltipActive { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (canvas != null)
            canvasRect = canvas.GetComponent<RectTransform>();

        if (tooltipPanel != null)
        {
            if (!tooltipPanel.activeSelf)
                tooltipPanel.SetActive(true);

            IsolateInStaticSubCanvas(tooltipPanel.transform);

            tooltipCanvasGroup = tooltipPanel.GetComponent<CanvasGroup>();

            if (tooltipCanvasGroup == null)
                tooltipCanvasGroup = tooltipPanel.AddComponent<CanvasGroup>();

            tooltipCanvasGroup.blocksRaycasts = false;
            tooltipCanvasGroup.interactable = false;
        }

        originalPosition = tooltipRect.localPosition;
        HideTooltipImmediately();
    }

    private void IsolateInStaticSubCanvas(Transform target)
    {
        if (target == null || target.parent == null)
            return;

        if (target.parent.GetComponent<Canvas>() != null &&
            target.parent != canvas?.transform)
            return;

        Transform originalParent = target.parent;
        int siblingIndex = target.GetSiblingIndex();

        GameObject host = new GameObject("TooltipSubCanvas", typeof(RectTransform), typeof(Canvas));
        RectTransform hostRect = host.GetComponent<RectTransform>();
        hostRect.SetParent(originalParent, false);
        hostRect.SetSiblingIndex(siblingIndex);
        hostRect.anchorMin = Vector2.zero;
        hostRect.anchorMax = Vector2.one;
        hostRect.offsetMin = Vector2.zero;
        hostRect.offsetMax = Vector2.zero;
        hostRect.localScale = Vector3.one;

        target.SetParent(hostRect, true);
    }

    private void LateUpdate()
    {
        if (tooltipPanel == null)
            return;

        if (hasPendingTooltip && Time.unscaledTime >= pendingShowTime)
        {
            hasPendingTooltip = false;
            ApplyTooltipNow(
                pendingTitle,
                pendingDescription,
                pendingOwner,
                pendingIsUpgradeTooltip
            );
        }

        if (!isVisible)
            return;

        if (layoutDirty)
        {
            layoutDirty = false;
            LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipRect);
            positionDirty = true;
        }

        if (canvasRect == null && canvas != null)
            canvasRect = canvas.GetComponent<RectTransform>();

        if (canvasRect == null)
            return;

        Vector3 mousePos = Input.mousePosition;

        if (!positionDirty && mousePos == lastMousePosition)
            return;

        lastMousePosition = mousePos;
        positionDirty = false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            mousePos,
            canvas.worldCamera,
            out Vector2 localPoint))
            return;

        float width = tooltipRect.rect.width;
        float height = tooltipRect.rect.height;

        Rect bounds = canvasRect.rect;

        Vector2 position = localPoint + new Vector2(
            offset.x,
            height * 0.5f + Mathf.Abs(offset.y)
        );

        float minX = bounds.xMin + width * tooltipRect.pivot.x;
        float maxX = bounds.xMax - width * (1f - tooltipRect.pivot.x);

        float minY = bounds.yMin + height * tooltipRect.pivot.y;
        float maxY = bounds.yMax - height * (1f - tooltipRect.pivot.y);

        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);

        tooltipRect.localPosition = position;
    }

    public void ShowTooltip(string title, string description, object owner)
    {
        ShowTooltipInternal(title, description, owner, false);
    }

    public void ShowUpgradeTooltip(string title, string description, object owner)
    {
        ShowTooltipInternal(title, description, owner, true);
    }

    private void ShowTooltipInternal(
        string title,
        string description,
        object owner,
        bool isUpgradeTooltip)
    {
        if (tooltipPanel == null)
            return;

        // If updating the already-visible tooltip for the same owner, apply immediately.
        if (isVisible && currentTooltipOwner == owner)
        {
            hasPendingTooltip = false;
            ApplyTooltipNow(title, description, owner, isUpgradeTooltip);
            return;
        }

        if (showDelay <= 0f)
        {
            hasPendingTooltip = false;
            ApplyTooltipNow(title, description, owner, isUpgradeTooltip);
            return;
        }

        pendingTitle = title;
        pendingDescription = description;
        pendingOwner = owner;
        pendingIsUpgradeTooltip = isUpgradeTooltip;
        pendingShowTime = Time.unscaledTime + showDelay;
        hasPendingTooltip = true;
    }

    private void ApplyTooltipNow(
        string title,
        string description,
        object owner,
        bool isUpgradeTooltip)
    {
        currentTooltipOwner = owner;
        IsUpgradeTooltipActive = isUpgradeTooltip;

        bool wasVisible = isVisible;
        bool textChanged = title != lastTitle || description != lastDescription;

        if (textChanged)
        {
            lastTitle = title;
            lastDescription = description;

            titleText.text = title;
            descriptionText.text = description;

            layoutElement.preferredWidth = maxWidth;

            layoutDirty = true;
            positionDirty = true;
        }

        if (!wasVisible)
        {
            isVisible = true;
            positionDirty = true;

            if (tooltipCanvasGroup != null)
                tooltipCanvasGroup.alpha = 1f;
            else
                tooltipPanel.SetActive(true);
        }
    }

    public void HideTooltip(object owner)
    {
        if (hasPendingTooltip && pendingOwner == owner)
        {
            hasPendingTooltip = false;
            pendingOwner = null;
        }

        if (currentTooltipOwner != owner)
            return;

        currentTooltipOwner = null;
        IsUpgradeTooltipActive = false;

        HideTooltipImmediately();
    }

    public void HideTooltipImmediately()
    {
        currentTooltipOwner = null;
        IsUpgradeTooltipActive = false;
        hasPendingTooltip = false;
        pendingOwner = null;
        isVisible = false;

        if (tooltipPanel != null)
        {
            if (tooltipCanvasGroup != null)
                tooltipCanvasGroup.alpha = 0f;
            else
                tooltipPanel.SetActive(false);

            tooltipRect.localPosition = originalPosition;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}