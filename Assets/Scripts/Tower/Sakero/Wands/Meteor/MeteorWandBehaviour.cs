
using System.Collections.Generic;
using UnityEngine;

public class MeteorWandBehaviour : WandAttackBehaviour
{
    [Header("Meteor")]
    [SerializeField] private MeteorProjectile meteorPrefab;

    [Header("Automatic Targeting")]
    [SerializeField, Min(0.1f)] private float targetingRange = 5f;
    [SerializeField, Min(1)] private int targetCount = 3;

    [Header("Resource Debris Upgrade")]
    [SerializeField, Range(0f, 1f)]
    private float resourceDebrisChance = 0.25f;

    [SerializeField, Range(0f, 1f)]
    private float resourceDebrisHealthMultiplier = 0.5f;

    [Header("Meteor Spawn")]
    [SerializeField, Min(1f)] private float spawnHeight = 8f;

    [SerializeField, Min(0f)]
    private float horizontalSpawnSpread = 1.5f;

    [Header("Shooting Star - Right Upgrade")]
    [SerializeField, Range(0f, 1f)]
    private float shootingStarChance = 0.2f;


    private readonly List<AttackableHealth> nearbyTargets = new();

    public override bool UsesAutomaticTargeting => true;

    public override void Initialize(SakeroWand wand)
    {
        base.Initialize(wand);
    }

    public override void Attack(AttackableHealth target)
    {
        if (!IsValidTarget(target))
            return;

        SpawnMeteor(target, Wand.CurrentDamage);
    }

    public override void AutoAttack()
    {
        FindNearbyTargets();

        foreach (AttackableHealth target in nearbyTargets)
        {
            SpawnMeteor(target, Wand.CurrentDamage);
        }

        AttackableHealth hoveredTarget = Wand != null
            ? Wand.GetHoveredTarget()
            : null;

        if (IsValidTarget(hoveredTarget))
        {
            SpawnMeteor(hoveredTarget, Wand.CurrentDamage);
        }
    }

    private void FindNearbyTargets()
    {
        nearbyTargets.Clear();

        var targets = AttackableTargetRegistry.Targets;

        if (targets == null)
            return;

        Vector2 origin = Wand.transform.position;
        float rangeSquared = targetingRange * targetingRange;

        List<AttackableHealth> candidates = new();

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth candidate = targets[i];

            if (!IsValidTarget(candidate))
                continue;

            Vector2 offset =
                (Vector2)candidate.transform.position - origin;

            if (offset.sqrMagnitude <= rangeSquared)
                candidates.Add(candidate);
        }

        // Sort targets by distance from Sakero.
        candidates.Sort((a, b) =>
        {
            float distanceA =
                ((Vector2)a.transform.position - origin).sqrMagnitude;

            float distanceB =
                ((Vector2)b.transform.position - origin).sqrMagnitude;

            return distanceA.CompareTo(distanceB);
        });

        int count = Mathf.Min(targetCount, candidates.Count);

        for (int i = 0; i < count; i++)
        {
            nearbyTargets.Add(candidates[i]);
        }
    }

    private void SpawnMeteor(
        AttackableHealth target,
        float damage)
    {
        if (meteorPrefab == null || !IsValidTarget(target))
            return;

        Vector3 spawnPosition = GetRandomSpawnPosition(target);

        GameObject meteorObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    meteorPrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                )
                : Instantiate(
                    meteorPrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                );

        if (meteorObject == null)
            return;

       
        MeteorProjectile meteor =
            meteorObject.GetComponent<MeteorProjectile>();

        if (meteor != null)
        {
            bool isShootingStar =
                Wand.HasRightUpgrade &&
                Random.value <= shootingStarChance;

            meteor.Initialize(
                target,
                damage,
                Wand.HasLeftUpgrade,
                resourceDebrisChance,
                resourceDebrisHealthMultiplier,
                isShootingStar
            );

            SoundFXManager.Instance?.PlaySound(
                isShootingStar ? "ShootingStarAttack" : "MeteorAttack",
                isShootingStar ? 0.25f : 0.15f,
                0.2f,
                isShootingStar ? 155 : 170
            );
        }
        else
        {
            Debug.LogWarning(
                "Meteor prefab is missing MeteorProjectile."
            );

            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.ReturnObject(meteorObject);
            else
                Destroy(meteorObject);
        }
    }

   
    private Vector3 GetRandomSpawnPosition(AttackableHealth target)
    {
        Vector3 targetPosition = target.transform.position;

        float randomOffset = Random.Range(
            -horizontalSpawnSpread,
            horizontalSpawnSpread
        );

        float spawnX = targetPosition.x + randomOffset;
        float spawnY = targetPosition.y + spawnHeight;

        return new Vector3(
            spawnX,
            spawnY,
            targetPosition.z
        );
    }

        private bool IsValidTarget(AttackableHealth target)
        {
            return target != null &&
                target.gameObject.activeInHierarchy &&
                target.IsAlive;
        }

        public override void HandleTowerImpact(
            TowerSection section,
            AttackableHealth target)
        {
            if (section == null || !IsValidTarget(target))
                return;

            SpawnMeteor(target, Wand.CurrentDamage);
        }
    }
