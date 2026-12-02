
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
