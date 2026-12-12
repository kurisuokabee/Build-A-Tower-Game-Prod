using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class WindProjectile : MonoBehaviour, IWhirlwindAffectable
{
    private static readonly List<Collider2D> explosionHitBuffer = new(32);

    [Header("Movement")]
    [SerializeField] private float speed = 8f;
    [SerializeField] private float lifetime = 4f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 360f;

    [Header("Explosion")]
    [SerializeField] private float explosionRadius = 2f;
    [SerializeField] private GameObject explosionEffectPrefab;
    [SerializeField] private Color explosionParticleColor = Color.cyan;
    [SerializeField] private Color explosionRingColor = Color.cyan;

    [Header("Storm")]
    [SerializeField] private float stormSplitTime = 2f;
    [SerializeField] private float stormSplitAngle = 25f;
    [SerializeField] private float stormDamageMultiplier = 0.5f;
    [SerializeField] private float stormExplosionRadiusMultiplier = 0.75f;
    [SerializeField] private float stormScaleMultiplier = 0.7f;

    private Rigidbody2D rb;
    private Vector3 baseScale;

    private AttackableHealth target;
    private TowerSection tower;
    private WindProjectile sourcePrefab;
    private float damage;
    private float lifetimeTimer;

    private bool hasExploded;
    private bool canSplit;
    private bool hasSplit;
    private bool isSmallerProjectile;

    private Vector2 direction;
    private WhirlwindTowerBehaviour whirlwindOwner;
    private readonly HashSet<AttackableHealth> damagedTargets = new();

    private float speedMultiplier = 1f;
    private float damageMultiplier = 1f;
    private float explosionRadiusBonus;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);
        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        transform.localScale = baseScale;
        transform.rotation = Quaternion.identity;

        speedMultiplier = 1f;
        damageMultiplier = 1f;
        explosionRadiusBonus = 0f;

        whirlwindOwner = null;
        sourcePrefab = null;
        damagedTargets.Clear();
        target = null;
        tower = null;
        hasExploded = false;
        canSplit = false;
        hasSplit = false;
        isSmallerProjectile = false;
    }

    public void Initialize(
        AttackableHealth newTarget,
        TowerSection newTower,
        float newDamage,
        Vector2 newDirection,
        TowerSectionUpgradeTree.UpgradeChoice branch,
        TowerSectionUpgradeTree.UpgradeChoice specialization,
        WhirlwindTowerBehaviour owner,
        WindProjectile prefabReference = null)
    {
        InitializeInternal(
            newTarget,
            newTower,
            newDamage,
            newDirection,
            owner,
            prefabReference,
            branch == TowerSectionUpgradeTree.UpgradeChoice.Left &&
            specialization == TowerSectionUpgradeTree.UpgradeChoice.Left2,
            false
        );
    }

    private void InitializeInternal(
        AttackableHealth newTarget,
        TowerSection newTower,
        float newDamage,
        Vector2 newDirection,
        WhirlwindTowerBehaviour owner,
        WindProjectile prefabReference,
        bool enableStorm,
        bool smallerProjectile)
    {
        target = newTarget;
        tower = newTower;
        damage = newDamage;
        whirlwindOwner = owner;
        sourcePrefab = prefabReference;
        direction = newDirection.normalized;

        lifetimeTimer = lifetime;
        hasExploded = false;
        canSplit = enableStorm;
        hasSplit = false;
        isSmallerProjectile = smallerProjectile;

        damagedTargets.Clear();

        speedMultiplier = 1f;
        damageMultiplier = 1f;
        explosionRadiusBonus = 0f;

        if (isSmallerProjectile)
        {
            damage *= stormDamageMultiplier;
            transform.localScale = baseScale * Mathf.Max(0.1f, stormScaleMultiplier);
        }
        else
        {
            transform.localScale = baseScale;
        }

        transform.rotation = Quaternion.identity;
        rb.linearVelocity =
            direction * speed * TowerUtilities.CurrentBlissSpeedScale;
        rb.angularVelocity = 0f;

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void Update()
    {
        if (hasExploded)
            return;

        float scaledDeltaTime =
            Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        if (!Mathf.Approximately(rotationSpeed, 0f))
            transform.Rotate(0f, 0f, rotationSpeed * scaledDeltaTime);

        lifetimeTimer -= scaledDeltaTime;

        if (canSplit &&
            !hasSplit &&
            lifetimeTimer <= lifetime - stormSplitTime)
        {
            SplitIntoSmallerProjectiles();
        }

        if (lifetimeTimer <= 0f)
            Explode();
    }

    private void FixedUpdate()
    {
        if (hasExploded)
            return;

        rb.linearVelocity =
            direction * speed * speedMultiplier *
            TowerUtilities.CurrentBlissSpeedScale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasExploded)
            return;

        AttackableHealth health =
            other.GetComponentInParent<AttackableHealth>();

        if (health == null ||
            !health.IsAlive ||
            tower == null ||
            !tower.CanTarget(health))
        {
            return;
        }

        Explode();
    }

    private void SplitIntoSmallerProjectiles()
    {
        if (hasSplit || isSmallerProjectile)
            return;

        hasSplit = true;

        if (ObjectPoolManager.Instance == null || sourcePrefab == null)
            return;

        Vector2 leftDirection =
            Quaternion.Euler(0f, 0f, stormSplitAngle) * direction;

        Vector2 rightDirection =
            Quaternion.Euler(0f, 0f, -stormSplitAngle) * direction;

        SpawnSmallerProjectile(leftDirection);
        SpawnSmallerProjectile(rightDirection);
    }

    private void SpawnSmallerProjectile(Vector2 newDirection)
    {
        GameObject projectileObject =
            ObjectPoolManager.Instance.GetObject(
                sourcePrefab.gameObject,
                transform.position,
                Quaternion.identity
            );

        if (projectileObject == null)
            return;

        WindProjectile projectile =
            projectileObject.GetComponent<WindProjectile>();

        if (projectile == null)
        {
            ObjectPoolManager.Instance.ReturnObject(projectileObject);
            return;
        }

        projectile.InitializeInternal(
            target,
            tower,
            damage,
            newDirection,
            whirlwindOwner,
            sourcePrefab,
            false,
            true
        );
    }

    private void Explode()
    {
        if (hasExploded)
            return;

        hasExploded = true;
        rb.linearVelocity = Vector2.zero;

        bool killedAnEntity = DamageTargetsInRange();

        float finalRadius = GetExplosionRadius();

        if (explosionEffectPrefab != null &&
            ObjectPoolManager.Instance != null)
        {
            GameObject effect =
                ObjectPoolManager.Instance.GetObject(
                    explosionEffectPrefab,
                    transform.position,
                    Quaternion.identity
                );

            if (effect != null)
            {
                ExplosionEffect explosion =
                    effect.GetComponent<ExplosionEffect>();

                if (explosion != null)
                {
                    explosion.Play(
                        finalRadius,
                        explosionParticleColor,
                        explosionRingColor,
                        "WhirlwindExplosion"
                    );
                }
                else
                {
                    ObjectPoolManager.Instance.ReturnObject(effect);
                }
            }
        }

        if (killedAnEntity)
            SpawnWhirlwind();

        ReturnToPool();
    }

    private bool DamageTargetsInRange()
    {
        bool killedAnEntity = false;

        float radius = GetExplosionRadius();
        explosionHitBuffer.Clear();

        int hitCount = Physics2D.OverlapCircle(
            transform.position,
            radius,
            ContactFilter2D.noFilter,
            explosionHitBuffer
        );

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = explosionHitBuffer[i];

            if (hit == null)
                continue;

            AttackableHealth health =
                hit.GetComponentInParent<AttackableHealth>();

            if (health == null ||
                !health.IsAlive ||
                !health.CanTakeDamage ||
                damagedTargets.Contains(health) ||
                tower == null ||
                !tower.CanTarget(health))
            {
                continue;
            }

            damagedTargets.Add(health);

            bool targetDied = false;

            void HandleTargetDeath()
            {
                targetDied = true;
            }

            health.OnDied += HandleTargetDeath;

            tower.ApplyWandImpact(health);

            tower.ApplyDamageToTarget(
                health,
                damage * damageMultiplier
            );

            health.OnDied -= HandleTargetDeath;

            if (targetDied)
                killedAnEntity = true;
        }

        return killedAnEntity;
    }

    private float GetExplosionRadius()
    {
        float radius = explosionRadius + explosionRadiusBonus;

        if (isSmallerProjectile)
            radius *= stormExplosionRadiusMultiplier;

        return Mathf.Max(0.1f, radius);
    }

    public void ApplyWhirlwindBuff(
        float projectileSpeedBonus,
        float projectileDamageBonus,
        float aoeBonus)
    {
        if (hasExploded)
            return;

        speedMultiplier = Mathf.Max(0.1f, projectileSpeedBonus);
        damageMultiplier = Mathf.Max(0.1f, projectileDamageBonus);
        explosionRadiusBonus = Mathf.Max(0f, aoeBonus);

        rb.linearVelocity =
            direction * speed * speedMultiplier *
            TowerUtilities.CurrentBlissSpeedScale;
    }

    public void RemoveWhirlwindBuff()
    {
        if (hasExploded)
            return;

        speedMultiplier = 1f;
        damageMultiplier = 1f;
        explosionRadiusBonus = 0f;

        rb.linearVelocity =
            direction * speed * TowerUtilities.CurrentBlissSpeedScale;
    }

    private void SpawnWhirlwind()
    {
        if (whirlwindOwner == null)
            return;

        whirlwindOwner.TrySpawnWhirlwind(transform.position);
    }

    public void ClearWhirlwindExplosionBonus()
    {
        explosionRadiusBonus = 0f;
    }

    private void ReturnToPool()
    {
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            explosionRadius + explosionRadiusBonus
        );
    }
}