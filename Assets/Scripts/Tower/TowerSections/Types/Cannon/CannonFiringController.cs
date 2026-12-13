
using UnityEngine;

public class CannonFiringController : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private CannonProjectile cannonPrefab;

    [Header("Projectile Sprites")]
    [SerializeField] private Sprite baseCannonSprite;
    [SerializeField] private Sprite missileCannonSprite;
    [SerializeField] private Sprite trebuchetCannonSprite;

    private SpriteRenderer projectileSpriteRenderer;

    [Header("Cannon Settings")]
    [SerializeField] private float areaOfEffect = 2f;
    [SerializeField] private int projectileCount = 1;

    [Header("Nuke Cannon")]
    [SerializeField] private float nukeDamageMultiplier = 2f;
    [SerializeField] private float nukeExplosionMultiplier = 2f;

    [Header("Cluster Cannon")]
    [SerializeField, Range(0.1f, 1f)]
    private float clusterDamageMultiplier = 0.5f;

    [SerializeField, Range(0.1f, 1f)]
    private float clusterExplosionMultiplier = 0.65f;

    [SerializeField] private float clusterSpread = 1.5f;

    [Header("Trebuchet")]
    [SerializeField] private float stunDuration = 2f;

    [Header("Trebuchet II")]
    [SerializeField, Range(0f, 1f)]
    private float shardDamageMultiplier = 0.5f;

    private TowerSection towerSection;

    private void Awake()
    {
        towerSection = GetComponentInParent<TowerSection>();

        
        if (towerSection == null)
        {
            Debug.LogError(
                "CannonFiringController requires a TowerSection.",
                this
            );
        }

        if (cannonPrefab != null)
        {
            projectileSpriteRenderer =
                cannonPrefab.GetComponent<SpriteRenderer>();

            if (projectileSpriteRenderer == null)
            {
                Debug.LogError(
                    "Cannon projectile is missing a SpriteRenderer.",
                    cannonPrefab
                );
            }
        }
    }

    public void Fire(
        AttackableHealth target,
        float damage,
        bool missile,
        bool nuke,
        bool cluster,
        bool trebuchet,
        bool trebuchetII,
        bool bombardment)
    {
        if (target == null ||
            !target.isActiveAndEnabled ||
            !target.IsAlive ||
            (towerSection != null && !towerSection.CanTarget(target)))
        {
            return;
        }

        if (firePoint == null || cannonPrefab == null)
            return;

        if (ObjectPoolManager.Instance == null)
        {
            Debug.LogError(
                "ObjectPoolManager is missing from the scene.",
                this
            );

            return;
        }

        float explosionRadius = areaOfEffect;

        if (nuke)
        {
            damage *= nukeDamageMultiplier;
            explosionRadius *= nukeExplosionMultiplier;
        }

        for (int i = 0; i < projectileCount; i++)
        {
            SpawnProjectile(
                target,
                damage,
                explosionRadius,
                missile,
                cluster,
                trebuchet,
                trebuchetII,
                bombardment
            );
        }
    }

    private void SpawnProjectile(
        AttackableHealth target,
        float damage,
        float explosionRadius,
        bool missile,
        bool cluster,
        bool trebuchet,
        bool trebuchetII,
        bool bombardment)
    {
        GameObject projectileObject =
            ObjectPoolManager.Instance.GetObject(
                cannonPrefab.gameObject,
                firePoint.position,
                Quaternion.identity
            );

        if (projectileObject == null)
            return;

        SpriteRenderer instanceRenderer =
            projectileObject.GetComponent<SpriteRenderer>();

        if (instanceRenderer != null)
        {
            if (missile)
                instanceRenderer.sprite = missileCannonSprite;
            else if (trebuchet)
                instanceRenderer.sprite = trebuchetCannonSprite;
            else
                instanceRenderer.sprite = baseCannonSprite;
        }

        CannonProjectile projectile =
            projectileObject.GetComponent<CannonProjectile>();

        if (projectile == null)
        {
            Debug.LogError(
                "Cannon prefab is missing CannonProjectile.",
                this
            );

            ObjectPoolManager.Instance.ReturnObject(projectileObject);
            return;
        }
        SoundFXManager.Instance?.PlaySound("CannonAttack", 0.25f, 0.4f, 180);
        projectile.Initialize(
            target,
            cannonPrefab.gameObject,
            damage,
            explosionRadius,
            missile,
            cluster,
            trebuchet,
            trebuchetII,
            stunDuration,
            clusterDamageMultiplier,
            clusterExplosionMultiplier,
            clusterSpread,
            shardDamageMultiplier,
            bombardment,
            towerSection
        );
    }
}
