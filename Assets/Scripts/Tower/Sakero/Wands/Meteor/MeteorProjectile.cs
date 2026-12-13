using System.Collections.Generic;
using UnityEngine;

public class MeteorProjectile : MonoBehaviour, IWhirlwindAffectable
{
    [Header("Movement")]
    [SerializeField] private float speed = 12f;
    [SerializeField] private float hitDistance = 0.2f;

    [Header("Explosion")]
    [SerializeField] private float explosionRadius = 2f;
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private Color explosionParticleColor = Color.cyan;
    [SerializeField] private Color explosionRingColor = Color.cyan;

    [Header("Shooting Star")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite shootingStarSprite;
    [SerializeField] private float shootingStarDamageMultiplier = 2f;
    [SerializeField] private float shootingStarExplosionMultiplier = 1.5f;
    [SerializeField] private float shootingStarRewardMultiplier = 2f;

    private AttackableHealth target;
    private float damage;
    private float currentExplosionRadius;
    private float currentRewardMultiplier = 1f;
    private Sprite originalSprite;

    private bool canSpawnResourceDebris;
    private float resourceDebrisChance;
    private float resourceDebrisHealthMultiplier;

    private float whirlwindSpeedMultiplier = 1f;
    private float whirlwindDamageMultiplier = 1f;
    private float whirlwindExplosionRadiusBonus;

    private PooledObject pooledObject;
    private bool hasExploded;
    private readonly List<AttackableHealth> explosionTargetsBuffer = new();

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();

        if (spriteRenderer != null)
            originalSprite = spriteRenderer.sprite;
    }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);

        hasExploded = false;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);
    }

    public void Initialize(
        AttackableHealth newTarget,
        float newDamage,
        bool spawnResourceDebris,
        float debrisChance,
        float debrisHealthMultiplier,
        bool isShootingStar = false)
    {
        target = newTarget;

        damage = isShootingStar
            ? newDamage * shootingStarDamageMultiplier
            : newDamage;

        currentExplosionRadius = isShootingStar
            ? explosionRadius * shootingStarExplosionMultiplier
            : explosionRadius;

        currentRewardMultiplier = isShootingStar
            ? shootingStarRewardMultiplier
            : 1f;

        canSpawnResourceDebris = spawnResourceDebris;
        resourceDebrisChance = debrisChance;
        resourceDebrisHealthMultiplier = debrisHealthMultiplier;

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = isShootingStar
                ? shootingStarSprite
                : originalSprite;
        }

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void Update()
    {
        if (hasExploded)
            return;

        if (target == null ||
            !target.gameObject.activeInHierarchy ||
            !target.IsAlive)
        {
            Explode(transform.position);
            return;
        }

        Vector3 targetPosition = target.transform.position;
        targetPosition.z = transform.position.z;

        Vector3 direction = targetPosition - transform.position;

        if (direction.sqrMagnitude <= hitDistance * hitDistance)
        {
            Explode(targetPosition);
            return;
        }

        float scaledDeltaTime = Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            speed * whirlwindSpeedMultiplier * scaledDeltaTime
        );

        if (direction.sqrMagnitude > 0f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void Explode(Vector3 explosionPosition)
    {
        if (hasExploded)
            return;

        hasExploded = true;

        var targets = AttackableTargetRegistry.Targets;

        float finalRadius = Mathf.Max(
            0.1f,
            currentExplosionRadius + whirlwindExplosionRadiusBonus
        );

        if (targets != null)
        {
            float radiusSquared = finalRadius * finalRadius;
            float finalDamage = damage * whirlwindDamageMultiplier;

            explosionTargetsBuffer.Clear();

            for (int i = 0; i < targets.Count; i++)
            {
                AttackableHealth hitTarget = targets[i];

                if (hitTarget == null ||
                    !hitTarget.gameObject.activeInHierarchy ||
                    !hitTarget.IsAlive ||
                    !hitTarget.CanTakeDamage)
                {
                    continue;
                }

                Vector2 offset =
                    (Vector2)hitTarget.transform.position -
                    (Vector2)explosionPosition;

                if (offset.sqrMagnitude > radiusSquared)
                    continue;

                explosionTargetsBuffer.Add(hitTarget);
            }

            for (int i = 0; i < explosionTargetsBuffer.Count; i++)
            {
                AttackableHealth hitTarget = explosionTargetsBuffer[i];

                if (hitTarget == null ||
                    !hitTarget.gameObject.activeInHierarchy ||
                    !hitTarget.IsAlive ||
                    !hitTarget.CanTakeDamage)
                {
                    continue;
                }

                hitTarget.TakeDamage(
                    finalDamage,
                    currentRewardMultiplier
                );
            }

            explosionTargetsBuffer.Clear();
        }

        if (ObjectPoolManager.Instance != null && explosionPrefab != null)
        {
            GameObject explosion = ObjectPoolManager.Instance.GetObject(
                explosionPrefab,
                explosionPosition,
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

        if (canSpawnResourceDebris &&
            DebrisSpawner.Instance != null &&
            Random.value <= resourceDebrisChance)
        {
            DebrisSpawner.Instance.SpawnResourceDebrisAt(
                explosionPosition,
                resourceDebrisHealthMultiplier
            );
        }

        ReturnToPool();
    }

    public void ApplyWhirlwindBuff(
        float projectileSpeedBonus,
        float projectileDamageBonus,
        float aoeBonus)
    {
        if (hasExploded)
            return;

        whirlwindSpeedMultiplier = Mathf.Max(0.1f, projectileSpeedBonus);
        whirlwindDamageMultiplier = Mathf.Max(0.1f, projectileDamageBonus);
        whirlwindExplosionRadiusBonus = Mathf.Max(0f, aoeBonus);
    }

    public void RemoveWhirlwindBuff()
    {
        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;
    }

    private void ReturnToPool()
    {
        target = null;
        damage = 0f;
        currentExplosionRadius = explosionRadius;
        currentRewardMultiplier = 1f;
        canSpawnResourceDebris = false;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
        whirlwindExplosionRadiusBonus = 0f;

        if (spriteRenderer != null)
            spriteRenderer.sprite = originalSprite;

        if (pooledObject != null)
            pooledObject.ReturnToPool();
        else if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }
}