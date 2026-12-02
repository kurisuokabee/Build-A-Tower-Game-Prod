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

        if (manaText != null)
            manaText.text = $"{economy.Mana}";

    
        if (expText != null)
            expText.text = $"{economy.Exp}";

        if (expSlider != null)
        {
            expSlider.maxValue = economy.ExpToNextLevel;
            expSlider.value = economy.CurrentLevelExp;
        }

        if (levelText != null)
            levelText.text = $"LVL {economy.Level}";

        if (uPointsText != null)
            uPointsText.text = $"{economy.UpgradePoints}";
    }
}