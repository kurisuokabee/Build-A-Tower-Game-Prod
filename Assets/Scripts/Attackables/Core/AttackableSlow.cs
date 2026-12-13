
using UnityEngine;
using System.Collections;

public class AttackableSlow : MonoBehaviour
{
    [Header("Slow Visual")]
    [SerializeField] private Color slowedColor = Color.lightSkyBlue;

    [Header("Hit Visual")]
    [SerializeField] private Color hitColor = Color.red;
    [SerializeField] private float hitDuration = 0.15f;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    private Coroutine hitEffectCoroutine;

    private float slowMultiplier = 1f;
    private float slowDuration;
    private float slowTimer;

    public float CurrentSpeedMultiplier =>
        slowTimer > 0f ? slowMultiplier : 1f;

    public bool IsSlowed => slowTimer > 0f;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;

        enabled = false;
    }

    private void Update()
    {
        if (slowTimer <= 0f)
            return;

        slowTimer -= Time.deltaTime;

        if (slowTimer <= 0f)
        {
            slowTimer = 0f;
            slowMultiplier = 1f;
            slowDuration = 0f;

            UpdateSlowVisual();
            enabled = false;
        }
    }

    public void ApplySlow(float multiplier, float duration)
    {
        if (duration <= 0f)
            return;

        multiplier = Mathf.Clamp01(multiplier);

        if (slowTimer <= 0f || multiplier < slowMultiplier)
            slowMultiplier = multiplier;

        slowDuration = Mathf.Max(slowDuration, duration);
        slowTimer = slowDuration;

        enabled = true;

        SoundFXManager.Instance?.PlaySound("IceAttack", 0.5f, 0.2f, 120);
        UpdateSlowVisual();
    }

    public void ApplyStackingSlow(
        float multiplierPerHit,
        float minimumMultiplier,
        float duration)
    {
        if (duration <= 0f)
            return;

        multiplierPerHit = Mathf.Clamp01(multiplierPerHit);
        minimumMultiplier = Mathf.Clamp01(minimumMultiplier);

        float currentMultiplier = CurrentSpeedMultiplier;

        slowMultiplier = Mathf.Max(
            minimumMultiplier,
            currentMultiplier * multiplierPerHit
        );

        slowDuration = Mathf.Max(slowDuration, duration);
        slowTimer = slowDuration;

        enabled = true;

        UpdateSlowVisual();
    }

    // HIT EFFECT

    public void PlayHitEffect()
    {
        if (spriteRenderer == null)
            return;

        if (hitEffectCoroutine != null)
            StopCoroutine(hitEffectCoroutine);

        hitEffectCoroutine = StartCoroutine(HitEffectRoutine());
    }

    private IEnumerator HitEffectRoutine()
    {
        Color startColor = spriteRenderer.color;
        float elapsed = 0f;

        while (elapsed < hitDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / hitDuration);

            spriteRenderer.color = Color.Lerp(
                startColor,
                hitColor,
                t
            );

            yield return null;
        }

        elapsed = 0f;

        Color returnColor = IsSlowed
            ? slowedColor
            : originalColor;

        while (elapsed < hitDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / hitDuration);

            spriteRenderer.color = Color.Lerp(
                hitColor,
                returnColor,
                t
            );

            yield return null;
        }

        UpdateSlowVisual();
        hitEffectCoroutine = null;
    }
    
    private void UpdateSlowVisual()
    {
        if (spriteRenderer == null)
            return;

        // Don't overwrite the active hit effect.
        if (hitEffectCoroutine != null)
            return;

        spriteRenderer.color = IsSlowed
            ? slowedColor
            : originalColor;
    }

    public void ResetSlow()
    {
        slowMultiplier = 1f;
        slowDuration = 0f;
        slowTimer = 0f;

        if (hitEffectCoroutine != null)
        {
            StopCoroutine(hitEffectCoroutine);
            hitEffectCoroutine = null;
        }

        UpdateSlowVisual();
    }
}
