
using UnityEngine;

public class EnemySetup : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyAttack enemyAttack;
    [SerializeField] private EnemyMovement enemyMovement;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private AttackableReward attackableReward;

    public EnemyData EnemyData { get; private set; }
    public bool IsHordeEnemy { get; private set; }
    public TowerSection TargetSection { get; private set; }
    public bool IsRevived { get; private set; }

    public bool TryRevive(
        float healthMultiplier,
        float damageMultiplier,
        float rewardMultiplier)
    {
        if (IsRevived)
            return false;

        AttackableHealth health = GetComponent<AttackableHealth>();

        if (health == null)
            return false;

        IsRevived = true;

        health.ReviveWithMultiplier(healthMultiplier);

        if (enemyAttack != null)
            enemyAttack.SetDamageMultiplier(damageMultiplier);

        if (attackableReward != null)
            attackableReward.SetPermanentRewardMultiplier(rewardMultiplier);

        return true;
    }
    private void Awake()
    {
        if (enemyAttack == null)
            enemyAttack = GetComponent<EnemyAttack>();

        if (enemyMovement == null)
            enemyMovement = GetComponent<EnemyMovement>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (attackableReward == null)
            attackableReward = GetComponent<AttackableReward>();
    }

    public void Initialize(
        EnemyData data,
        TowerSection target,
        bool isHordeEnemy = false)
    {
        if (data == null)
            return;

        IsRevived = false;

        if (enemyAttack != null)
            enemyAttack.SetDamageMultiplier(1f);

        if (attackableReward != null)
            attackableReward.SetPermanentRewardMultiplier(1f);
            
        TargetSection = target;
        
        // Remove any previous registration.
        EnemySpawner.Instance?.UnregisterEnemy(this);

        EnemyData = data;
        IsHordeEnemy = isHordeEnemy;

        float attackRange = data.attackType == EnemyAttack.AttackType.Melee
            ? Random.Range(1.2f, 1.6f)
            : Random.Range(4.5f, 7f);

        if (enemyAttack != null)
            enemyAttack.Initialize(data.attackType, target);

        if (enemyMovement != null)
            enemyMovement.Initialize(target, attackRange);

        if (spriteRenderer != null)
            spriteRenderer.sprite = data.sprite;

        if (attackableReward != null)
        {
            attackableReward.Initialize(
                data.expReward,
                data.blocksReward,
                data.upgradePointsReward
            );
        }

        if (IsHordeEnemy)
            EnemySpawner.Instance?.RegisterEnemy(this);
    }

    private void OnDisable()
    {
        EnemySpawner.Instance?.UnregisterEnemy(this);
    }
}
