using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ArrowProjectile : MonoBehaviour, IWhirlwindAffectable
{
    [Header("Movement")]
    [SerializeField] private float speed = 8f;
    [SerializeField] private float despawnTime = 3f;

    [Header("Homing")]
    [SerializeField] private float homingDelay = 0.5f;
    [SerializeField] private float homingTurnSpeed = 360f;

    [Header("Returning Arrow")]
    [SerializeField, Range(0f, 1f)]
    private float returnDamageMultiplier = 0.5f;

    [SerializeField] private float outboundDuration = 0.75f;

    private Rigidbody2D rb;
    private AttackableHealth target;
    private Transform returnPoint;
    private TowerSection towerSection;
    private PooledObject pooledObject;

    private Vector2 moveDirection;

    private float damage;
    private float lifetime;
    private float outboundTimer;
    private float homingTimer;

    private float whirlwindSpeedMultiplier = 1f;
    private float whirlwindDamageMultiplier = 1f;

    private bool initialized;
    private bool piercing;
    private bool returningEnabled;
    private bool isReturning;
    private bool homingEnabled;
    private bool isHoming;

    private readonly HashSet<AttackableHealth> hitTargets = new();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        pooledObject = GetComponent<PooledObject>();
    }

    private void OnEnable()
    {
        WhirlwindProjectileRegistry.Register(this);

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void OnDisable()
    {
        WhirlwindProjectileRegistry.Unregister(this);
    }

    public void Initialize(
        AttackableHealth target,
        float damage,
        bool piercing,
        bool returning,
        Transform returnPoint,
        Vector2 direction,
        bool homing,
        TowerSection towerSection)
    {
        if (direction.sqrMagnitude <= 0f)
        {
            ReturnToPool(true);
            return;
        }

        if (homing && !IsTargetValid(target))
        {
            ReturnToPool(true);
            return;
        }

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        this.target = target;
        this.damage = damage;
        this.piercing = piercing;
        returningEnabled = returning;
        this.returnPoint = returnPoint;
        homingEnabled = homing;
        this.towerSection = towerSection;

        lifetime = 0f;
        outboundTimer = 0f;
        homingTimer = 0f;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        initialized = true;
        isReturning = false;
        isHoming = false;

        hitTargets.Clear();

        SetDirection(direction.normalized);

        WhirlwindProjectileRegistry.RefreshProjectile(this);
    }

    private void Update()
    {
        if (!initialized)
            return;

        float scaledDeltaTime = Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        lifetime += scaledDeltaTime;

        if (lifetime >= despawnTime)
        {
            ReturnToPool();
            return;
        }

        if (homingEnabled && !isReturning)
        {
            homingTimer += scaledDeltaTime;

            if (homingTimer >= homingDelay)
                isHoming = true;
        }
    }

    private void FixedUpdate()
    {
        if (!initialized)
            return;

        float blissScale = TowerUtilities.CurrentBlissSpeedScale;
        float deltaTime = Time.fixedDeltaTime * blissScale;

        if (returningEnabled && !isReturning)
        {
            outboundTimer += deltaTime;

            if (outboundTimer >= outboundDuration)
                BeginReturn();
        }

        if (isReturning)
        {
            MoveTowardReturnPoint(blissScale);
            return;
        }

        if (homingEnabled)
        {
            if (!IsTargetValid(target))
            {
                ReturnToPool();
                return;
            }

            if (isHoming)
                HomeTowardTarget(blissScale);
            else
                UpdateProjectileSpeed();
        }
        else
        {
            UpdateProjectileSpeed();
        }
    }

    private void UpdateProjectileSpeed()
    {
        if (moveDirection != Vector2.zero)
            SetDirection(moveDirection);
    }

    private bool IsTargetValid(AttackableHealth attackable)
    {
        return attackable != null &&
               attackable.isActiveAndEnabled &&
               attackable.IsAlive;
    }

    private void HomeTowardTarget(float blissScale)
    {
        Vector2 direction =
            ((Vector2)target.transform.position - rb.position).normalized;

        if (direction == Vector2.zero)
            return;

        Vector2 currentDirection = moveDirection != Vector2.zero
            ? moveDirection
            : rb.linearVelocity.normalized;

        Vector2 newDirection = Vector2.MoveTowards(
            currentDirection,
            direction,
            homingTurnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime * blissScale
        ).normalized;

        SetDirection(newDirection);
    }

    private void MoveTowardReturnPoint(float blissScale)
    {
        if (returnPoint == null)
        {
            ReturnToPool();
            return;
        }

        Vector2 toReturnPoint =
            (Vector2)returnPoint.position - rb.position;

        if (toReturnPoint.magnitude <=
            speed * whirlwindSpeedMultiplier * blissScale * Time.fixedDeltaTime)
        {
            ReturnToPool();
            return;
        }

        SetDirection(toReturnPoint.normalized);
    }

    private void BeginReturn()
    {
        isReturning = true;
        isHoming = false;
        hitTargets.Clear();
    }

    private void SetDirection(Vector2 direction)
    {
        moveDirection = direction;

        rb.linearVelocity =
            direction * speed * whirlwindSpeedMultiplier *
            TowerUtilities.CurrentBlissSpeedScale;

        float angle = Mathf.Atan2(direction.y, direction.x)
            * Mathf.Rad2Deg - 90f;

        rb.rotation = angle;
    }

    private float GetActualDamage()
    {
        float finalDamage = damage * whirlwindDamageMultiplier;

        if (isReturning)
            finalDamage *= returnDamageMultiplier;

        return finalDamage;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    private void HandleHit(Collider2D hit)
    {
        if (!initialized || hit == null)
            return;

        AttackableHealth attackable =
            hit.GetComponentInParent<AttackableHealth>();

        if (homingEnabled && attackable != target)
            return;

        if (attackable != null &&
            towerSection != null &&
            !towerSection.CanTarget(attackable))
        {
            return;
        }

        if (attackable != null)
        {
            if (IsTargetValid(attackable) &&
                (towerSection == null || towerSection.CanTarget(attackable)) &&
                hitTargets.Add(attackable))
            {
                if (towerSection != null)
                    towerSection.ApplyDamageToTarget(
                        attackable,
                        GetActualDamage()
                    );
                else
                    attackable.TakeDamage(GetActualDamage());

                towerSection?.ApplyWandImpact(attackable);
            }

            if (!piercing)
                ReturnToPool();

            return;
        }

        if (homingEnabled)
            return;

        bool isDebris =
            hit.CompareTag("Debris") ||
            hit.transform.root.CompareTag("Debris");

        if (isDebris && !piercing)
            ReturnToPool();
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

        UpdateProjectileSpeed();
    }

    public void RemoveWhirlwindBuff()
    {
        if (!initialized)
            return;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        UpdateProjectileSpeed();
    }

    private void ReturnToPool(bool force = false)
    {
        if (!initialized && !force)
            return;

        initialized = false;
        target = null;
        returnPoint = null;
        towerSection = null;
        moveDirection = Vector2.zero;

        whirlwindSpeedMultiplier = 1f;
        whirlwindDamageMultiplier = 1f;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        hitTargets.Clear();

        if (pooledObject != null)
            pooledObject.ReturnToPool();
        else if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }
}