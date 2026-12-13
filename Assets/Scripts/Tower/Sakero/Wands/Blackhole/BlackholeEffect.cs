
using System.Collections.Generic;
using UnityEngine;

public class BlackholeEffect : MonoBehaviour
{
    private class MovementState
    {
        public EnemyMovement enemyMovement;
        public DebrisMovement debrisMovement;

        public bool enemyWasEnabled;
        public bool debrisWasEnabled;
        public int spawnGeneration;
    }

    [Header("Blackhole Settings")]
    [SerializeField] private float radius = 4f;
    [SerializeField] private float pullSpeed = 8f;
    [SerializeField] private float duration = 3f;
    [SerializeField] private float centerDistance = 0.15f;

    [SerializeField, Min(0.01f)]
    private float targetScanInterval = 0.05f;

    [Header("Singularity - Left Upgrade")]
    [SerializeField, Min(0.01f)]
    private float singularityPullSpeedMultiplier = 0.5f;

    [Header("Event Horizon - Right Upgrade")]
    [SerializeField, Range(0f, 1f)]
    private float duplicationChance = 0.2f;

    [SerializeField, Min(0.1f)]
    private float eventHorizonRadius = 1.5f;

    [SerializeField, Min(0f)]
    private float duplicateSpawnOffset = 0.5f;

    [Header("Ring Visuals")]
    [SerializeField] private PixelRing radiusRing;
    [SerializeField] private PixelRing eventHorizonRing;
    [SerializeField] private ParticleSystem blackholeParticles;

    [Header("Serenity")]
    [SerializeField, Min(1f)]
    private float serenityPullSpeedMultiplier = 2.5f;

    private bool serenityActive;

    private float activeRadius;
    private float damage;
    private float damageInterval;
    private float damageTimer;
    private float lifeTimer;
    private float targetScanTimer;

    private bool isPersistent;
    private bool singularityEnabled;
    private bool eventHorizonEnabled;

    private readonly List<AttackableHealth> scanBuffer = new();
    private readonly List<AttackableHealth> targetsInRadius = new();

    private readonly HashSet<AttackableHealth> inRadiusSet = new();
    private readonly Dictionary<AttackableHealth, int> processedTargetGenerations = new();

    private readonly Dictionary<AttackableHealth, MovementState>
        disabledMovement = new();

    private void OnEnable()
    {
        serenityActive = false;
        damage = 0f;
        damageInterval = 1f;
        damageTimer = 0f;
        lifeTimer = 0f;
        targetScanTimer = 0f;
        activeRadius = radius;

        isPersistent = false;
        singularityEnabled = false;
        eventHorizonEnabled = false;

        scanBuffer.Clear();
        targetsInRadius.Clear();
        inRadiusSet.Clear();
        processedTargetGenerations.Clear();
        if (blackholeParticles == null)
            blackholeParticles = GetComponentInChildren<ParticleSystem>(true);

        UpdateParticleVisuals();
    }

    public void SetSerenityActive(bool active)
    {
        serenityActive = active;
    }

    public void SetSerenityRange(float bonusRange)
    {
        float newRadius = radius + Mathf.Max(0f, bonusRange);

        if (Mathf.Approximately(activeRadius, newRadius))
            return;

        activeRadius = newRadius;

        if (radiusRing != null)
            radiusRing.SetRadius(activeRadius);

        UpdateParticleVisuals();
    }

    public void Initialize(
        float newDamage,
        float attacksPerSecond,
        bool persistent,
        bool hasSingularity,
        bool hasEventHorizon)
    {
        damage = Mathf.Max(0f, newDamage);

        damageInterval =
            1f / Mathf.Max(0.01f, attacksPerSecond);

        isPersistent = persistent;
        singularityEnabled = hasSingularity;
        eventHorizonEnabled = hasEventHorizon;

        if (radiusRing != null)
        {
            radiusRing.SetVisible(true);
            radiusRing.SetRadius(activeRadius);
        }

        if (eventHorizonRing != null)
        {
            eventHorizonRing.SetVisible(eventHorizonEnabled);
            eventHorizonRing.SetRadius(eventHorizonRadius);
        }

        UpdateParticleVisuals();
    }

    private void UpdateParticleVisuals()
    {
        if (blackholeParticles == null)
            return;

        float particleRadius = Mathf.Max(0.1f, activeRadius * 0.95f);

        var shape = blackholeParticles.shape;
        shape.radius = particleRadius;

        var main = blackholeParticles.main;
        float inwardSpeed = Mathf.Max(0.5f, Mathf.Abs(main.startSpeed.constant));
        main.startLifetime = Mathf.Max(0.25f, particleRadius / inwardSpeed);
    }

    private void Update()
    {
        lifeTimer += Time.deltaTime;

        targetScanTimer -= Time.deltaTime;

        if (targetScanTimer <= 0f)
        {
            ScanTargets();
            targetScanTimer = Mathf.Max(0.01f, targetScanInterval);
        }

        PullTargets();

        damageTimer += Time.deltaTime;

        while (damageTimer >= damageInterval)
        {
            damageTimer -= damageInterval;
            DamageTargets();
        }

        if (!isPersistent && lifeTimer >= duration)
            ReturnToPool();
    }

    private void ScanTargets()
    {
        scanBuffer.Clear();
        inRadiusSet.Clear();

        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        Vector2 center = transform.position;
        float radiusSquared = activeRadius * activeRadius;

        // Collect registered targets.
        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (target != null)
                scanBuffer.Add(target);
        }

        // Find valid targets inside the blackhole.
        // Bosses are included so they can take damage.
        foreach (AttackableHealth target in scanBuffer)
        {
            if (!IsValidTarget(target))
                continue;

            Vector2 offset =
                (Vector2)target.transform.position - center;

            if (offset.sqrMagnitude > radiusSquared)
                continue;

            inRadiusSet.Add(target);
        }

        // Restore movement for targets that left the radius.
        foreach (AttackableHealth previousTarget in targetsInRadius)
        {
            if (previousTarget == null ||
                !inRadiusSet.Contains(previousTarget))
            {
                RestoreEntityMovement(previousTarget);
            }
        }

        targetsInRadius.Clear();

        // Keep only targets inside the radius.
        foreach (AttackableHealth target in scanBuffer)
        {
            if (!inRadiusSet.Contains(target))
                continue;

            targetsInRadius.Add(target);

            // Bosses should not have their movement disabled.
            if (!target.IsBoss)
                DisableEntityMovement(target);
        }
    }

    private void PullTargets()
    {
        Vector2 center = transform.position;

        float radiusSquared = activeRadius * activeRadius;
        float centerDistanceSquared = centerDistance * centerDistance;

        float currentPullSpeed = pullSpeed;

        if (singularityEnabled)
            currentPullSpeed *= singularityPullSpeedMultiplier;

        if (serenityActive)
            currentPullSpeed *= serenityPullSpeedMultiplier;

        // Iterate backwards so targets can be removed safely.
        for (int i = targetsInRadius.Count - 1; i >= 0; i--)
        {
            AttackableHealth target = targetsInRadius[i];

            if (!IsValidTarget(target))
            {
                RestoreEntityMovement(target);
                targetsInRadius.RemoveAt(i);
                continue;
            }

            // Bosses take damage but are never pulled or instantly destroyed.
            if (target.IsBoss)
                continue;

            Vector2 targetPosition = target.transform.position;
            Vector2 offset = targetPosition - center;

            float previousDistanceSquared = offset.sqrMagnitude;

            if (previousDistanceSquared > radiusSquared)
            {
                RestoreEntityMovement(target);
                targetsInRadius.RemoveAt(i);
                continue;
            }

            if (previousDistanceSquared <= centerDistanceSquared)
            {
                if (singularityEnabled)
                {
                    target.TakeDamage(float.MaxValue);

                    if (!IsValidTarget(target))
                    {
                        RestoreEntityMovement(target);
                        targetsInRadius.RemoveAt(i);
                    }
                }

                continue;
            }

            target.transform.position = Vector2.MoveTowards(
                targetPosition,
                center,
                currentPullSpeed * Time.deltaTime
            );

            if (eventHorizonEnabled)
            {
                Vector2 newOffset =
                    (Vector2)target.transform.position - center;

                float currentDistanceSquared = newOffset.sqrMagnitude;

                CheckEventHorizon(
                    target,
                    previousDistanceSquared,
                    currentDistanceSquared
                );
            }
        }
    }

    public bool IsTargetInsideRadius(AttackableHealth target)
    {
        if (target == null || !target.gameObject.activeInHierarchy)
            return false;

        Vector2 offset =
            (Vector2)target.transform.position - (Vector2)transform.position;

        return offset.sqrMagnitude <= activeRadius * activeRadius;
    }

    private void CheckEventHorizon(
        AttackableHealth target,
        float previousDistanceSquared,
        float currentDistanceSquared)
    {
        // Bosses cannot be duplicated.
        if (target == null || target.IsBoss)
            return;

        if (processedTargetGenerations.TryGetValue(target, out int processedGen) &&
            processedGen == target.SpawnGeneration)
            return;

        float eventHorizonRadiusSquared =
            eventHorizonRadius * eventHorizonRadius;

        if (previousDistanceSquared <= eventHorizonRadiusSquared ||
            currentDistanceSquared > eventHorizonRadiusSquared)
            return;

        processedTargetGenerations[target] = target.SpawnGeneration;

        if (Random.value > duplicationChance)
            return;

        DuplicateTarget(target);
    }

    private void DuplicateTarget(AttackableHealth source)
    {
        if (!IsValidTarget(source))
            return;

        Vector2 randomOffset = Random.insideUnitCircle *
                               duplicateSpawnOffset;

        Vector3 spawnPosition =
            source.transform.position + (Vector3)randomOffset;

        EnemySetup enemySetup = source.GetComponent<EnemySetup>();

        if (enemySetup != null && enemySetup.EnemyData != null)
        {
            DuplicateEnemy(source, enemySetup, spawnPosition);
            return;
        }

        DebrisSetup debrisSetup = source.GetComponent<DebrisSetup>();

        if (debrisSetup != null && debrisSetup.DebrisData != null)
        {
            DuplicateDebris(debrisSetup, spawnPosition);
        }
    }

    private void DuplicateEnemy(
        AttackableHealth source,
        EnemySetup sourceSetup,
        Vector3 spawnPosition)
    {
        EnemyData data = sourceSetup.EnemyData;

        GameObject duplicate = SpawnObject(
            data.prefab,
            spawnPosition
        );

        if (duplicate == null)
            return;

        EnemySetup setup = duplicate.GetComponent<EnemySetup>();
        AttackableHealth health =
            duplicate.GetComponent<AttackableHealth>();

        if (setup == null || health == null)
        {
            ReturnObject(duplicate);
            return;
        }

        setup.Initialize(
            data,
            sourceSetup.TargetSection,
            sourceSetup.IsHordeEnemy,
            1f,
            sourceSetup.BaseDamageMultiplier
        );

        health.InitializeHealth(source.MaxHealth);
    }

    private void DuplicateDebris(
        DebrisSetup sourceSetup,
        Vector3 spawnPosition)
    {
        DebrisData data = sourceSetup.DebrisData;

        GameObject duplicate = SpawnObject(
            data.prefab,
            spawnPosition
        );

        if (duplicate == null)
            return;

        DebrisSetup setup = duplicate.GetComponent<DebrisSetup>();

        if (setup == null)
        {
            ReturnObject(duplicate);
            return;
        }

        setup.Initialize(
            data,
            sourceSetup.HealthMultiplier
        );
    }

    private GameObject SpawnObject(
        GameObject prefab,
        Vector3 position)
    {
        if (prefab == null)
            return null;

        return ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.GetObject(
                prefab,
                position,
                Quaternion.identity
            )
            : Instantiate(
                prefab,
                position,
                Quaternion.identity
            );
    }

    private void ReturnObject(GameObject obj)
    {
        if (obj == null)
            return;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(obj);
        else
            Destroy(obj);
    }

    private void DamageTargets()
    {
        

        for (int i = targetsInRadius.Count - 1; i >= 0; i--)
        {
            AttackableHealth target = targetsInRadius[i];

            if (!IsValidTarget(target))
                continue;

            target.TakeDamage(damage);
           

            if (!IsValidTarget(target))
            {
                RestoreEntityMovement(target);
                targetsInRadius.RemoveAt(i);
            }
        }


    }

    private bool IsValidTarget(AttackableHealth target)
    {
        return target != null &&
               target.gameObject.activeInHierarchy &&
               target.IsAlive &&
               target.CanTakeDamage;
    }

    private void DisableEntityMovement(AttackableHealth target)
    {
        if (disabledMovement.TryGetValue(target, out MovementState existingState))
        {
            if (existingState.spawnGeneration == target.SpawnGeneration)
                return;

            disabledMovement.Remove(target);
        }

        if (target.TryGetComponent(out UpdraftLaunch updraftLaunch))
            updraftLaunch.CancelForExternalControl();

        MovementState state = new MovementState
        {
            enemyMovement = target.GetComponent<EnemyMovement>(),
            debrisMovement = target.GetComponent<DebrisMovement>(),
            spawnGeneration = target.SpawnGeneration
        };

        if (state.enemyMovement != null)
        {
            state.enemyWasEnabled = state.enemyMovement.enabled;
            state.enemyMovement.enabled = false;
        }

        if (state.debrisMovement != null)
        {
            state.debrisWasEnabled = state.debrisMovement.enabled;
            state.debrisMovement.enabled = false;
        }

        disabledMovement.Add(target, state);

        SoundFXManager.Instance?.PlaySound("BlackholePull", 0.3f, 0.15f, 190);
    }

    private void RestoreEntityMovement(AttackableHealth target)
    {
        if (target == null)
            return;

        if (processedTargetGenerations.TryGetValue(target, out int processedGen) &&
            processedGen != target.SpawnGeneration)
        {
            processedTargetGenerations.Remove(target);
        }

        if (!disabledMovement.TryGetValue(target, out MovementState state))
            return;

        if (target.SpawnGeneration == state.spawnGeneration)
        {
            if (state.enemyMovement != null)
                state.enemyMovement.enabled = state.enemyWasEnabled;

            if (state.debrisMovement != null)
                state.debrisMovement.enabled = state.debrisWasEnabled;
        }

        disabledMovement.Remove(target);
    }

    private void RestoreAllMovement()
    {
        foreach (var entry in disabledMovement)
        {
            AttackableHealth target = entry.Key;
            MovementState state = entry.Value;

            if (target == null || target.SpawnGeneration != state.spawnGeneration)
                continue;

            if (state.enemyMovement != null)
                state.enemyMovement.enabled = state.enemyWasEnabled;

            if (state.debrisMovement != null)
                state.debrisMovement.enabled = state.debrisWasEnabled;
        }

        disabledMovement.Clear();
    }

    private void ReturnToPool()
    {
        ReturnObject(gameObject);
    }

    private void OnDisable()
    {
        RestoreAllMovement();
    }
}
