
using System.Collections.Generic;
using UnityEngine;

public class KnightsTowerBehaviour : TowerAttackBehaviour
{
    private KnightFamiliarController flailKnight;
    private KnightFamiliarController swordKnight;

    private TowerSectionUpgradeTree upgradeTree;
    private SakeroWand sakeroWand;

    [Header("Angel Knights")]
    [SerializeField, Min(1f)]
    private float debrisDamageMultiplier = 1.5f;

    [SerializeField, Range(0f, 1f)]
    private float extraRewardChance = 0.2f;

    [SerializeField, Min(1f)]
    private float extraRewardMultiplier = 2f;

    [Header("Archangels")]
    [SerializeField, Range(0.05f, 1f)]
    private float archangelAttackSpeedMultiplier = 0.25f;

    [Header("Demon Knights")]
    [SerializeField, Min(1f)]
    private float demonEnemyDamageMultiplier = 1.5f;

    [SerializeField, Min(1f)]
    private float demonAttackSpeedMultiplier = 1.5f;

    [SerializeField, Range(0f, 1f)]
    private float sakeroTargetChance = 0.1f;

    [SerializeField, Min(1f)]
    private float sakeroTargetInterval = 30f;

    private float sakeroTargetTimer;
    private bool wasDemonBranchSelected;
    private bool pendingSakeroTarget;

    [Header("Hell Spawn")]
    [SerializeField, Range(0f, 1f)]
    private float hellSpawnChance = 0.5f;

    [SerializeField, Min(1f)]
    private float hellSpawnHealthMultiplier = 2f;

    [SerializeField, Min(1f)]
    private float hellSpawnDamageMultiplier = 1.5f;

    [SerializeField, Min(1f)]
    private float hellSpawnRewardMultiplier = 2f;

    public float ApostlesDebrisDamageMultiplier =>
        debrisDamageMultiplier;

    public float ApostlesExtraRewardChance =>
        extraRewardChance;

    public float ApostlesRewardMultiplier =>
        extraRewardMultiplier;

    public override void Initialize(TowerSection tower)
    {
        base.Initialize(tower);

        upgradeTree = tower.GetComponent<TowerSectionUpgradeTree>();

        KnightFamiliarController[] knights =
            tower.GetComponentsInChildren<KnightFamiliarController>(true);

        if (knights.Length < 2)
        {
            Debug.LogError(
                "[Knights] Expected two KnightFamiliarController components.",
                tower);

            return;
        }

        flailKnight = knights[0];
        swordKnight = knights[1];

        sakeroWand = FindAnyObjectByType<SakeroWand>();

        sakeroTargetTimer = sakeroTargetInterval;
        wasDemonBranchSelected = false;
        pendingSakeroTarget = false;

        flailKnight.Initialize();
        swordKnight.Initialize();
    }

    private void Update()
    {
        if (Tower == null ||
            flailKnight == null ||
            swordKnight == null)
            return;

        if (sakeroWand == null)
            sakeroWand = FindAnyObjectByType<SakeroWand>();

        float damage = Tower.EffectiveDamage;
        float attackSpeed = Tower.EffectiveAttacksPerSecond;

        var branch = upgradeTree != null
            ? upgradeTree.SelectedBranch
            : TowerSectionUpgradeTree.UpgradeChoice.None;

        var specialization = upgradeTree != null
            ? upgradeTree.SelectedSpecialization
            : TowerSectionUpgradeTree.UpgradeChoice.None;

        bool angelBranchSelected =
            branch == TowerSectionUpgradeTree.UpgradeChoice.Left;

        bool demonBranchSelected =
            branch == TowerSectionUpgradeTree.UpgradeChoice.Right;

        bool archangelsActive =
            angelBranchSelected &&
            specialization ==
            TowerSectionUpgradeTree.UpgradeChoice.Left2;

        bool hellSpawnActive =
            demonBranchSelected &&
            specialization ==
            TowerSectionUpgradeTree.UpgradeChoice.Right2;

        if (archangelsActive)
            attackSpeed *= archangelAttackSpeedMultiplier;

        if (demonBranchSelected)
            attackSpeed *= demonAttackSpeedMultiplier;

        flailKnight.SetStats(damage, attackSpeed);
        swordKnight.SetStats(damage, attackSpeed);

        flailKnight.SetAngelBonuses(
            angelBranchSelected,
            debrisDamageMultiplier,
            extraRewardChance,
            extraRewardMultiplier);

        swordKnight.SetAngelBonuses(
            angelBranchSelected,
            debrisDamageMultiplier,
            extraRewardChance,
            extraRewardMultiplier);

        flailKnight.SetArchangelsActive(archangelsActive);
        swordKnight.SetArchangelsActive(archangelsActive);

        flailKnight.SetDemonBonuses(
            demonBranchSelected,
            demonEnemyDamageMultiplier);

        swordKnight.SetDemonBonuses(
            demonBranchSelected,
            demonEnemyDamageMultiplier);

        flailKnight.SetHellSpawn(
            hellSpawnActive,
            hellSpawnChance,
            hellSpawnHealthMultiplier,
            hellSpawnDamageMultiplier,
            hellSpawnRewardMultiplier);

        swordKnight.SetHellSpawn(
            hellSpawnActive,
            hellSpawnChance,
            hellSpawnHealthMultiplier,
            hellSpawnDamageMultiplier,
            hellSpawnRewardMultiplier);

        flailKnight.SetKnightAppearance(
            angelBranchSelected,
            demonBranchSelected);

        swordKnight.SetKnightAppearance(
            angelBranchSelected,
            demonBranchSelected);

        UpdateSakeroTargetTimer(demonBranchSelected);

        flailKnight.Tick();
        swordKnight.Tick();

        AssignTargets(demonBranchSelected);
    }

    private void UpdateSakeroTargetTimer(bool demonBranchSelected)
    {
        if (!demonBranchSelected)
        {
            wasDemonBranchSelected = false;
            sakeroTargetTimer = sakeroTargetInterval;
            pendingSakeroTarget = false;
            return;
        }

        if (!wasDemonBranchSelected)
        {
            wasDemonBranchSelected = true;
            sakeroTargetTimer = sakeroTargetInterval;
        }

        sakeroTargetTimer -= Time.deltaTime;

        if (sakeroTargetTimer > 0f)
            return;

        sakeroTargetTimer = sakeroTargetInterval;

        if (Random.value < sakeroTargetChance)
            pendingSakeroTarget = true;
    }

    private readonly HashSet<AttackableHealth> assignedTargetsBuffer = new();
    private readonly List<AttackableHealth> validTargetsBuffer = new();

    private void AssignTargets(bool demonBranchSelected)
    {
        assignedTargetsBuffer.Clear();

        if (flailKnight.CurrentTarget != null &&
            flailKnight.CurrentTarget.IsAlive)
        {
            assignedTargetsBuffer.Add(flailKnight.CurrentTarget);
        }

        if (swordKnight.CurrentTarget != null &&
            swordKnight.CurrentTarget.IsAlive)
        {
            assignedTargetsBuffer.Add(swordKnight.CurrentTarget);
        }

        bool sakeroAlreadyAssigned =
            flailKnight.IsTargetingSakero ||
            swordKnight.IsTargetingSakero;

        // Assign a successful Sakero roll to an available Knight.
        if (demonBranchSelected &&
            pendingSakeroTarget &&
            !sakeroAlreadyAssigned &&
            sakeroWand != null)
        {
            if (!flailKnight.IsBusy)
            {
                flailKnight.SetSakeroTarget(sakeroWand.transform);
                pendingSakeroTarget = false;
                sakeroAlreadyAssigned = true;
            }
            else if (!swordKnight.IsBusy)
            {
                swordKnight.SetSakeroTarget(sakeroWand.transform);
                pendingSakeroTarget = false;
                sakeroAlreadyAssigned = true;
            }
        }

        AssignTargetToKnight(flailKnight, assignedTargetsBuffer);
        AssignTargetToKnight(swordKnight, assignedTargetsBuffer);
    }

    private void AssignTargetToKnight(
        KnightFamiliarController knight,
        HashSet<AttackableHealth> assignedTargets)
    {
        if (knight == null || knight.IsBusy)
            return;

        AttackableHealth target = FindTarget(assignedTargets);

        if (target != null)
        {
            assignedTargets.Add(target);
            knight.SetTarget(target);
        }
        else
        {
            knight.BeginReturnToIdle();
        }
    }

    private AttackableHealth FindTarget(
        HashSet<AttackableHealth> assignedTargets)
    {
        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        validTargetsBuffer.Clear();

        float range = Tower.AttackRange;
        float rangeSquared = range * range;

        Vector2 towerPosition = Tower.transform.position;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (target == null ||
                !target.isActiveAndEnabled ||
                !target.IsAlive ||
                assignedTargets.Contains(target))
                continue;

            float distanceSquared =
                ((Vector2)target.transform.position -
                 towerPosition).sqrMagnitude;

            if (distanceSquared > rangeSquared)
                continue;

            if (!IsValidTarget(target))
                continue;

            validTargetsBuffer.Add(target);
        }

        if (validTargetsBuffer.Count == 0)
            return null;

        return validTargetsBuffer[Random.Range(0, validTargetsBuffer.Count)];
    }

    
    private bool IsValidTarget(AttackableHealth target)
    {
        if (Tower != null && !Tower.CanTarget(target))
            return false;

        var branch = upgradeTree != null
            ? upgradeTree.SelectedBranch
            : TowerSectionUpgradeTree.UpgradeChoice.None;

        switch (branch)
        {
            case TowerSectionUpgradeTree.UpgradeChoice.Left:
                return target.IsDebris;

            case TowerSectionUpgradeTree.UpgradeChoice.Right:
                return target.IsEnemy ||
                       target.IsBoss ||
                       target.GetComponentInParent<BossProjectile>() != null;

            default:
                return target.IsDebris ||
                       target.IsEnemy ||
                       target.IsBoss ||
                       target.GetComponentInParent<BossProjectile>() != null;
        }
    }


    public override IReadOnlyList<AttackableHealth> FindTargets()
    {
        return System.Array.Empty<AttackableHealth>();
    }

    public override void Attack(
        IReadOnlyList<AttackableHealth> targets)
    {
        // Knights manage their own attacks.
    }
}
