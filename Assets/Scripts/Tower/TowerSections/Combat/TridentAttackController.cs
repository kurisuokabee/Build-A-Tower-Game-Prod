
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TridentAttackController : MonoBehaviour
{
    [Header("Trident References")]
    [SerializeField] private Transform leftTrident;
    [SerializeField] private Transform rightTrident;
    [SerializeField] private Transform leftHandleSprite;
    [SerializeField] private Transform rightHandleSprite;
    [SerializeField] private Transform leftHead;
    [SerializeField] private Transform rightHead;

    [Header("Water Ball")]
    [SerializeField] private Transform leftWaterBallSpawnPoint;
    [SerializeField] private Transform rightWaterBallSpawnPoint;
    [SerializeField] private TridentWaterBall waterBallPrefab;
    [SerializeField] private float waterBallSpread = 0.25f;

    [Header("Attack Settings")]
    [SerializeField] private float thrustDuration = 0.15f;
    [SerializeField] private float retractDuration = 0.15f;
    [SerializeField] private float hitRadius = 0.35f;

    [Header("Rusty Trident")]
    [SerializeField] private float pinnedDamagePerTick = 2f;
    [SerializeField] private float pinnedDamageInterval = 1f;

    [Header("Poseidon's Trident")]
    [SerializeField] private TridentProjectile poseidonsProjectilePrefab;
    [SerializeField] private Transform leftProjectileSpawnPoint;
    [SerializeField] private Transform rightProjectileSpawnPoint;

    private Vector3 leftRestPosition;
    private Vector3 rightRestPosition;

    private Vector3 leftHandlePosition;
    private Vector3 rightHandlePosition;

    private Vector3 leftHandleScale;
    private Vector3 rightHandleScale;

    private float leftHandleBaseWidth;
    private float rightHandleBaseWidth;

    private TowerSection towerSection;

    private readonly HashSet<AttackableHealth> hitTargets = new();
    private readonly List<AttackableHealth> pinnedTargets = new();

    private SpriteRenderer leftHandleRenderer;
    private SpriteRenderer rightHandleRenderer;

    private Coroutine attackRoutine;
    private Coroutine pinnedDamageRoutine;

    private TridentProjectile leftActiveProjectile;
    private TridentProjectile rightActiveProjectile;

    public bool IsAttacking => attackRoutine != null;

    private void Awake()
    {
        if (leftTrident != null)
            leftRestPosition = leftTrident.localPosition;

        if (rightTrident != null)
            rightRestPosition = rightTrident.localPosition;

        towerSection = GetComponentInParent<TowerSection>();

        CacheHandle(
            leftHandleSprite,
            out leftHandlePosition,
            out leftHandleScale,
            out leftHandleRenderer,
            out leftHandleBaseWidth
        );

        CacheHandle(
            rightHandleSprite,
            out rightHandlePosition,
            out rightHandleScale,
            out rightHandleRenderer,
            out rightHandleBaseWidth
        );

        UpdateHandleLengths();
    }

    private void CacheHandle(
        Transform handle,
        out Vector3 originalPosition,
        out Vector3 originalScale,
        out SpriteRenderer renderer,
        out float baseWidth)
    {
        originalPosition = handle != null
            ? handle.localPosition
            : Vector3.zero;

        originalScale = handle != null
            ? handle.localScale
            : Vector3.one;

        renderer = handle != null
            ? handle.GetComponent<SpriteRenderer>()
            : null;

        baseWidth = 0f;

        if (renderer != null && renderer.sprite != null)
        {
            baseWidth =
                renderer.sprite.bounds.size.x *
                Mathf.Abs(originalScale.x);
        }
    }

    private void SetTridentVisuals(bool visible)
    {
        if (leftTrident != null)
            leftTrident.gameObject.SetActive(visible);

        if (rightTrident != null)
            rightTrident.gameObject.SetActive(visible);
    }

    public void StartAttack(
        IReadOnlyList<AttackableHealth> targets,
        float reach,
        float damage,
        bool isRusty,
        bool isMultiWaterball,
        bool isExplodingWater,
        bool isPoseidons,
        bool isIceTrident,
        bool isElectricTrident)
    {
        if (IsAttacking)
            return;

        if (isPoseidons)
        {
            StartPoseidonsAttack(
                targets,
                reach,
                damage,
                isIceTrident,
                isElectricTrident
            );
            return;
        }

        if (leftTrident == null || rightTrident == null)
        {
            Debug.LogError(
                "TridentAttackController is missing trident references.",
                this
            );
            return;
        }

        hitTargets.Clear();

        attackRoutine = StartCoroutine(
            AttackRoutine(
                reach,
                damage,
                isRusty,
                isMultiWaterball,
                isExplodingWater
            )
        );

        SoundFXManager.Instance.PlaySound(
            "SpearAttack", 0.25f, 0.4f, 180
        );
    }

    // ----------------------------------------
    // Poseidon's Trident
    // ----------------------------------------

    private void StartPoseidonsAttack(
        IReadOnlyList<AttackableHealth> targets,
        float reach,
        float damage,
        bool isIceTrident,
        bool isElectricTrident)
    {
        if (poseidonsProjectilePrefab == null ||
            targets == null)
            return;

        AttackableHealth leftTarget = null;
        AttackableHealth rightTarget = null;

        float leftDistance = float.MaxValue;
        float rightDistance = float.MaxValue;

        Vector2 origin = towerSection.transform.position;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (target == null ||
                !target.isActiveAndEnabled ||
                !target.IsAlive ||
                (towerSection != null && !towerSection.CanTarget(target)))
            {
                continue;
            }

            float distance = Vector2.Distance(
                origin,
                target.transform.position
            );

            if (target.transform.position.x < origin.x &&
                distance < leftDistance)
            {
                leftTarget = target;
                leftDistance = distance;
            }
            else if (target.transform.position.x > origin.x &&
                     distance < rightDistance)
            {
                rightTarget = target;
                rightDistance = distance;
            }
        }

        leftActiveProjectile = null;
        rightActiveProjectile = null;

        if (leftTarget != null)
        {
            leftActiveProjectile = LaunchPoseidonsProjectile(
                leftProjectileSpawnPoint,
                leftTarget,
                reach,
                damage,
                isIceTrident,
                isElectricTrident
            );
        }

        if (rightTarget != null)
        {
            rightActiveProjectile = LaunchPoseidonsProjectile(
                rightProjectileSpawnPoint,
                rightTarget,
                reach,
                damage,
                isIceTrident,
                isElectricTrident
            );
        }

        if (leftActiveProjectile == null &&
            rightActiveProjectile == null)
            return;

        SetTridentVisuals(false);

        attackRoutine = StartCoroutine(
            WaitForPoseidonsProjectiles()
        );

        SoundFXManager.Instance.PlaySound(
            "SpearAttack", 0.25f, 0.4f, 180
        );
    }

    private TridentProjectile LaunchPoseidonsProjectile(
        Transform spawnPoint,
        AttackableHealth target,
        float reach,
        float damage,
        bool isIceTrident,
        bool isElectricTrident)
    {
        if (spawnPoint == null || target == null)
            return null;

        Vector2 direction =
            ((Vector2)target.transform.position -
             (Vector2)spawnPoint.position).normalized;

        float targetDistance = Vector2.Distance(
            spawnPoint.position,
            target.transform.position
        );

        float projectileReach = Mathf.Max(
            reach * 3,
            targetDistance
        );

        GameObject projectileObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    poseidonsProjectilePrefab.gameObject,
                    spawnPoint.position,
                    Quaternion.identity
                )
                : Instantiate(
                    poseidonsProjectilePrefab.gameObject,
                    spawnPoint.position,
                    Quaternion.identity
                );

        if (projectileObject == null)
            return null;

        TridentProjectile projectile =
            projectileObject.GetComponent<TridentProjectile>();

        if (projectile == null)
        {
            Debug.LogError(
                "Poseidon's projectile is missing TridentProjectile.",
                projectileObject
            );

            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.ReturnObject(projectileObject);
            else
                Destroy(projectileObject);

            return null;
        }

        projectile.Launch(
            towerSection.transform,
            direction,
            projectileReach,
            damage,
            towerSection,
            isIceTrident,
            isElectricTrident
        );

        return projectile;
    }

    private IEnumerator WaitForPoseidonsProjectiles()
    {
        while (
            (leftActiveProjectile != null &&
             leftActiveProjectile.IsActive) ||
            (rightActiveProjectile != null &&
             rightActiveProjectile.IsActive))
        {
            yield return null;
        }

        leftActiveProjectile = null;
        rightActiveProjectile = null;

        SetTridentVisuals(true);

        attackRoutine = null;
    }

    // ----------------------------------------
    // Normal Trident Attack
    // ----------------------------------------

    private IEnumerator AttackRoutine(
        float reach,
        float damage,
        bool isRusty,
        bool isMultiWaterball,
        bool isExplodingWater)
    {
        Vector3 leftExtended =
            leftRestPosition + Vector3.left * reach;

        Vector3 rightExtended =
            rightRestPosition + Vector3.right * reach;

        yield return MoveTridents(
            leftRestPosition,
            leftExtended,
            rightRestPosition,
            rightExtended,
            thrustDuration,
            damage,
            isRusty,
            true
        );

        FireWaterBalls(
            damage,
            isMultiWaterball,
            isExplodingWater
        );

        yield return MoveTridents(
            leftExtended,
            leftRestPosition,
            rightExtended,
            rightRestPosition,
            retractDuration,
            damage,
            isRusty,
            false
        );

        hitTargets.Clear();
        attackRoutine = null;
    }

    private IEnumerator MoveTridents(
        Vector3 leftFrom,
        Vector3 leftTo,
        Vector3 rightFrom,
        Vector3 rightTo,
        float duration,
        float damage,
        bool isRusty,
        bool detectHits)
    {
        if (duration <= 0f)
        {
            leftTrident.localPosition = leftTo;
            rightTrident.localPosition = rightTo;

            UpdateHandleLengths();

            if (detectHits)
                DetectPinnedTargets(damage, isRusty);

            yield break;
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / duration);

            leftTrident.localPosition =
                Vector3.Lerp(leftFrom, leftTo, t);

            rightTrident.localPosition =
                Vector3.Lerp(rightFrom, rightTo, t);

            UpdateHandleLengths();

            if (detectHits)
                DetectPinnedTargets(damage, isRusty);

            yield return null;
        }

        leftTrident.localPosition = leftTo;
        rightTrident.localPosition = rightTo;

        UpdateHandleLengths();

        if (detectHits)
            DetectPinnedTargets(damage, isRusty);
    }

    // ----------------------------------------
    // Pinning and Rusty Trident Damage
    // ----------------------------------------

    private void DetectPinnedTargets(float damage, bool isRusty)
    {
        IReadOnlyList<AttackableHealth> targets =
            AttackableTargetRegistry.Targets;

        Vector2 leftPosition =
            GetHeadPosition(leftHead, leftTrident);

        Vector2 rightPosition =
            GetHeadPosition(rightHead, rightTrident);

        float hitRadiusSquared = hitRadius * hitRadius;

        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (target == null ||
                !target.isActiveAndEnabled ||
                !target.IsAlive ||
                hitTargets.Contains(target) ||
                (towerSection != null && !towerSection.CanTarget(target)))
            {
                continue;
            }

            Collider2D targetCollider =
                target.GetComponent<Collider2D>();

            Vector2 leftClosestPoint = targetCollider != null
                ? targetCollider.ClosestPoint(leftPosition)
                : (Vector2)target.transform.position;

            Vector2 rightClosestPoint = targetCollider != null
                ? targetCollider.ClosestPoint(rightPosition)
                : (Vector2)target.transform.position;

            float leftDistance =
                (leftClosestPoint - leftPosition).sqrMagnitude;

            float rightDistance =
                (rightClosestPoint - rightPosition).sqrMagnitude;

            bool hitLeft = leftDistance <= hitRadiusSquared;
            bool hitRight = rightDistance <= hitRadiusSquared;

            if (!hitLeft && !hitRight)
                continue;

            hitTargets.Add(target);

            Transform pinAnchor =
                hitLeft && (!hitRight || leftDistance <= rightDistance)
                    ? (leftHead != null ? leftHead : leftTrident)
                    : (rightHead != null ? rightHead : rightTrident);

            AttackablePinned pinned =
                target.GetComponent<AttackablePinned>();

            if (pinned == null)
                pinned = target.gameObject.AddComponent<AttackablePinned>();

            if (!pinned.IsPinned)
                pinned.PinTo(pinAnchor);

            towerSection?.ApplyWandImpact(target);

            ApplyDamage(target, damage);

            if (isRusty && target.IsAlive)
                AddPinnedDamageTarget(target);
        }
    }

    private void ApplyDamage(AttackableHealth target, float damageAmount)
    {
        if (target == null || !target.IsAlive)
            return;

        if (towerSection != null)
            towerSection.ApplyDamageToTarget(target, damageAmount);
        else
            target.TakeDamage(damageAmount);
    }

    private void AddPinnedDamageTarget(AttackableHealth target)
    {
        if (target == null || pinnedTargets.Contains(target))
            return;

        pinnedTargets.Add(target);

        if (pinnedDamageRoutine == null)
            pinnedDamageRoutine = StartCoroutine(PinnedDamageRoutine());
    }

    private IEnumerator PinnedDamageRoutine()
    {
        while (pinnedTargets.Count > 0)
        {
            yield return new WaitForSeconds(pinnedDamageInterval);

            for (int i = pinnedTargets.Count - 1; i >= 0; i--)
            {
                AttackableHealth target = pinnedTargets[i];

                if (towerSection != null &&
                    !towerSection.CanTarget(target))
                {
                    pinnedTargets.RemoveAt(i);
                    continue;
                }

                AttackablePinned pinned =
                    target.GetComponent<AttackablePinned>();

                if (pinned == null || !pinned.IsPinned)
                {
                    pinnedTargets.RemoveAt(i);
                    continue;
                }

                ApplyDamage(target, pinnedDamagePerTick);
            }
        }

        pinnedDamageRoutine = null;
    }

    private Vector2 GetHeadPosition(
        Transform head,
        Transform trident)
    {
        return head != null
            ? head.position
            : trident.position;
    }

    // ----------------------------------------
    // Water Balls
    // ----------------------------------------

    private void FireWaterBalls(
        float damage,
        bool isMultiWaterball,
        bool isExplodingWater)
    {
        if (waterBallPrefab == null)
            return;

        FireWaterBall(
            leftWaterBallSpawnPoint,
            Vector2.left,
            damage,
            isExplodingWater
        );

        FireWaterBall(
            rightWaterBallSpawnPoint,
            Vector2.right,
            damage,
            isExplodingWater
        );

        if (!isMultiWaterball)
            return;

        FireWaterBall(
            leftWaterBallSpawnPoint,
            Vector2.left + Vector2.up * waterBallSpread,
            damage,
            isExplodingWater
        );

        FireWaterBall(
            rightWaterBallSpawnPoint,
            Vector2.right + Vector2.up * waterBallSpread,
            damage,
            isExplodingWater
        );

        FireWaterBall(
            leftWaterBallSpawnPoint,
            Vector2.left + Vector2.down * waterBallSpread,
            damage,
            isExplodingWater
        );

        FireWaterBall(
            rightWaterBallSpawnPoint,
            Vector2.right + Vector2.down * waterBallSpread,
            damage,
            isExplodingWater
        );
    }

    private void FireWaterBall(
        Transform spawnPoint,
        Vector2 direction,
        float damage,
        bool isExplodingWater)
    {
        if (spawnPoint == null)
            return;

        GameObject projectile =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    waterBallPrefab.gameObject,
                    spawnPoint.position,
                    Quaternion.identity
                )
                : Instantiate(
                    waterBallPrefab.gameObject,
                    spawnPoint.position,
                    Quaternion.identity
                );

        if (projectile == null)
            return;

        TridentWaterBall waterBall =
            projectile.GetComponent<TridentWaterBall>();

        waterBall?.Initialize(
            direction.normalized,
            damage,
            isExplodingWater,
            towerSection
        );
    }

    // ----------------------------------------
    // Handle Scaling
    // ----------------------------------------

    private void UpdateHandleLengths()
    {
        UpdateHandleLength(
            leftTrident,
            leftHandleSprite,
            leftRestPosition,
            leftHandlePosition,
            leftHandleScale,
            leftHandleBaseWidth,
            -1f
        );

        UpdateHandleLength(
            rightTrident,
            rightHandleSprite,
            rightRestPosition,
            rightHandlePosition,
            rightHandleScale,
            rightHandleBaseWidth,
            1f
        );
    }

    private void UpdateHandleLength(
        Transform trident,
        Transform handle,
        Vector3 restPosition,
        Vector3 originalPosition,
        Vector3 originalScale,
        float baseWidth,
        float direction)
    {
        if (trident == null || handle == null || baseWidth <= 0f)
            return;

        float extension = Mathf.Abs(
            trident.localPosition.x - restPosition.x
        );

        Vector3 scale = originalScale;

        scale.x = originalScale.x *
            (baseWidth + extension) / baseWidth;

        handle.localScale = scale;

        Vector3 position = originalPosition;
        position.x += -direction * extension * 0.5f;

        handle.localPosition = position;
    }

    // ----------------------------------------
    // Cleanup
    // ----------------------------------------

    private void OnDisable()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        if (pinnedDamageRoutine != null)
        {
            StopCoroutine(pinnedDamageRoutine);
            pinnedDamageRoutine = null;
        }

        if (leftTrident != null)
            leftTrident.localPosition = leftRestPosition;

        if (rightTrident != null)
            rightTrident.localPosition = rightRestPosition;

        SetTridentVisuals(true);

        ResetHandle(
            leftHandleSprite,
            leftHandlePosition,
            leftHandleScale
        );

        ResetHandle(
            rightHandleSprite,
            rightHandlePosition,
            rightHandleScale
        );

        leftActiveProjectile = null;
        rightActiveProjectile = null;

        hitTargets.Clear();
        pinnedTargets.Clear();
    }

    private void ResetHandle(
        Transform handle,
        Vector3 originalPosition,
        Vector3 originalScale)
    {
        if (handle == null)
            return;

        handle.localPosition = originalPosition;
        handle.localScale = originalScale;
    }
}
