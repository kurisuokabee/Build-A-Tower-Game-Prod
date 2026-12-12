using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    private const float HitDistanceSquared = 0.01f;

    private TowerSection target;
    private float moveSpeed;
    private int damage;
    private bool canDamageTower = true;

    private PooledObject pooledObject;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    private void OnEnable()
    {
        target = null;
    }

    public void Initialize(
        TowerSection targetSection,
        float speed,
        float damageAmount,
        bool damageTower = true)
    {
        target = targetSection;
        moveSpeed = speed;
        damage = Mathf.RoundToInt(damageAmount);
        canDamageTower = damageTower;
    }

    private void Update()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            ReturnToPool();
            return;
        }

        Vector3 targetPosition = target.transform.position;
        float scaledDeltaTime =
            Time.deltaTime * TowerUtilities.CurrentBlissSpeedScale;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * scaledDeltaTime
        );

        if ((targetPosition - transform.position).sqrMagnitude <= HitDistanceSquared)
        {
            if (canDamageTower && AbyssManager.Instance != null)
            {
                AbyssManager.Instance.DamageTower(damage);
            }

            ReturnToPool();
        }
    }

    private void ReturnToPool()
    {
        target = null;

        if (pooledObject != null)
            pooledObject.ReturnToPool();
        else
            ObjectPoolManager.Instance?.ReturnObject(gameObject);
    }

    private void OnDisable()
    {
        target = null;
    }
}