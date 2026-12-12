
using System.Collections.Generic;
using UnityEngine;

public class TridentTowerBehaviour : TowerAttackBehaviour
{
    [Header("Trident Settings")]
    [SerializeField] private float tridentReach = 2f;
    [SerializeField] private float verticalHitRange = 0.5f;

    private readonly List<AttackableHealth> targetBuffer = new();

    private TowerSectionUpgradeTree upgradeTree;
    private TridentAttackController attackController;

    private bool IsRusty =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Left;

    private bool IsMultiWaterball =>
        IsRusty &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left1;

    private bool IsExplodingWater =>
        IsRusty &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left2;

    private bool IsPoseidons =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Right;

    private bool IsIceTrident =>
        IsPoseidons &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right1;

    private bool IsElectricTrident =>
        IsPoseidons &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right2;

    public override void Initialize(TowerSection tower)
    {
        base.Initialize(tower);

        upgradeTree =
            tower.GetComponent<TowerSectionUpgradeTree>();

        attackController =
            GetComponentInChildren<TridentAttackController>(true);

        if (upgradeTree == null)
            Debug.LogError("Trident tower is missing TowerSectionUpgradeTree.", this);

        if (attackController == null)
            Debug.LogError("Trident behaviour prefab is missing TridentAttackController.", this);
    }

    public override IReadOnlyList<AttackableHealth> FindTargets()
    {
        targetBuffer.Clear();

        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        Vector3 origin = Tower.transform.position;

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

            Vector3 position = target.transform.position;

            if (IsPoseidons)
            {
                // Normal range-based detection.
                if (Vector2.Distance(origin, position) <= Tower.AttackRange)
                    targetBuffer.Add(target);
            }
            else
            {
                // Original melee detection.
                if (Mathf.Abs(position.x - origin.x) <= tridentReach &&
                    Mathf.Abs(position.y - origin.y) <= verticalHitRange)
                {
                    targetBuffer.Add(target);
                }
            }
        }

        return targetBuffer;
    }

    public override void Attack(
        IReadOnlyList<AttackableHealth> targets)
    {
        if (attackController == null || attackController.IsAttacking)
            return;

        attackController.StartAttack(
            targets,
            tridentReach,
            Tower.EffectiveDamage * 0.2f,
            IsRusty,
            IsMultiWaterball,
            IsExplodingWater,
            IsPoseidons,
            IsIceTrident,
            IsElectricTrident
        );
    }
}
