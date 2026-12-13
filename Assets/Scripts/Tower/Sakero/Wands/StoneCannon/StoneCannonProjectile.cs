using System.Collections.Generic;
using UnityEngine;

public class StoneCannonProjectile : MonoBehaviour, IWhirlwindAffectable
{
    [Header("Projectile Settings")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float hitDistance = 0.2f;
    [SerializeField] private float lifetime = 5f;

    [Header("Performance")]
    [SerializeField, Min(0.01f)]
    private float collisionCheckInterval = 0.04f;

    [Header("Launch Delay")]
    [SerializeField, Min(0f)]
    private float launchDelay = 0.3f;

    private float launchTimer;
    private bool hasLaunched;

    private float damage;
    private float currentSpeed;
    private float initializationSpeedMultiplier = 1f;
    private Vector3 currentDirection;
    private bool canPierce = true;

    private float lifetimeTimer;
    private float collisionCheckTimer;

    private Vector3 lastCheckedPosition;

    private float whirlwindSpeedMultiplier = 1f;
    private float whirlwindDamageMultiplier = 1f;

    private readonly HashSet<AttackableHealth> hitTargets = new();

    private PooledObject pooledObject;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);

        damage = 0f;
        currentDirection = transform.right;
        initializationSpeedMultiplier = 1f;
        currentSpeed = speed;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        lifetimeTimer = 0f;
        collisionCheckTimer = 0f;

        lastCheckedPosition = transform.position;

        launchTimer = 0f;
        hasLaunched = false;
        canPierce = true;

        hitTargets.Clear();

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);
    }

    public void Initialize(
        AttackableHealth newTarget,
        float newDamage,
        float speedMultiplier,
        float delay,
        bool allowPierce = true)
    {
        damage = newDamage;
        initializationSpeedMultiplier = speedMultiplier;
        canPierce = allowPierce;

        UpdateCurrentSpeed();

        launchDelay = delay;

        if (newTarget != null)
        {
            Vector3 direction =
                newTarget.transform.position - transform.position;

            direction.z = 0f;

            if (direction.sqrMagnitude > 0f)
                currentDirection = direction.normalized;
        }

        RotateTowardsDirection();
        lastCheckedPosition = transform.position;

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void UpdateCurrentSpeed()
    {
        currentSpeed =
            speed *
            initializationSpeedMultiplier *
            whirlwindSpeedMultiplier;
    }

    private void Update()
    {
        float scaledDeltaTime = Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        if (!hasLaunched)
        {
            launchTimer += scaledDeltaTime;

            if (launchTimer < launchDelay)
                return;

            hasLaunched = true;

            if (launchDelay > 0f)
            {
                SoundFXManager.Instance?.PlaySound(
                    "SuperSonicStoneAttack", 0.5f, 0.2f, 160
                );
            }
        }

        lifetimeTimer += scaledDeltaTime;

        if (lifetimeTimer >= lifetime)
        {
            ReturnToPool();
            return;
        }

        transform.position +=
            currentDirection * (currentSpeed * scaledDeltaTime);

        RotateTowardsDirection();

        collisionCheckTimer += Time.deltaTime;

        if (collisionCheckTimer >= collisionCheckInterval)
        {
            CheckForHits(
                lastCheckedPosition,
                transform.position
            );

            lastCheckedPosition = transform.position;
            collisionCheckTimer = 0f;
        }
    }

    private void CheckForHits(
        Vector3 previousPosition,
        Vector3 currentPosition)
    {
        Vector2 start = previousPosition;
        Vector2 end = currentPosition;

        Vector2 segment = end - start;
        float segmentLengthSquared = segment.sqrMagnitude;

        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        AttackableHealth closestHit = null;
        float closestT = float.MaxValue;

        for (int i = targets.Count - 1; i >= 0; i--)
        {
            if (i >= targets.Count)
                continue;

            AttackableHealth candidate = targets[i];

            if (!IsValidTarget(candidate) ||
                hitTargets.Contains(candidate))
                continue;

            Collider2D targetCollider =
                AttackableTargetRegistry.GetCollider(candidate);

            Vector2 targetPosition = targetCollider != null
                ? targetCollider.bounds.center
                : candidate.transform.position;

            float t = segmentLengthSquared > 0f
                ? Mathf.Clamp01(
                    Vector2.Dot(targetPosition - start, segment) /
                    segmentLengthSquared
                )
                : 0f;

            Vector2 closestPoint = start + segment * t;

            float collisionRadius = hitDistance;

            if (targetCollider != null)
            {
                collisionRadius +=
                    targetCollider.bounds.extents.magnitude;
            }

            if ((targetPosition - closestPoint).sqrMagnitude >
                collisionRadius * collisionRadius)
                continue;

            if (!canPierce)
            {
                if (t < closestT)
                {
                    closestT = t;
                    closestHit = candidate;
                }

                continue;
            }

            hitTargets.Add(candidate);

            candidate.TakeDamage(
                damage * whirlwindDamageMultiplier
            );
        }

        if (!canPierce && closestHit != null)
        {
            hitTargets.Add(closestHit);

            closestHit.TakeDamage(
                damage * whirlwindDamageMultiplier
            );

            ReturnToPool();
        }
    }

    private bool IsValidTarget(AttackableHealth candidate)
    {
        return candidate != null &&
               candidate.gameObject.activeInHierarchy &&
               candidate.IsAlive &&
               candidate.CanTakeDamage;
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

        UpdateCurrentSpeed();
    }

    public void RemoveWhirlwindBuff()
    {
        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        UpdateCurrentSpeed();
    }

    private void RotateTowardsDirection()
    {
        if (currentDirection.sqrMagnitude <= 0f)
            return;

        float angle = Mathf.Atan2(
            currentDirection.y,
            currentDirection.x
        ) * Mathf.Rad2Deg;

        transform.rotation =
            Quaternion.Euler(0f, 0f, angle);
    }

    private void ReturnToPool()
    {
        hitTargets.Clear();

        damage = 0f;
        initializationSpeedMultiplier = 1f;
        currentSpeed = speed;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        launchTimer = 0f;
        hasLaunched = false;
        canPierce = true;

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