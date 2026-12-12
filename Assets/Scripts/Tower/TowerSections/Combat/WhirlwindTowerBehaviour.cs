using System.Collections.Generic;
using UnityEngine;

public class WhirlwindTowerBehaviour : TowerAttackBehaviour
{
    [Header("Whirlwind")]
    [SerializeField] private WhirlwindEffect whirlwindPrefab;
    [SerializeField] private float whirlwindRadius = 2.5f;
    [SerializeField] private float whirlwindDuration = 60f;
    [SerializeField] private float whirlwindCooldown = 10f;

    [Header("Hurricane Bonuses")]
    [SerializeField] private float hurricaneRadiusMultiplier = 1.5f;
    [SerializeField] private float hurricaneDurationMultiplier = 1.5f;

    [Header("Projectile Bonuses")]
    [SerializeField] private float projectileSpeedMultiplier = 1.25f;
    [SerializeField] private float projectileDamageMultiplier = 1.25f;
    [SerializeField] private float explosionRadiusBonus = 0.5f;

    [Header("Sonic Arrow Bonuses")]
    [SerializeField] private float sonicArrowSpeedMultiplierBonus = 0.25f;
    [SerializeField] private float sonicArrowDamageMultiplierBonus = 0.25f;

    [Header("Cannon Blast Bonuses")]
    [SerializeField] private float cannonBlastExplosionRadiusBonus = 0.5f;

    private WhirlwindFiringController firingController;
    private TowerSectionUpgradeTree upgradeTree;

    private WhirlwindEffect activeWhirlwind;
    private float cooldownTimer;

    private TowerSectionUpgradeTree.UpgradeChoice SelectedBranch =>
        upgradeTree != null
            ? upgradeTree.SelectedBranch
            : TowerSectionUpgradeTree.UpgradeChoice.None;

    private TowerSectionUpgradeTree.UpgradeChoice SelectedSpecialization =>
        upgradeTree != null
            ? upgradeTree.SelectedSpecialization
            : TowerSectionUpgradeTree.UpgradeChoice.None;

    private bool HasHurricane =>
        SelectedBranch == TowerSectionUpgradeTree.UpgradeChoice.Right;

    private bool HasSonicArrow =>
        HasHurricane &&
        SelectedSpecialization == TowerSectionUpgradeTree.UpgradeChoice.Right1;

    private bool HasCannonBlast =>
        HasHurricane &&
        SelectedSpecialization == TowerSectionUpgradeTree.UpgradeChoice.Right2;

    private bool HasBothAdjacentArrows =>
        Tower != null &&
        TowerBuilding.Instance != null &&
        TowerBuilding.Instance.HasBothAdjacentSections(Tower, TowerUpgradeID.Arrow);

    private bool HasBothAdjacentCannons =>
        Tower != null &&
        TowerBuilding.Instance != null &&
        TowerBuilding.Instance.HasBothAdjacentSections(Tower, TowerUpgradeID.Cannon);

    private float EffectiveProjectileSpeedMultiplier =>
        projectileSpeedMultiplier +
        (HasSonicArrow && HasBothAdjacentArrows ? sonicArrowSpeedMultiplierBonus : 0f);

    private float EffectiveProjectileDamageMultiplier =>
        projectileDamageMultiplier +
        (HasSonicArrow && HasBothAdjacentArrows ? sonicArrowDamageMultiplierBonus : 0f);

    private float EffectiveExplosionRadiusBonus =>
        explosionRadiusBonus +
        (HasCannonBlast && HasBothAdjacentCannons ? cannonBlastExplosionRadiusBonus : 0f);

    public override void Initialize(TowerSection tower)
    {
        base.Initialize(tower);

        upgradeTree = tower.GetComponent<TowerSectionUpgradeTree>();

        firingController =
            GetComponentInChildren<WhirlwindFiringController>(true);

        if (firingController == null)
        {
            Debug.LogError(
                "WhirlwindFiringController is missing.",
                this
            );
        }
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    public override IReadOnlyList<AttackableHealth> FindTargets()
    {
        if (Tower == null)
            return System.Array.Empty<AttackableHealth>();

        return Tower.GetNearestTargets(1);
    }

    public override void Attack(
        IReadOnlyList<AttackableHealth> targets)
    {
        if (firingController == null ||
            targets == null ||
            targets.Count == 0)
            return;

        AttackableHealth target = targets[0];

        if (target == null ||
            !target.IsAlive ||
            !Tower.CanTarget(target))
            return;

        int projectileCount = 1;

        if (SelectedBranch ==
            TowerSectionUpgradeTree.UpgradeChoice.Left)
        {
            projectileCount += 2;
        }

        firingController.Fire(
            target,
            Tower.EffectiveDamage,
            projectileCount,
            SelectedBranch,
            SelectedSpecialization,
            this
        );
    }

    public bool TrySpawnWhirlwind(Vector3 position)
    {
        if (activeWhirlwind != null || cooldownTimer > 0f)
            return false;

        if (whirlwindPrefab == null ||
            ObjectPoolManager.Instance == null)
            return false;

        float finalRadius = whirlwindRadius;
        float finalDuration = whirlwindDuration;

        if (HasHurricane)
        {
            finalRadius *= hurricaneRadiusMultiplier;
            finalDuration *= hurricaneDurationMultiplier;
        }

        GameObject effectObject =
            ObjectPoolManager.Instance.GetObject(
                whirlwindPrefab.gameObject,
                position,
                Quaternion.identity
            );

        if (effectObject == null)
            return false;

        activeWhirlwind =
            effectObject.GetComponent<WhirlwindEffect>();

        if (activeWhirlwind == null)
        {
            ObjectPoolManager.Instance.ReturnObject(effectObject);
            return false;
        }

        activeWhirlwind.Initialize(
            this,
            finalRadius,
            finalDuration,
            EffectiveProjectileSpeedMultiplier,
            EffectiveProjectileDamageMultiplier,
            EffectiveExplosionRadiusBonus
        );

        SoundFXManager.Instance?.PlaySound("WhirlwindSpawn", 0.35f, 0.3f, 150);

        return true;
    }

    public void RefreshActiveWhirlwindBuffs()
    {
        if (activeWhirlwind == null)
            return;

        activeWhirlwind.UpdateBonuses(
            EffectiveProjectileSpeedMultiplier,
            EffectiveProjectileDamageMultiplier,
            EffectiveExplosionRadiusBonus
        );
    }

    public void NotifyWhirlwindExpired(WhirlwindEffect effect)
    {
        if (activeWhirlwind != effect)
            return;

        activeWhirlwind = null;
        cooldownTimer = whirlwindCooldown;
    }

    private void OnDisable()
    {
        if (activeWhirlwind != null)
        {
            activeWhirlwind.Despawn();
            activeWhirlwind = null;
        }

        cooldownTimer = 0f;
    }
}