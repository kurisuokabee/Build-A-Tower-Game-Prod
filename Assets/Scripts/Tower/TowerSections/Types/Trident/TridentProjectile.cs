using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TridentProjectile : MonoBehaviour, IWhirlwindAffectable
{
    [Header("Movement")]
    [SerializeField] private float travelSpeed = 10f;
    [SerializeField, Min(1f)] private float returnSpeedMultiplier = 2f;
    [SerializeField] private float lifetime = 5f;

    [Header("Rotation")]
    [SerializeField] private float rotationOffset = 0f;

    [Header("Projectile Colors")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color electricColor = Color.yellow;
    [SerializeField] private Color iceColor = new Color(0.5f, 0.85f, 1f);
    [SerializeField] private Color defaultColor = Color.white;

    [Header("Ice Trident")]
    [SerializeField, Range(0f, 1f)]
    private float iceSlowMultiplier = 0.5f;

    [SerializeField]
    private float iceSlowDuration = 3f;

    [SerializeField]
    private float freezeDuration = 2f;

    [Header("Electric Trident")]
    [SerializeField] private ElectricLightning lightningPrefab;
    [SerializeField] private int maxTargets = 4;
    [SerializeField] private float chainRange = 3f;
    [SerializeField] private float lightningDuration = 0.15f;

    [SerializeField, Min(1f)]
    private float wetDamageMultiplier = 1.5f;

    private readonly HashSet<AttackableHealth> hitTargets = new();

    private TowerSection towerSection;
    private Transform returnTarget;

    private Vector3 startPosition;
    private Vector3 outwardTarget;

    private float damage;

    private float whirlwindSpeedMultiplier = 1f;
    private float whirlwindDamageMultiplier = 1f;

    private bool initialized;
    private bool returning;

    private bool isIceTrident;
    private bool isElectricTrident;

    private Coroutine movementRoutine;
    private readonly List<AttackableHealth> chainTargetsBuffer = new();

    public bool IsReturning => returning;
    public bool IsActive => initialized;
    public int LaunchGeneration { get; private set; }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);
        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);

        initialized = false;
        returning = false;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        if (movementRoutine != null)
        {
            StopCoroutine(movementRoutine);
            movementRoutine = null;
        }

        hitTargets.Clear();
    }

    public void Launch(
        Transform origin,
        Vector3 direction,
        float reach,
        float projectileDamage,
        TowerSection sourceSection,
        bool iceTrident,
        bool electricTrident)
    {
        if (origin == null)
            return;

        if (movementRoutine != null)
        {
            StopCoroutine(movementRoutine);
            movementRoutine = null;
        }

        hitTargets.Clear();

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        returnTarget = origin;
        startPosition = transform.position;
        outwardTarget = startPosition + direction.normalized * reach;

        damage = projectileDamage;
        towerSection = sourceSection;

        isIceTrident = iceTrident;
        isElectricTrident = electricTrident;

        UpdateProjectileColor();

        LaunchGeneration++;

        initialized = true;
        returning = false;

        RotateTowards(direction);

        movementRoutine = StartCoroutine(MovementRoutine());

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void UpdateProjectileColor()
    {
        if (spriteRenderer == null)
            return;

        if (isElectricTrident)
            spriteRenderer.color = electricColor;
        else if (isIceTrident)
            spriteRenderer.color = iceColor;
        else
            spriteRenderer.color = defaultColor;
    }

    private IEnumerator MovementRoutine()
    {
        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            if (returnTarget == null)
                break;

            float scaledDeltaTime =
                Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

            elapsed += scaledDeltaTime;

            Vector3 movementTarget = returning
                ? returnTarget.position
                : outwardTarget;

            Vector3 direction = movementTarget - transform.position;

            if (direction.sqrMagnitude > 0.001f)
                RotateTowards(direction);

            float currentSpeed = returning
                ? travelSpeed * returnSpeedMultiplier
                : travelSpeed;

            transform.position = Vector3.MoveTowards(
                transform.position,
                movementTarget,
                currentSpeed * whirlwindSpeedMultiplier * scaledDeltaTime
            );

            if (Vector3.Distance(transform.position, movementTarget) <=
                (returning ? 0.05f : 0.01f))
            {
                if (!returning)
                {
                    returning = true;
                    hitTargets.Clear();
                }
                else
                {
                    transform.position = returnTarget.position;
                    ReturnToPool();
                    yield break;
                }
            }

            yield return null;
        }

        ReturnToPool();
    }

    private void RotateTowards(Vector3 direction)
    {
        float angle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(
            0f,
            0f,
            angle + rotationOffset
        );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!initialized)
            return;

        AttackableHealth target =
            other.GetComponentInParent<AttackableHealth>();

        if (target == null ||
            !target.isActiveAndEnabled ||
            !target.IsAlive ||
            (towerSection != null && !towerSection.CanTarget(target)) ||
            !hitTargets.Add(target))
            return;

        // Check Wet before applying Wet from this projectile.
        AttackableWet wet = target.GetComponent<AttackableWet>();
        bool wasWet = wet != null && wet.IsWet;

        // Apply Wet to every entity hit.
        wet?.ApplyWet();

        towerSection?.ApplyWandImpact(target);

        if (isElectricTrident)
        {
            TriggerChainAttack(target);
            return;
        }

        // Ice Trident applies its normal slow.
        if (isIceTrident)
        {
            AttackableSlow slow =
                target.GetComponent<AttackableSlow>();

            if (slow != null)
            {
                slow.ApplySlow(
                    iceSlowMultiplier,
                    iceSlowDuration
                );
            }
        }

        if (towerSection != null)
            towerSection.ApplyDamageToTarget(target, GetActualDamage());
        else
            target.TakeDamage(GetActualDamage());

        // Freeze only if the entity was already Wet before impact.
        if (isIceTrident && wasWet && target.IsAlive)
        {
            ApplyIceFreeze(target);
        }
    }

    private float GetActualDamage()
    {
        return damage * whirlwindDamageMultiplier;
    }

    private void ApplyIceFreeze(AttackableHealth target)
    {
        if (target == null || !target.IsAlive)
            return;

        target.ApplyStun(freezeDuration);

        IceFreezeEffect freezeEffect =
            target.GetComponent<IceFreezeEffect>();

        if (freezeEffect == null)
        {
            freezeEffect =
                target.gameObject.AddComponent<IceFreezeEffect>();
        }

        freezeEffect.Configure(
            target,
            freezeDuration,
            null,
            0,
            0f,
            0f
        );
    }

    private void TriggerChainAttack(AttackableHealth firstTarget)
    {
        if (!IsValidTarget(firstTarget))
            return;

        if (lightningPrefab == null)
        {
            Debug.LogWarning(
                "Electric Trident is missing its ElectricLightning prefab.",
                this
            );

            float finalDamage = GetWetDamage(firstTarget);

            if (towerSection != null)
                towerSection.ApplyDamageToTarget(firstTarget, finalDamage);
            else
                firstTarget.TakeDamage(finalDamage);

            return;
        }

        chainTargetsBuffer.Clear();

        AttackableHealth currentTarget = firstTarget;
        Vector3 previousPosition = firstTarget.transform.position;

        for (int i = 0; i < maxTargets; i++)
        {
            if (!IsValidTarget(currentTarget))
                break;

            chainTargetsBuffer.Add(currentTarget);

            Vector3 targetPosition = currentTarget.transform.position;

            if (i == 0)
            {
                Vector2 randomOffset =
                    Random.insideUnitCircle * 0.35f;

                Vector3 burstEnd = targetPosition +
                    new Vector3(randomOffset.x, randomOffset.y, 0f);

                SpawnLightning(targetPosition, burstEnd);
            }
            else
            {
                SpawnLightning(previousPosition, targetPosition);
            }

            ApplyElectricDamage(currentTarget);

            previousPosition = targetPosition;

            currentTarget = FindNearestTarget(
                previousPosition,
                chainTargetsBuffer
            );

            if (currentTarget == null)
                break;
        }
    }

    private AttackableHealth FindNearestTarget(
        Vector2 origin,
        List<AttackableHealth> chainTargets)
    {
        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        AttackableHealth nearestTarget = null;
        float nearestDistanceSquared = chainRange * chainRange;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth candidate = targets[i];

            if (!IsValidTarget(candidate) ||
                chainTargets.Contains(candidate))
                continue;

            Vector2 offset =
                (Vector2)candidate.transform.position - origin;

            float distanceSquared = offset.sqrMagnitude;

            if (distanceSquared >= nearestDistanceSquared)
                continue;

            nearestDistanceSquared = distanceSquared;
            nearestTarget = candidate;
        }

        return nearestTarget;
    }

    private void ApplyElectricDamage(AttackableHealth target)
    {
        if (!IsValidTarget(target))
            return;

        SoundFXManager.Instance?.PlaySound(
            "Electric", 0.5f, 0.2f, 200
        );

        float finalDamage = GetWetDamage(target);

        if (towerSection != null)
            towerSection.ApplyDamageToTarget(target, finalDamage);
        else
            target.TakeDamage(finalDamage);
    }

    private float GetWetDamage(AttackableHealth target)
    {
        float finalDamage = GetActualDamage();

        AttackableWet wet =
            target.GetComponent<AttackableWet>();

        if (wet != null && wet.IsWet)
            finalDamage *= wetDamageMultiplier;

        return finalDamage;
    }

    private bool IsValidTarget(AttackableHealth target)
    {
        return target != null &&
            target.gameObject.activeInHierarchy &&
            target.IsAlive &&
            (towerSection == null || towerSection.CanTarget(target));
    }

    private void SpawnLightning(
        Vector3 startPosition,
        Vector3 endPosition)
    {
        if (lightningPrefab == null)
            return;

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

        ElectricLightning lightning =
            lightningObject.GetComponent<ElectricLightning>();

        if (lightning != null)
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

    public void ApplyWhirlwindBuff(
        float speedMultiplier,
        float damageMultiplier,
        float explosionRadiusBonus)
    {
        if (!initialized)
            return;

        whirlwindSpeedMultiplier = Mathf.Max(1f, speedMultiplier);
        whirlwindDamageMultiplier = Mathf.Max(1f, damageMultiplier);
    }

    public void RemoveWhirlwindBuff()
    {
        if (!initialized)
            return;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;
    }

    private void ReturnToPool()
    {
        initialized = false;
        returning = false;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        if (movementRoutine != null)
        {
            StopCoroutine(movementRoutine);
            movementRoutine = null;
        }

        hitTargets.Clear();

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            Destroy(gameObject);
    }
}