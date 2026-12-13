using System.Collections.Generic;
using UnityEngine;

public static class WhirlwindProjectileRegistry
{
    private static readonly HashSet<IWhirlwindAffectable> projectiles = new();
    private static readonly HashSet<WhirlwindEffect> whirlwinds = new();

    public static IEnumerable<IWhirlwindAffectable> Projectiles => projectiles;

    public static void Register(IWhirlwindAffectable projectile)
    {
        if (projectile is not MonoBehaviour behaviour ||
            behaviour == null ||
            !behaviour.isActiveAndEnabled)
        {
            return;
        }

        projectiles.Add(projectile);

        RefreshProjectile(projectile);
    }

    public static void Unregister(IWhirlwindAffectable projectile)
    {
        if (projectile == null)
            return;

        projectiles.Remove(projectile);
    }

    public static void RegisterWhirlwind(WhirlwindEffect whirlwind)
    {
        if (whirlwind == null)
            return;

        whirlwinds.Add(whirlwind);
    }

    public static void UnregisterWhirlwind(WhirlwindEffect whirlwind)
    {
        if (whirlwind == null)
            return;

        whirlwinds.Remove(whirlwind);
    }

    public static void RefreshProjectile(IWhirlwindAffectable projectile)
    {
        TryApplyBuffFromActiveWhirlwinds(projectile, null);
    }

    public static void HandleProjectileExitedWhirlwind(
        IWhirlwindAffectable projectile,
        WhirlwindEffect exitedWhirlwind)
    {
        if (projectile is not Component component || component == null)
            return;

        if (!TryApplyBuffFromActiveWhirlwinds(projectile, exitedWhirlwind))
            projectile.RemoveWhirlwindBuff();
    }

    private static bool TryApplyBuffFromActiveWhirlwinds(
        IWhirlwindAffectable projectile,
        WhirlwindEffect excludeWhirlwind)
    {
        if (projectile is not MonoBehaviour behaviour ||
            behaviour == null ||
            !behaviour.isActiveAndEnabled)
        {
            return false;
        }

        Vector3 position = behaviour.transform.position;

        bool insideAny = false;
        float bestSpeedMultiplier = 1f;
        float bestDamageMultiplier = 1f;
        float bestExplosionRadiusBonus = 0f;

        foreach (WhirlwindEffect whirlwind in whirlwinds)
        {
            if (whirlwind == null ||
                whirlwind == excludeWhirlwind ||
                !whirlwind.IsActive ||
                !whirlwind.IsInside(position))
            {
                continue;
            }

            whirlwind.TrackAffectedProjectile(projectile);

            if (!insideAny)
            {
                bestSpeedMultiplier = whirlwind.ProjectileSpeedMultiplier;
                bestDamageMultiplier = whirlwind.ProjectileDamageMultiplier;
                bestExplosionRadiusBonus = whirlwind.ExplosionRadiusBonus;
                insideAny = true;
            }
            else
            {
                bestSpeedMultiplier = Mathf.Max(
                    bestSpeedMultiplier,
                    whirlwind.ProjectileSpeedMultiplier
                );
                bestDamageMultiplier = Mathf.Max(
                    bestDamageMultiplier,
                    whirlwind.ProjectileDamageMultiplier
                );
                bestExplosionRadiusBonus = Mathf.Max(
                    bestExplosionRadiusBonus,
                    whirlwind.ExplosionRadiusBonus
                );
            }
        }

        if (!insideAny)
            return false;

        projectile.ApplyWhirlwindBuff(
            bestSpeedMultiplier,
            bestDamageMultiplier,
            bestExplosionRadiusBonus
        );

        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        projectiles.Clear();
        whirlwinds.Clear();
    }
}