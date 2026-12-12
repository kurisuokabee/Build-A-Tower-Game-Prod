
using UnityEngine;

public class AttackableReward : MonoBehaviour
{
    [Header("Rewards")]
    [SerializeField, Min(0)] private int blocksReward = 5;
    [SerializeField, Min(0)] private int expReward = 10;
    [SerializeField, Min(0)] private int guaranteedUpgradePoints;
    [SerializeField, Range(0f, 1f)] private float upgradePointChance;

    [Header("Level Bonus")]
    [SerializeField, Min(0)] private int blocksPerLevel = 5;
    [SerializeField, Min(0)] private int expPerLevel = 5;

    private PlayerEconomy playerEconomy;
    private TowerUtilities towerUtilities;
    private bool hasRewarded;

    private bool useDebrisReward;
    private DebrisData.DebrisType debrisType;
    private int debrisRewardAmount;

    private float nextRewardMultiplier = 1f;
    private float permanentRewardMultiplier = 1f;

    public void SetPermanentRewardMultiplier(float multiplier)
    {
        permanentRewardMultiplier = Mathf.Max(1f, multiplier);
    }

    private void Awake()
    {
        playerEconomy = PlayerEconomy.Instance;
        towerUtilities = TowerUtilities.Instance;
    }

    private void OnEnable()
    {
        hasRewarded = false;
        nextRewardMultiplier = 1f;
        permanentRewardMultiplier = 1f;
    }

    public void Initialize(int exp, int blocks, int upgradePoints)
    {
        useDebrisReward = false;
        permanentRewardMultiplier = 1f;
        expReward = Mathf.Max(0, exp);
        blocksReward = Mathf.Max(0, blocks);
        guaranteedUpgradePoints = Mathf.Max(0, upgradePoints);
        upgradePointChance = 0f;
    }

    public void Initialize(DebrisData.DebrisType type, int amount)
    {
        useDebrisReward = true;
        permanentRewardMultiplier = 1f;
        debrisType = type;
        debrisRewardAmount = Mathf.Max(0, amount);
    }

    public void SetNextRewardMultiplier(float multiplier)
    {
        if (hasRewarded)
            return;

        nextRewardMultiplier = Mathf.Max(1f, multiplier);
    }

    public void GiveReward()
    {
        if (hasRewarded)
            return;

        hasRewarded = true;

        if (playerEconomy == null)
            playerEconomy = PlayerEconomy.Instance;

        if (towerUtilities == null)
            towerUtilities = TowerUtilities.Instance;

        if (playerEconomy == null)
        {
            Debug.LogWarning("PlayerEconomy is missing!");
            return;
        }

        if (useDebrisReward)
        {
            GiveDebrisReward();
            return;
        }

        GiveNormalReward();
        nextRewardMultiplier = 1f;
    }

    
    private void GiveDebrisReward()
    {
        int playerLevel = playerEconomy.Level;

        bool zealActive =
            towerUtilities != null &&
            towerUtilities.IsZealActive;

        int amount;
        string message = "";

        switch (debrisType)
        {
            case DebrisData.DebrisType.Blocks:
                amount = debrisRewardAmount +
                    (blocksPerLevel * playerLevel);

                amount = Mathf.RoundToInt(amount * nextRewardMultiplier);

                if (zealActive)
                    amount *= 2;

                playerEconomy.AddMana(amount);

                AppendRewardLine(ref message, amount, "Mana");
                break;

            case DebrisData.DebrisType.Experience:
                amount = debrisRewardAmount +
                    (expPerLevel * playerLevel);

                amount = Mathf.RoundToInt(amount * nextRewardMultiplier);

                if (zealActive)
                    amount *= 2;

                playerEconomy.AddExp(amount);

                AppendRewardLine(ref message, amount, "EXP");
                break;

            case DebrisData.DebrisType.UpgradePoint:
                amount = Mathf.RoundToInt(
                    debrisRewardAmount * nextRewardMultiplier
                );

                playerEconomy.AddUpgradePoints(amount);

                AppendRewardLine(ref message, amount, "Gems");
                break;
        }

        ShowRewardPopup(message);

        nextRewardMultiplier = 1f;
    }


    private void GiveNormalReward()
    {
        int playerLevel = playerEconomy.Level;

        int finalBlocks = blocksReward + (blocksPerLevel * playerLevel);
        int finalExp = expReward + (expPerLevel * playerLevel);

        finalBlocks = Mathf.RoundToInt(finalBlocks * nextRewardMultiplier);
        finalExp = Mathf.RoundToInt(finalExp * nextRewardMultiplier);

        float finalUpgradePointChance = Mathf.Clamp01(
            upgradePointChance * nextRewardMultiplier
        );

        if (towerUtilities != null && towerUtilities.IsZealActive)
        {
            finalBlocks *= 2;
            finalExp *= 2;
        }

        string message = "";

        playerEconomy.AddMana(finalBlocks);
        playerEconomy.AddExp(finalExp);

        AppendRewardLine(ref message, finalBlocks, "Mana");
        AppendRewardLine(ref message, finalExp, "EXP");

        if (guaranteedUpgradePoints > 0)
        {
            playerEconomy.AddUpgradePoints(guaranteedUpgradePoints);

            AppendRewardLine(
                ref message,
                guaranteedUpgradePoints,
                "Gems"
            );
        }

        if (finalUpgradePointChance > 0f &&
            Random.value < finalUpgradePointChance)
        {
            playerEconomy.AddUpgradePoints(1);

            AppendRewardLine(ref message, 1, "Gems");

            Debug.Log("Upgrade Point dropped!");
        }

        ShowRewardPopup(message);
    }

    private void AppendRewardLine(
        ref string message,
        int amount,
        string rewardName)
    {
        if (amount <= 0)
            return;

        if (!string.IsNullOrEmpty(message))
            message += "\n";

        message += $"+{amount} {rewardName}";
    }

    private void ShowRewardPopup(string message)
    {
        if (string.IsNullOrEmpty(message) ||
            RewardPopupManager.Instance == null)
            return;

        RewardPopupManager.Instance.ShowReward(
            transform.position,
            message
        );
    }
}
