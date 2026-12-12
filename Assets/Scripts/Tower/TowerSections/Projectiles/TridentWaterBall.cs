using System.Collections.Generic;
using UnityEngine;

public class TridentWaterBall : MonoBehaviour, IWhirlwindAffectable
{
    private static readonly List<Collider2D> explosionHitBuffer = new(32);

    [Header("Movement")]
    [SerializeField] private float speed = 8f;
    [SerializeField] private float lifetime = 3f;

    [Header("Explosion")]
    [SerializeField] private float explosionRadius = 2f;

    [Header("Exploding Water")]
    [SerializeField] private ExplosionEffect explosionEffectPrefab;
    [SerializeField] private Color explosionParticleColor = Color.cyan;
    [SerializeField] private Color explosionRingColor = Color.cyan;

    private readonly HashSet<AttackableHealth> hitTargets = new();

    private TowerSection towerSection;
    private Vector2 direction;
    private float damage;
    private float lifetimeTimer;

    private float whirlwindSpeedMultiplier = 1f;
    private float whirlwindDamageMultiplier = 1f;
    private float whirlwindExplosionRadiusBonus;

    private bool explodingWater;
    private bool initialized;

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);
        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);

        initialized = false;
        lifetimeTimer = 0f;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;

        hitTargets.Clear();
        towerSection = null;
    }

    public void Initialize(
        Vector2 travelDirection,
        float projectileDamage,
        bool isExploding,
        TowerSection sourceSection)
    {
        hitTargets.Clear();

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;

        direction = travelDirection.normalized;
        damage = projectileDamage;
        explodingWater = isExploding;
        towerSection = sourceSection;
        lifetimeTimer = 0f;
        initialized = true;

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void Update()
    {
        if (!initialized)
            return;

        float scaledDeltaTime =
            Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        lifetimeTimer += scaledDeltaTime;

        if (lifetimeTimer >= lifetime)
        {
            ReturnToPool();
            return;
        }

        transform.position +=
            (Vector3)(
                direction *
                speed *
                whirlwindSpeedMultiplier *
                scaledDeltaTime
            );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized)
            return;

        AttackableHealth target =
            other.GetComponentInParent<AttackableHealth>();

        if (target == null ||
            !target.isActiveAndEnabled ||
            !target.IsAlive ||
            hitTargets.Contains(target) ||
            (towerSection != null && !towerSection.CanTarget(target)))
        {
            return;
        }

        if (explodingWater)
        {
            Explode();
            return;
        }

        HitTarget(target);
    }

    private void HitTarget(AttackableHealth target)
    {
        if (target == null ||
            !target.isActiveAndEnabled ||
            !target.IsAlive ||
            !hitTargets.Add(target) ||
            (towerSection != null && !towerSection.CanTarget(target)))
        {
            return;
        }

        if (target.TryGetComponent(out AttackableWet wet))
            wet.ApplyWet();

        SoundFXManager.Instance?.PlaySound("WaterballImpact", 0.35f, 0.2f, 175);

        towerSection?.ApplyWandImpact(target);

        float finalDamage = damage * whirlwindDamageMultiplier;

        if (towerSection != null)
            towerSection.ApplyDamageToTarget(target, finalDamage);
        else
            target.TakeDamage(finalDamage);
    }

    private void Explode()
    {
        if (!initialized)
            return;

        float finalRadius =
            explosionRadius + whirlwindExplosionRadiusBonus;

        if (explosionEffectPrefab != null)
        {
            GameObject effect =
                ObjectPoolManager.Instance != null
                    ? ObjectPoolManager.Instance.GetObject(
                        explosionEffectPrefab.gameObject,
                        transform.position,
                        Quaternion.identity
                    )
                    : Instantiate(
                        explosionEffectPrefab.gameObject,
                        transform.position,
                        Quaternion.identity
                    );

            if (effect != null &&
                effect.TryGetComponent(out ExplosionEffect explosion))
            {
                explosion.Play(
                    finalRadius,
                    explosionParticleColor,
                    explosionRingColor
                );
            }
        }

        explosionHitBuffer.Clear();

        int hitCount = Physics2D.OverlapCircle(
            transform.position,
            finalRadius,
            ContactFilter2D.noFilter,
            explosionHitBuffer
        );

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hitCollider = explosionHitBuffer[i];

            if (hitCollider == null)
                continue;

            AttackableHealth target =
                hitCollider.GetComponentInParent<AttackableHealth>();

            if (target == null ||
                !target.isActiveAndEnabled ||
                !target.IsAlive)
            {
                continue;
            }

            HitTarget(target);
        }

        ReturnToPool();
    }

    public void ApplyWhirlwindBuff(
        float speedMultiplier,
        float damageMultiplier,
        float explosionRadiusBonus)
    {
        if (!initialized)
            return;

        whirlwindSpeedMultiplier = Mathf.Max(1f, speedMultiplier);
        whirlwindDamageMultiplier = Mathf.Max(1f, damageMultiplier);
        whirlwindExplosionRadiusBonus = Mathf.Max(0f, explosionRadiusBonus);
    }

    public void RemoveWhirlwindBuff()
    {
        if (!initialized)
            return;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;
    }

    private void ReturnToPool()
    {
        initialized = false;
        lifetimeTimer = 0f;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;

        hitTargets.Clear();
        towerSection = null;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(
            transform.position,
            explosionRadius + whirlwindExplosionRadiusBonus
        );
    }
}