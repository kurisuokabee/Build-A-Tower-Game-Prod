using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class CannonProjectile : MonoBehaviour, IWhirlwindAffectable
{
    [Header("Movement")]
    [SerializeField] private float launchSpeed = 8f;
    [SerializeField] private float despawnTime = 4f;

    [Header("Trebuchet Shards")]
    [SerializeField] private float shardSpeed = 7f;
    [SerializeField] private float shardLifetime = 1.5f;

    [Header("Explosion")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private Color explosionParticleColor = Color.cyan;
    [SerializeField] private Color explosionRingColor = Color.cyan;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private float originalGravityScale;
    private float activeBaseGravityScale;
    private float appliedBlissScale = 1f;

    private TowerSection towerSection;

    private float damage;
    private float areaOfEffect;
    private float lifetime;
    private float flightTime;
    private float stunDuration;

    private float clusterDamageMultiplier;
    private float clusterExplosionMultiplier;
    private float clusterSpread;
    private float shardDamageMultiplier;

    private float whirlwindSpeedMultiplier = 1f;
    private float whirlwindDamageMultiplier = 1f;
    private float whirlwindExplosionRadiusBonus;

    private Vector2 destination;

    private GameObject projectilePrefab;

    private bool initialized;
    private bool hasExploded;
    private bool hasSplit;

    private bool isMissile;
    private bool isCluster;
    private bool isTrebuchet;
    private bool isTrebuchetII;
    private bool isShard;
    private bool isBombardment;
    private bool autoExplodeAtDestination;

    private AttackableHealth assignedTarget;
    private AttackableHealth ignoredTarget;

    private readonly List<AttackableHealth> targetSnapshot =
        new List<AttackableHealth>(64);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalGravityScale = rb.gravityScale;
        activeBaseGravityScale = originalGravityScale;
    }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);

        if (rb == null)
            return;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.gravityScale = originalGravityScale;
        activeBaseGravityScale = originalGravityScale;
        appliedBlissScale = 1f;

        initialized = false;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;
    }

    public void Initialize(
        AttackableHealth target,
        GameObject projectilePrefab,
        float damage,
        float aoe,
        bool missile,
        bool cluster,
        bool trebuchet,
        bool trebuchetII,
        float stunDuration,
        float clusterDamageMultiplier,
        float clusterExplosionMultiplier,
        float clusterSpread,
        float shardDamageMultiplier,
        bool bombardment,
        TowerSection towerSection)
    {
        ResetProjectile();

        if (target == null ||
            !target.gameObject.activeInHierarchy ||
            !target.IsAlive ||
            (towerSection != null && !towerSection.CanTarget(target)))
        {
            ReturnToPool();
            return;
        }

        this.projectilePrefab = projectilePrefab;
        this.damage = damage;
        areaOfEffect = aoe;

        isMissile = missile;
        isCluster = cluster;
        isTrebuchet = trebuchet;
        isTrebuchetII = trebuchetII;
        isBombardment = bombardment;

        this.towerSection = towerSection;

        assignedTarget = target;

        this.stunDuration = stunDuration;

        this.clusterDamageMultiplier = clusterDamageMultiplier;
        this.clusterExplosionMultiplier = clusterExplosionMultiplier;
        this.clusterSpread = clusterSpread;
        this.shardDamageMultiplier = shardDamageMultiplier;

        destination = target.transform.position;

        Launch(destination, isMissile);

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void Launch(Vector2 targetPosition, bool straight)
    {
        lifetime = 0f;

        Vector2 startPosition = rb.position;
        Vector2 direction = targetPosition - startPosition;

        float effectiveSpeed = launchSpeed * whirlwindSpeedMultiplier;

        flightTime = Mathf.Max(
            direction.magnitude / Mathf.Max(effectiveSpeed, 0.01f),
            0.5f
        );

        destination = targetPosition;

        if (straight)
        {
            activeBaseGravityScale = 0f;
            rb.gravityScale = 0f;
            rb.linearVelocity = direction.normalized * effectiveSpeed;
        }
        else
        {
            activeBaseGravityScale = originalGravityScale;
            rb.gravityScale = originalGravityScale;

            float gravity =
                Physics2D.gravity.y * activeBaseGravityScale;

            Vector2 velocity = new Vector2(
                direction.x / flightTime,
                (direction.y -
                 0.5f * gravity * flightTime * flightTime)
                / flightTime
            );

            rb.linearVelocity = velocity * whirlwindSpeedMultiplier;
        }

        appliedBlissScale = 1f;
        SyncBlissPhysicsScale();

        initialized = true;
    }

    private void SyncBlissPhysicsScale()
    {
        float blissScale = TowerUtilities.CurrentBlissSpeedScale;

        if (!Mathf.Approximately(blissScale, appliedBlissScale))
        {
            float ratio = blissScale / Mathf.Max(0.0001f, appliedBlissScale);
            rb.linearVelocity *= ratio;
            appliedBlissScale = blissScale;
        }

        rb.gravityScale = activeBaseGravityScale * blissScale * blissScale;
    }

    private void ResetProjectile()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.gravityScale = originalGravityScale;
        activeBaseGravityScale = originalGravityScale;
        appliedBlissScale = 1f;

        lifetime = 0f;
        flightTime = 0f;

        initialized = false;
        hasExploded = false;
        hasSplit = false;

        isMissile = false;
        isCluster = false;
        isTrebuchet = false;
        isTrebuchetII = false;
        isShard = false;
        isBombardment = false;
        autoExplodeAtDestination = false;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;

        projectilePrefab = null;
        towerSection = null;

        assignedTarget = null;
        ignoredTarget = null;
    }

    private void Update()
    {
        if (!initialized || hasExploded)
            return;

        lifetime += Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        RotateTowardsTarget();

        if (isCluster && !hasSplit &&
            lifetime >= flightTime * 0.5f)
        {
            SplitCluster();
            return;
        }

        if (autoExplodeAtDestination && lifetime >= flightTime)
        {
            Explode();
            return;
        }

        if (lifetime >= (isShard ? shardLifetime : despawnTime))
            ReturnToPool();
    }

    private void FixedUpdate()
    {
        if (!initialized || hasExploded)
            return;

        SyncBlissPhysicsScale();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized || hasExploded)
            return;

        AttackableHealth target =
            other.GetComponentInParent<AttackableHealth>();

        if (isBombardment)
        {
            if (target == null || target != assignedTarget)
                return;
        }
        else if (!IsValidTarget(other))
        {
            return;
        }

        if (isShard)
        {
            HitWithShard(other);
            return;
        }

        if (isTrebuchet)
        {
            HitWithTrebuchet(other);
            return;
        }

        Explode();
    }

    private bool IsValidTarget(Collider2D other)
    {
        return other.GetComponentInParent<AttackableHealth>() != null ||
               other.CompareTag("Debris") ||
               other.transform.root.CompareTag("Debris");
    }

    private void Explode()
    {
        if (hasExploded)
            return;

        hasExploded = true;
        initialized = false;

        float finalDamage = damage * whirlwindDamageMultiplier;

        float finalRadius = Mathf.Max(
            0.1f,
            areaOfEffect + whirlwindExplosionRadiusBonus
        );

        DamageAllInRange(
            transform.position,
            finalRadius,
            finalDamage
        );

        if (explosionPrefab != null &&
            ObjectPoolManager.Instance != null)
        {
            GameObject explosion = ObjectPoolManager.Instance.GetObject(
                explosionPrefab,
                transform.position,
                Quaternion.identity
            );

            if (explosion != null)
            {
                ExplosionEffect effect =
                    explosion.GetComponent<ExplosionEffect>();

                if (effect != null)
                {
                    effect.Play(
                        finalRadius,
                        explosionParticleColor,
                        explosionRingColor
                    );
                }
                else
                {
                    ObjectPoolManager.Instance.ReturnObject(explosion);
                }
            }
        }

        ReturnToPool();
    }

    private void DamageAllInRange(
        Vector2 center,
        float radius,
        float damageAmount)
    {
        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        targetSnapshot.Clear();

        for (int i = 0; i < targets.Count; i++)
        {
            targetSnapshot.Add(targets[i]);
        }

        float radiusSquared = radius * radius;

        for (int i = targetSnapshot.Count - 1; i >= 0; i--)
        {
            AttackableHealth target = targetSnapshot[i];

            if (target == null ||
                !target.gameObject.activeInHierarchy ||
                !target.IsAlive ||
                (towerSection != null && !towerSection.CanTarget(target)))
            {
                continue;
            }

            Vector2 offset =
                (Vector2)target.transform.position - center;

            if (offset.sqrMagnitude > radiusSquared)
                continue;

            ApplyWandImpact(target);

            if (target != null && target.IsAlive)
            {
                if (towerSection != null)
                    towerSection.ApplyDamageToTarget(target, damageAmount);
                else
                    target.TakeDamage(damageAmount);
            }
        }
    }

    private void ApplyWandImpact(AttackableHealth target)
    {
        if (target == null || !target.IsAlive)
            return;

        towerSection?.ApplyWandImpact(target);
    }

    private void SplitCluster()
    {
        if (hasSplit || hasExploded)
            return;

        hasSplit = true;
        initialized = false;

        Vector2 splitPosition = transform.position;

        Vector2[] directions =
        {
            Vector2.up,
            Vector2.down,
            Vector2.left,
            Vector2.right
        };

        for (int i = 0; i < directions.Length; i++)
        {
            Vector2 childDestination =
                destination + directions[i] * clusterSpread;

            SpawnClusterChild(
                splitPosition,
                childDestination
            );
        }

        ReturnToPool();
    }

    private void SpawnClusterChild(
        Vector2 startPosition,
        Vector2 childDestination)
    {
        CannonProjectile child = GetPooledProjectile(startPosition);

        if (child == null)
            return;

        Sprite childSprite = spriteRenderer != null
            ? spriteRenderer.sprite
            : null;

        child.InitializeClusterChild(
            childDestination,
            projectilePrefab,
            damage * clusterDamageMultiplier,
            areaOfEffect * clusterExplosionMultiplier,
            isMissile,
            towerSection,
            childSprite
        );
    }

    private void InitializeClusterChild(
        Vector2 targetPosition,
        GameObject prefab,
        float childDamage,
        float childAOE,
        bool straight,
        TowerSection towerSection,
        Sprite childSprite)
    {
        ResetProjectile();

        projectilePrefab = prefab;
        damage = childDamage;
        areaOfEffect = childAOE;
        this.towerSection = towerSection;

        if (spriteRenderer != null && childSprite != null)
            spriteRenderer.sprite = childSprite;

        autoExplodeAtDestination = true;

        Launch(targetPosition, straight);

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void HitWithTrebuchet(Collider2D other)
    {
        if (hasExploded)
            return;

        hasExploded = true;
        initialized = false;

        AttackableHealth target =
            other.GetComponentInParent<AttackableHealth>();

        if (target != null &&
            towerSection != null &&
            !towerSection.CanTarget(target))
        {
            ReturnToPool();
            return;
        }

        if (target != null && target.IsAlive)
        {
            ApplyWandImpact(target);

            if (target.IsAlive)
            {
                float finalDamage =
                    damage * whirlwindDamageMultiplier;

                if (towerSection != null)
                    towerSection.ApplyDamageToTarget(target, finalDamage);
                else
                    target.TakeDamage(finalDamage);

                if (target.IsAlive)
                    target.ApplyStun(stunDuration);

                Debug.Log(
                    $"[Trebuchet] Hit {target.name}. Stunned for {stunDuration}s.",
                    this
                );
            }
        }

        if (isTrebuchetII)
            SpawnTrebuchetShards(transform.position, target);

        ReturnToPool();
    }

    private void SpawnTrebuchetShards(
        Vector2 position,
        AttackableHealth originalTarget)
    {
        Vector2[] directions =
        {
            Vector2.up,
            Vector2.down,
            Vector2.left,
            Vector2.right
        };

        for (int i = 0; i < directions.Length; i++)
        {
            CannonProjectile shard = GetPooledProjectile(position);

            if (shard == null)
            {
                Debug.LogWarning(
                    $"[Trebuchet II] Failed to spawn shard {i + 1}.",
                    this
                );

                continue;
            }

            shard.InitializeShard(
                directions[i],
                projectilePrefab,
                damage * shardDamageMultiplier,
                stunDuration,
                originalTarget,
                towerSection
            );
        }

        Debug.Log("[Trebuchet II] Spawned shards.", this);
    }

    private void InitializeShard(
        Vector2 direction,
        GameObject prefab,
        float shardDamage,
        float stun,
        AttackableHealth originalTarget,
        TowerSection towerSection)
    {
        ResetProjectile();

        projectilePrefab = prefab;
        damage = shardDamage;
        stunDuration = stun;
        ignoredTarget = originalTarget;
        this.towerSection = towerSection;

        isShard = true;

        activeBaseGravityScale = 0f;
        rb.gravityScale = 0f;
        rb.linearVelocity =
            direction.normalized * shardSpeed * whirlwindSpeedMultiplier;

        appliedBlissScale = 1f;
        SyncBlissPhysicsScale();

        initialized = true;

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void HitWithShard(Collider2D other)
    {
        if (hasExploded)
            return;

        AttackableHealth target =
            other.GetComponentInParent<AttackableHealth>();

        if (target != null &&
            towerSection != null &&
            !towerSection.CanTarget(target))
        {
            ReturnToPool();
            return;
        }

        if (target != null && target == ignoredTarget)
            return;

        hasExploded = true;
        initialized = false;

        if (target != null && target.IsAlive)
        {
            ApplyWandImpact(target);

            if (target.IsAlive)
            {
                float finalDamage =
                    damage * whirlwindDamageMultiplier;

                if (towerSection != null)
                    towerSection.ApplyDamageToTarget(target, finalDamage);
                else
                    target.TakeDamage(finalDamage);

                if (target.IsAlive)
                    target.ApplyStun(stunDuration);
            }
        }

        ReturnToPool();
    }

    private CannonProjectile GetPooledProjectile(Vector2 position)
    {
        if (ObjectPoolManager.Instance == null ||
            projectilePrefab == null)
        {
            return null;
        }

        GameObject projectileObject =
            ObjectPoolManager.Instance.GetObject(
                projectilePrefab,
                position,
                Quaternion.identity
            );

        if (projectileObject == null)
            return null;

        CannonProjectile projectile =
            projectileObject.GetComponent<CannonProjectile>();

        if (projectile == null)
        {
            Debug.LogError(
                "Pooled Cannon projectile is missing CannonProjectile."
            );

            ObjectPoolManager.Instance.ReturnObject(projectileObject);
            return null;
        }

        return projectile;
    }

    private void RotateTowardsTarget()
    {
        Vector2 direction = rb.linearVelocity;

        if (direction.sqrMagnitude <= 0.000001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        rb.rotation = angle;
    }

    public void ApplyWhirlwindBuff(
        float speedMultiplier,
        float damageMultiplier,
        float explosionRadiusBonus)
    {
        if (!initialized)
            return;

        float newSpeedMultiplier = Mathf.Max(1f, speedMultiplier);

        float speedRatio =
            newSpeedMultiplier / whirlwindSpeedMultiplier;

        whirlwindSpeedMultiplier = newSpeedMultiplier;
        whirlwindDamageMultiplier = Mathf.Max(1f, damageMultiplier);
        whirlwindExplosionRadiusBonus = Mathf.Max(0f, explosionRadiusBonus);

        rb.linearVelocity *= speedRatio;
    }

    public void RemoveWhirlwindBuff()
    {
        if (!initialized)
            return;

        float speedRatio = 1f / whirlwindSpeedMultiplier;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;

        rb.linearVelocity *= speedRatio;
    }

    private void ReturnToPool()
    {
        initialized = false;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.gravityScale = originalGravityScale;
        activeBaseGravityScale = originalGravityScale;
        appliedBlissScale = 1f;

        PooledObject pooledObject = GetComponent<PooledObject>();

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