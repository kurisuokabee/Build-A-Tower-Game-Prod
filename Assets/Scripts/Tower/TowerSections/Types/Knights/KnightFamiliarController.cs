
using UnityEngine;

public class KnightFamiliarController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float movementSpeed = 6f;
    [SerializeField] private Transform idlePosition;

    
    [Header("Weapon")]
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private GameObject weaponVisual;
    [SerializeField] private KnightWeaponHitbox weaponHitbox;

    [Header("Appearance")]
    [SerializeField] private SpriteRenderer knightSpriteRenderer;
    [SerializeField] private Sprite angelSprite;
    [SerializeField] private Sprite demonSprite;

    private Sprite defaultSprite;

    private AttackableHealth currentTarget;
    private Transform sakeroTarget;

    private Vector3 fallbackIdleLocalPosition;
    private Transform idleParent;

    private float damage;
    private float attacksPerSecond;
    private float currentRotationSpeed;
    private float currentAngle;

    private bool returningToIdle;
    private bool isAttacking;

    public AttackableHealth CurrentTarget => currentTarget;
    public bool IsTargetingSakero => sakeroTarget != null;

    public bool IsBusy =>
        currentTarget != null ||
        sakeroTarget != null ||
        returningToIdle;

    private void Awake()
    {   
         if (knightSpriteRenderer != null)
        defaultSprite = knightSpriteRenderer.sprite;

        SaveFallbackIdlePosition();
        StopAttacking();
    }

    public void SetKnightAppearance(bool angelBranch, bool demonBranch)
    {
        if (knightSpriteRenderer == null)
            return;

        if (angelBranch)
            knightSpriteRenderer.sprite = angelSprite;
        else if (demonBranch)
            knightSpriteRenderer.sprite = demonSprite;
        else
            knightSpriteRenderer.sprite = defaultSprite;
    }

    private void SaveFallbackIdlePosition()
    {
        idleParent = transform.parent;
        fallbackIdleLocalPosition = transform.localPosition;
    }

    public void Initialize()
    {
        SaveFallbackIdlePosition();

        currentTarget = null;
        sakeroTarget = null;
        returningToIdle = false;
        currentAngle = 0f;

        if (idlePosition != null)
            transform.position = idlePosition.position;

        StopAttacking();
    }

    public void SetStats(float damage, float attacksPerSecond)
    {
        this.damage = damage;
        this.attacksPerSecond = Mathf.Max(0.01f, attacksPerSecond);

        currentRotationSpeed = 360f * this.attacksPerSecond;

        if (weaponHitbox != null)
        {
            weaponHitbox.SetDamage(this.damage);
        }
    }

    public void SetAngelBonuses(
        bool active,
        float damageMultiplier,
        float rewardChance,
        float rewardMultiplier)
    {
        weaponHitbox?.SetAngelBonuses(
            active,
            damageMultiplier,
            rewardChance,
            rewardMultiplier);
    }

    public void SetArchangelsActive(bool active)
    {
        weaponHitbox?.SetArchangelsActive(active);
    }

    public void SetDemonBonuses(bool active, float enemyDamageMultiplier)
    {
        weaponHitbox?.SetDemonBonuses(active, enemyDamageMultiplier);
    }

    public void SetHellSpawn(
        bool active,
        float chance,
        float healthMultiplier,
        float damageMultiplier,
        float rewardMultiplier)
    {
        weaponHitbox?.SetHellSpawn(
            active,
            chance,
            healthMultiplier,
            damageMultiplier,
            rewardMultiplier);
    }

   
    public void SetSakeroTarget(Transform target)
    {
        if (target == null || IsBusy)
            return;

        currentTarget = null;
        sakeroTarget = target;
        returningToIdle = false;

        StopAttacking();
    }

    public void SetTarget(AttackableHealth target)
    {
        if (target == null ||
            !target.isActiveAndEnabled ||
            !target.IsAlive ||
            IsBusy)
            return;

        currentTarget = target;
        sakeroTarget = null;
        returningToIdle = false;

        StopAttacking();
    }

    public void BeginReturnToIdle()
    {
        if (currentTarget != null ||
            sakeroTarget != null ||
            returningToIdle)
            return;

        returningToIdle = true;
        StopAttacking();
    }

    public void Tick()
    {
        if (sakeroTarget != null)
        {
            TickSakeroTarget();
            return;
        }

        if (currentTarget != null)
        {
            if (!currentTarget.isActiveAndEnabled ||
                !currentTarget.IsAlive)
            {
                ClearTarget();
                return;
            }

            MoveTowardsTarget();
            return;
        }

        if (returningToIdle)
            MoveBackToIdle();
    }

    private void TickSakeroTarget()
    {
        if (sakeroTarget == null)
        {
            ClearSakeroTarget();
            return;
        }

        float distance = Vector2.Distance(
            transform.position,
            sakeroTarget.position);

        float weaponReach = GetWeaponReach();

        if (distance > weaponReach)
        {
            if (isAttacking)
                AnimateWeapon();

            MoveToTarget(sakeroTarget.position);
            return;
        }

        if (weaponHitbox != null && weaponHitbox.HasHitSakero)
        {
            ClearSakeroTarget();
            returningToIdle = true;
            return;
        }

        AttackTarget(true);

        if (weaponHitbox != null && weaponHitbox.HasHitSakero)
        {
            ClearSakeroTarget();
            returningToIdle = true;
        }
    }

    private void MoveTowardsTarget()
    {
        if (currentTarget == null)
            return;

        Vector3 targetPosition = currentTarget.transform.position;

        float distance = Vector2.Distance(
            transform.position,
            targetPosition);

        float weaponReach = GetWeaponReach();

        if (distance > weaponReach)
        {
            // Keep the weapon visible if the Knight has already started attacking.
            if (isAttacking)
                AnimateWeapon();

            MoveToTarget(targetPosition);
            return;
        }

        AttackTarget();
    }

    private void MoveToTarget(Vector3 targetPosition)
    {
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            movementSpeed * Time.deltaTime);
    }

    private float GetWeaponReach()
    {
        if (weaponHitbox != null)
        {
            return Vector2.Distance(
                transform.position,
                weaponHitbox.transform.position);
        }

        if (weaponPivot != null)
        {
            return Vector2.Distance(
                transform.position,
                weaponPivot.position);
        }

        return 0f;
    }

    private void AttackTarget(bool isSakeroAttack = false)
    {
        isAttacking = true;

        AnimateWeapon();

        if (weaponHitbox != null)
        {
            weaponHitbox.SetSakeroAttack(isSakeroAttack);
            weaponHitbox.SetActive(true);
        }
    }

    private void AnimateWeapon()
    {
        SetWeaponVisible(true);

        if (weaponPivot != null)
        {
            currentAngle += currentRotationSpeed * Time.deltaTime;

            weaponPivot.localRotation =
                Quaternion.Euler(0f, 0f, currentAngle);
        }
    }

    private void StopAttacking()
    {
        isAttacking = false;

        SetWeaponVisible(false);

        if (weaponHitbox != null)
        {
            weaponHitbox.SetSakeroAttack(false);
            weaponHitbox.SetActive(false);
        }
    }

    private void ClearTarget()
    {
        currentTarget = null;
        StopAttacking();
    }

    private void ClearSakeroTarget()
    {
        sakeroTarget = null;
        StopAttacking();
    }

    private Vector3 GetIdleWorldPosition()
    {
        if (idlePosition != null)
            return idlePosition.position;

        if (idleParent != null)
        {
            return idleParent.TransformPoint(
                fallbackIdleLocalPosition);
        }

        return fallbackIdleLocalPosition;
    }

    private void MoveBackToIdle()
    {
        Vector3 targetPosition = GetIdleWorldPosition();

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            movementSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetPosition) <= 0.05f)
        {
            transform.position = targetPosition;
            returningToIdle = false;
        }
    }

    private void SetWeaponVisible(bool visible)
    {
        if (weaponVisual != null)
            weaponVisual.SetActive(visible);
    }

    private void OnDisable()
    {
        currentTarget = null;
        sakeroTarget = null;
        returningToIdle = false;
        currentAngle = 0f;

        StopAttacking();
    }
}
