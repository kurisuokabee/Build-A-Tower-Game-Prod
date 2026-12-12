using UnityEngine;

public class WhirlwindFiringController : MonoBehaviour
{
    [Header("Projectiles")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private WindProjectile projectilePrefab;
    [SerializeField] private WindSliceProjectile windSlicePrefab;

    [Header("Multi-Shot")]
    [SerializeField] private float angleGap = 12f;

    private TowerSection cachedTowerSection;

    private void Awake()
    {
        cachedTowerSection = GetComponentInParent<TowerSection>();
    }

    public void Fire(
        AttackableHealth target,
        float damage,
        int projectileCount,
        TowerSectionUpgradeTree.UpgradeChoice branch,
        TowerSectionUpgradeTree.UpgradeChoice specialization,
        WhirlwindTowerBehaviour owner)
    {
        if (target == null ||
            !target.IsAlive ||
            owner == null ||
            ObjectPoolManager.Instance == null)
        {
            return;
        }

        bool useWindSlice =
            branch == TowerSectionUpgradeTree.UpgradeChoice.Left &&
            specialization == TowerSectionUpgradeTree.UpgradeChoice.Left1;

        GameObject selectedPrefab = useWindSlice
            ? windSlicePrefab != null ? windSlicePrefab.gameObject : null
            : projectilePrefab != null ? projectilePrefab.gameObject : null;

        if (selectedPrefab == null)
            return;

        TowerSection tower = TowerReference;
        projectileCount = Mathf.Max(1, projectileCount);

        Vector3 spawnPosition = firePoint != null
            ? firePoint.position
            : transform.position;

        Vector2 direction =
            (target.transform.position - spawnPosition).normalized;

        float startingAngle =
            -(projectileCount - 1) * angleGap * 0.5f;

        for (int i = 0; i < projectileCount; i++)
        {
            float angle = startingAngle + i * angleGap;

            Vector2 projectileDirection =
                Quaternion.Euler(0f, 0f, angle) * direction;

            GameObject projectileObject =
                ObjectPoolManager.Instance.GetObject(
                    selectedPrefab,
                    spawnPosition,
                    Quaternion.identity
                );

            if (projectileObject == null)
                continue;

            if (useWindSlice)
            {
                WindSliceProjectile projectile =
                    projectileObject.GetComponent<WindSliceProjectile>();

                if (projectile == null)
                {
                    ObjectPoolManager.Instance.ReturnObject(projectileObject);
                    continue;
                }

                projectile.Initialize(
                    target,
                    tower,
                    damage,
                    projectileDirection,
                    branch,
                    specialization,
                    owner
                );
            }
            else
            {
                WindProjectile projectile =
                    projectileObject.GetComponent<WindProjectile>();

                if (projectile == null)
                {
                    ObjectPoolManager.Instance.ReturnObject(projectileObject);
                    continue;
                }

                projectile.Initialize(
                    target,
                    tower,
                    damage,
                    projectileDirection,
                    branch,
                    specialization,
                    owner,
                    projectilePrefab
                );
            }
        }

        SoundFXManager.Instance?.PlaySound("WhirlwindAttack", 0.25f, 0.3f, 180);
    }

    private TowerSection TowerReference
    {
        get
        {
            if (cachedTowerSection == null)
                cachedTowerSection = GetComponentInParent<TowerSection>();

            return cachedTowerSection;
        }
    }
}