using System.Collections.Generic;
using UnityEngine;

public class ThundercloudWandBehaviour : WandAttackBehaviour
{
    [Header("Thundercloud")]
    [SerializeField] private ThundercloudEffect thundercloudPrefab;
    [SerializeField] private int maxTargets = 2;
    [SerializeField] private float chainRange = 3f;
    [SerializeField] private float lightningDuration = 0.15f;
    [SerializeField] private ElectricLightning lightningPrefab;

    [Header("Lightning Spawn Offset")]
    [SerializeField] private float randomSpawnOffsetX = 0.4f;
    [SerializeField] private float randomSpawnOffsetY = 0.2f;

    [Header("Typhoon - Left Upgrade")]
    [SerializeField] private int additionalChains = 1;
    [SerializeField, Range(0f, 1f)]
    private float thunderstrikeChance = 0.2f;
    [SerializeField] private float thunderstrikeDamageMultiplier = 1f;
    [SerializeField] private float cameraTopOffset = 1f;

    [Header("Nimbus - Right Upgrade")]
    [SerializeField] private Vector2 nimbusSpawnOffset = new Vector2(2f, 1f);

    private readonly HashSet<AttackableHealth> cloudHitTargets = new();
    private readonly HashSet<AttackableHealth> nimbusHitTargets = new();
    private readonly HashSet<AttackableHealth> towerImpactHitTargets = new();
    private readonly List<AttackableHealth> candidateTargetsBuffer = new();

    private ThundercloudEffect thundercloud;
    private ThundercloudEffect nimbusCloud;
    private Camera mainCamera;

    public override bool UsesAutomaticTargeting => true;

    public override void Initialize(SakeroWand wand)
    {
        base.Initialize(wand);

        mainCamera = Camera.main;

        if (thundercloudPrefab == null)
        {
            Debug.LogError("Thundercloud prefab is missing.", this);
            return;
        }

        ReleaseCloud(ref thundercloud);

        thundercloud = SpawnCloud(wand.transform.position);

        if (thundercloud != null)
            thundercloud.Initialize(wand.transform, true, true);

        UpdateNimbusCloud();
    }

    private void Update()
    {
        UpdateNimbusCloud();
    }

    private void UpdateNimbusCloud()
    {
        if (Wand == null || thundercloud == null)
            return;

        if (Wand.HasRightUpgrade)
        {
            if (nimbusCloud == null)
            {
                Vector3 spawnPosition =
                    thundercloud.transform.position +
                    (Vector3)nimbusSpawnOffset;

                nimbusCloud = SpawnCloud(spawnPosition);

                if (nimbusCloud != null)
                {
                    nimbusCloud.Initialize(Wand.transform, true);
                    nimbusCloud.transform.position = spawnPosition;
                }
            }
        }
        else if (nimbusCloud != null)
        {
            ReleaseCloud(ref nimbusCloud);
        }
    }

    private ThundercloudEffect SpawnCloud(Vector3 position)
    {
        if (thundercloudPrefab == null)
            return null;

        GameObject cloudObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    thundercloudPrefab.gameObject,
                    position,
                    Quaternion.identity
                )
                : Instantiate(
                    thundercloudPrefab.gameObject,
                    position,
                    Quaternion.identity
                );

        if (cloudObject == null)
            return null;

        if (cloudObject.TryGetComponent(out ThundercloudEffect effect))
            return effect;

        Debug.LogWarning(
            "Thundercloud prefab is missing ThundercloudEffect."
        );

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(cloudObject);
        else
            Destroy(cloudObject);

        return null;
    }

    private void ReleaseCloud(ref ThundercloudEffect cloud)
    {
        if (cloud == null)
            return;

        GameObject cloudObject = cloud.gameObject;
        cloud = null;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(cloudObject);
        else
            Destroy(cloudObject);
    }

    public override void AutoAttack()
    {
        Attack(null);
    }

    public override void Attack(AttackableHealth target)
    {
        if (thundercloud == null || lightningPrefab == null)
            return;

        bool serenityActive =
            TowerUtilities.Instance != null &&
            TowerUtilities.Instance.IsSerenityActive;

        if (serenityActive)
        {
            if (!IsValidTarget(target))
                return;

            float rangeSquared = Wand.SerenityRange * Wand.SerenityRange;

            // Original cloud uses its own Serenity range.
            Vector2 cloudOffset =
                (Vector2)target.transform.position -
                (Vector2)thundercloud.transform.position;

            if (cloudOffset.sqrMagnitude <= rangeSquared)
            {
                cloudHitTargets.Clear();
                PerformCloudAttack(
                    thundercloud,
                    cloudHitTargets,
                    target
                );
            }

            // Nimbus uses its own Serenity range.
            if (nimbusCloud != null)
            {
                Vector2 nimbusOffset =
                    (Vector2)target.transform.position -
                    (Vector2)nimbusCloud.transform.position;

                if (nimbusOffset.sqrMagnitude <= rangeSquared)
                {
                    nimbusHitTargets.Clear();
                    PerformCloudAttack(
                        nimbusCloud,
                        nimbusHitTargets,
                        target
                    );
                }
            }

            return;
        }

        // Preserve existing normal attack behavior.
        cloudHitTargets.Clear();
        PerformCloudAttack(
            thundercloud,
            cloudHitTargets,
            target
        );

        if (nimbusCloud == null)
            return;

        nimbusHitTargets.Clear();

        if (IsValidTarget(target))
            nimbusHitTargets.Add(target);

        AttackableHealth nimbusTarget = FindRandomTargetInRange(
            nimbusCloud.transform.position,
            nimbusHitTargets,
            Wand.SerenityRange
        );

        if (nimbusTarget == null)
            return;

        PerformCloudAttack(
            nimbusCloud,
            nimbusHitTargets,
            nimbusTarget
        );
    }

    public override void CollectAdditionalSerenityTargets(
        List<AttackableHealth> targets)
    {
        CollectCloudSerenityTargets(thundercloud, targets);
        CollectCloudSerenityTargets(nimbusCloud, targets);
    }

    private void CollectCloudSerenityTargets(
        ThundercloudEffect cloud,
        List<AttackableHealth> targets)
    {
        if (cloud == null)
            return;

        Vector2 cloudPosition = cloud.transform.position;
        float rangeSquared = Wand.SerenityRange * Wand.SerenityRange;

        var registeredTargets = AttackableTargetRegistry.Targets;

        for (int i = 0; i < registeredTargets.Count; i++)
        {
            AttackableHealth target = registeredTargets[i];

            if (!IsValidTarget(target))
                continue;

            Vector2 offset =
                (Vector2)target.transform.position - cloudPosition;

            if (offset.sqrMagnitude > rangeSquared)
                continue;

            if (!targets.Contains(target))
                targets.Add(target);
        }
    }

    public override void HandleTowerImpact(
        TowerSection section,
        AttackableHealth target)
    {
        if (section == null ||
            !IsValidTarget(target) ||
            lightningPrefab == null)
            return;

        PerformTowerImpactAttack(
            target,
            Wand.CurrentDamage
        );
    }

    private void PerformTowerImpactAttack(
        AttackableHealth startingTarget,
        float damage)
    {
        if (!IsValidTarget(startingTarget))
            return;

        towerImpactHitTargets.Clear();

        int totalChains = maxTargets;

        if (Wand.HasLeftUpgrade)
            totalChains += additionalChains;

        startingTarget.TakeDamage(damage);

        if (IsValidTarget(startingTarget) &&
            Random.value <= thunderstrikeChance)
        {
            TriggerThunderstrike(startingTarget);
        }

        towerImpactHitTargets.Add(startingTarget);

        Vector3 previousPosition =
            startingTarget.transform.position;

        for (int chain = 0; chain < totalChains; chain++)
        {
            AttackableHealth nextTarget = FindNearestTarget(
                previousPosition,
                towerImpactHitTargets,
                chainRange
            );

            if (nextTarget == null)
                break;

            Vector3 targetPosition =
                nextTarget.transform.position;

            SpawnLightning(
                previousPosition,
                targetPosition
            );

            SoundFXManager.Instance?.PlaySound(
                "Electric", 0.5f, 0.2f, 200
            );

            nextTarget.TakeDamage(damage);

            if (Wand.HasLeftUpgrade &&
                IsValidTarget(nextTarget) &&
                Random.value <= thunderstrikeChance)
            {
                TriggerThunderstrike(nextTarget);
            }

            towerImpactHitTargets.Add(nextTarget);
            previousPosition = targetPosition;
        }
    }

    private void PerformCloudAttack(
        ThundercloudEffect cloud,
        HashSet<AttackableHealth> allHitTargets,
        AttackableHealth startingTarget)
    {
        if (cloud == null)
            return;

        Vector3 cloudPosition = cloud.transform.position;

        int totalChains = maxTargets;

        if (Wand.HasLeftUpgrade)
            totalChains += additionalChains;

        for (int chain = 0; chain < totalChains; chain++)
        {
            AttackableHealth firstTarget = null;

            if (chain == 0 &&
                IsValidTarget(startingTarget) &&
                !allHitTargets.Contains(startingTarget))
            {
                firstTarget = startingTarget;
            }
            else
            {
                firstTarget = FindRandomTargetInRange(
                    cloudPosition,
                    allHitTargets,
                    Wand.SerenityRange
                );
            }

            if (firstTarget == null)
                break;

            AttackableHealth currentTarget = firstTarget;

            Vector3 previousPosition =
                GetRandomLightningSpawnPosition(cloud);

            // Each chain can hit up to 6 targets.
            for (int i = 0; i < 6; i++)
            {
                if (!IsValidTarget(currentTarget))
                    break;

                allHitTargets.Add(currentTarget);

                Vector3 targetPosition =
                    currentTarget.transform.position;

                SpawnLightning(
                    previousPosition,
                    targetPosition
                );

                SoundFXManager.Instance?.PlaySound(
                    "Electric", 0.5f, 0.2f, 200
                );

                currentTarget.TakeDamage(Wand.CurrentDamage);

                if (Wand.HasLeftUpgrade &&
                    IsValidTarget(currentTarget) &&
                    Random.value <= thunderstrikeChance)
                {
                    TriggerThunderstrike(currentTarget);
                }

                previousPosition = targetPosition;

                currentTarget = FindNearestTarget(
                    targetPosition,
                    allHitTargets,
                    chainRange
                );

                if (currentTarget == null)
                    break;
            }
        }
    }

    private AttackableHealth FindRandomTargetInRange(
        Vector2 origin,
        HashSet<AttackableHealth> hitTargets,
        float searchRange)
    {
        var targets = AttackableTargetRegistry.Targets;
        float rangeSquared = searchRange * searchRange;

        candidateTargetsBuffer.Clear();

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth candidate = targets[i];

            if (!IsValidTarget(candidate) ||
                hitTargets.Contains(candidate))
                continue;

            float distanceSquared =
                ((Vector2)candidate.transform.position - origin).sqrMagnitude;

            if (distanceSquared > rangeSquared)
                continue;

            candidateTargetsBuffer.Add(candidate);
        }

        if (candidateTargetsBuffer.Count == 0)
            return null;

        return candidateTargetsBuffer[
            Random.Range(0, candidateTargetsBuffer.Count)
        ];
    }

    private AttackableHealth FindNearestTarget(
        Vector2 origin,
        HashSet<AttackableHealth> hitTargets,
        float searchRange)
    {
        var targets = AttackableTargetRegistry.Targets;

        AttackableHealth nearestTarget = null;
        float nearestDistanceSquared = searchRange * searchRange;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth candidate = targets[i];

            if (!IsValidTarget(candidate) ||
                hitTargets.Contains(candidate))
                continue;

            float distanceSquared =
                ((Vector2)candidate.transform.position - origin).sqrMagnitude;

            if (distanceSquared >= nearestDistanceSquared)
                continue;

            nearestDistanceSquared = distanceSquared;
            nearestTarget = candidate;
        }

        return nearestTarget;
    }

    private bool IsValidTarget(AttackableHealth target)
    {
        return target != null &&
               target.gameObject.activeInHierarchy &&
               target.IsAlive;
    }

    private void TriggerThunderstrike(AttackableHealth target)
    {
        if (!IsValidTarget(target))
            return;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        Vector3 targetPosition = target.transform.position;

        float cameraTop = mainCamera.ViewportToWorldPoint(
            new Vector3(0.5f, 1f, 0f)
        ).y;

        Vector3 skyPosition = new Vector3(
            targetPosition.x,
            cameraTop + cameraTopOffset,
            targetPosition.z
        );

        SpawnLightning(skyPosition, targetPosition);

        SoundFXManager.Instance?.PlaySound("Thunderstrike", 0.5f, 0.2f, 150);

        target.TakeDamage(
            Wand.CurrentDamage * thunderstrikeDamageMultiplier
        );
    }

    private void SpawnLightning(
        Vector3 startPosition,
        Vector3 endPosition)
    {
        GameObject lightningObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    lightningPrefab.gameObject,
                    startPosition,
                    Quaternion.identity
                )
                : Instantiate(
                    lightningPrefab.gameObject,
                    startPosition,
                    Quaternion.identity
                );

        if (lightningObject == null)
            return;

        if (lightningObject.TryGetComponent(out ElectricLightning lightning))
        {
            lightning.Initialize(
                startPosition,
                endPosition,
                lightningDuration
            );
        }
        else
        {
            Debug.LogWarning(
                "The lightning prefab is missing ElectricLightning."
            );

            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.ReturnObject(lightningObject);
            else
                Destroy(lightningObject);
        }
    }

    private Vector3 GetRandomLightningSpawnPosition(
        ThundercloudEffect cloud)
    {
        Vector3 cloudPosition = cloud.transform.position;

        Vector2 randomOffset = new Vector2(
            Random.Range(-randomSpawnOffsetX, randomSpawnOffsetX),
            Random.Range(-randomSpawnOffsetY, randomSpawnOffsetY)
        );

        return cloudPosition + (Vector3)randomOffset;
    }

    private void OnDisable()
    {
        ReleaseCloud(ref thundercloud);
        ReleaseCloud(ref nimbusCloud);
    }

    private void OnDestroy()
    {
        ReleaseCloud(ref thundercloud);
        ReleaseCloud(ref nimbusCloud);
    }
}