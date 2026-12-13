using UnityEngine;

public class CustomCursor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform cursorRect;
    [SerializeField] private Canvas canvas;

    [Header("Rotation")]
    [SerializeField] private float rotationAngle = 20f;
    [SerializeField] private float rotationSpeed = 15f;

    [Header("Click Scale")]
    [SerializeField] private float clickScale = 0.9f;
    [SerializeField] private float scaleSpeed = 15f;

    private Quaternion originalRotation;
    private Quaternion clickRotation;
    private Vector3 originalScale;
    private Vector3 clickTargetScale;
    private RectTransform canvasRect;
    private Vector3 lastMousePosition = new Vector3(float.NaN, float.NaN, float.NaN);

    private void Start()
    {
        Cursor.visible = false;

        originalRotation = cursorRect.localRotation;
        clickRotation = originalRotation * Quaternion.Euler(0f, 0f, rotationAngle);
        originalScale = cursorRect.localScale;
        clickTargetScale = originalScale * clickScale;

        if (canvas != null)
            canvasRect = canvas.GetComponent<RectTransform>();

        // Wrap cursor inside a static sub-Canvas so cursor movement never
        // marks the parent UI Canvas dirty.
        if (cursorRect != null && cursorRect.parent != null)
        {
            Transform originalParent = cursorRect.parent;

            if (originalParent.GetComponent<Canvas>() == null ||
                originalParent == canvas?.transform)
            {
                int siblingIndex = cursorRect.GetSiblingIndex();

                GameObject host = new GameObject(
                    "CursorSubCanvas",
                    typeof(RectTransform),
                    typeof(Canvas)
                );

                RectTransform hostRect = host.GetComponent<RectTransform>();
                hostRect.SetParent(originalParent, false);
                hostRect.SetSiblingIndex(siblingIndex);
                hostRect.anchorMin = Vector2.zero;
                hostRect.anchorMax = Vector2.one;
                hostRect.offsetMin = Vector2.zero;
                hostRect.offsetMax = Vector2.zero;
                hostRect.localScale = Vector3.one;

                cursorRect.SetParent(hostRect, true);
            }
        }
    }

    private void Update()
    {
        if (canvasRect == null && canvas != null)
            canvasRect = canvas.GetComponent<RectTransform>();

        Vector3 mousePos = Input.mousePosition;

        if (canvasRect != null && mousePos != lastMousePosition)
        {
            lastMousePosition = mousePos;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                mousePos,
                canvas.worldCamera,
                out Vector2 localPoint))
            {
                cursorRect.localPosition = localPoint;
            }
        }

        bool clicking = Input.GetMouseButton(0);

        Quaternion targetRotation = clicking ? clickRotation : originalRotation;
        Vector3 targetScale = clicking ? clickTargetScale : originalScale;

        if (Quaternion.Angle(cursorRect.localRotation, targetRotation) > 0.05f)
        {
            cursorRect.localRotation = Quaternion.Lerp(
                cursorRect.localRotation,
                targetRotation,
                rotationSpeed * Time.unscaledDeltaTime
            );
        }
        else if (cursorRect.localRotation != targetRotation)
        {
            cursorRect.localRotation = targetRotation;
        }

        if ((cursorRect.localScale - targetScale).sqrMagnitude > 0.000001f)
        {
            cursorRect.localScale = Vector3.Lerp(
                cursorRect.localScale,
                targetScale,
                scaleSpeed * Time.unscaledDeltaTime
            );
        }
        else if (cursorRect.localScale != targetScale)
        {
            cursorRect.localScale = targetScale;
        }
    }

    private void OnDestroy()
    {
        Cursor.visible = true;
    }
}