
using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHoverEffect : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover Settings")]
    [SerializeField] private float hoverScaleMultiplier = 1.1f;
    [SerializeField] private float hoverSpeed = 10f;

    private Vector3 originalScale;
    private Vector3 targetScale;
    private bool isAnimating;

    private void Awake()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    private void OnDisable()
    {
        isAnimating = false;
        targetScale = originalScale;
        transform.localScale = originalScale;
    }

    private void Update()
    {
        if (!isAnimating)
            return;

        Vector3 nextScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Mathf.Clamp01(hoverSpeed * Time.unscaledDeltaTime)
        );

        if ((nextScale - targetScale).sqrMagnitude <= 0.0001f)
        {
            transform.localScale = targetScale;
            isAnimating = false;
        }
        else
        {
            transform.localScale = nextScale;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = originalScale * hoverScaleMultiplier;
        isAnimating = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = originalScale;
        isAnimating = true;
    }
}
