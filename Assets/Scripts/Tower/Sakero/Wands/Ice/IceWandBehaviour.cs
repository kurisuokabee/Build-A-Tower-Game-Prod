
using UnityEngine;

public class IceWandBehaviour : WandAttackBehaviour
{
    [Header("Ice Projectile")]
    [SerializeField] private IceWandProjectile projectilePrefab;

    [Header("Deep Freeze - Left Upgrade")]
    [SerializeField, Range(0f, 1f)]
    private float slowMultiplierPerHit = 0.85f;

    [SerializeField, Range(0f, 1f)]
    private float minimumSlowMultiplier = 0.25f;

    [SerializeField, Min(0f)]
    private float bonusDamageAtFullSlow = 1f;

    [Header("Frozen Shatter - Right Upgrade")]
    [SerializeField, Range(0f, 1f)]
    private float freezeChance = 0.2f;

    [SerializeField, Min(0f)]
    private float freezeDuration = 1.5f;

    [SerializeField, Min(0)]
    private int shardCount = 3;

    [SerializeField, Min(0f)]
    private float shardRadius = 4f;

    [SerializeField, Min(0f)]
    private float shardDamageMultiplier = 0.5f;

    public override void Attack(AttackableHealth target)
    {
        if (projectilePrefab == null || target == null || Wand == null)
            return;

        Vector3 spawnPosition =
            Wand.GetProjectileSpawnPosition(target);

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

        SoundFXManager.Instance.PlaySound(
            "IceAttack", 0.5f, 0.2f, 180
        );

        IceWandProjectile projectile =
            projectileObject.GetComponent<IceWandProjectile>();

        if (projectile != null)
        {
            projectile.Initialize(
                target,
                Wand.CurrentDamage,

                Wand.HasLeftUpgrade,
                slowMultiplierPerHit,
                minimumSlowMultiplier,
                bonusDamageAtFullSlow,

                Wand.HasRightUpgrade,
                freezeChance,
                freezeDuration,
                projectilePrefab,
                shardCount,
                shardRadius,
                Wand.CurrentDamage * shardDamageMultiplier
            );
        }
        else
        {
            Debug.LogWarning(
                "The projectile prefab is missing IceWandProjectile."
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
        if (section == null || target == null || !target.IsAlive)
            return;

        if (projectilePrefab == null)
            return;

        AttackableSlow slow = target.GetComponent<AttackableSlow>();

        if (slow != null)
        {
            slow.ApplySlow(
                projectilePrefab.SlowMultiplier,
                projectilePrefab.SlowDuration
            );
        }
    }
}
