
using System;
using UnityEngine;

public class SakeroCombatUpgrade : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SakeroWand sakeroCombat;

    [Header("Upgrade Increases")]
    [SerializeField] private float damagePerUpgrade = 1f;
    [SerializeField] private float attacksPerSecondPerUpgrade = 0.1f;

    [Header("Upgrade Costs")]
    [SerializeField] private int baseBlockCost = 100;
    [SerializeField] private int baseExpCost = 20;
    [SerializeField] private float blockCostMultiplier = 1.5f;
    [SerializeField] private float expCostMultiplier = 1.5f;
    
    public float DamagePerUpgrade => damagePerUpgrade;
    public float AttacksPerSecondPerUpgrade => attacksPerSecondPerUpgrade;
    public int UpgradeLevel { get; private set; }

    public static event Action OnUpgradesChanged;

    public int GetBlockCost()
    {
        return Mathf.RoundToInt(
            baseBlockCost * Mathf.Pow(blockCostMultiplier, UpgradeLevel)
        );
    }

    public int GetExpCost()
    {
        return Mathf.RoundToInt(
            baseExpCost * Mathf.Pow(expCostMultiplier, UpgradeLevel)
        );
    }

    public bool CanUpgrade()
    {
        PlayerEconomy economy = PlayerEconomy.Instance;

        return sakeroCombat != null &&
               economy != null &&
               economy.Mana >= GetBlockCost() &&
               economy.Exp >= GetExpCost();
    }

    public bool TryUpgrade()
    {
        PlayerEconomy economy = PlayerEconomy.Instance;

        if (economy == null || sakeroCombat == null || !CanUpgrade())
            return false;

        int blockCost = GetBlockCost();
        int expCost = GetExpCost();

        if (!economy.SpendMana(blockCost))
            return false;

        if (!economy.SpendExp(expCost))
        {
            economy.AddMana(blockCost);
            return false;
        }

        sakeroCombat.ApplyUpgrade(
            damagePerUpgrade,
            attacksPerSecondPerUpgrade
        );

        SoundFXManager.Instance.PlaySound("UpgradeStat", 0.5f, 0.2f);
        TextPopup.Instance?.ShowPopup("+1 Level to Sakero Wand!");
        UpgradeLevel++;

        OnUpgradesChanged?.Invoke();

        return true;
    }

    public void RestoreUpgradeLevel(int level)
    {
        UpgradeLevel = Mathf.Max(0, level);

        if (sakeroCombat != null)
            ApplyRestoredUpgrades();

        OnUpgradesChanged?.Invoke();
    }

    public void SetSakeroWand(SakeroWand wand)
    {
        sakeroCombat = wand;

        if (SaveSystem.LoadedData != null)
        {
            RestoreUpgradeLevel(
                SaveSystem.LoadedData.sakeroCombatUpgradeLevel
            );
        }
    }

    private void ApplyRestoredUpgrades()
    {
        for (int i = 0; i < UpgradeLevel; i++)
        {
            sakeroCombat.ApplyUpgrade(
                damagePerUpgrade,
                attacksPerSecondPerUpgrade
            );
        }
    }
}
