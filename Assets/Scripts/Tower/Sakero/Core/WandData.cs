using System;
using UnityEngine;

public enum WandID
{
    Ice,
    Electric,
    StoneCannon,
    Vortex,
    Blizzard,
    Thundercloud,
    Meteor,
    Blackhole
}

[CreateAssetMenu(
    fileName = "NewWandData",
    menuName = "Sakero/Wand Data"
)]
public class WandData : ScriptableObject
{
    [Serializable]
    public class UpgradeInfo
    {
        public string upgradeName;

        [TextArea]
        public string description;

        [Min(0)]
        public int upgradePointCost = 1;

        [Header("Visuals (Optional)")]
        public Sprite upgradedSprite;
    }

    [Header("Wand Identity")]
    [SerializeField] private WandID wandId;

    [Header("Base Stats")]
    [SerializeField, Min(0f)] private float baseDamage = 1f;
    [SerializeField, Min(0.01f)] private float attacksPerSecond = 2f;
    [SerializeField, Min(0f)] private float serenityRange = 5f;

    [Header("Attack Behaviour")]
    [SerializeField] private GameObject attackBehaviourPrefab;

    [Header("Upgrades")]
    [SerializeField] private UpgradeInfo leftUpgrade;
    [SerializeField] private UpgradeInfo rightUpgrade;

    [Header("Visuals (Optional)")]
    [SerializeField] private Sprite upgradedSprite;

    [Header("Combat Upgrade Increases")]
    [SerializeField] private float damagePerUpgrade = 1f;
    [SerializeField] private float attacksPerSecondPerUpgrade = 0.1f;

    [Header("Platform Tooltip")]
    [TextArea(2, 5)]
    [SerializeField] private string platformTooltipMessage;

    public WandID WandId => wandId;

    public GameObject AttackBehaviourPrefab => attackBehaviourPrefab;

    public string PlatformTooltipMessage => platformTooltipMessage;

    public float BaseDamage => baseDamage;
    public float AttacksPerSecond => attacksPerSecond;
    public float SerenityRange => serenityRange;

    public UpgradeInfo LeftUpgrade => leftUpgrade;
    public UpgradeInfo RightUpgrade => rightUpgrade;
    public Sprite UpgradedSprite => upgradedSprite;

    public float DamagePerUpgrade => damagePerUpgrade;
    public float AttacksPerSecondPerUpgrade => attacksPerSecondPerUpgrade;
}