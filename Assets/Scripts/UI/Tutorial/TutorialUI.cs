using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialUI : MonoBehaviour
{
    [Header("Tooltip Panel References")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private RectTransform tutorialRect;
    [SerializeField] private LayoutElement layoutElement;
    [SerializeField] private Canvas canvas;

    [Header("Positioning Above Sakero")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 2f, 0f);
    [SerializeField] private float maxWidth = 350f;
    [SerializeField] private Vector2 screenPadding = new Vector2(20f, 20f);

    private RectTransform canvasRect;
    private CanvasGroup canvasGroup;
    private Camera mainCamera;
    private Transform sakeroTransform;

    private bool isVisible;
    private bool layoutDirty;

    private void Awake()
    {
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        if (canvas != null)
            canvasRect = canvas.GetComponent<RectTransform>();

        if (tutorialPanel != null)
        {
            if (tutorialRect == null)
                tutorialRect = tutorialPanel.GetComponent<RectTransform>();

            if (layoutElement == null)
                layoutElement = tutorialPanel.GetComponent<LayoutElement>();

            canvasGroup = tutorialPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = tutorialPanel.AddComponent<CanvasGroup>();

            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        mainCamera = Camera.main;
        Hide();
    }

    public void ShowStep(string title, string description)
    {
        if (tutorialPanel == null)
            return;

        if (titleText != null)
            titleText.text = title;

        if (descriptionText != null)
            descriptionText.text = description;

        if (layoutElement != null)
            layoutElement.preferredWidth = maxWidth;

        isVisible = true;
        layoutDirty = true;

        if (!tutorialPanel.activeSelf)
            tutorialPanel.SetActive(true);

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
    }

    public void Hide()
    {
        isVisible = false;
        layoutDirty = false;

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!isVisible || tutorialPanel == null || tutorialRect == null)
            return;

        if (layoutDirty)
        {
            layoutDirty = false;
            LayoutRebuilder.ForceRebuildLayoutImmediate(tutorialRect);
        }

        UpdatePositionAboveSakero();
    }

    private void UpdatePositionAboveSakero()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (canvasRect == null && canvas != null)
            canvasRect = canvas.GetComponent<RectTransform>();

        if (mainCamera == null || canvasRect == null)
            return;

        Transform anchor = GetSakeroTransform();

        if (anchor == null)
            return;

        Vector3 worldPos = anchor.position + worldOffset;
        Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);

        if (screenPos.z < 0f)
            return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : (canvas.worldCamera != null ? canvas.worldCamera : mainCamera);

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPos,
            uiCamera,
            out Vector2 localPoint))
        {
            return;
        }

        float width = tutorialRect.rect.width;
        float height = tutorialRect.rect.height;
        Rect bounds = canvasRect.rect;

        Vector2 position = new Vector2(
            localPoint.x,
            localPoint.y + height * 0.5f
        );

        float minX = bounds.xMin + screenPadding.x + width * tutorialRect.pivot.x;
        float maxX = bounds.xMax - screenPadding.x - width * (1f - tutorialRect.pivot.x);
        float minY = bounds.yMin + screenPadding.y + height * tutorialRect.pivot.y;
        float maxY = bounds.yMax - screenPadding.y - height * (1f - tutorialRect.pivot.y);

        if (minX <= maxX)
            position.x = Mathf.Clamp(position.x, minX, maxX);

        if (minY <= maxY)
            position.y = Mathf.Clamp(position.y, minY, maxY);

        tutorialRect.localPosition = position;
    }

    private Transform GetSakeroTransform()
    {
        if (sakeroTransform != null && sakeroTransform.gameObject.activeInHierarchy)
            return sakeroTransform;

        SakeroWand wand = FindAnyObjectByType<SakeroWand>();
        if (wand != null)
        {
            sakeroTransform = wand.transform;
            return sakeroTransform;
        }

        if (TowerBuilding.Instance != null)
        {
            if (TowerBuilding.Instance.StartingBase != null)
                return TowerBuilding.Instance.StartingBase.transform;

            return TowerBuilding.Instance.transform;
        }

        return null;
    }
}
