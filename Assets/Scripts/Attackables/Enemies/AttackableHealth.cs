using System;
using System.Collections;
using UnityEngine;

public class AttackableHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField] private bool giveRewards = true;

    [Header("Hit Effect")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float hitDuration = 0.15f;

    [SerializeField] private bool returnToPoolOnDeath = true;

    private float currentHealth;
    private float originalMaxHealth;
    private float stunTimer;

    private Color originalColor;
    private Coroutine hitEffectCoroutine;

    private PooledObject pooledObject;
    private AttackableReward reward;
    private Abyss2Clone abyss2Clone;
    private Abyss3Minion abyss3Minion;
    private AttackableSlow attackableSlow;
    private EnemySetup enemySetup;
    private EnemyAttack enemyAttack;

    private bool hasBeenRevived;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsAlive => currentHealth > 0f;
    public bool IsStunned => stunTimer > 0f;
    public bool HasBeenRevived => hasBeenRevived;

    public bool IsEnemy { get; private set; }
    public bool IsDebris { get; private set; }
    public bool IsBoss { get; private set; }

    public bool CanTakeDamage { get; set; } = true;
    [Header("Hell Spawn")]
    [SerializeField, Min(1f)]
    private float hellSpawnScaleMultiplier = 1.25f;

    private Vector3 originalScale;
    public bool ReturnToPoolOnDeath
    {
        get => returnToPoolOnDeath;
        set => returnToPoolOnDeath = value;
    }

    public event Action OnDied;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        reward = GetComponent<AttackableReward>();
        abyss2Clone = GetComponent<Abyss2Clone>();
        abyss3Minion = GetComponent<Abyss3Minion>();
        attackableSlow = GetComponent<AttackableSlow>();
        enemySetup = GetComponentInParent<EnemySetup>();
        enemyAttack = GetComponent<EnemyAttack>();

        IsEnemy = enemySetup != null;
        IsDebris = GetComponentInParent<DebrisSetup>() != null;
        IsBoss = GetComponentInParent<BossController>() != null;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;

        currentHealth = maxHealth;
        originalMaxHealth = maxHealth;
        originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        maxHealth = originalMaxHealth;
        currentHealth = maxHealth;
        stunTimer = 0f;
        CanTakeDamage = true;
        hasBeenRevived = false;
        transform.localScale = originalScale;

        if (enemyAttack != null)
            enemyAttack.SetDamageMultiplier(1f);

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

    public void TakeDamage(float damage, float rewardMultiplier = 1f)
    {
        ApplyDamage(damage, rewardMultiplier, false, 0f, 1f, 1f, 1f);
    }

    public void TakeDamageWithHellSpawn(
        float damage,
        float rewardMultiplier,
        float hellSpawnChance,
        float healthMultiplier,
        float attackDamageMultiplier,
        float revivedRewardMultiplier)
    {
        ApplyDamage(
            damage,
            rewardMultiplier,
            true,
            hellSpawnChance,
            healthMultiplier,
            attackDamageMultiplier,
            revivedRewardMultiplier
        );
    }

    private void ApplyDamage(
        float damage,
        float rewardMultiplier,
        bool allowHellSpawn,
        float hellSpawnChance,
        float healthMultiplier,
        float attackDamageMultiplier,
        float revivedRewardMultiplier)
    {
        if (!IsAlive || !CanTakeDamage || damage <= 0f)
            return;

        SoundFXManager.Instance?.PlaySound("Hit", 0.5f, 0.2f, 180);
        PlayHitEffect();

        if (abyss2Clone != null &&
            abyss2Clone.TryForwardDamage(damage, rewardMultiplier))
        {
            return;
        }

        currentHealth = Mathf.Max(currentHealth - damage, 0f);

        if (currentHealth <= 0f)
        {
            if (reward != null)
                reward.SetNextRewardMultiplier(rewardMultiplier);

            Die(
                allowHellSpawn,
                hellSpawnChance,
                healthMultiplier,
                attackDamageMultiplier,
                revivedRewardMultiplier
            );
        }
    }

    public void TakeSharedDamage(
        float damage,
        bool playHitEffect = true,
        float rewardMultiplier = 1f)
    {
        if (!IsAlive || !CanTakeDamage || damage <= 0f)
            return;

        currentHealth = Mathf.Max(currentHealth - damage, 0f);

        if (playHitEffect)
            PlayHitEffect();

        if (currentHealth <= 0f)
        {
            if (reward != null)
                reward.SetNextRewardMultiplier(rewardMultiplier);

            Die(false, 0f, 1f, 1f, 1f);
        }
    }

    private bool TryHellSpawn(
        float chance,
        float healthMultiplier,
        float attackDamageMultiplier,
        float revivedRewardMultiplier)
    {
        if (hasBeenRevived || !IsEnemy)
            return false;

        if (chance <= 0f || UnityEngine.Random.value >= chance)
            return false;

        hasBeenRevived = true;

        ReviveWithMultiplier(healthMultiplier);
        transform.localScale = originalScale * hellSpawnScaleMultiplier;

        if (enemyAttack != null)
            enemyAttack.SetDamageMultiplier(attackDamageMultiplier);

        if (reward != null)
            reward.SetNextRewardMultiplier(revivedRewardMultiplier);

        return true;
    }

    public void ReviveWithMultiplier(float healthMultiplier)
    {
        maxHealth *= Mathf.Max(1f, healthMultiplier);
        currentHealth = maxHealth;

        stunTimer = 0f;
        CanTakeDamage = true;

        ResetHitEffect();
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

    private void Die(
        bool allowHellSpawn,
        float hellSpawnChance,
        float healthMultiplier,
        float attackDamageMultiplier,
        float revivedRewardMultiplier)
    {
        if (allowHellSpawn &&
            TryHellSpawn(
                hellSpawnChance,
                healthMultiplier,
                attackDamageMultiplier,
                revivedRewardMultiplier))
        {
            if (giveRewards && reward != null)
                reward.GiveReward();

            return;
        }

        if (giveRewards && reward != null)
            reward.GiveReward();

        if (IsDebris)
            SoundFXManager.Instance?.PlaySound("DebrisBreak", 0.35f, 0.15f, 190);
        else if (IsEnemy && !IsBoss)
            SoundFXManager.Instance?.PlaySound("EnemyDeath", 0.35f, 0.15f, 175);

        abyss3Minion?.RegisterKill();

        if (IsEnemy || IsBoss)
            WandUnlockManager.RecordEnemyKill();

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
        originalMaxHealth = Mathf.Max(1f, health);
        maxHealth = originalMaxHealth;
        currentHealth = maxHealth;
    }

    public void RestoreSavedHealth(
        float savedMaxHealth,
        float savedCurrentHealth)
    {
        originalMaxHealth = Mathf.Max(1f, savedMaxHealth);
        maxHealth = originalMaxHealth;
        currentHealth = Mathf.Clamp(savedCurrentHealth, 0f, maxHealth);

        stunTimer = 0f;
        CanTakeDamage = true;
    }
}