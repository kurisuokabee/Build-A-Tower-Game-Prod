using System.Collections.Generic;
using UnityEngine;

public static class AttackableTargetRegistry
{
    private static readonly List<AttackableHealth> targets = new();

    private static readonly HashSet<AttackableHealth> registeredTargets = new();

    private static readonly Dictionary<AttackableHealth, Collider2D> targetColliders = new();

    public static IReadOnlyList<AttackableHealth> Targets => targets;

    public static void Register(AttackableHealth target)
    {
        if (target == null || !registeredTargets.Add(target))
            return;

        targets.Add(target);

        targetColliders[target] =
            target.GetComponentInChildren<Collider2D>();
    }

    public static void Unregister(AttackableHealth target)
    {
        if (ReferenceEquals(target, null))
            return;

        if (!registeredTargets.Remove(target))
            return;

        targets.Remove(target);
        targetColliders.Remove(target);
    }

    public static Collider2D GetCollider(AttackableHealth target)
    {
        if (target == null)
            return null;

        targetColliders.TryGetValue(target, out Collider2D collider);

        return collider;
    }

    public static void Clear()
    {
        targets.Clear();
        registeredTargets.Clear();
        targetColliders.Clear();
    }
}