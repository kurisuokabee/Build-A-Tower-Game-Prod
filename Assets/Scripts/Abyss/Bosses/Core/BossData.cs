using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "New Boss Data", menuName = "Abyss/Boss Data")]
public class BossData : ScriptableObject
{
    [Header("Boss Identity")]
    public string bossName = "Abyss Boss";
    public GameObject bossPrefab;
    public Sprite bossSprite;

    [Header("Event Settings")]
    public float eventTimerLength = 60f;

    [Header("Boss Music")]
    public AudioClip bossMusic;

    [Header("Boss Spawn SFX")]
    public string spawnSFX;

    [Header("Combat Stats")]
    [SerializeField] private float maxHealth = 300f;

    [Header("Rewards")]
    [FormerlySerializedAs("blocksReward")]
    [Min(0)] public int manaReward = 100;
    [Min(0)] public int expReward = 100;
    [Min(0)] public int upgradePointsReward = 1;

    public float MaxHealth => maxHealth;

    [Header("Boss Dialogue")]
    [TextArea(2, 5)]
    public string[] dialogueLines;

    [Header("Boss Timeout Popup")]
    public string timeoutMessage;
}