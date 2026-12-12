
using System.Collections.Generic;
using UnityEngine;

public class CannonTowerBehaviour : TowerAttackBehaviour
{
    [Header("Attack Settings")]
    [SerializeField, Range(0.1f, 1f)]
    private float nukeAttackSpeedMultiplier = 0.5f;

    private TowerSectionUpgradeTree upgradeTree;
    private CannonFiringController firingController;

    private readonly List<AttackableHealth> singleTarget = new(1);

    private bool IsMissile =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Left;

    private bool IsNuke =>
        IsMissile &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left1;

    private bool IsCluster =>
        IsMissile &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left2;

    private bool IsTrebuchet =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Right;

    private bool IsTrebuchetII =>
        IsTrebuchet &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right1;

    public bool IsBombardment =>
        IsTrebuchet &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right2;

    public override float AttackSpeedMultiplier =>
        IsNuke ? nukeAttackSpeedMultiplier : 1f;

    public override void Initialize(TowerSection tower)
    {
        base.Initialize(tower);

        upgradeTree = tower.GetComponent<TowerSectionUpgradeTree>();
        firingController = GetComponentInChildren<CannonFiringController>(true);

        if (upgradeTree == null)
            Debug.LogError("Cannon tower is missing TowerSectionUpgradeTree.", tower);

        if (firingController == null)
            Debug.LogError("Cannon behaviour prefab is missing CannonFiringController.", this);
    }

    public override IReadOnlyList<AttackableHealth> FindTargets()
    {
        if (IsBombardment)
        {
            AttackableHealth target = FindHighestMaxHealthTarget();

            singleTarget.Clear();

            if (target != null)
                singleTarget.Add(target);

            return singleTarget;
        }

        return FindNearestTarget();
    }

    private AttackableHealth FindHighestMaxHealthTarget()
    {
        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        AttackableHealth bestTarget = null;
        float highestMaxHealth = -1f;
        float closestDistance = float.MaxValue;
        float rangeSquared = Tower.AttackRange * Tower.AttackRange;

        Vector2 origin = Tower.transform.position;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (target == null ||
                !target.isActiveAndEnabled ||
                !target.IsAlive ||
                !Tower.CanTarget(target))
            {
                continue;
            }

            float distanceSquared =
                ((Vector2)target.transform.position - origin).sqrMagnitude;

            if (distanceSquared > rangeSquared)
                continue;

            float maxHealth = target.MaxHealth;

            if (maxHealth > highestMaxHealth ||
                (Mathf.Approximately(maxHealth, highestMaxHealth) &&
                 distanceSquared < closestDistance))
            {
                bestTarget = target;
                highestMaxHealth = maxHealth;
                closestDistance = distanceSquared;
            }
        }

        return bestTarget;
    }

    private IReadOnlyList<AttackableHealth> FindNearestTarget()
    {
        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        AttackableHealth nearestTarget = null;
        float closestDistance = float.MaxValue;
        float rangeSquared = Tower.AttackRange * Tower.AttackRange;

        Vector2 origin = Tower.transform.position;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (target == null ||
                !target.isActiveAndEnabled ||
                !target.IsAlive ||
                !Tower.CanTarget(target))
            {
                continue;
            }

            float distanceSquared =
                ((Vector2)target.transform.position - origin).sqrMagnitude;

            if (distanceSquared > rangeSquared ||
                distanceSquared >= closestDistance)
                continue;

            nearestTarget = target;
            closestDistance = distanceSquared;
        }

        singleTarget.Clear();

        if (nearestTarget != null)
            singleTarget.Add(nearestTarget);

        return singleTarget;
    }

    public override void Attack(IReadOnlyList<AttackableHealth> targets)
    {
        if (firingController == null || targets == null)
            return;

        AttackableHealth bombardmentTarget = null;

        foreach (AttackableHealth target in targets)
        {
            if (target == null ||
                !target.gameObject.activeInHierarchy ||
                !target.IsAlive)
                continue;


            firingController.Fire(
                target,
                Tower.EffectiveDamage,
                IsMissile,
                IsNuke,
                IsCluster,
                IsTrebuchet,
                IsTrebuchetII,
                IsBombardment
            );

            if (IsBombardment)
                bombardmentTarget = target;
        }

        if (IsBombardment &&
            bombardmentTarget != null &&
            !Tower.IsTriggeredAttack)
        {
            TowerBuilding.Instance?.TriggerAdjacentBombardmentCannons(
                Tower,
                bombardmentTarget
            );
        }
    }
}
