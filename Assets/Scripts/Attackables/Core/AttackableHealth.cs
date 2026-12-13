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
    [SerializeField] private Color hitColor = Color.red;
    [SerializeField, Range(0f, 1f)] private float hitColorIntensity = 1f;

    [SerializeField] private bool returnToPoolOnDeath = true;

    private float currentHealth;
    private float originalMaxHealth;
    private float stunEndTime;

    private Color originalColor;
    private Color hitStartColor;
    private float hitEffectElapsed;
    private bool hitEffectActive;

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
    public bool IsStunned => Time.time < stunEndTime;
    public bool HasBeenRevived => hasBeenRevived;

    public bool IsEnemy { get; private set; }
    public bool IsDebris { get; private set; }
    public bool IsBoss { get; private set; }
    public int SpawnGeneration { get; private set; }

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
        SpawnGeneration++;
        maxHealth = originalMaxHealth;
        currentHealth = maxHealth;
        stunEndTime = 0f;
        CanTakeDamage = true;
        hasBeenRevived = false;
        transform.localScale = originalScale;

        if (enemyAttack != null)
        {
            enemyAttack.SetDamageMultiplier(1f);
            enemyAttack.SetBaseScale(originalScale);
        }

        ResetHitEffect();

        if (attackableSlow != null)
            attackableSlow.ResetSlow();

        AttackableTargetRegistry.Register(this);
    }

    private void OnDisable()
    {
        AttackableTargetRegistry.Unregister(this);
        stunEndTime = 0f;

        ResetHitEffect();
    }

    private void OnDestroy()
    {
        AttackableTargetRegistry.OnTargetDestroyed(this);
    }

    private void Update()
    {
        if (!hitEffectActive)
            return;

        if (spriteRenderer == null || hitDuration <= 0f)
        {
            ResetHitEffect();
            return;
        }

        hitEffectElapsed += Time.deltaTime;
        Color targetHitColor = Color.Lerp(originalColor, hitColor, hitColorIntensity);

        if (hitEffectElapsed < hitDuration)
        {
            float t = hitEffectElapsed / hitDuration;
            spriteRenderer.color = Color.Lerp(hitStartColor, targetHitColor, t);
        }
        else if (hitEffectElapsed < hitDuration * 2f)
        {
            float t = (hitEffectElapsed - hitDuration) / hitDuration;
            spriteRenderer.color = Color.Lerp(targetHitColor, originalColor, t);
        }
        else
        {
            spriteRenderer.color = originalColor;
            hitEffectActive = false;
        }
    }

    public void ApplyStun(float duration)
    {
        if (duration <= 0f || !IsAlive)
            return;

        float endTime = Time.time + duration;
        if (endTime > stunEndTime)
            stunEndTime = endTime;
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
        if (!IsAlive || damage <= 0f)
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

    private void PerformHellSpawnRevive(
        float healthMultiplier,
        float attackDamageMultiplier,
        float revivedRewardMultiplier)
    {
        hasBeenRevived = true;

        ReviveWithMultiplier(healthMultiplier);
        transform.localScale = originalScale * hellSpawnScaleMultiplier;

        if (enemyAttack != null)
        {
            enemyAttack.SetDamageMultiplier(attackDamageMultiplier);
            enemyAttack.SetBaseScale(transform.localScale);
        }

        if (reward != null)
            reward.PrepareForRevive(revivedRewardMultiplier);
    }

    public void ReviveWithMultiplier(float healthMultiplier)
    {
        maxHealth *= Mathf.Max(1f, healthMultiplier);
        currentHealth = maxHealth;

        stunEndTime = 0f;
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

        if (spriteRenderer == null || hitColorIntensity <= 0f)
            return;

        hitStartColor = spriteRenderer.color;
        hitEffectElapsed = 0f;
        hitEffectActive = true;
    }

    private void ResetHitEffect()
    {
        hitEffectActive = false;
        hitEffectElapsed = 0f;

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
        if (allowHellSpawn && !hasBeenRevived && IsEnemy &&
            hellSpawnChance > 0f && UnityEngine.Random.value < hellSpawnChance)
        {
            if (giveRewards && reward != null)
                reward.GiveReward();

            PerformHellSpawnRevive(
                healthMultiplier,
                attackDamageMultiplier,
                revivedRewardMultiplier
            );

            return;
        }

        if (giveRewards && reward != null)
            reward.GiveReward();

        if (IsDebris)
            SoundFXManager.Instance?.PlaySound("DebrisBreak", 0.35f, 0.15f, 190);
        else if (IsEnemy && !IsBoss)
            SoundFXManager.Instance?.PlaySound("EnemyDeath", 0.35f, 0.15f, 175);

        if (abyss3Minion == null)
            abyss3Minion = GetComponent<Abyss3Minion>();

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
        stunEndTime = 0f;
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

        stunEndTime = 0f;
        CanTakeDamage = true;
    }
}