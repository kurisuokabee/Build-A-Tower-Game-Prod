
using UnityEngine;
using TMPro;

public class SakeroStatsUI : MonoBehaviour
{
    [Header("Stats Text")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private TMP_Text attackSpeedText;

    private SakeroWand sakeroWand;
    private SakeroCombatUpgrade combatUpgrade;

    private float updateTimer;
    [SerializeField] private float updateInterval = 0.25f;

    private int lastLevel = int.MinValue;
    private float lastDamage = float.NaN;
    private float lastAttackSpeed = float.NaN;

    private void OnEnable()
    {
        SakeroCombatUpgrade.OnUpgradesChanged += UpdateStats;
        FindSakeroReferences();
        UpdateStats();
    }

    private void OnDisable()
    {
        SakeroCombatUpgrade.OnUpgradesChanged -= UpdateStats;
    }

    private void Update()
    {
        updateTimer += Time.deltaTime;

        if (updateTimer < updateInterval)
            return;

        updateTimer = 0f;

        if (sakeroWand == null || combatUpgrade == null)
            FindSakeroReferences();

        UpdateStats();
    }

    private void FindSakeroReferences()
    {
        sakeroWand = FindAnyObjectByType<SakeroWand>();
        combatUpgrade = FindAnyObjectByType<SakeroCombatUpgrade>();
    }

    private void UpdateStats()
    {
        if (sakeroWand == null || combatUpgrade == null)
            return;

        if (levelText != null && combatUpgrade.UpgradeLevel != lastLevel)
        {
            lastLevel = combatUpgrade.UpgradeLevel;
            levelText.SetText("LVL: {0}", lastLevel);
        }

        if (damageText != null &&
            !Mathf.Approximately(sakeroWand.CurrentDamage, lastDamage))
        {
            lastDamage = sakeroWand.CurrentDamage;
            damageText.text = $"DMG: {lastDamage:0.##}";
        }

        if (attackSpeedText != null &&
            !Mathf.Approximately(sakeroWand.CurrentAttacksPerSecond, lastAttackSpeed))
        {
            lastAttackSpeed = sakeroWand.CurrentAttacksPerSecond;
            attackSpeedText.text = $"ATK SPD: {lastAttackSpeed:0.##}";
        }
    }
}
