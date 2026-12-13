using UnityEngine;

[RequireComponent(typeof(AttackableHealth))]
public class BossProjectile : MonoBehaviour
{
    public enum ProjectileState
    {
        MovingToTower,
        Reflected,
        Finished
    }

    [Header("References")]
    [SerializeField] private AttackableHealth health;

    [Header("Movement")]
    [SerializeField] private float movementSpeed = 2f;
    [SerializeField, Min(0.01f)] private float hitDistance = 0.1f;

    [Header("Pulse Effect")]
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField] private float pulseScale = 1.2f;
    [SerializeField, Range(0f, 1f)] private float pulseVolume = 0.5f;
    [SerializeField] private float maxPulseSpeed = 6f;
    [SerializeField] private float pulseAcceleration = 2f;

    private Transform towerTarget;
    private Abyss1Boss bossController;
    private Abyss1AttackController attackController;
    private AttackableSlow attackableSlow;

    private Vector3 originalScale;

    private float currentPulseSpeed;
    private float pulseTimer;

    private bool wasExpanded;

    public ProjectileState CurrentState { get; private set; }

    private void Awake()
    {
        if (health == null)
            health = GetComponent<AttackableHealth>();

        attackableSlow = GetComponent<AttackableSlow>();

        originalScale = transform.localScale;

        health.OnDied += HandleDestroyed;
        health.ReturnToPoolOnDeath = false;
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDied -= HandleDestroyed;
    }

    private void OnEnable()
    {
        CurrentState = ProjectileState.MovingToTower;

        transform.localScale = originalScale;

        currentPulseSpeed = pulseSpeed;
        pulseTimer = 0f;
        wasExpanded = false;
    }

    public void Initialize(
        Transform tower,
        float speed,
        Abyss1Boss boss,
        Abyss1AttackController controller)
    {
        towerTarget = tower;
        movementSpeed = speed;
        bossController = boss;
        attackController = controller;

        CurrentState = ProjectileState.MovingToTower;

        health.ReturnToPoolOnDeath = false;
        health.ResetHealth();
        health.CanTakeDamage = true;
    }

    private void Update()
    {
        if (CurrentState == ProjectileState.Finished)
            return;

        UpdatePulse();

        switch (CurrentState)
        {
            case ProjectileState.MovingToTower:
                MoveTowardsTower();
                break;

            case ProjectileState.Reflected:
                MoveTowardsBoss();
                break;
        }
    }

    private void UpdatePulse()
    {
        float scaledDeltaTime =
            Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        Transform target = CurrentState == ProjectileState.Reflected
            ? bossController != null ? bossController.transform : null
            : towerTarget;

        float targetPulseSpeed = pulseSpeed;

        if (target != null)
        {
            float distance = Vector3.Distance(
                transform.position,
                target.position
            );

            float proximity = 1f - Mathf.Clamp01(
                distance / pulseAcceleration
            );

            targetPulseSpeed = Mathf.Lerp(
                pulseSpeed,
                maxPulseSpeed,
                proximity
            );
        }

        // Gradually accelerate or decelerate the pulse.
        currentPulseSpeed = Mathf.MoveTowards(
            currentPulseSpeed,
            targetPulseSpeed,
            pulseAcceleration * scaledDeltaTime
        );

        // Advance the pulse smoothly without resetting its phase.
        pulseTimer += currentPulseSpeed * scaledDeltaTime;

        float pulse = (Mathf.Sin(pulseTimer * Mathf.PI * 2f) + 1f) * 0.5f;

        float scaleMultiplier = Mathf.Lerp(
            1f,
            pulseScale,
            pulse
        );

        transform.localScale = originalScale * scaleMultiplier;

        bool isExpanded = pulse >= 0.99f;

        if (isExpanded && !wasExpanded)
        {
            SoundFXManager.Instance?.PlaySound("BossProjectile", pulseVolume, 0.4f, 20);
        }

        wasExpanded = isExpanded;
    }

    private void MoveTowardsTower()
    {
        if (towerTarget == null)
        {
            bossController?.OnProjectileAborted();
            FinishProjectile();
            return;
        }

        MoveTowards(towerTarget.position, 0);

        if (Vector3.Distance(transform.position, towerTarget.position) <= hitDistance)
            HitTower();
    }

    private void MoveTowardsBoss()
    {
        if (bossController == null)
        {
            FinishProjectile();
            return;
        }

        MoveTowards(bossController.transform.position, 15);

        if (Vector3.Distance(transform.position, bossController.transform.position) <= hitDistance)
            HitBoss();
    }

    private void MoveTowards(Vector3 targetPosition, int addedMovement)
    {
        float speedMultiplier = attackableSlow != null
            ? attackableSlow.CurrentSpeedMultiplier
            : 1f;

        float scaledDeltaTime =
            Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            (movementSpeed * speedMultiplier + addedMovement) * scaledDeltaTime
        );
    }

    private void HandleDestroyed()
    {
        if (CurrentState != ProjectileState.MovingToTower)
            return;

        CurrentState = ProjectileState.Reflected;
        health.CanTakeDamage = false;
    }

    private void HitTower()
    {
        if (CurrentState != ProjectileState.MovingToTower)
            return;

        AbyssManager.Instance?.DamageTower(10101);

        bossController?.OnProjectileHitTower();

        FinishProjectile();
    }

    private void HitBoss()
    {
        if (CurrentState != ProjectileState.Reflected)
            return;

        Debug.Log("Reflected projectile hit the boss!");
        SoundFXManager.Instance?.PlaySound("Hit", 1f, 0.2f, 20);

        if (bossController != null)
        {
            bossController.OnProjectileReflected();
        }
        else
        {
            Debug.LogWarning("BossController reference is missing!");
        }

        FinishProjectile();
    }

    private void FinishProjectile()
    {
        if (CurrentState == ProjectileState.Finished)
            return;

        CurrentState = ProjectileState.Finished;

        attackController?.OnProjectileFinished(this);

        PooledObject pooledObject = GetComponent<PooledObject>();

        if (pooledObject != null)
            pooledObject.ReturnToPool();
        else if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }
}