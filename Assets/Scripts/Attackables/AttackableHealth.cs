
using System;
using System.Collections;
using System.Security.Cryptography;
using UnityEngine;

public class AttackableHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField] private bool giveRewards = true;

    [Header("Hit Effect")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float hitDuration = 0.15f;

    private float currentHealth;
    private float stunTimer;

    private Color originalColor;
    private Coroutine hitEffectCoroutine;

    private PooledObject pooledObject;
    private AttackableReward reward;
    private Abyss2Clone abyss2Clone;
    private Abyss3Minion abyss3Minion;
    private AttackableSlow attackableSlow;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsAlive => currentHealth > 0f;
    public bool IsStunned => stunTimer > 0f;

    public bool CanTakeDamage { get; set; } = true;

    public event Action OnDied;

    [SerializeField] private bool returnToPoolOnDeath = true;

    public bool ReturnToPoolOnDeath
    {
        get => returnToPoolOnDeath;
        set => returnToPoolOnDeath = value;
    }

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        reward = GetComponent<AttackableReward>();
        abyss2Clone = GetComponent<Abyss2Clone>();
        abyss3Minion = GetComponent<Abyss3Minion>();

        attackableSlow = GetComponent<AttackableSlow>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;

        currentHealth = maxHealth;
    }

    private void OnEnable()
    {
        currentHealth = maxHealth;
        stunTimer = 0f;
        CanTakeDamage = true;

        ResetHitEffect();

        if (attackableSlow != null)
            attackableSlow.ResetSlow();

        AttackableTargetRegistry.Register(this);
    }

    private void OnDisable()
    {
        AttackableTargetRegistry.Unregister(this);
        stunTimer = 0f;

        ResetHitEffect();
    }

    private void Update()
    {
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;

            if (stunTimer < 0f)
                stunTimer = 0f;
        }
    }

    public void ApplyStun(float duration)
    {
        if (duration <= 0f || !IsAlive)
            return;

        stunTimer = Mathf.Max(stunTimer, duration);
    }

    public void TakeDamage(float damage)
    {
        if (!IsAlive || !CanTakeDamage || damage <= 0f)
            return;

        SoundFXManager.Instance?.PlaySound("Hit", 0.5f, 0.2f);
        PlayHitEffect();

        // Forward damage to the shared health if needed.
        if (abyss2Clone != null &&
            abyss2Clone.TryForwardDamage(damage))
            return;

        currentHealth = Mathf.Max(currentHealth - damage, 0f);

        if (currentHealth <= 0f)
            Die();
    }

    public void TakeSharedDamage(float damage, bool playHitEffect = true)
    {
        if (!IsAlive || !CanTakeDamage || damage <= 0f)
            return;

        currentHealth = Mathf.Max(currentHealth - damage, 0f);

        if (playHitEffect)
            PlayHitEffect();

        if (currentHealth <= 0f)
            Die();
    }

    private void PlayHitEffect()
    {   
        if (abyss2Clone != null && !abyss2Clone.IsMainBoss)
        return;
        
        if (attackableSlow != null)
        {
            attackableSlow.PlayHitEffect();
            return;
        }

        if (spriteRenderer == null)
            return;

        if (hitEffectCoroutine != null)
            StopCoroutine(hitEffectCoroutine);

        hitEffectCoroutine = StartCoroutine(HitEffectRoutine());
    }

    private IEnumerator HitEffectRoutine()
    {
        float elapsed = 0f;

        Color startColor = spriteRenderer.color;

        while (elapsed < hitDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / hitDuration);

            spriteRenderer.color = Color.Lerp(
                startColor,
                Color.red,
                t
            );

            yield return null;
        }

        elapsed = 0f;

        while (elapsed < hitDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / hitDuration);

            spriteRenderer.color = Color.Lerp(
                Color.red,
                originalColor,
                t
            );

            yield return null;
        }

        spriteRenderer.color = originalColor;
        hitEffectCoroutine = null;
    }

    private void ResetHitEffect()
    {
        if (hitEffectCoroutine != null)
        {
            StopCoroutine(hitEffectCoroutine);
            hitEffectCoroutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    private void Die()
    {
        if (giveRewards && reward != null)
            reward.GiveReward();

        Abyss3Minion minion = abyss3Minion != null
            ? abyss3Minion
            : GetComponent<Abyss3Minion>();

        minion?.RegisterKill();

        OnDied?.Invoke();

        if (!returnToPoolOnDeath)
            return;

        if (pooledObject != null)
            pooledObject.ReturnToPool();
        else if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        stunTimer = 0f;
        CanTakeDamage = true;

        ResetHitEffect();
    }

    public void InitializeHealth(float health)
    {
        maxHealth = Mathf.Max(1f, health);
        currentHealth = maxHealth;
    }

    public void RestoreSavedHealth(float savedMaxHealth, float savedCurrentHealth)
    {
        maxHealth = Mathf.Max(1f, savedMaxHealth);
        currentHealth = Mathf.Clamp(savedCurrentHealth, 0f, maxHealth);
        stunTimer = 0f;
        CanTakeDamage = true;
    }
}
