
using System.Collections.Generic;
using UnityEngine;

public class SpearTowerBehaviour : TowerAttackBehaviour
{
    [Header("Spear Settings")]
    [SerializeField] private float spearReach = 2f;
    [SerializeField] private float verticalHitRange = 0.5f;

    [Header("Stunning Spear")]
    [SerializeField] private float stunDuration = 2f;

    [Header("Longer Spear")]
    [SerializeField] private float additionalReach = 1f;

    [Header("Relentless Spear")]
    [SerializeField, Range(0.05f, 1f)]
    private float relentlessAttackSpeedMultiplier = 0.5f;

    private readonly List<AttackableHealth> targetBuffer = new();

    private TowerSectionUpgradeTree upgradeTree;
    private SpearAttackController attackController;

    private int attackCount;

    private bool IsStunning =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Left;

    private bool IsLonger =>
        IsStunning &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left1;

    private bool IsRuthless =>
        IsStunning &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left2;

    private bool IsSynergy =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Right;

    public bool GrantsAdjacentUpgrade =>
        IsSynergy &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right1;

    private bool IsRelentless =>
        IsSynergy &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right2;

    public override bool AttackWithoutTargets => IsRelentless;

    public override float AttackSpeedMultiplier =>
        IsRelentless ? relentlessAttackSpeedMultiplier : 1f;

    private float EffectiveReach =>
        spearReach + (IsLonger ? additionalReach : 0f);

    public override void Initialize(TowerSection tower)
    {
        base.Initialize(tower);

        upgradeTree = tower.GetComponent<TowerSectionUpgradeTree>();

        attackController =
            GetComponentInChildren<SpearAttackController>(true);

        if (upgradeTree == null)
            Debug.LogError("Spear tower is missing TowerSectionUpgradeTree.", this);

        if (attackController == null)
            Debug.LogError("Spear behaviour prefab is missing SpearAttackController.", this);
    }

    public override IReadOnlyList<AttackableHealth> FindTargets()
    {
        targetBuffer.Clear();

        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        float originX = Tower.transform.position.x;
        float originY = Tower.transform.position.y;

        float reach = EffectiveReach;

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

            if (Mathf.Abs(position.x - originX) <= reach &&
                Mathf.Abs(position.y - originY) <= verticalHitRange)
            {
                targetBuffer.Add(target);
            }
        }

        return targetBuffer;
    }

    public override void Attack(
        IReadOnlyList<AttackableHealth> targets)
    {
        if (attackController == null || attackController.IsAttacking)
            return;

        if (IsSynergy && !Tower.IsTriggeredAttack)
        {
            TowerBuilding.Instance?.TriggerAdjacentSections(Tower);
        }

        bool ruthlessAttack = attackCount == 2;

        attackController.StartAttack(
            EffectiveReach,
            Tower.EffectiveDamage,
            IsRuthless,
            ruthlessAttack,
            IsStunning,
            stunDuration
        );

        attackCount++;

        if (attackCount >= 3)
            attackCount = 0;
    }
}
