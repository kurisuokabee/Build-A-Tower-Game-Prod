using System.Collections.Generic;
using UnityEngine;

public class BlizzardEffect : MonoBehaviour
{
    [Header("Blizzard")]
    [SerializeField, Min(0.1f)] private float radius = 3.5f;
    [SerializeField, Min(0.1f)] private float damageInterval = 1f;

    [Header("Slow")]
    [SerializeField, Range(0f, 1f)] private float slowMultiplier = 0.5f;
    [SerializeField, Min(0f)] private float slowDuration = 1.5f;

    [Header("Ice Age - Left Upgrade")]
    [SerializeField, Range(0f, 1f)] private float freezeChance = 0.15f;
    [SerializeField, Min(0f)] private float freezeDuration = 1.5f;
    [SerializeField, Min(1f)] private float frozenDamageMultiplier = 2f;

    [Header("Hail Storm - Right Upgrade")]
    [SerializeField, Range(0f, 1f)] private float hailChance = 0.1f;
    [SerializeField] private IceWandProjectile hailPrefab;
    [SerializeField, Min(0f)] private float hailDamageMultiplier = 1f;

    [Header("Hail Shatter")]
    [SerializeField] private IceWandProjectile shardPrefab;
    [SerializeField, Min(0)] private int shardCount = 3;
    [SerializeField, Min(0f)] private float shardRadius = 4f;
    [SerializeField, Min(0f)] private float shardDamageMultiplier = 0.5f;

    private readonly List<AttackableHealth> targets = new();

    private float damageTimer;
    private float hailTimer;
    private float currentDamage;

    private bool iceAgeEnabled;
    private bool hailStormEnabled;

    private void OnEnable()
    {
        damageTimer = 0f;
        hailTimer = 0f;
        targets.Clear();
    }

    public void Initialize(
        float newDamage,
        bool hasIceAge,
        bool hasHailStorm)
    {
        currentDamage = newDamage;
        iceAgeEnabled = hasIceAge;
        hailStormEnabled = hasHailStorm;
    }

    private void Update()
    {
        damageTimer += Time.deltaTime;

        if (damageTimer >= damageInterval)
        {
            damageTimer -= damageInterval;
            DamageTargets();
        }

        if (hailStormEnabled)
        {
            hailTimer += Time.deltaTime;

            if (hailTimer >= 1f)
            {
                hailTimer -= 1f;
                TryHailStorm();
            }
        }
    }

    private void DamageTargets()
    {
        FindTargets();

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (!IsValidTarget(target))
                continue;

            if (target.TryGetComponent(out AttackableSlow slow))
                slow.ApplySlow(slowMultiplier, slowDuration);

            bool isWet =
                target.TryGetComponent(out AttackableWet wet) && wet.IsWet;

            target.TryGetComponent(out BlizzardFreezeEffect freeze);

            // Wet guarantees freezing. Otherwise, use the normal Ice Age chance.
            if (isWet || (iceAgeEnabled && Random.value <= freezeChance))
            {
                if (freeze == null)
                {
                    freeze = target.gameObject
                        .AddComponent<BlizzardFreezeEffect>();
                }

                freeze.ApplyFreeze(freezeDuration);
            }

            float finalDamage = currentDamage;

            if (freeze != null && freeze.IsFrozen)
                finalDamage *= frozenDamageMultiplier;

            target.TakeDamage(finalDamage);
        }
    }

    private void TryHailStorm()
    {
        if (hailPrefab == null || Random.value > hailChance)
            return;

        FindTargets();

        if (targets.Count == 0)
            return;

        AttackableHealth target =
            targets[Random.Range(0, targets.Count)];

        if (IsValidTarget(target))
            SpawnHail(target);
    }

    public void SetUpgrades(bool hasIceAge, bool hasHailStorm)
    {
        iceAgeEnabled = hasIceAge;
        hailStormEnabled = hasHailStorm;
    }

    private void SpawnHail(AttackableHealth target)
    {
        Vector3 spawnPosition = transform.position;

        GameObject hailObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    hailPrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                )
                : Instantiate(
                    hailPrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                );

        if (hailObject == null)
            return;

        if (hailObject.TryGetComponent(out IceWandProjectile hail))
        {
            hail.InitializeHail(
                target,
                currentDamage * hailDamageMultiplier,
                shardPrefab,
                shardCount,
                shardRadius,
                currentDamage * shardDamageMultiplier
            );
        }
        else
        {
            Debug.LogWarning(
                "Hail prefab is missing IceWandProjectile."
            );

            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.ReturnObject(hailObject);
            else
                Destroy(hailObject);
        }

        SoundFXManager.Instance?.PlaySound(
            "IceAttack", 0.5f, 0.2f, 180
        );
    }

    private void FindTargets()
    {
        targets.Clear();

        var registeredTargets = AttackableTargetRegistry.Targets;

        if (registeredTargets == null)
            return;

        Vector2 origin = transform.position;
        float radiusSquared = radius * radius;

        for (int i = 0; i < registeredTargets.Count; i++)
        {
            AttackableHealth target = registeredTargets[i];

            if (!IsValidTarget(target))
                continue;

            Vector2 offset =
                (Vector2)target.transform.position - origin;

            if (offset.sqrMagnitude <= radiusSquared)
                targets.Add(target);
        }
    }

    private bool IsValidTarget(AttackableHealth target)
    {
        return target != null &&
               target.gameObject.activeInHierarchy &&
               target.IsAlive &&
               target.CanTakeDamage;
    }

    public void SetDamage(float newDamage)
    {
        currentDamage = newDamage;
    }

    public void SetAttackSpeed(float attacksPerSecond)
    {
        if (attacksPerSecond <= 0f)
            return;

        damageInterval = 1f / attacksPerSecond;
    }

    public void SetRadius(float newRadius)
    {
        radius = Mathf.Max(0f, newRadius);
    }

    private void OnDisable()
    {
        targets.Clear();
    }
}