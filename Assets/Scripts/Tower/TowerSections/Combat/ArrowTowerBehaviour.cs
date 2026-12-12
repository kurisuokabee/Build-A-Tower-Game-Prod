using System.Collections.Generic;
using UnityEngine;

public class ArrowTowerBehaviour : TowerAttackBehaviour
{
    private TowerSectionUpgradeTree upgradeTree;
    private ArrowFiringController firingController;
    private Camera mainCamera;

    private readonly List<AttackableHealth> homingTargetBuffer = new();
    private readonly List<AttackableHealth> singleTargetBuffer = new(1);
    private readonly List<Collider2D> cursorHitBuffer = new(16);

    private bool IsPiercing =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Left;

    private bool IsReturning =>
        IsPiercing &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left1;

    private bool IsFollow =>
        IsPiercing &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left2;

    private bool IsHoming =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Right &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right1;

    private bool IsBarrage =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Right &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right2;

    private bool HasExtraArrows =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Right;

    public override void Initialize(TowerSection tower)
    {
        base.Initialize(tower);

        mainCamera = Camera.main;
        upgradeTree = tower.GetComponent<TowerSectionUpgradeTree>();

        firingController =
            GetComponentInChildren<ArrowFiringController>(true);

        if (upgradeTree == null)
            Debug.LogError("Arrow tower is missing TowerSectionUpgradeTree.", tower);

        if (firingController == null)
            Debug.LogError("Arrow behaviour prefab is missing ArrowFiringController.", this);
    }

    public override IReadOnlyList<AttackableHealth> FindTargets()
    {
        if (IsFollow)
        {
            AttackableHealth cursorTarget = FindCursorTarget();

            singleTargetBuffer.Clear();

            if (cursorTarget != null)
                singleTargetBuffer.Add(cursorTarget);

            return singleTargetBuffer;
        }

        if (IsHoming)
            return FindHomingTargets();

        AttackableHealth target = AttackableTargetFinder.FindNearestTarget(
            Tower.transform.position,
            Tower.AttackRange,
            Tower
        );

        singleTargetBuffer.Clear();

        if (target != null)
            singleTargetBuffer.Add(target);

        return singleTargetBuffer;
    }

    private AttackableHealth FindCursorTarget()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return null;

        Vector2 mousePosition =
            mainCamera.ScreenToWorldPoint(Input.mousePosition);

        cursorHitBuffer.Clear();

        int hitCount = Physics2D.OverlapPoint(
            mousePosition,
            ContactFilter2D.noFilter,
            cursorHitBuffer
        );

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = cursorHitBuffer[i];

            if (col == null)
                continue;

            AttackableHealth target =
                col.GetComponentInParent<AttackableHealth>();

            if (target != null &&
                target.isActiveAndEnabled &&
                target.IsAlive &&
                Tower.CanTarget(target))
            {
                return target;
            }
        }

        return null;
    }

    private IReadOnlyList<AttackableHealth> FindHomingTargets()
    {
        homingTargetBuffer.Clear();

        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        Vector2 origin = Tower.transform.position;
        float attackRangeSquared = Tower.AttackRange * Tower.AttackRange;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (!Tower.CanTarget(target))
                continue;

            if (target == null ||
                !target.isActiveAndEnabled ||
                !target.IsAlive)
            {
                continue;
            }

            float distanceSquared =
                ((Vector2)target.transform.position - origin).sqrMagnitude;

            if (distanceSquared <= attackRangeSquared)
                homingTargetBuffer.Add(target);
        }

        homingTargetBuffer.Sort((a, b) =>
        {
            float distanceA =
                ((Vector2)a.transform.position - origin).sqrMagnitude;

            float distanceB =
                ((Vector2)b.transform.position - origin).sqrMagnitude;

            return distanceB.CompareTo(distanceA);
        });

        return homingTargetBuffer;
    }

    public override void Attack(
        IReadOnlyList<AttackableHealth> targets)
    {
        if (firingController == null ||
            targets == null ||
            targets.Count == 0)
            return;

        if (IsHoming)
        {
            firingController.FireHoming(
                targets,
                HasExtraArrows,
                Tower.EffectiveDamage
            );

            return;
        }

        AttackableHealth target = targets[0];

        if (target == null || !target.IsAlive)
            return;

        firingController.Fire(
            target,
            IsPiercing,
            IsReturning,
            false,
            IsBarrage,
            HasExtraArrows,
            Tower.EffectiveDamage
        );
    }
}