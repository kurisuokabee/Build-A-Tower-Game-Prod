using UnityEngine;

public class UpdraftLaunch : MonoBehaviour
{
    private DebrisMovement debrisMovement;
    private EnemyMovement enemyMovement;
    private EnemyAttack enemyAttack;
    private AttackableHealth attackableHealth;
    private AttackableSlow attackableSlow;
    private AttackablePinned attackablePinned;

    private Vector2 velocity;
    private float gravity = 14f;
    private float horizontalDrag = 1.5f;
    private float spinSpeed;
    private bool isDebris;

    private bool isLaunching;
    private int launchSpawnGeneration;

    public bool IsLaunching => isLaunching;

    private void Awake()
    {
        CacheComponents();
        enabled = false;
    }

    private void CacheComponents()
    {
        if (debrisMovement == null)
            debrisMovement = GetComponent<DebrisMovement>();

        if (enemyMovement == null)
            enemyMovement = GetComponent<EnemyMovement>();

        if (enemyAttack == null)
            enemyAttack = GetComponent<EnemyAttack>();

        if (attackableHealth == null)
            attackableHealth = GetComponent<AttackableHealth>();

        if (attackableSlow == null)
            attackableSlow = GetComponent<AttackableSlow>();

        if (attackablePinned == null)
            attackablePinned = GetComponent<AttackablePinned>();
    }

    public void Launch(
        Vector2 initialVelocity,
        float updraftGravity,
        float drag = 1.5f)
    {
        CacheComponents();

        velocity = initialVelocity;
        gravity = Mathf.Max(0.1f, updraftGravity);
        horizontalDrag = Mathf.Max(0f, drag);

        isDebris = debrisMovement != null;
        spinSpeed = isDebris
            ? Random.Range(40f, 110f) * (Random.value > 0.5f ? 1f : -1f)
            : 0f;

        launchSpawnGeneration = attackableHealth != null
            ? attackableHealth.SpawnGeneration
            : 0;

        debrisMovement?.SetUpdraftLaunch(this);
        enemyMovement?.SetUpdraftLaunch(this);
        enemyAttack?.SetUpdraftLaunch(this);

        isLaunching = true;
        enabled = true;
    }

    private void Update()
    {
        if (!isLaunching)
        {
            enabled = false;
            return;
        }

        if (attackableHealth != null &&
            (!attackableHealth.IsAlive ||
             attackableHealth.SpawnGeneration != launchSpawnGeneration))
        {
            FinishLaunch();
            return;
        }

        if (attackablePinned != null && attackablePinned.IsPinned)
        {
            FinishLaunch();
            return;
        }

        if (attackableHealth != null && attackableHealth.IsStunned)
            return;

        float speedMultiplier = attackableSlow != null
            ? attackableSlow.CurrentSpeedMultiplier
            : 1f;

        float deltaTime = Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        Vector3 position = transform.position;
        position.x += velocity.x * speedMultiplier * deltaTime;
        position.y += velocity.y * speedMultiplier * deltaTime;
        transform.position = position;

        if (isDebris)
            transform.Rotate(Vector3.forward, spinSpeed * deltaTime);

        velocity.y -= gravity * speedMultiplier * deltaTime;

        if (horizontalDrag > 0f)
            velocity.x = Mathf.MoveTowards(velocity.x, 0f, horizontalDrag * deltaTime);

        // Once the entity reaches the apex, hand control back to its normal movement/AI.
        if (velocity.y <= 0f)
            FinishLaunch();
    }

    public void CancelForExternalControl()
    {
        if (isLaunching)
            FinishLaunch();
    }

    private void FinishLaunch()
    {
        isLaunching = false;
        enabled = false;
    }

    private void OnDisable()
    {
        isLaunching = false;
        enabled = false;
    }
}
