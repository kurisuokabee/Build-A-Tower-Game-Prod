
using System.Collections;
using UnityEngine;

public class Abyss1AttackController : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 2f;

    [Header("References")]
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private Abyss1Boss bossController;

    [Header("Attack Animation")]
    [SerializeField] private float squashAmount = 0.75f;
    [SerializeField] private float stretchAmount = 1.2f;
    [SerializeField] private float animationDuration = 0.1f;
    [SerializeField] private float recoveryDuration = 0.15f;

    private GameObject activeProjectile;
    private Vector3 originalScale;
    private Coroutine attackAnimation;

    public bool HasActiveProjectile => activeProjectile != null;

    private void Awake()
    {
        if (bossController == null)
            bossController = GetComponent<Abyss1Boss>();

        originalScale = transform.localScale;
    }

    private void OnDisable()
    {
        ReturnActiveProjectile();

        if (attackAnimation != null)
        {
            StopCoroutine(attackAnimation);
            attackAnimation = null;
        }

        transform.localScale = originalScale;
    }

    public bool LaunchProjectile()
    {
        if (HasActiveProjectile)
        {
            Debug.LogWarning("AttackController: Another projectile is already active.");
            return false;
        }

        TowerBuilding tower = TowerBuilding.Instance;

        if (projectilePrefab == null ||
            ObjectPoolManager.Instance == null ||
            tower == null ||
            tower.StartingBase == null)
        {
            Debug.LogWarning("AttackController: Missing prefab, pool manager, or tower starting base.");
            return false;
        }

        Vector3 spawnPosition = projectileSpawnPoint != null
            ? projectileSpawnPoint.position
            : transform.position;

        activeProjectile = ObjectPoolManager.Instance.GetObject(
            projectilePrefab,
            spawnPosition,
            Quaternion.identity
        );

        if (activeProjectile == null)
        {
            Debug.LogError("AttackController: ObjectPoolManager failed to spawn projectile!");
            return false;
        }

        BossProjectile projectile = activeProjectile.GetComponent<BossProjectile>();

        if (projectile == null)
        {
            Debug.LogError("AttackController: Projectile prefab has no BossProjectile component!");
            ReturnActiveProjectile();
            return false;
        }

        SoundFXManager.Instance?.PlaySound("Boss1Attack", 0.5f, 0.2f, 20);
        projectile.Initialize(
            tower.StartingBase.transform,
            projectileSpeed,
            bossController,
            this
        );

        if (attackAnimation != null)
            StopCoroutine(attackAnimation);

        attackAnimation = StartCoroutine(PlayAttackAnimation());

        return true;
    }

    private IEnumerator PlayAttackAnimation()
    {
        Vector3 squashedScale = new Vector3(
            originalScale.x * squashAmount,
            originalScale.y * stretchAmount,
            originalScale.z
        );

        float timer = 0f;

        while (timer < animationDuration)
        {
            timer += Time.deltaTime;

            transform.localScale = Vector3.Lerp(
                originalScale,
                squashedScale,
                timer / animationDuration
            );

            yield return null;
        }

        timer = 0f;

        while (timer < recoveryDuration)
        {
            timer += Time.deltaTime;

            transform.localScale = Vector3.Lerp(
                squashedScale,
                originalScale,
                timer / recoveryDuration
            );

            yield return null;
        }

        transform.localScale = originalScale;
        attackAnimation = null;
    }

    public void OnProjectileFinished(BossProjectile projectile)
    {
        if (projectile == null || activeProjectile != projectile.gameObject)
            return;

        activeProjectile = null;
    }

    private void ReturnActiveProjectile()
    {
        if (activeProjectile == null)
            return;

        GameObject projectile = activeProjectile;
        activeProjectile = null;

        PooledObject pooledObject = projectile.GetComponent<PooledObject>();

        if (pooledObject != null)
            pooledObject.ReturnToPool();
        else if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(projectile);
        else
            projectile.SetActive(false);
    }
}
