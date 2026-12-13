using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerEconomyUI : MonoBehaviour
{
    [Header("Resource Text")]
    [SerializeField] private TMP_Text manaText;
    [SerializeField] private TMP_Text expText;
    [SerializeField] private TMP_Text uPointsText;

    
    [Header("Level UI")]
    [SerializeField] private Slider expSlider;
    [SerializeField] private TMP_Text levelText;

    private PlayerEconomy economy;

    private int lastMana = int.MinValue;
    private int lastExp = int.MinValue;
    private int lastExpToNextLevel = int.MinValue;
    private int lastCurrentLevelExp = int.MinValue;
    private int lastLevel = int.MinValue;
    private int lastUpgradePoints = int.MinValue;

    private void Start()
    {
        economy = PlayerEconomy.Instance;

        if (economy == null)
        {
            Debug.LogError("PlayerEconomy instance not found!");
            return;
        }
        
        economy.OnResourcesChanged += UpdateUI;
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (economy != null)
            economy.OnResourcesChanged -= UpdateUI;
    }

    private void UpdateUI()
    {
        if (economy == null) return;

        if (manaText != null && economy.Mana != lastMana)
        {
            lastMana = economy.Mana;
            manaText.SetText("{0}", lastMana);
        }

        if (expText != null && economy.Exp != lastExp)
        {
            lastExp = economy.Exp;
            expText.SetText("{0}", lastExp);
        }

        if (expSlider != null)
        {
            if (economy.ExpToNextLevel != lastExpToNextLevel)
            {
                lastExpToNextLevel = economy.ExpToNextLevel;
                expSlider.maxValue = lastExpToNextLevel;
            }

            if (economy.CurrentLevelExp != lastCurrentLevelExp)
            {
                lastCurrentLevelExp = economy.CurrentLevelExp;
                expSlider.value = lastCurrentLevelExp;
            }
        }

        if (levelText != null && economy.EffectiveLevel != lastLevel)
        {
            lastLevel = economy.EffectiveLevel;
            levelText.SetText("LVL {0}", lastLevel);
        }

        if (uPointsText != null && economy.UpgradePoints != lastUpgradePoints)
        {
            lastUpgradePoints = economy.UpgradePoints;
            uPointsText.SetText("{0}", lastUpgradePoints);
        }
    }
}