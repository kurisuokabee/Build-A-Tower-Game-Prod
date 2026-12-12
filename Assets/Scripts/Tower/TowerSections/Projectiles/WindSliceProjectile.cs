using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class WindSliceProjectile : MonoBehaviour, IWhirlwindAffectable
{
    private static readonly List<Collider2D> explosionHitBuffer = new(32);

    [Header("Movement")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 4f;

    [Header("Rotation")]
    [SerializeField] private float rotationOffset = 0f;

    [Header("Explosion")]
    [SerializeField] private float explosionRadius = 2f;
    [SerializeField] private GameObject explosionEffectPrefab;
    [SerializeField] private Color explosionParticleColor = Color.cyan;
    [SerializeField] private Color explosionRingColor = Color.cyan;

    private Rigidbody2D rb;

    private AttackableHealth target;
    private TowerSection tower;
    private WhirlwindTowerBehaviour whirlwindOwner;

    private float damage;
    private float lifetimeTimer;

    private Vector2 direction;

    private bool initialized;
    private bool hasExploded;

    private readonly HashSet<AttackableHealth> damagedTargets = new();

    private float speedMultiplier = 1f;
    private float damageMultiplier = 1f;
    private float explosionRadiusBonus;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);
        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);

        initialized = false;
        hasExploded = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        transform.rotation = Quaternion.identity;

        target = null;
        tower = null;
        whirlwindOwner = null;

        damagedTargets.Clear();

        speedMultiplier = 1f;
        damageMultiplier = 1f;
        explosionRadiusBonus = 0f;
    }

    public void Initialize(
        AttackableHealth newTarget,
        TowerSection newTower,
        float newDamage,
        Vector2 newDirection,
        TowerSectionUpgradeTree.UpgradeChoice branch,
        TowerSectionUpgradeTree.UpgradeChoice specialization,
        WhirlwindTowerBehaviour owner)
    {
        target = newTarget;
        tower = newTower;
        damage = newDamage;
        whirlwindOwner = owner;

        direction = newDirection.normalized;

        lifetimeTimer = lifetime;

        initialized = true;
        hasExploded = false;

        damagedTargets.Clear();

        speedMultiplier = 1f;
        damageMultiplier = 1f;
        explosionRadiusBonus = 0f;

        rb.linearVelocity =
            direction * speed * TowerUtilities.CurrentBlissSpeedScale;
        rb.angularVelocity = 0f;

        RotateTowardsDirection(direction);

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void RotateTowardsDirection(Vector2 travelDirection)
    {
        if (travelDirection.sqrMagnitude <= 0.0001f)
            return;

        float angle =
            Mathf.Atan2(travelDirection.y, travelDirection.x) *
            Mathf.Rad2Deg +
            rotationOffset;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        if (rb != null)
            rb.rotation = angle;
    }

    private void Update()
    {
        if (!initialized || hasExploded)
            return;

        lifetimeTimer -= Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        if (lifetimeTimer <= 0f)
            Explode();
    }

    private void FixedUpdate()
    {
        if (!initialized || hasExploded)
            return;

        rb.linearVelocity =
            direction * speed * speedMultiplier *
            TowerUtilities.CurrentBlissSpeedScale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized || hasExploded)
            return;

        AttackableHealth health =
            other.GetComponentInParent<AttackableHealth>();

        if (health == null ||
            !health.isActiveAndEnabled ||
            !health.IsAlive ||
            !health.CanTakeDamage ||
            tower == null ||
            !tower.CanTarget(health) ||
            damagedTargets.Contains(health))
        {
            return;
        }

        HitTarget(health);
    }

    private void HitTarget(AttackableHealth health)
    {
        if (health == null ||
            !health.IsAlive ||
            !damagedTargets.Add(health))
        {
            return;
        }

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
            SpawnWhirlwind();
    }

    private void Explode()
    {
        if (!initialized || hasExploded)
            return;

        hasExploded = true;
        rb.linearVelocity = Vector2.zero;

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

        DamageTargetsInExplosion(finalRadius);

        ReturnToPool();
    }

    private void DamageTargetsInExplosion(float radius)
    {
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
                !health.isActiveAndEnabled ||
                !health.IsAlive ||
                !health.CanTakeDamage ||
                tower == null ||
                !tower.CanTarget(health) ||
                damagedTargets.Contains(health))
            {
                continue;
            }

            HitTarget(health);
        }
    }

    private float GetExplosionRadius()
    {
        return Mathf.Max(
            0.1f,
            explosionRadius + explosionRadiusBonus
        );
    }

    public void ApplyWhirlwindBuff(
        float projectileSpeedBonus,
        float projectileDamageBonus,
        float aoeBonus)
    {
        if (!initialized || hasExploded)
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
        if (!initialized || hasExploded)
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
        initialized = false;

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