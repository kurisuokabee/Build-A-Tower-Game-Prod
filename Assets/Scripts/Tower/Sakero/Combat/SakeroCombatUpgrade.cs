
using System;
using UnityEngine;

public class SakeroCombatUpgrade : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SakeroWand sakeroCombat;

    [Header("Upgrade Costs")]
    [SerializeField] private int baseBlockCost = 100;
    [SerializeField] private int baseExpCost = 20;
    [SerializeField] private float blockCostMultiplier = 1.5f;
    [SerializeField] private float expCostMultiplier = 1.5f;

    [Header("Milestone Upgrade")]
    [SerializeField, Range(0f, 1f)]
    private float fifthLevelMultiplier = 0.1f;

    public float DamagePerUpgrade =>
        sakeroCombat != null && sakeroCombat.Data != null
            ? sakeroCombat.Data.DamagePerUpgrade
            : 1f;

    public float AttacksPerSecondPerUpgrade =>
        sakeroCombat != null && sakeroCombat.Data != null
            ? sakeroCombat.Data.AttacksPerSecondPerUpgrade
            : 0.1f;

    public float FifthLevelMultiplier => fifthLevelMultiplier;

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
               sakeroCombat.Data != null &&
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

        int nextLevel = UpgradeLevel + 1;

        if (nextLevel % 5 == 0)
        {
            // Multiply current total stats on every 5th level.
            sakeroCombat.ApplyPercentageUpgrade(
                1f + fifthLevelMultiplier
            );
        }
        else
        {
            // Normal flat upgrade.
            sakeroCombat.ApplyUpgrade(
                DamagePerUpgrade,
                AttacksPerSecondPerUpgrade
            );
        }

        if (SoundFXManager.Instance != null)
        {
            SoundFXManager.Instance.PlaySound(
                "UpgradeStat", 0.5f, 0.2f, 60
            );
        }

        UpgradeLevel = nextLevel;

        TextPopup.Instance?.ShowPopup(
            UpgradeLevel % 5 == 0
                ? "+1 Level to Sakero Wand! (Bonus Upgrade!)"
                : "+1 Level to Sakero Wand!"
        );

        OnUpgradesChanged?.Invoke();

        return true;
    }

    public void RestoreUpgradeLevel(int level)
    {
        UpgradeLevel = Mathf.Max(0, level);

        if (sakeroCombat != null && sakeroCombat.Data != null)
        {
            sakeroCombat.InitializeWandData(sakeroCombat.Data);
            ApplyRestoredUpgrades();
        }

        OnUpgradesChanged?.Invoke();
    }

    public void SetSakeroWand(SakeroWand wand)
    {
        sakeroCombat = wand;

        int savedLevel = SaveSystem.LoadedData != null
            ? SaveSystem.LoadedData.sakeroCombatUpgradeLevel
            : 0;

        RestoreUpgradeLevel(savedLevel);
    }

    private void ApplyRestoredUpgrades()
    {
        for (int i = 1; i <= UpgradeLevel; i++)
        {
            if (i % 5 == 0)
            {
                sakeroCombat.ApplyPercentageUpgrade(
                    1f + fifthLevelMultiplier
                );
            }
            else
            {
                sakeroCombat.ApplyUpgrade(
                    DamagePerUpgrade,
                    AttacksPerSecondPerUpgrade
                );
            }
        }
    }
}
