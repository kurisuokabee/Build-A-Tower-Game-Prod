
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public enum AttackType
    {
        Melee,
        Ranged,
        Darting,
        Drill
    }

    private enum DartState
    {
        Approaching,
        Windup,
        Darting,
        Repositioning
    }

    private enum DrillState
    {
        MovingAboveSakero,
        Drilling
    }

    [Header("Attack Settings")]
    [SerializeField] private AttackType attackType;
    [SerializeField] private float attackInterval = 2f;
    [SerializeField] private int damage = 10;

    [Header("Ranged Settings")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float projectileSpeed = 6f;

    [Header("Rotation")]
    [SerializeField] private bool rotateTowardsTarget = true;
    [SerializeField] private float rotationSpeed = 360f;
    [SerializeField] private float rotationOffset = 0f;

    [Header("Ranged Animation")]
    [SerializeField] private float rangedSquash = 0.7f;
    [SerializeField] private float rangedStretch = 1.3f;
    [SerializeField] private float rangedAnimationDuration = 0.2f;

    [Header("Melee Animation")]
    [SerializeField] private float meleeRotationAngle = 25f;
    [SerializeField] private float meleeAnimationDuration = 0.2f;

    [Header("Darting Settings")]
    [SerializeField, Min(0.1f)] private float dartSpeed = 12f;
    [SerializeField, Min(0.1f)] private float dartRepositionSpeed = 4f;
    [SerializeField, Min(0f)] private float dartWindupDuration = 0.45f;
    [SerializeField, Min(0.1f)] private float dartHitRadius = 0.85f;
    [SerializeField, Range(15f, 180f)] private float minRepositionAngle = 60f;
    [SerializeField, Range(15f, 180f)] private float maxRepositionAngle = 150f;
    [SerializeField, Min(1f)] private float dartStretchX = 1.5f;
    [SerializeField, Min(0.01f)] private float dartStretchReturnDuration = 0.25f;

    [Header("Drill Settings")]
    [SerializeField, Min(1f)] private float drillAboveHeight = 10f;
    [SerializeField, Min(0.1f)] private float drillPositioningSpeed = 6f;
    [SerializeField, Min(0.1f)] private float drillSpeed = 4.5f;
    [SerializeField, Min(0.1f)] private float drillHitRadius = 0.85f;
    [SerializeField, Min(0.5f)] private float drillPastBottomOffset = 2f;
    [SerializeField, Min(1f)] private float drillStretchX = 1.25f;
    [SerializeField, Range(0.5f, 1f)] private float drillSquashY = 0.85f;
    [SerializeField, Min(0.1f)] private float drillStretchSpeed = 20f;

    private TowerSection target;
    private AttackableHealth attackableHealth;
    private AttackableSlow attackableSlow;
    private AttackablePinned attackablePinned;
    private UpdraftLaunch updraftLaunch;
    private EnemyMovement enemyMovement;

    private float attackTimer;
    private float baseDamageMultiplier = 1f;
    private float damageMultiplier = 1f;

    private DartState dartState;
    private float dartStartRange = 5f;
    private float dartTimer;
    private float dartWindupTotalDuration;
    private float dartTravelledDistance;
    private float dartStretchTimer;
    private bool hasDamagedThisDart;
    private Vector2 dartDirection;
    private float repositionAngle;
    private float repositionTargetAngle;

    private DrillState drillState;
    private float drillAnimTimer;
    private readonly HashSet<TowerSection> drilledSections = new();

    private Vector3 originalScale;
    private Coroutine attackAnimation;

    public AttackType CurrentAttackType => attackType;
    public int Damage => damage;

    public void SetBaseDamageMultiplier(float multiplier)
    {
        baseDamageMultiplier = Mathf.Max(0.01f, multiplier);
    }

    public void SetDamageMultiplier(float multiplier)
    {
        damageMultiplier = Mathf.Max(1f, multiplier);
    }

    public void SetUpdraftLaunch(UpdraftLaunch launch)
    {
        updraftLaunch = launch;
    }

    public void SetBaseScale(Vector3 baseScale)
    {
        if (baseScale != Vector3.zero)
            originalScale = baseScale;
    }

    private void Awake()
    {
        attackableHealth = GetComponent<AttackableHealth>();
        attackableSlow = GetComponent<AttackableSlow>();
        attackablePinned = GetComponent<AttackablePinned>();
        enemyMovement = GetComponent<EnemyMovement>();

        originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        attackTimer = 0f;
        target = null;
        baseDamageMultiplier = 1f;
        damageMultiplier = 1f;
        ResetDartState();
        ResetDrillState();

        transform.localScale = originalScale;
    }

    public void Initialize(
        AttackType type,
        TowerSection targetSection,
        float range = 5f)
    {
        attackType = type;
        target = targetSection;
        attackTimer = 0f;
        dartStartRange = Mathf.Max(2f, range);
        ResetDartState();
        ResetDrillState();
    }

    private void ResetDrillState()
    {
        drillState = DrillState.MovingAboveSakero;
        drillAnimTimer = 0f;
        drilledSections.Clear();

        if (originalScale != Vector3.zero)
            transform.localScale = originalScale;
    }

    private void ResetDartState()
    {
        dartState = DartState.Approaching;
        dartTimer = 0f;
        dartTravelledDistance = 0f;
        dartStretchTimer = 0f;
        hasDamagedThisDart = false;
        dartDirection = Vector2.right;
        repositionAngle = 0f;
        repositionTargetAngle = 0f;

        if (originalScale != Vector3.zero)
            transform.localScale = originalScale;
    }

    private void Update()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
            return;

        if (attackableHealth != null && attackableHealth.IsStunned)
            return;

        if (updraftLaunch != null && updraftLaunch.IsLaunching)
            return;

        if (attackablePinned != null && attackablePinned.IsPinned)
            return;

        if (attackType == AttackType.Darting)
        {
            UpdateDarting();
            return;
        }

        if (attackType == AttackType.Drill)
        {
            UpdateDrill();
            return;
        }

        RotateTowardsTarget();

        if (enemyMovement != null && !enemyMovement.IsInAttackRange)
            return;

        attackTimer += Time.deltaTime;

        if (attackTimer < attackInterval)
            return;

        bool attacked = attackType == AttackType.Melee
            ? MeleeAttack()
            : RangedAttack();

        if (attacked)
        {
            attackTimer = 0f;
            PlayAttackAnimation();
        }
    }

    private void UpdateDarting()
    {
        if (updraftLaunch != null && updraftLaunch.IsLaunching)
            return;

        if (attackablePinned != null && attackablePinned.IsPinned)
            return;

        float speedMultiplier = attackableSlow != null
            ? attackableSlow.CurrentSpeedMultiplier
            : 1f;

        float scaledDeltaTime =
            Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        Vector2 currentPos = transform.position;
        Vector2 targetPos = target.transform.position;

        switch (dartState)
        {
            case DartState.Approaching:
            {
                RotateTowardsTarget();

                float approachSpeed = enemyMovement != null
                    ? enemyMovement.MoveSpeed
                    : 2f;

                Vector2 nextPos = Vector2.MoveTowards(
                    currentPos,
                    targetPos,
                    approachSpeed * speedMultiplier * scaledDeltaTime
                );

                transform.position = new Vector3(
                    nextPos.x,
                    nextPos.y,
                    transform.position.z
                );

                if ((nextPos - targetPos).sqrMagnitude <=
                    dartStartRange * dartStartRange)
                {
                    dartWindupTotalDuration = dartWindupDuration;
                    dartTimer = dartWindupTotalDuration;
                    dartState = DartState.Windup;
                }

                break;
            }

            case DartState.Windup:
            {
                RotateTowardsTarget();

                dartTimer -= scaledDeltaTime;

                float windupProgress = dartWindupTotalDuration > 0f
                    ? 1f - Mathf.Clamp01(dartTimer / dartWindupTotalDuration)
                    : 1f;

                float stretchedX = Mathf.Lerp(
                    originalScale.x,
                    originalScale.x * dartStretchX,
                    windupProgress
                );

                transform.localScale = new Vector3(
                    stretchedX,
                    originalScale.y,
                    originalScale.z
                );

                if (dartTimer <= 0f)
                {
                    Vector2 toTarget = targetPos - currentPos;
                    dartDirection = toTarget.sqrMagnitude > 0.0001f
                        ? toTarget.normalized
                        : Vector2.right;

                    hasDamagedThisDart = false;
                    dartTravelledDistance = 0f;
                    dartStretchTimer = dartStretchReturnDuration;
                    transform.localScale = new Vector3(
                        originalScale.x * dartStretchX,
                        originalScale.y,
                        originalScale.z
                    );
                    dartState = DartState.Darting;
                }

                break;
            }

            case DartState.Darting:
            {
                RotateTowardsDirection(dartDirection);

                if (dartStretchTimer > 0f)
                {
                    dartStretchTimer -= scaledDeltaTime;

                    float t = dartStretchReturnDuration > 0f
                        ? 1f - Mathf.Clamp01(dartStretchTimer / dartStretchReturnDuration)
                        : 1f;

                    float currentX = Mathf.Lerp(
                        originalScale.x * dartStretchX,
                        originalScale.x,
                        t
                    );

                    transform.localScale = new Vector3(
                        currentX,
                        originalScale.y,
                        originalScale.z
                    );
                }

                float step = dartSpeed * speedMultiplier * scaledDeltaTime;
                Vector2 nextPos = currentPos + dartDirection * step;

                transform.position = new Vector3(
                    nextPos.x,
                    nextPos.y,
                    transform.position.z
                );

                dartTravelledDistance += step;

                if (!hasDamagedThisDart &&
                    (nextPos - targetPos).sqrMagnitude <=
                    dartHitRadius * dartHitRadius)
                {
                    TryApplyDartDamage();
                }

                Vector2 offsetFromTarget = nextPos - targetPos;
                bool passedTarget =
                    Vector2.Dot(offsetFromTarget, dartDirection) > 0f;

                if ((passedTarget &&
                     offsetFromTarget.sqrMagnitude >= dartStartRange * dartStartRange) ||
                    dartTravelledDistance >= dartStartRange * 2.5f)
                {
                    BeginDartReposition(offsetFromTarget);
                }

                break;
            }

            case DartState.Repositioning:
            {
                RotateTowardsTarget();

                float angularSpeed =
                    (dartRepositionSpeed * speedMultiplier) /
                    Mathf.Max(0.5f, dartStartRange);

                repositionAngle = Mathf.MoveTowards(
                    repositionAngle,
                    repositionTargetAngle,
                    angularSpeed * scaledDeltaTime
                );

                Vector2 desiredPos = targetPos + new Vector2(
                    Mathf.Cos(repositionAngle),
                    Mathf.Sin(repositionAngle)
                ) * dartStartRange;

                Vector2 nextPos = Vector2.MoveTowards(
                    currentPos,
                    desiredPos,
                    dartRepositionSpeed * speedMultiplier * scaledDeltaTime * 1.5f
                );

                transform.position = new Vector3(
                    nextPos.x,
                    nextPos.y,
                    transform.position.z
                );

                if (Mathf.Approximately(repositionAngle, repositionTargetAngle))
                {
                    dartWindupTotalDuration = Mathf.Max(dartWindupDuration, attackInterval * 0.5f);
                    dartTimer = dartWindupTotalDuration;
                    dartState = DartState.Windup;
                }

                break;
            }
        }
    }

    private void BeginDartReposition(Vector2 offsetFromTarget)
    {
        dartStretchTimer = 0f;
        transform.localScale = originalScale;

        repositionAngle = Mathf.Atan2(offsetFromTarget.y, offsetFromTarget.x);

        float minAngle = Mathf.Min(minRepositionAngle, maxRepositionAngle);
        float maxAngle = Mathf.Max(minRepositionAngle, maxRepositionAngle);
        float angleDelta = Random.Range(minAngle, maxAngle) * Mathf.Deg2Rad;

        if (Random.value < 0.5f)
            angleDelta = -angleDelta;

        repositionTargetAngle = repositionAngle + angleDelta;
        dartState = DartState.Repositioning;
    }

    private void TryApplyDartDamage()
    {
        if (hasDamagedThisDart)
            return;

        if (MeleeAttack())
            hasDamagedThisDart = true;
    }

    private void UpdateDrill()
    {
        if (updraftLaunch != null && updraftLaunch.IsLaunching)
            return;

        if (attackablePinned != null && attackablePinned.IsPinned)
            return;

        float speedMultiplier = attackableSlow != null
            ? attackableSlow.CurrentSpeedMultiplier
            : 1f;

        float scaledDeltaTime =
            Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        Vector2 currentPos = transform.position;
        Vector2 sakeroPos = GetSakeroTopPosition();

        if (drillState == DrillState.MovingAboveSakero)
        {
            Vector2 aboveSakeroPos = new Vector2(
                sakeroPos.x,
                sakeroPos.y + drillAboveHeight
            );

            Vector2 toAbove = aboveSakeroPos - currentPos;

            if (toAbove.sqrMagnitude > 0.0001f)
                RotateTowardsDirection(toAbove.normalized);

            Vector2 nextPos = Vector2.MoveTowards(
                currentPos,
                aboveSakeroPos,
                drillPositioningSpeed * speedMultiplier * scaledDeltaTime
            );

            transform.position = new Vector3(
                nextPos.x,
                nextPos.y,
                transform.position.z
            );

            if ((nextPos - aboveSakeroPos).sqrMagnitude <= 0.0625f)
            {
                drilledSections.Clear();
                drillAnimTimer = 0f;
                drillState = DrillState.Drilling;
            }

            return;
        }

        // Drill straight downward through Sakero and all tower sections.
        RotateTowardsDirection(Vector2.down);

        drillAnimTimer += scaledDeltaTime;
        float pulse = (Mathf.Sin(drillAnimTimer * drillStretchSpeed) + 1f) * 0.5f;

        transform.localScale = new Vector3(
            Mathf.Lerp(originalScale.x, originalScale.x * drillStretchX, pulse),
            Mathf.Lerp(originalScale.y, originalScale.y * drillSquashY, pulse),
            originalScale.z
        );

        Vector2 drilledPos = new Vector2(
            Mathf.MoveTowards(
                currentPos.x,
                sakeroPos.x,
                drillSpeed * 0.5f * speedMultiplier * scaledDeltaTime
            ),
            currentPos.y - drillSpeed * speedMultiplier * scaledDeltaTime
        );

        transform.position = new Vector3(
            drilledPos.x,
            drilledPos.y,
            transform.position.z
        );

        CheckDrillTowerHits(drilledPos);

        float lowestY = GetLowestTowerSectionY(sakeroPos.y);

        if (drilledPos.y <= lowestY - drillPastBottomOffset)
        {
            drilledSections.Clear();
            DespawnAfterDrill();
        }
    }

    private void DespawnAfterDrill()
    {
        drillAnimTimer = 0f;

        if (originalScale != Vector3.zero)
            transform.localScale = originalScale;

        if (TryGetComponent(out PooledObject pooled))
            pooled.ReturnToPool();
        else if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }

    private Vector2 GetSakeroTopPosition()
    {
        if (TowerBuilding.Instance != null)
        {
            if (TowerBuilding.Instance.StartingBase != null)
                return TowerBuilding.Instance.StartingBase.transform.position;

            return TowerBuilding.Instance.transform.position;
        }

        return target != null ? (Vector2)target.transform.position : (Vector2)transform.position;
    }

    private float GetLowestTowerSectionY(float fallbackY)
    {
        if (TowerBuilding.Instance == null ||
            TowerBuilding.Instance.Sections.Count == 0)
        {
            return fallbackY;
        }

        float lowestY = fallbackY;
        var sections = TowerBuilding.Instance.Sections;

        for (int i = 0; i < sections.Count; i++)
        {
            TowerSection section = sections[i];

            if (section == null || !section.gameObject.activeInHierarchy)
                continue;

            float sectionBottom =
                section.transform.position.y - section.height * 0.5f;

            if (sectionBottom < lowestY)
                lowestY = sectionBottom;
        }

        return lowestY;
    }

    private void CheckDrillTowerHits(Vector2 drillPos)
    {
        if (TowerBuilding.Instance == null)
            return;

        float hitRadiusSquared = drillHitRadius * drillHitRadius;

        TowerSection startingBase = TowerBuilding.Instance.StartingBase;
        if (startingBase != null &&
            startingBase.gameObject.activeInHierarchy &&
            !drilledSections.Contains(startingBase))
        {
            Vector2 basePos = startingBase.transform.position;
            if ((drillPos - basePos).sqrMagnitude <= hitRadiusSquared)
                TryApplyDrillDamage(startingBase);
        }

        var sections = TowerBuilding.Instance.Sections;

        for (int i = 0; i < sections.Count; i++)
        {
            TowerSection section = sections[i];

            if (section == null ||
                !section.gameObject.activeInHierarchy ||
                drilledSections.Contains(section))
            {
                continue;
            }

            Vector2 sectionPos = section.transform.position;

            if ((drillPos - sectionPos).sqrMagnitude <= hitRadiusSquared)
                TryApplyDrillDamage(section);
        }
    }

    private void TryApplyDrillDamage(TowerSection section)
    {
        if (section == null || !drilledSections.Add(section))
            return;

        MeleeAttack();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (attackType == AttackType.Darting &&
            dartState == DartState.Darting &&
            !hasDamagedThisDart)
        {
            if (other.GetComponentInParent<TowerSection>() != null)
                TryApplyDartDamage();

            return;
        }

        if (attackType == AttackType.Drill &&
            drillState == DrillState.Drilling)
        {
            TowerSection section = other.GetComponentInParent<TowerSection>();

            if (section != null)
                TryApplyDrillDamage(section);
        }
    }

    private void RotateTowardsDirection(Vector2 direction)
    {
        if (!rotateTowardsTarget || direction.sqrMagnitude <= 0.0001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        angle += rotationOffset;

        Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private void RotateTowardsTarget()
    {
        if (!rotateTowardsTarget || target == null)
            return;

        Vector2 direction =
            (Vector2)(target.transform.position - transform.position);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        angle += rotationOffset;

        Quaternion targetRotation = Quaternion.Euler(0f, 0f, angle);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private bool MeleeAttack()
    {
        if (AbyssManager.Instance == null)
            return false;

        AbyssManager.Instance.DamageTower(GetCurrentDamage());

        return true;
    }

    private bool RangedAttack()
    {
        if (projectilePrefab == null || ObjectPoolManager.Instance == null)
            return false;

        GameObject projectile = ObjectPoolManager.Instance.GetObject(
            projectilePrefab,
            transform.position,
            Quaternion.identity
        );

        if (projectile == null)
            return false;

        EnemyProjectile enemyProjectile =
            projectile.GetComponent<EnemyProjectile>();

        if (enemyProjectile == null)
        {
            ObjectPoolManager.Instance.ReturnObject(projectile);
            return false;
        }

        enemyProjectile.Initialize(target, projectileSpeed, GetCurrentDamage());
        return true;
    }

    private void PlayAttackAnimation()
    {
        if (attackAnimation != null)
            StopCoroutine(attackAnimation);

        attackAnimation = attackType == AttackType.Ranged
            ? StartCoroutine(RangedAttackAnimation())
            : StartCoroutine(MeleeAttackAnimation());
    }

    private IEnumerator RangedAttackAnimation()
    {
        Vector3 squashedScale = new Vector3(
            originalScale.x * rangedSquash,
            originalScale.y,
            originalScale.z
        );

        Vector3 stretchedScale = new Vector3(
            originalScale.x * rangedStretch,
            originalScale.y,
            originalScale.z
        );

        float halfDuration = rangedAnimationDuration * 0.5f;
        float timer = 0f;

        while (timer < halfDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / halfDuration);

            transform.localScale = Vector3.Lerp(
                originalScale,
                squashedScale,
                t
            );

            yield return null;
        }

        timer = 0f;

        while (timer < halfDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / halfDuration);

            transform.localScale = Vector3.Lerp(
                squashedScale,
                stretchedScale,
                t
            );

            yield return null;
        }

        transform.localScale = originalScale;
        attackAnimation = null;
    }

    private IEnumerator MeleeAttackAnimation()
    {
        Quaternion startingRotation = transform.rotation;

        Quaternion backwardRotation =
            startingRotation * Quaternion.Euler(
                0f, 0f, -meleeRotationAngle
            );

        Quaternion forwardRotation =
            startingRotation * Quaternion.Euler(
                0f, 0f, meleeRotationAngle
            );

        float halfDuration = meleeAnimationDuration * 0.5f;
        float timer = 0f;

        while (timer < halfDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / halfDuration);

            transform.rotation = Quaternion.Slerp(
                startingRotation,
                backwardRotation,
                t
            );

            yield return null;
        }

        timer = 0f;

        while (timer < halfDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / halfDuration);

            transform.rotation = Quaternion.Slerp(
                backwardRotation,
                forwardRotation,
                t
            );

            yield return null;
        }

        transform.rotation = startingRotation;
        attackAnimation = null;
    }

    private int GetCurrentDamage()
    {
        int baseDamage = damage + AttackableTargetRegistry.ActiveEnemyCount;

        return Mathf.Max(
            1,
            Mathf.RoundToInt(baseDamage * baseDamageMultiplier * damageMultiplier)
        );
    }

    private void OnDisable()
    {
        if (attackAnimation != null)
        {
            StopCoroutine(attackAnimation);
            attackAnimation = null;
        }

        transform.localScale = originalScale;
    }
}
