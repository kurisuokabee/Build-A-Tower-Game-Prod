
using UnityEngine;

public class EnemySetup : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyAttack enemyAttack;
    [SerializeField] private EnemyMovement enemyMovement;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private AttackableReward attackableReward;
    [SerializeField] private AttackableHealth attackableHealth;

    public EnemyData EnemyData { get; private set; }
    public bool IsHordeEnemy { get; private set; }
    public TowerSection TargetSection { get; private set; }
    public bool IsRevived { get; private set; }
    public float BaseDamageMultiplier { get; private set; } = 1f;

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

        if (attackableHealth == null)
            attackableHealth = GetComponent<AttackableHealth>();
    }

    public void Initialize(
        EnemyData data,
        TowerSection target,
        bool isHordeEnemy = false,
        float healthMultiplier = 1f,
        float damageMultiplier = 1f)
    {
        if (data == null)
            return;

        IsRevived = false;
        BaseDamageMultiplier = Mathf.Max(0.01f, damageMultiplier);

        if (enemyAttack != null)
        {
            enemyAttack.SetBaseDamageMultiplier(BaseDamageMultiplier);
            enemyAttack.SetDamageMultiplier(1f);
        }

        if (attackableReward != null)
            attackableReward.SetPermanentRewardMultiplier(1f);
            
        TargetSection = target;
        
        // Remove any previous registration.
        EnemySpawner.Instance?.UnregisterEnemy(this);

        EnemyData = data;
        IsHordeEnemy = isHordeEnemy;

        if (attackableHealth != null)
        {
            float scaledHealth = data.maxHealth * Mathf.Max(0.01f, healthMultiplier);
            attackableHealth.InitializeHealth(scaledHealth);
        }

        float attackRange = data.GetRandomAttackRange();

        if (enemyAttack != null)
            enemyAttack.Initialize(data.attackType, target, attackRange);

        if (enemyMovement != null)
        {
            enemyMovement.Initialize(target, attackRange);

            if (data.attackType == EnemyAttack.AttackType.Darting ||
                data.attackType == EnemyAttack.AttackType.Drill)
            {
                enemyMovement.enabled = false;
            }
        }

        if (spriteRenderer != null)
            spriteRenderer.sprite = data.sprite;

        if (attackableReward != null)
        {
            attackableReward.Initialize(
                data.expReward,
                data.manaReward,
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
