using UnityEngine;

public class TowerSectionHover : MonoBehaviour
{
    [Header("Hover Settings")]
    [SerializeField] private float hoverScaleMultiplier = 1.1f;
    [SerializeField] private float hoverSpeed = 10f;

    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Collider2D sectionCollider;

    private static int cachedMouseFrame = -1;
    private static Vector2 cachedMouseWorldPosition;

    private Vector3 originalScale;
    private Vector3 targetScale;
    private bool isHovered;
    private bool isScaling;

    private void Awake()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (sectionCollider == null)
            sectionCollider = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (mainCamera == null || sectionCollider == null)
            return;

        if (cachedMouseFrame != Time.frameCount)
        {
            cachedMouseFrame = Time.frameCount;
            cachedMouseWorldPosition =
                mainCamera.ScreenToWorldPoint(Input.mousePosition);
        }

        bool currentlyHovered =
            sectionCollider.OverlapPoint(cachedMouseWorldPosition);

        if (currentlyHovered != isHovered)
        {
            if (currentlyHovered)
                SoundFXManager.Instance?.PlaySound("HoverTower", 0.5f, 0.2f, 50);

            isHovered = currentlyHovered;
            targetScale = isHovered
                ? originalScale * hoverScaleMultiplier
                : originalScale;
            isScaling = true;
        }

        if (!isScaling)
            return;

        Vector3 nextScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Mathf.Clamp01(hoverSpeed * Time.deltaTime)
        );

        if ((nextScale - targetScale).sqrMagnitude <= 0.0001f)
        {
            transform.localScale = targetScale;
            isScaling = false;
        }
        else
        {
            transform.localScale = nextScale;
        }
    }
}