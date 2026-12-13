using System.Collections.Generic;
using UnityEngine;

public static class AttackableTargetRegistry
{
    private static readonly List<AttackableHealth> targets = new();

    private static readonly Dictionary<AttackableHealth, int> targetIndices = new();

    private static readonly Dictionary<AttackableHealth, Collider2D> targetColliders = new();

    public static IReadOnlyList<AttackableHealth> Targets => targets;
    public static int ActiveEnemyCount { get; private set; }

    public static void Register(AttackableHealth target)
    {
        if (target == null || targetIndices.ContainsKey(target))
            return;

        targetIndices[target] = targets.Count;
        targets.Add(target);

        if (target.IsEnemy)
            ActiveEnemyCount++;

        if (!targetColliders.ContainsKey(target))
        {
            targetColliders[target] =
                target.GetComponentInChildren<Collider2D>();
        }
    }

    public static void Unregister(AttackableHealth target)
    {
        if (ReferenceEquals(target, null))
            return;

        if (!targetIndices.TryGetValue(target, out int index))
            return;

        targetIndices.Remove(target);

        if (target.IsEnemy && ActiveEnemyCount > 0)
            ActiveEnemyCount--;

        int lastIndex = targets.Count - 1;

        if (index != lastIndex)
        {
            AttackableHealth swapped = targets[lastIndex];
            targets[index] = swapped;
            targetIndices[swapped] = index;
        }

        targets.RemoveAt(lastIndex);
    }

    public static void OnTargetDestroyed(AttackableHealth target)
    {
        if (ReferenceEquals(target, null))
            return;

        Unregister(target);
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
        targetIndices.Clear();
        targetColliders.Clear();
        ActiveEnemyCount = 0;
    }
}