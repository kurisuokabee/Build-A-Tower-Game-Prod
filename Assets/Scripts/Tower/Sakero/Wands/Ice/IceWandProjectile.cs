using System.Collections.Generic;
using UnityEngine;

public class IceWandProjectile : MonoBehaviour, IWhirlwindAffectable
{
    [Header("Projectile Settings")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float hitDistance = 0.15f;
    [SerializeField, Min(0.5f)] private float maxLifetime = 6f;

    [Header("Ice Effect")]
    [SerializeField, Range(0f, 1f)] private float slowMultiplier = 0.5f;
    [SerializeField] private float slowDuration = 3f;

    private AttackableHealth target;
    private float damage;
    private Vector3 currentDirection;

    private float whirlwindSpeedMultiplier = 1f;
    private float whirlwindDamageMultiplier = 1f;

    // Deep Freeze
    private bool deepFreezeEnabled;
    private float slowMultiplierPerHit;
    private float minimumSlowMultiplier;
    private float bonusDamageAtFullSlow;

    // Frozen Shatter
    private bool frozenShatterEnabled;
    private float freezeChance;
    private float freezeDuration;
    private IceWandProjectile shardPrefab;
    private int shardCount;
    private float shardRadius;
    private float shardDamageMultiplier;

    private bool isShard;
    private bool isHail;
    private float lifeTimer;

    private PooledObject pooledObject;

    private readonly List<AttackableHealth> nearbyTargets = new();

    public float SlowMultiplier => slowMultiplier;
    public float SlowDuration => slowDuration;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);

        currentDirection = transform.right;

        target = null;
        damage = 0f;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        deepFreezeEnabled = false;
        frozenShatterEnabled = false;
        isShard = false;
        isHail = false;
        lifeTimer = 0f;

        nearbyTargets.Clear();

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);
    }

    public void Initialize(
        AttackableHealth newTarget,
        float newDamage,
        bool hasDeepFreeze,
        float newSlowMultiplierPerHit,
        float newMinimumSlowMultiplier,
        float newBonusDamageAtFullSlow,
        bool hasFrozenShatter,
        float newFreezeChance,
        float newFreezeDuration,
        IceWandProjectile newShardPrefab,
        int newShardCount,
        float newShardRadius,
        float newShardDamageMultiplier)
    {
        target = newTarget;
        damage = newDamage;

        deepFreezeEnabled = hasDeepFreeze;
        slowMultiplierPerHit = newSlowMultiplierPerHit;
        minimumSlowMultiplier = newMinimumSlowMultiplier;
        bonusDamageAtFullSlow = newBonusDamageAtFullSlow;

        frozenShatterEnabled = hasFrozenShatter;
        freezeChance = newFreezeChance;
        freezeDuration = newFreezeDuration;
        shardPrefab = newShardPrefab;
        shardCount = newShardCount;
        shardRadius = newShardRadius;
        shardDamageMultiplier = newShardDamageMultiplier;

        isShard = false;
        isHail = false;
        lifeTimer = 0f;

        SetInitialDirection();
        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    public void InitializeShard(
        AttackableHealth newTarget,
        float newDamage)
    {
        target = newTarget;
        damage = newDamage;

        deepFreezeEnabled = false;
        frozenShatterEnabled = false;
        isShard = true;
        isHail = false;

        SetInitialDirection();
        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    public void InitializeHail(
        AttackableHealth newTarget,
        float newDamage,
        IceWandProjectile newShardPrefab,
        int newShardCount,
        float newShardRadius,
        float newShardDamage)
    {
        target = newTarget;
        damage = newDamage;

        shardPrefab = newShardPrefab;
        shardCount = newShardCount;
        shardRadius = newShardRadius;
        shardDamageMultiplier = newDamage > 0f
            ? newShardDamage / newDamage
            : 0f;

        deepFreezeEnabled = false;
        frozenShatterEnabled = false;
        isShard = false;
        isHail = true;

        SetInitialDirection();
        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void SetInitialDirection()
    {
        if (IsValidTarget(target))
        {
            Vector3 direction =
                target.transform.position - transform.position;

            direction.z = 0f;

            if (direction.sqrMagnitude > 0f)
                currentDirection = direction.normalized;
        }
        else
        {
            currentDirection = transform.right;
        }
    }

    private void Update()
    {
        float scaledDeltaTime = Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        lifeTimer += scaledDeltaTime;

        if (lifeTimer >= maxLifetime)
        {
            ReturnToPool();
            return;
        }

        if (IsValidTarget(target))
        {
            Vector3 targetPosition = target.transform.position;
            targetPosition.z = transform.position.z;

            Vector3 direction = targetPosition - transform.position;

            if (direction.sqrMagnitude <= hitDistance * hitDistance)
            {
                HitTarget();
                return;
            }

            if (direction.sqrMagnitude > 0f)
                currentDirection = direction.normalized;
        }
        else
        {
            target = FindNearestTarget();
        }

        RotateTowardsTarget(currentDirection);

        transform.position += currentDirection *
            (speed * whirlwindSpeedMultiplier * scaledDeltaTime);
    }

    private AttackableHealth FindNearestTarget()
    {
        AttackableHealth nearestTarget = null;
        float nearestDistance = float.MaxValue;

        var targets = AttackableTargetRegistry.Targets;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth candidate = targets[i];

            if (!IsValidTarget(candidate))
                continue;

            float distance =
                (candidate.transform.position - transform.position).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestTarget = candidate;
            }
        }

        return nearestTarget;
    }

    private bool IsValidTarget(AttackableHealth candidate)
    {
        return candidate != null &&
               candidate.gameObject.activeInHierarchy &&
               candidate.IsAlive &&
               candidate.CanTakeDamage;
    }

    private void HitTarget()
    {
        if (!IsValidTarget(target))
        {
            target = null;
            return;
        }

        if (isHail)
        {
            HitWithHail();
            return;
        }

        AttackableSlow slow = target.GetComponent<AttackableSlow>();

        float finalDamage = damage * whirlwindDamageMultiplier;

        if (slow != null)
        {
            if (deepFreezeEnabled && !isShard)
            {
                slow.ApplyStackingSlow(
                    slowMultiplierPerHit,
                    minimumSlowMultiplier,
                    slowDuration
                );

                float maxSlowAmount = Mathf.Max(0.01f, 1f - minimumSlowMultiplier);
                float slowProgress = Mathf.Clamp01(
                    (1f - slow.CurrentSpeedMultiplier) / maxSlowAmount
                );

                finalDamage += slowProgress * bonusDamageAtFullSlow;
            }
            else
            {
                slow.ApplySlow(slowMultiplier, slowDuration);
            }
        }

        AttackableWet wet = target.GetComponent<AttackableWet>();
        bool isWet = wet != null && wet.IsWet;

        target.TakeDamage(finalDamage);

        if (!isShard && isWet && target.IsAlive)
        {
            ApplyFrozenShatter();
        }
        else if (frozenShatterEnabled &&
                 !isShard &&
                 slow != null &&
                 slow.IsSlowed &&
                 Random.value <= freezeChance &&
                 target.IsAlive)
        {
            ApplyFrozenShatter();
        }

        ReturnToPool();
    }

    private void HitWithHail()
    {
        AttackableHealth hitTarget = target;

        hitTarget.TakeDamage(damage * whirlwindDamageMultiplier);

        SpawnHailShards(hitTarget.transform.position);

        ReturnToPool();
    }

    private void SpawnHailShards(Vector3 spawnPosition)
    {
        if (shardPrefab == null || shardCount <= 0)
            return;

        ListNearbyTargets(spawnPosition);

        int count = Mathf.Min(shardCount, nearbyTargets.Count);

        for (int i = 0; i < count; i++)
        {
            int randomIndex = Random.Range(0, nearbyTargets.Count);

            AttackableHealth selectedTarget = nearbyTargets[randomIndex];
            nearbyTargets.RemoveAt(randomIndex);

            SpawnShard(spawnPosition, selectedTarget);
        }
    }

    private void ListNearbyTargets(Vector3 spawnPosition)
    {
        nearbyTargets.Clear();

        float radiusSquared = shardRadius * shardRadius;

        var targets = AttackableTargetRegistry.Targets;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth candidate = targets[i];

            if (!IsValidTarget(candidate) || candidate == target)
                continue;

            Vector2 offset =
                (Vector2)candidate.transform.position -
                (Vector2)spawnPosition;

            if (offset.sqrMagnitude <= radiusSquared)
                nearbyTargets.Add(candidate);
        }
    }

    private void SpawnShard(
        Vector3 spawnPosition,
        AttackableHealth selectedTarget)
    {
        GameObject shardObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    shardPrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                )
                : Instantiate(
                    shardPrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                );

        if (shardObject == null)
            return;

        IceWandProjectile shard =
            shardObject.GetComponent<IceWandProjectile>();

        if (shard != null)
        {
            shard.InitializeShard(
                selectedTarget,
                damage * shardDamageMultiplier * whirlwindDamageMultiplier
            );
        }
        else
        {
            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.ReturnObject(shardObject);
            else
                Destroy(shardObject);
        }
    }

    private void ApplyFrozenShatter()
    {
        if (target == null || !target.IsAlive)
            return;

        target.ApplyStun(freezeDuration);

        IceFreezeEffect freezeEffect =
            target.GetComponent<IceFreezeEffect>();

        if (freezeEffect == null)
            freezeEffect = target.gameObject.AddComponent<IceFreezeEffect>();

        freezeEffect.Configure(
            target,
            freezeDuration,
            frozenShatterEnabled ? shardPrefab : null,
            frozenShatterEnabled ? shardCount : 0,
            shardRadius,
            frozenShatterEnabled
                ? damage * shardDamageMultiplier * whirlwindDamageMultiplier
                : 0f
        );
    }

    public void ApplyWhirlwindBuff(
        float projectileSpeedBonus,
        float projectileDamageBonus,
        float aoeBonus)
    {
        whirlwindSpeedMultiplier = Mathf.Max(0.1f, projectileSpeedBonus);
        whirlwindDamageMultiplier = Mathf.Max(0.1f, projectileDamageBonus);
    }

    public void RemoveWhirlwindBuff()
    {
        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
    }

    private void RotateTowardsTarget(Vector3 direction)
    {
        if (direction.sqrMagnitude <= 0f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void ReturnToPool()
    {
        target = null;
        damage = 0f;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        nearbyTargets.Clear();

        if (pooledObject != null)
        {
            pooledObject.ReturnToPool();
        }
        else if (ObjectPoolManager.Instance != null)
        {
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}