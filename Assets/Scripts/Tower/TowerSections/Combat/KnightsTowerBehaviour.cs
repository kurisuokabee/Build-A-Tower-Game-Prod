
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

    private void AssignTargets(bool demonBranchSelected)
    {
        HashSet<AttackableHealth> assignedTargets = new();

        if (flailKnight.CurrentTarget != null &&
            flailKnight.CurrentTarget.IsAlive)
        {
            assignedTargets.Add(flailKnight.CurrentTarget);
        }

        if (swordKnight.CurrentTarget != null &&
            swordKnight.CurrentTarget.IsAlive)
        {
            assignedTargets.Add(swordKnight.CurrentTarget);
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

        AssignTargetToKnight(flailKnight, assignedTargets);
        AssignTargetToKnight(swordKnight, assignedTargets);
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

        List<AttackableHealth> validTargets = new();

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

            if (!IsValidTarget(target))
                continue;

            float distanceSquared =
                ((Vector2)target.transform.position -
                 towerPosition).sqrMagnitude;

            if (distanceSquared > rangeSquared)
                continue;

            validTargets.Add(target);
        }

        if (validTargets.Count == 0)
            return null;

        return validTargets[Random.Range(0, validTargets.Count)];
    }

    
    private bool IsValidTarget(AttackableHealth target)
    {
        var branch = upgradeTree != null
            ? upgradeTree.SelectedBranch
            : TowerSectionUpgradeTree.UpgradeChoice.None;

        bool isDebris =
            target.GetComponentInParent<DebrisSetup>() != null;

        bool isEnemy =
            target.GetComponentInParent<EnemySetup>() != null;

        bool isBoss =
            target.GetComponentInParent<BossController>() != null;

        bool isBossProjectile =
            target.GetComponentInParent<BossProjectile>() != null;

        switch (branch)
        {
            case TowerSectionUpgradeTree.UpgradeChoice.Left:
                return isDebris;

            case TowerSectionUpgradeTree.UpgradeChoice.Right:
                return isEnemy || isBoss || isBossProjectile;

            default:
                return isDebris || isEnemy || isBoss || isBossProjectile;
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
