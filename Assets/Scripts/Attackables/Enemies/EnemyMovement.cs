using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float attackRange = 1f;

    private TowerSection targetSection;
    private AttackableHealth attackableHealth;
    private AttackableSlow attackableSlow;
    private AttackablePinned attackablePinned;
    private UpdraftLaunch updraftLaunch;
    private float attackRangeSquared;

    public void SetUpdraftLaunch(UpdraftLaunch launch)
    {
        updraftLaunch = launch;
    }

    public bool IsInAttackRange { get; private set; }
    public float MoveSpeed => moveSpeed;

    private void Awake()
    {
        attackableHealth = GetComponent<AttackableHealth>();
        attackableSlow = GetComponent<AttackableSlow>();
        attackablePinned = GetComponent<AttackablePinned>();

        UpdateAttackRange();
    }

    private void OnEnable()
    {
        targetSection = null;
        IsInAttackRange = false;
    }

    private void OnDisable()
    {
        targetSection = null;
        IsInAttackRange = false;
    }

    private void Update()
    {
        if (updraftLaunch != null && updraftLaunch.IsLaunching)
        {
            IsInAttackRange = false;
            return;
        }

        if (attackablePinned != null && attackablePinned.IsPinned)
        {
            IsInAttackRange = false;
            return;
        }

        if (attackableHealth != null && attackableHealth.IsStunned)
            return;

        if (targetSection == null || !targetSection.gameObject.activeInHierarchy)
        {
            IsInAttackRange = false;
            return;
        }

        MoveToTarget();
    }

    private void MoveToTarget()
    {
        Vector3 targetPosition = targetSection.transform.position;

        float distanceSquared =
            (targetPosition - transform.position).sqrMagnitude;

        IsInAttackRange = distanceSquared <= attackRangeSquared;

        if (IsInAttackRange)
            return;

        float speedMultiplier = attackableSlow != null
            ? attackableSlow.CurrentSpeedMultiplier
            : 1f;

        float deltaTime = Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * speedMultiplier * deltaTime
        );
    }

    private void UpdateAttackRange()
    {
        attackRangeSquared = attackRange * attackRange;
    }

    public void Initialize(TowerSection target, float range)
    {
        enabled = true;

        targetSection = target;
        attackRange = range;

        UpdateAttackRange();

        IsInAttackRange = false;
    }
}