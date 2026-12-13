using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Tower Section", menuName = "Tower/Tower Section Data")]
public class TowerSectionData : ScriptableObject
{
    [Header("Section Info")]
    public string sectionName;
    [TextArea(2, 4)]
    public string sectionDescription;
    public Sprite icon;
    public int cost = 100;
    [Min(0)] public int buildCostIncreasePerSection = 25;
    public TowerUpgradeID towerUpgradeID;

    [Header("Sprites")]
    public Sprite normalSprite;
    public Sprite upgradedSprite;
    public Sprite fullyUpgradedSprite;
    public Sprite upgradeIndicatorSprite;

    [Header("Attack Settings")]
    public float attackRange = 5f;
    public float attacksPerSecond = 1f;
    public float damage = 10f;

    [Header("Upgrade Increases Per Level")]
    public float damageIncreasePerLevel = 2f;
    public float attackSpeedIncreasePerLevel = 0.1f;
    [Range(0f, 1f)] public float fifthLevelMultiplier = 0.1f;

    [Header("Tower Upgrades")]
    public List<TowerSectionUpgradeTree.UpgradeInfo> upgrades = new();

    [Header("Attack Behaviour")]
    public TowerAttackBehaviour attackBehaviourPrefab;

    public bool IsUnlocked =>
        TowerSectionUnlockManager.IsUnlocked(towerUpgradeID);
}

public enum TowerUpgradeID
{
    Arrow,
    Spear,
    Cannon,
    Flail,
    Trident,
    Knight,
    Whirlwind,
    Copy
}