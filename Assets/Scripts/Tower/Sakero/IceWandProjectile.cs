
using UnityEngine;

public class IceWandProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float hitDistance = 0.15f;

    [Header("Ice Effect")]
    [SerializeField, Range(0f, 1f)] private float slowMultiplier = 0.5f;
    [SerializeField] private float slowDuration = 3f;

    private AttackableHealth target;
    private float damage;
    private Vector3 currentDirection;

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

    private PooledObject pooledObject;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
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

        SetInitialDirection();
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

        SetInitialDirection();
    }

    private void SetInitialDirection()
    {
        if (IsValidTarget(target))
        {
            Vector3 direction = target.transform.position - transform.position;
            direction.z = 0f;

            if (direction.sqrMagnitude > 0f)
                currentDirection = direction.normalized;
        }
        else
        {
            currentDirection = transform.right;
        }
    }

    private void OnEnable()
    {
        // Prevent stale direction when reused from the pool.
        currentDirection = transform.right;
    }

    private void Update()
    {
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

        transform.position += currentDirection * (speed * Time.deltaTime);
    }

    private AttackableHealth FindNearestTarget()
    {
        AttackableHealth nearestTarget = null;
        float nearestDistance = float.MaxValue;

        foreach (AttackableHealth candidate in AttackableTargetRegistry.Targets)
        {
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

        AttackableSlow slow = target.GetComponent<AttackableSlow>();

        float finalDamage = damage;

        if (slow != null)
        {
            if (deepFreezeEnabled && !isShard)
            {
                slow.ApplyStackingSlow(
                    slowMultiplierPerHit,
                    minimumSlowMultiplier,
                    slowDuration
                );

                float slowAmount = 1f - slow.CurrentSpeedMultiplier;

                finalDamage *= 1f +
                    slowAmount * bonusDamageAtFullSlow;
            }
            else
            {
                slow.ApplySlow(slowMultiplier, slowDuration);
            }
        }

        target.TakeDamage(finalDamage);

        if (frozenShatterEnabled &&
            !isShard &&
            slow != null &&
            slow.IsSlowed &&
            Random.value <= freezeChance &&
            target.IsAlive)
        {
            target.ApplyStun(freezeDuration);

            IceFreezeEffect freezeEffect =
                target.GetComponent<IceFreezeEffect>();

            if (freezeEffect == null)
                freezeEffect = target.gameObject.AddComponent<IceFreezeEffect>();

            freezeEffect.Configure(
                target,
                freezeDuration,
                shardPrefab,
                shardCount,
                shardRadius,
                damage * shardDamageMultiplier
            );
        }

        ReturnToPool();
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
