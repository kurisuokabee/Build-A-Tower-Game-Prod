using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int version = SaveSystem.CurrentVersion;
    public string savedAtUtc;

    public EconomySaveData economy = new EconomySaveData();
    public List<TowerSectionSaveData> towerSections = new();
    public List<SectionUpgradeSaveData> sectionUpgrades = new();

    public int sakeroCombatUpgradeLevel;
    public SakeroWandUpgradeTree.UpgradeChoice sakeroWandUpgrade;
    public int selectedSakeroIndex = -1;
    public List<SakeroEmotionID> selectedEmotions = new();
    public List<TowerUpgradeID> selectedTowerSections = new();

    public int currentAbyssLevel = 1;
    public int successfulBuilds;
    public UtilityCooldownSaveData utilityCooldowns = new UtilityCooldownSaveData();

    public List<HordeEnemySaveData> hordeEnemies =
        new List<HordeEnemySaveData>();
}

[Serializable]
public class EconomySaveData
{
    public int level = 1;
    public int mana;
    public int exp;
    public int currentLevelExp;
    public int upgradePoints;
}

[Serializable]
public class TowerSectionSaveData
{
    public TowerUpgradeID sectionId;
    public int level;
    public bool isCreatedByCopy;
    public int mergeGroupId;

    public TowerSectionUpgradeTree.UpgradeChoice selectedBranch;
    public TowerSectionUpgradeTree.UpgradeChoice selectedSpecialization;
}

[Serializable]
public class SectionUpgradeSaveData
{
    public TowerUpgradeID sectionId;
    public int level;
}

[Serializable]
public class EmotionCooldownEntry
{
    public SakeroEmotionID emotionId;
    public float remaining;
}

[Serializable]
public class UtilityCooldownSaveData
{
    public float rageRemaining;
    public float zealRemaining;
    public float serenityRemaining;
    public List<EmotionCooldownEntry> emotionCooldowns = new();
}

[System.Serializable]
public class HordeEnemySaveData
{
    public string enemyDataName;
    public Vector3 position;
    public Quaternion rotation;
    public float maxHealth;
    public float currentHealth;
}