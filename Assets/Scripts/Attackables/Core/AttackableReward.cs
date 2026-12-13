
using UnityEngine;
using UnityEngine.Serialization;

public class AttackableReward : MonoBehaviour
{
    [Header("Rewards")]
    [FormerlySerializedAs("blocksReward")]
    [SerializeField, Min(0)] private int manaReward = 5;
    [SerializeField, Min(0)] private int expReward = 10;
    [SerializeField, Min(0)] private int guaranteedUpgradePoints;
    [SerializeField, Range(0f, 1f)] private float upgradePointChance;

    [Header("Level Bonus")]
    [FormerlySerializedAs("blocksPerLevel")]
    [SerializeField, Min(0)] private int manaPerLevel = 5;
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

    public void PrepareForRevive(float revivedMultiplier)
    {
        hasRewarded = false;
        nextRewardMultiplier = 1f;
        permanentRewardMultiplier = Mathf.Max(1f, revivedMultiplier);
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

    public void Initialize(int exp, int mana, int upgradePoints)
    {
        useDebrisReward = false;
        permanentRewardMultiplier = 1f;
        expReward = Mathf.Max(0, exp);
        manaReward = Mathf.Max(0, mana);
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
        int playerLevel = playerEconomy.EffectiveLevel;

        bool zealActive =
            towerUtilities != null &&
            towerUtilities.IsZealActive;

        int amount;
        string message = "";
        float totalMultiplier = nextRewardMultiplier * permanentRewardMultiplier;

        switch (debrisType)
        {
            case DebrisData.DebrisType.Mana:
                amount = debrisRewardAmount +
                    (manaPerLevel * playerLevel);

                amount = Mathf.RoundToInt(amount * totalMultiplier);

                if (zealActive)
                    amount *= 2;

                playerEconomy.AddMana(amount);

                AppendRewardLine(ref message, amount, "Mana");
                break;

            case DebrisData.DebrisType.Experience:
                amount = debrisRewardAmount +
                    (expPerLevel * playerLevel);

                amount = Mathf.RoundToInt(amount * totalMultiplier);

                if (zealActive)
                    amount *= 2;

                playerEconomy.AddExp(amount);

                AppendRewardLine(ref message, amount, "EXP");
                break;

            case DebrisData.DebrisType.UpgradePoint:
                amount = Mathf.RoundToInt(
                    debrisRewardAmount * totalMultiplier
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
        int playerLevel = playerEconomy.EffectiveLevel;

        int finalMana = manaReward + (manaPerLevel * playerLevel);
        int finalExp = expReward + (expPerLevel * playerLevel);

        float totalMultiplier = nextRewardMultiplier * permanentRewardMultiplier;
        finalMana = Mathf.RoundToInt(finalMana * totalMultiplier);
        finalExp = Mathf.RoundToInt(finalExp * totalMultiplier);

        float finalUpgradePointChance = Mathf.Clamp01(
            upgradePointChance * totalMultiplier
        );

        if (towerUtilities != null && towerUtilities.IsZealActive)
        {
            finalMana *= 2;
            finalExp *= 2;
        }

        string message = "";

        playerEconomy.AddMana(finalMana);
        playerEconomy.AddExp(finalExp);

        AppendRewardLine(ref message, finalMana, "Mana");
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

            Debug.Log("Gem dropped!");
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
