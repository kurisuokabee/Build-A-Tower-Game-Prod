
using System.Collections.Generic;
using UnityEngine;

public class VortexEffect : MonoBehaviour, IWhirlwindAffectable
{
    [Header("Vortex Settings")]
    [SerializeField] private float radius = 3f;
    [SerializeField] private float pullSpeed = 8f;
    [SerializeField] private float duration = 3f;

    [Header("Particle Scaling")]
    [SerializeField] private ParticleSystem vortexParticles;
    [SerializeField] private float visualBaseRadius = 3f;

    [Header("Ring Visuals")]
    [SerializeField] private PixelRing radiusRing;

    [Header("Soul Harvest - Left Upgrade")]
    [SerializeField, Min(1f)]
    private float rewardMultiplier = 2f;

    [Header("Gravitational Crush - Right Upgrade")]
    [SerializeField, Min(0f)]
    private float damagePerAdditionalEnemy = 0.25f;

    private float defaultRadius;
    private float baseRadius;
    private float defaultPullSpeed;
    private Vector3 defaultParticleScale;

    private float damage;
    private float damageInterval;

    private float damageTimer;
    private float lifeTimer;

    private float whirlwindSpeedMultiplier = 1f;
    private float whirlwindDamageMultiplier = 1f;
    private float whirlwindRadiusBonus;

    private bool isPersistent;
    private bool isPullingOnce;

    private bool soulHarvestEnabled;
    private bool gravitationalCrushEnabled;

    private readonly List<AttackableHealth> pulledTargets = new();
    private readonly List<AttackableHealth> nearbyTargets = new();

    private void Awake()
    {
        defaultRadius = radius;
        baseRadius = radius;
        defaultPullSpeed = pullSpeed;

        if (vortexParticles != null)
            defaultParticleScale = vortexParticles.transform.localScale;
    }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);

        ResetEffect();

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);

        if (radiusRing != null)
            radiusRing.SetVisible(false);
    }

    private void ResetEffect()
    {
        baseRadius = defaultRadius;
        radius = baseRadius;
        pullSpeed = defaultPullSpeed;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindRadiusBonus = 0f;

        if (vortexParticles != null)
            vortexParticles.transform.localScale = defaultParticleScale;

        UpdateRadiusVisual();

        if (radiusRing != null)
        {
            radiusRing.SetVisible(true);
            radiusRing.SetRadius(radius);
        }

        damage = 0f;
        damageInterval = 1f;
        damageTimer = 0f;
        lifeTimer = 0f;

        isPersistent = false;
        isPullingOnce = false;

        soulHarvestEnabled = false;
        gravitationalCrushEnabled = false;

        pulledTargets.Clear();
        nearbyTargets.Clear();
    }

    public void SetDamageStats(float newDamage, float attacksPerSecond)
    {
        damage = Mathf.Max(0f, newDamage);
        damageInterval = 1f / Mathf.Max(0.01f, attacksPerSecond);
    }

    public void SetRadius(float newRadius)
    {
        baseRadius = Mathf.Max(0.1f, newRadius);
        UpdateRadius();
    }

    private void UpdateRadius()
    {
        radius = baseRadius + whirlwindRadiusBonus;

        UpdateParticleScale();

        if (radiusRing != null)
            radiusRing.SetRadius(radius);
    }

    private void UpdateRadiusVisual()
    {
        UpdateParticleScale();

        if (radiusRing != null)
            radiusRing.SetRadius(radius);
    }

    private void UpdateParticleScale()
    {
        if (vortexParticles == null)
            return;

        float scaleMultiplier =
            radius / Mathf.Max(0.1f, visualBaseRadius);

        vortexParticles.transform.localScale =
            defaultParticleScale * scaleMultiplier;
    }

    public void SetPersistent(bool persistent)
    {
        isPersistent = persistent;
    }

    public void SetUpgrades(
        bool hasSoulHarvest,
        bool hasGravitationalCrush)
    {
        soulHarvestEnabled = hasSoulHarvest;
        gravitationalCrushEnabled = hasGravitationalCrush;
    }

    public void ApplyWhirlwindBuff(
        float projectileSpeedBonus,
        float projectileDamageBonus,
        float aoeBonus)
    {
        whirlwindSpeedMultiplier =
            Mathf.Max(0.1f, projectileSpeedBonus);

        whirlwindDamageMultiplier =
            Mathf.Max(0.1f, projectileDamageBonus);

        whirlwindRadiusBonus = Mathf.Max(0f, aoeBonus);

        pullSpeed = defaultPullSpeed * whirlwindSpeedMultiplier;

        UpdateRadius();
    }

    public void RemoveWhirlwindBuff()
    {
        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindRadiusBonus = 0f;

        pullSpeed = defaultPullSpeed;

        UpdateRadius();
    }

    private void Update()
    {
        lifeTimer += Time.deltaTime;

        if (isPersistent)
        {
            PullTargets();

            damageTimer += Time.deltaTime;

            while (damageTimer >= damageInterval)
            {
                damageTimer -= damageInterval;
                DamageTargets();
            }
        }
        else
        {
            PullCapturedTargets();
        }

        if (!isPersistent && lifeTimer >= duration)
            ReturnToPool();
    }

    private void DamageTargets()
    {
        nearbyTargets.Clear();

        var targets = AttackableTargetRegistry.Targets;

        if (targets == null)
            return;

        float radiusSquared = radius * radius;
        Vector2 vortexPosition = transform.position;

        for (int i = targets.Count - 1; i >= 0; i--)
        {
            AttackableHealth target = targets[i];

            if (!IsValidTarget(target))
                continue;

            Vector2 offset =
                (Vector2)target.transform.position - vortexPosition;

            if (offset.sqrMagnitude <= radiusSquared)
                nearbyTargets.Add(target);
        }

        int targetCount = nearbyTargets.Count;

        float damageMultiplier = gravitationalCrushEnabled
            ? 1f + Mathf.Max(0, targetCount - 1) *
              damagePerAdditionalEnemy
            : 1f;

        float finalDamage =
            damage * damageMultiplier * whirlwindDamageMultiplier;

        bool damagedAny = false;

        foreach (AttackableHealth target in nearbyTargets)
        {
            if (!IsValidTarget(target))
                continue;

            float finalRewardMultiplier =
                soulHarvestEnabled && target.CurrentHealth <= finalDamage
                    ? rewardMultiplier
                    : 1f;

            damagedAny = true;

            target.TakeDamage(
                finalDamage,
                finalRewardMultiplier
            );
        }

        if (damagedAny && SoundFXManager.Instance != null)
        {
            SoundFXManager.Instance.PlaySound(
                "Vortex", 0.25f, 0.3f, 200
            );
        }
    }

    private void PullTargets()
    {
        var targets = AttackableTargetRegistry.Targets;

        if (targets == null)
            return;

        float radiusSquared = radius * radius;
        Vector2 vortexPosition = transform.position;

        for (int i = targets.Count - 1; i >= 0; i--)
        {
            AttackableHealth target = targets[i];

            if (!CanBePulled(target))
                continue;

            Vector2 targetPosition = target.transform.position;
            Vector2 offset = vortexPosition - targetPosition;

            if (offset.sqrMagnitude > radiusSquared)
                continue;

            target.transform.position = Vector2.MoveTowards(
                targetPosition,
                vortexPosition,
                pullSpeed * Time.deltaTime
            );
        }
    }

    public void PullTargetsOnce()
    {
        pulledTargets.Clear();

        var targets = AttackableTargetRegistry.Targets;

        if (targets == null)
            return;

        float radiusSquared = radius * radius;
        Vector2 vortexPosition = transform.position;

        for (int i = targets.Count - 1; i >= 0; i--)
        {
            AttackableHealth target = targets[i];

            if (!CanBePulled(target))
                continue;

            Vector2 offset =
                vortexPosition - (Vector2)target.transform.position;

            if (offset.sqrMagnitude > radiusSquared)
                continue;

            pulledTargets.Add(target);
        }

        isPullingOnce = pulledTargets.Count > 0;
    }

    private void PullCapturedTargets()
    {
        if (!isPullingOnce)
            return;

        Vector2 vortexPosition = transform.position;
        bool allArrived = true;

        for (int i = pulledTargets.Count - 1; i >= 0; i--)
        {
            AttackableHealth target = pulledTargets[i];

            if (!CanBePulled(target))
            {
                pulledTargets.RemoveAt(i);
                continue;
            }

            Vector2 targetPosition = target.transform.position;

            if ((targetPosition - vortexPosition).sqrMagnitude <= 0.01f)
                continue;

            allArrived = false;

            target.transform.position = Vector2.MoveTowards(
                targetPosition,
                vortexPosition,
                pullSpeed * Time.deltaTime
            );
        }

        if (allArrived || pulledTargets.Count == 0)
            isPullingOnce = false;
    }

    private bool IsValidTarget(AttackableHealth target)
    {
        return target != null &&
               target.gameObject.activeInHierarchy &&
               target.IsAlive;
    }

    private bool CanBePulled(AttackableHealth target)
    {
        return IsValidTarget(target) && !target.IsBoss;
    }

    private void ReturnToPool()
    {
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }
}
