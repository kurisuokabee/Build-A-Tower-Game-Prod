using UnityEngine;

public class DebrisMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float fallSpeed = 3f;

    [SerializeField] private float despawnHeight = -9f;

    [Header("Rotation")]
    [SerializeField] private Vector2 rotationSpeedRange = new Vector2(15f, 40f);

    [Header("Scale")]
    [SerializeField] private Vector2 scaleRange = new Vector2(0.8f, 1.2f);

    private PooledObject pooledObject;
    private AttackableHealth attackableHealth;
    private AttackableSlow attackableSlow;
    private AttackablePinned attackablePinned;
    private UpdraftLaunch updraftLaunch;
    private float rotationSpeed;

    public void SetUpdraftLaunch(UpdraftLaunch launch)
    {
        updraftLaunch = launch;
    }

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
        attackableHealth = GetComponent<AttackableHealth>();
        attackableSlow = GetComponent<AttackableSlow>();
        attackablePinned = GetComponent<AttackablePinned>();
    }

    public void Initialize(float speed)
    {
        enabled = true;

        fallSpeed = speed;

        rotationSpeed = Random.Range(
            rotationSpeedRange.x,
            rotationSpeedRange.y
        );

        if (Random.value > 0.5f)
            rotationSpeed *= -1f;

        float randomScale = Random.Range(
            scaleRange.x,
            scaleRange.y
        );

        transform.localScale = Vector3.one * randomScale;
    }

    private void Update()
    {
        if (updraftLaunch != null && updraftLaunch.IsLaunching)
            return;

        if (attackablePinned != null && attackablePinned.IsPinned)
            return;

        if (attackableHealth != null && attackableHealth.IsStunned)
            return;

        float speedMultiplier = attackableSlow != null
            ? attackableSlow.CurrentSpeedMultiplier
            : 1f;

        float deltaTime = Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        Vector3 position = transform.position;

        position.y -= fallSpeed * speedMultiplier * deltaTime;

        if (position.y < despawnHeight)
        {
            ReturnToPool();
            return;
        }

        transform.position = position;

        transform.Rotate(
            Vector3.forward,
            rotationSpeed * deltaTime
        );
    }

    private void ReturnToPool()
    {
        if (pooledObject != null)
            pooledObject.ReturnToPool();
        else if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(gameObject);
        else
            gameObject.SetActive(false);
    }
}