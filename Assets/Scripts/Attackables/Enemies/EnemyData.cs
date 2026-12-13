
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "New Enemy", menuName = "Enemies/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Enemy")]
    public GameObject prefab;
    public Sprite sprite;

    public EnemyAttack.AttackType attackType;

    [Header("Spawn Weight")]
    [Min(0f)] public float spawnWeight = 50f;

    [Header("Stats")]
    [Min(1f)] public float maxHealth = 100f;

    [Header("Attack Range")]
    [Min(0.1f)] public float minAttackRange = 1.2f;
    [Min(0.1f)] public float maxAttackRange = 1.6f;

    [Header("Rewards")]
    [FormerlySerializedAs("blocksReward")]
    [Min(0)] public int manaReward = 5;
    [Min(0)] public int expReward = 10;
    [Min(0)] public int upgradePointsReward = 0;

    public float GetRandomAttackRange()
    {
        float min = Mathf.Min(minAttackRange, maxAttackRange);
        float max = Mathf.Max(minAttackRange, maxAttackRange);
        return Random.Range(min, max);
    }
}
