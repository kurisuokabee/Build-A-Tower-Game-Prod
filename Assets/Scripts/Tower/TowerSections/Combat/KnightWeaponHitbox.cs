using System.Collections.Generic;
using UnityEngine;

public class KnightWeaponHitbox : MonoBehaviour
{
    private TowerSection towerSection;
    private Collider2D weaponCollider;

    private float damage;

    private bool canHit;

    // Sakero
    private bool sakeroAttackActive;
    public bool HasHitSakero { get; private set; }

    // Angel Knights
    private bool angelBonusesActive;
    private float debrisDamageMultiplier = 1.5f;
    private float extraRewardChance = 0.2f;
    private float extraRewardMultiplier = 2f;

    // Archangels
    private bool archangelsActive;

    // Demon Knights
    private bool demonBonusesActive;
    private float demonEnemyDamageMultiplier = 1.5f;

    // Hell Spawn
    private bool hellSpawnActive;
    private float hellSpawnChance = 0.5f;
    private float hellSpawnHealthMultiplier = 2f;
    private float hellSpawnDamageMultiplier = 1.5f;
    private float hellSpawnRewardMultiplier = 2f;

    private void Awake()
    {
        towerSection = GetComponentInParent<TowerSection>();
        weaponCollider = GetComponent<Collider2D>();

        if (weaponCollider != null)
            weaponCollider.enabled = false;
    }

    public void SetDamage(float value)
    {
        damage = value;
    }

    public void SetAngelBonuses(
        bool active,
        float damageMultiplier,
        float rewardChance,
        float rewardMultiplier)
    {
        angelBonusesActive = active;
        debrisDamageMultiplier = Mathf.Max(1f, damageMultiplier);
        extraRewardChance = Mathf.Clamp01(rewardChance);
        extraRewardMultiplier = Mathf.Max(1f, rewardMultiplier);
    }

    public void SetArchangelsActive(bool active)
    {
        archangelsActive = active;
    }

    public void SetDemonBonuses(bool active, float enemyDamageMultiplier)
    {
        demonBonusesActive = active;
        demonEnemyDamageMultiplier = Mathf.Max(1f, enemyDamageMultiplier);
    }

    public void SetHellSpawn(
        bool active,
        float chance,
        float healthMultiplier,
        float damageMultiplier,
        float rewardMultiplier)
    {
        hellSpawnActive = active;
        hellSpawnChance = Mathf.Clamp01(chance);
        hellSpawnHealthMultiplier = Mathf.Max(1f, healthMultiplier);
        hellSpawnDamageMultiplier = Mathf.Max(1f, damageMultiplier);
        hellSpawnRewardMultiplier = Mathf.Max(1f, rewardMultiplier);
    }

    public void SetSakeroAttack(bool active)
    {
        if (sakeroAttackActive == active)
            return;

        sakeroAttackActive = active;

        if (active)
            HasHitSakero = false;
    }

    public void SetActive(bool active)
    {
        if (canHit == active)
            return;

        canHit = active;

        if (weaponCollider != null)
            weaponCollider.enabled = active;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHitTarget(other);
    }

    private void TryHitTarget(Collider2D other)
    {
        if (!canHit)
            return;

        SakeroWand sakero = other.GetComponentInParent<SakeroWand>();

        // Ignore Sakero completely unless this is an active Sakero attack.
        if (sakero != null)
        {
            if (sakeroAttackActive)
                TryHitSakero();

            return;
        }

        AttackableHealth target =
            other.GetComponentInParent<AttackableHealth>();

        if (target == null ||
            !target.isActiveAndEnabled ||
            !target.IsAlive)
            return;

        if (towerSection != null &&
            !towerSection.CanTarget(target))
            return;

        towerSection?.ApplyWandImpact(target);

        if (!target.IsAlive)
            return;

        bool isDebris = target.IsDebris;
        bool isEnemy = target.IsEnemy;

        float finalDamage = damage;
        float rewardMultiplier = 1f;

        if (isDebris)
        {
            if (archangelsActive)
            {
                finalDamage = Mathf.Max(damage, target.CurrentHealth);
                rewardMultiplier = 2f;
            }
            else if (angelBonusesActive)
            {
                finalDamage *= debrisDamageMultiplier;

                if (finalDamage >= target.CurrentHealth &&
                    Random.value < extraRewardChance)
                {
                    rewardMultiplier = extraRewardMultiplier;
                }
            }
        }

        if (isEnemy && demonBonusesActive)
            finalDamage *= demonEnemyDamageMultiplier;

        if (isEnemy && hellSpawnActive)
        {
            bool enemyDied = false;

            void HandleTargetDeath()
            {
                enemyDied = true;
            }

            target.OnDied += HandleTargetDeath;

            target.TakeDamageWithHellSpawn(
                finalDamage,
                rewardMultiplier,
                hellSpawnChance,
                hellSpawnHealthMultiplier,
                hellSpawnDamageMultiplier,
                hellSpawnRewardMultiplier
            );

            target.OnDied -= HandleTargetDeath;

            if (enemyDied)
                TowerSectionUnlockManager.RecordEnemyKill(TowerUpgradeID.Knight);

            return;
        }

        if (towerSection != null)
        {
            towerSection.ApplyDamageToTarget(
                target,
                finalDamage,
                rewardMultiplier);
        }
        else
        {
            target.TakeDamage(finalDamage, rewardMultiplier);
        }
    }

    private void TryHitSakero()
    {
        if (!sakeroAttackActive || HasHitSakero)
            return;

        HasHitSakero = true;

        if (AbyssManager.Instance != null)
            AbyssManager.Instance.DamageTower(GetCurrentDamage());
    }

    private int GetCurrentDamage()
    {
        return Mathf.Max(1, Mathf.RoundToInt(damage));
    }

    private void OnDisable()
    {
        canHit = false;
        sakeroAttackActive = false;
        HasHitSakero = false;

        if (weaponCollider != null)
            weaponCollider.enabled = false;
    }
}