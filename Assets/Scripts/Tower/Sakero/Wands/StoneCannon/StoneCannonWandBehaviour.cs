using UnityEngine;

public class StoneCannonWandBehaviour : WandAttackBehaviour
{
    [Header("Stone Projectile")]
    [SerializeField] private StoneCannonProjectile projectilePrefab;

    [Header("Super Sonic - Left Upgrade")]
    [SerializeField, Min(0.01f)]
    private float attackSpeedMultiplier = 0.5f;

    [SerializeField, Min(1f)]
    private float projectileSpeedMultiplier = 2.5f;

    [SerializeField, Min(1f)]
    private float damageMultiplier = 2f;

    [Header("Focus Fire - Right Upgrade")]
    [SerializeField, Min(1)]
    private int additionalProjectiles = 2;
    [SerializeField, Min(0f)]
    private float projectileSpacing = 0.35f;
    [SerializeField, Range(0.1f, 1f)]
    private float focusFireDamageMultiplier = 0.75f;
    
    [SerializeField, Min(0f)]
    private float superSonicLaunchDelay = 0.3f;

    public override float AttackSpeedMultiplier =>
    Wand != null && Wand.HasLeftUpgrade
        ? attackSpeedMultiplier
        : 1f;

    public override void Attack(AttackableHealth target)
    {
        if (projectilePrefab == null ||
            target == null ||
            !target.IsAlive ||
            Wand == null)
            return;

        int projectileCount = Wand.HasRightUpgrade
            ? 1 + additionalProjectiles
            : 1;

        float damage = Wand.CurrentDamage;
        float projectileSpeed = 1f;

        if (Wand.HasLeftUpgrade)
        {
            damage *= damageMultiplier;
            projectileSpeed = projectileSpeedMultiplier;
        }
        else if (Wand.HasRightUpgrade)
        {
            damage *= focusFireDamageMultiplier;
        }

        for (int i = 0; i < projectileCount; i++)
        {
            float offset = 0f;

            if (projectileCount > 1)
            {
                offset = (i - (projectileCount - 1) * 0.5f)
                        * projectileSpacing;
            }

            SpawnProjectile(
                target,
                damage,
                projectileSpeed,
                offset
            );
        }

        if (!Wand.HasLeftUpgrade)
        {
            SoundFXManager.Instance?.PlaySound(
                "StoneAttack", 0.4f, 0.2f, 180
            );
        }
    }

    private void SpawnProjectile(
        AttackableHealth target,
        float damage,
        float speedMultiplier,
        float offset)
    {
        if (projectilePrefab == null || Wand == null)
            return;

        Vector3 spawnPosition =
            Wand.GetProjectileSpawnPosition(target);

        spawnPosition += Vector3.right * offset;
        spawnPosition += Vector3.up;

        GameObject projectileObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    projectilePrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                )
                : Instantiate(
                    projectilePrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                );

        if (projectileObject == null)
            return;

        StoneCannonProjectile projectile =
            projectileObject.GetComponent<StoneCannonProjectile>();

        if (projectile != null)
        {
            projectile.Initialize(
                target,
                damage,
                speedMultiplier,
                Wand.HasLeftUpgrade ? superSonicLaunchDelay : 0f,
                !Wand.HasRightUpgrade
            );
        }
        else
        {
            Debug.LogWarning(
                "The projectile prefab is missing StoneCannonProjectile."
            );

            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.ReturnObject(projectileObject);
            else
                Destroy(projectileObject);
        }
    }

    public override void HandleTowerImpact(
        TowerSection section,
        AttackableHealth target)
    {
        if (projectilePrefab == null || target == null || !target.IsAlive || Wand == null)
            return;

        float damage = Wand.CurrentDamage;
        float speedMultiplier = 1f;

        if (Wand.HasLeftUpgrade)
        {
            damage *= damageMultiplier;
            speedMultiplier = projectileSpeedMultiplier;
        }

        SpawnProjectile(
            target,
            damage,
            speedMultiplier,
            0f
        );

        if (!Wand.HasLeftUpgrade)
        {
            SoundFXManager.Instance?.PlaySound(
                "StoneAttack", 0.4f, 0.2f, 180
            );
        }
    }
}