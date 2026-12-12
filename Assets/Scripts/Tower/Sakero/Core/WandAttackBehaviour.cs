using UnityEngine;
using System.Collections.Generic;

public abstract class WandAttackBehaviour : MonoBehaviour
{
    protected SakeroWand Wand { get; private set; }
    public virtual bool UsesAutomaticTargeting => false;
    public virtual bool UsesSingleSerenityAttack => false;
    public virtual float AttackSpeedMultiplier => 1f;
    public virtual void SerenityAttack()
    {
        AutoAttack();
    }

    public virtual void Initialize(SakeroWand wand)
    {
        Wand = wand;
    }

    public abstract void Attack(AttackableHealth target);

    public virtual void HandleTowerImpact(
        TowerSection section,
        AttackableHealth target)
    {
        // Optional effect implemented by individual wand behaviours.
    }

    public virtual void CollectAdditionalSerenityTargets(
    List<AttackableHealth> targets)
{
}

    public virtual void AutoAttack()
    {
    }
}