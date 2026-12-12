
using UnityEngine;

public class TowerSectionUpgradeIndicator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer upgradeSprite;

    [Header("Animation")]
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 1f;

    private void Awake()
    {
        SetAlpha(0f);
        enabled = false;
    }

    public void Initialize(TowerSectionData data)
    {
        if (data != null && upgradeSprite != null)
            upgradeSprite.sprite = data.upgradeIndicatorSprite;

        SetAlpha(0f);
    }

    private void Update()
    {
        float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        float alpha = Mathf.Lerp(minAlpha, maxAlpha, t);

        SetAlpha(alpha);
    }

    public void SetUpgradeAvailable(bool available)
    {
        enabled = available;

        if (!available)
            SetAlpha(0f);
    }

    private void SetAlpha(float alpha)
    {
        if (upgradeSprite == null)
            return;

        Color color = upgradeSprite.color;
        color.a = alpha;
        upgradeSprite.color = color;
    }
}
