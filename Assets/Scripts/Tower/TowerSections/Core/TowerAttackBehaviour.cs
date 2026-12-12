
using System.Collections.Generic;
using UnityEngine;

public abstract class TowerAttackBehaviour : MonoBehaviour
{
    protected TowerSection Tower { get; private set; }

    public virtual float AttackSpeedMultiplier => 1f;
    public virtual bool AttackWithoutTargets => false;

    public virtual void Initialize(TowerSection tower)
    {
        Tower = tower;
    }

    public virtual IReadOnlyList<AttackableHealth> FindTargets()
    {
        return System.Array.Empty<AttackableHealth>();
    }

    public abstract void Attack(
        IReadOnlyList<AttackableHealth> targets
    );
}
