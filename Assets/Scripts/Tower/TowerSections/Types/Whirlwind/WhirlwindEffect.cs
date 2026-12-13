using System.Collections.Generic;
using UnityEngine;

public class WhirlwindEffect : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private PixelRing pixelRing;
    [SerializeField] private ParticleSystem whirlwindParticles;

    [Header("Settings")]
    [SerializeField] private float radius = 2.5f;
    [SerializeField] private float duration = 60f;
    [SerializeField] private float projectileScanInterval = 0.05f;

    [Header("Projectile Bonuses")]
    [SerializeField] private float projectileSpeedMultiplier = 1.25f;
    [SerializeField] private float projectileDamageMultiplier = 1.25f;
    [SerializeField] private float explosionRadiusBonus = 0.5f;

    private WhirlwindTowerBehaviour owner;

    private float remainingDuration;
    private float projectileScanTimer;
    private bool initialized;

    private readonly HashSet<IWhirlwindAffectable> affectedProjectiles = new();
    private readonly HashSet<IWhirlwindAffectable> currentProjectiles = new();
    private readonly List<IWhirlwindAffectable> exitedProjectiles = new();

    public bool IsActive => initialized && isActiveAndEnabled;
    public float ProjectileSpeedMultiplier => projectileSpeedMultiplier;
    public float ProjectileDamageMultiplier => projectileDamageMultiplier;
    public float ExplosionRadiusBonus => explosionRadiusBonus;

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.RegisterWhirlwind(this);
    }

    private void Awake()
    {
        if (pixelRing == null)
            pixelRing = GetComponentInChildren<PixelRing>();

        if (whirlwindParticles == null)
            whirlwindParticles = GetComponentInChildren<ParticleSystem>(true);

        UpdateRadius();
    }

    public void Initialize(
        WhirlwindTowerBehaviour newOwner,
        float newRadius,
        float newDuration,
        float speedMultiplier,
        float damageMultiplier,
        float aoeBonus)
    {
        ClearAffectedProjectiles();

        owner = newOwner;

        radius = Mathf.Max(0.1f, newRadius);
        duration = Mathf.Max(0.1f, newDuration);

        projectileSpeedMultiplier = speedMultiplier;
        projectileDamageMultiplier = damageMultiplier;
        explosionRadiusBonus = aoeBonus;

        remainingDuration = duration;
        projectileScanTimer = 0f;
        initialized = true;

        WhirlwindProjectileRegistry.RegisterWhirlwind(this);
        UpdateRadius();
        DetectProjectiles();
    }

    public void UpdateBonuses(
        float speedMultiplier,
        float damageMultiplier,
        float aoeBonus)
    {
        projectileSpeedMultiplier = speedMultiplier;
        projectileDamageMultiplier = damageMultiplier;
        explosionRadiusBonus = aoeBonus;

        if (!initialized)
            return;

        foreach (IWhirlwindAffectable projectile in affectedProjectiles)
        {
            if (projectile is Component component && component != null)
            {
                WhirlwindProjectileRegistry.RefreshProjectile(projectile);
            }
        }
    }

    private void Update()
    {
        if (!initialized)
            return;

        remainingDuration -= Time.deltaTime;

        if (remainingDuration <= 0f)
        {
            Despawn();
            return;
        }

        projectileScanTimer -= Time.deltaTime;

        if (projectileScanTimer <= 0f)
        {
            DetectProjectiles();
            projectileScanTimer = Mathf.Max(0.01f, projectileScanInterval);
        }
    }

    private void UpdateRadius()
    {
        if (pixelRing != null)
            pixelRing.SetRadius(radius);

        if (whirlwindParticles != null)
        {
            var shape = whirlwindParticles.shape;
            shape.radius = Mathf.Max(0.1f, radius * 0.95f);
        }
    }

    private void DetectProjectiles()
    {
        currentProjectiles.Clear();

        Vector2 whirlwindPosition = transform.position;
        float radiusSquared = radius * radius;

        foreach (IWhirlwindAffectable projectile in WhirlwindProjectileRegistry.Projectiles)
        {
            if (projectile is not MonoBehaviour behaviour)
                continue;

            if (behaviour == null ||
                !behaviour.isActiveAndEnabled ||
                behaviour.gameObject == gameObject)
            {
                continue;
            }

            Vector2 projectilePosition = behaviour.transform.position;

            bool isInside =
                (projectilePosition - whirlwindPosition).sqrMagnitude
                <= radiusSquared;

            if (!isInside)
                continue;

            currentProjectiles.Add(projectile);

            if (!affectedProjectiles.Contains(projectile))
            {
                affectedProjectiles.Add(projectile);
                WhirlwindProjectileRegistry.RefreshProjectile(projectile);
            }
        }

        exitedProjectiles.Clear();

        foreach (IWhirlwindAffectable projectile in affectedProjectiles)
        {
            if (!currentProjectiles.Contains(projectile))
                exitedProjectiles.Add(projectile);
        }

        for (int i = 0; i < exitedProjectiles.Count; i++)
        {
            IWhirlwindAffectable projectile = exitedProjectiles[i];
            affectedProjectiles.Remove(projectile);

            WhirlwindProjectileRegistry.HandleProjectileExitedWhirlwind(
                projectile,
                this
            );
        }
    }

    private void ClearAffectedProjectiles()
    {
        exitedProjectiles.Clear();

        foreach (IWhirlwindAffectable projectile in affectedProjectiles)
            exitedProjectiles.Add(projectile);

        affectedProjectiles.Clear();
        currentProjectiles.Clear();

        for (int i = 0; i < exitedProjectiles.Count; i++)
        {
            WhirlwindProjectileRegistry.HandleProjectileExitedWhirlwind(
                exitedProjectiles[i],
                this
            );
        }

        exitedProjectiles.Clear();
    }

    public bool IsInside(Vector3 position)
    {
        float radiusSquared = radius * radius;

        return ((Vector2)position - (Vector2)transform.position).sqrMagnitude
            <= radiusSquared;
    }

    public void TrackAffectedProjectile(IWhirlwindAffectable projectile)
    {
        if (initialized && projectile != null)
            affectedProjectiles.Add(projectile);
    }

    public void ApplyBuffTo(IWhirlwindAffectable projectile)
    {
        if (!initialized || projectile == null)
            return;

        affectedProjectiles.Add(projectile);

        projectile.ApplyWhirlwindBuff(
            projectileSpeedMultiplier,
            projectileDamageMultiplier,
            explosionRadiusBonus
        );
    }

    public void Despawn()
    {
        if (!initialized)
            return;

        initialized = false;

        ClearAffectedProjectiles();

        WhirlwindTowerBehaviour previousOwner = owner;
        owner = null;

        previousOwner?.NotifyWhirlwindExpired(this);

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        initialized = false;

        ClearAffectedProjectiles();

        owner = null;
        remainingDuration = 0f;
        projectileScanTimer = 0f;

        WhirlwindProjectileRegistry.UnregisterWhirlwind(this);
    }
}