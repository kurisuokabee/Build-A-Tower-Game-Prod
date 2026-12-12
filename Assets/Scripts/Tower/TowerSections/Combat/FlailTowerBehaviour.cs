
using System.Collections.Generic;
using UnityEngine;

public class FlailTowerBehaviour : TowerAttackBehaviour
{
    private TowerSectionUpgradeTree upgradeTree;
    private FlailWeaponController weaponController;

    private bool IsMultiFlail =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Left;

    private bool IsCharging =>
        IsMultiFlail &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left1;

    private bool IsRoulette =>
        IsMultiFlail &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Left2;

    private bool IsSword =>
        upgradeTree != null &&
        upgradeTree.SelectedBranch ==
        TowerSectionUpgradeTree.UpgradeChoice.Right;

    private bool IsMultiSword =>
        IsSword &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right1;

    public bool GrantsAlliance =>
        IsSword &&
        upgradeTree.SelectedSpecialization ==
        TowerSectionUpgradeTree.UpgradeChoice.Right2;

    private bool HasSecondWeapon =>
        IsMultiFlail || IsMultiSword;

    public override void Initialize(TowerSection tower)
    {
        base.Initialize(tower);

        upgradeTree =
            tower.GetComponent<TowerSectionUpgradeTree>();

        weaponController =
            GetComponentInChildren<FlailWeaponController>(true);

        if (upgradeTree == null)
        {
            Debug.LogError(
                "Flail tower is missing TowerSectionUpgradeTree.",
                tower
            );
        }

        if (weaponController == null)
        {
            Debug.LogError(
                "Flail behaviour prefab is missing FlailWeaponController.",
                this
            );
        }
    }

    private void Update()
    {
        if (Tower == null || weaponController == null)
            return;

        float attackSpeedMultiplier =
            Tower.BaseAttacksPerSecond > 0f
                ? Tower.EffectiveAttacksPerSecond /
                Tower.BaseAttacksPerSecond
                : 1f;

        weaponController.Tick(
            IsCharging,
            HasSecondWeapon,
            IsSword,
            IsRoulette,
            Tower.EffectiveDamage,
            Tower.EffectiveAttacksPerSecond
        );
    }

    public override IReadOnlyList<AttackableHealth> FindTargets()
    {
        return System.Array.Empty<AttackableHealth>();
    }

    public override void Attack(
        IReadOnlyList<AttackableHealth> targets)
    {
        // Flail damage is handled by its weapon hitboxes.
    }
}
