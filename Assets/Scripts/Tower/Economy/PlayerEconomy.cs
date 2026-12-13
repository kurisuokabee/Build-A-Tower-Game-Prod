using UnityEngine;
using System;

public class PlayerEconomy : MonoBehaviour
{
    public static PlayerEconomy Instance { get; private set; }

    [Header("Starting Resources")]
    [SerializeField] private int startingMana = 0;
    [SerializeField] private int startingExp = 0;
    [SerializeField] private int startingUpgradePoints = 0;

    [Header("Leveling")]
    [SerializeField] private int baseExpRequired = 100;
    [SerializeField] private float expGrowth = 1.25f;

    public int Mana { get; private set; }
    public int Exp { get; private set; }
    public int Level { get; private set; } = 1;

    public int AttunementBonusLevel =>
        AttunementManager.Instance != null
            ? AttunementManager.Instance.AttunementLevel
            : 0;

    public int AbyssBonusLevel =>
        AbyssManager.Instance != null
            ? Mathf.Max(0, AbyssManager.Instance.GetCurrentAbyssLevel() - 1)
            : 0;

    public int EffectiveLevel => Level + AttunementBonusLevel + AbyssBonusLevel;

    public int CurrentLevelExp { get; private set; }
    public int ExpToNextLevel { get; private set; }

    public int UpgradePoints { get; private set; }

    public event Action OnResourcesChanged;
    public static event Action OnResourceGained;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        Mana = startingMana;
        Exp = startingExp;
        UpgradePoints = startingUpgradePoints;

        UpdateExpRequirement();

        if (SaveSystem.LoadedData != null)
        {
            ApplySaveData(SaveSystem.LoadedData.economy);
        }
#if UNITY_EDITOR
        else if (EditorGameState.HasTestingBonusResources)
        {
            Mana = EditorGameState.TestingMana;
            Exp = EditorGameState.TestingExp;
            UpgradePoints = EditorGameState.TestingGems;
            CurrentLevelExp = 0;
        }
#endif
    }

    private void Start()
    {
        if (AbyssManager.Instance != null)
            AbyssManager.Instance.OnAbyssLevelChanged += HandleAbyssLevelChanged;
    }

    private void OnDestroy()
    {
        if (AbyssManager.Instance != null)
            AbyssManager.Instance.OnAbyssLevelChanged -= HandleAbyssLevelChanged;
    }

    private void HandleAbyssLevelChanged(int newAbyssLevel)
    {
        OnResourcesChanged?.Invoke();
    }

    public EconomySaveData CreateSaveData()
    {
        return new EconomySaveData
        {
            level = Level,
            mana = Mana,
            exp = Exp,
            currentLevelExp = CurrentLevelExp,
            upgradePoints = UpgradePoints
        };
    }

    public void ApplySaveData(EconomySaveData data)
    {
        if (data == null)
            return;

        Level = Mathf.Max(1, data.level);
        UpdateExpRequirement();

        Exp = Mathf.Max(0, data.exp);
        CurrentLevelExp = Mathf.Clamp(data.currentLevelExp, 0, ExpToNextLevel - 1);
        UpgradePoints = Mathf.Max(0, data.upgradePoints);
        Mana = Mathf.Max(0, data.mana);

        OnResourcesChanged?.Invoke();
    }

    public void AddMana(int amount)
    {
        if (amount <= 0) return;

        Mana += amount;
        WandUnlockManager.RecordManaCollected(amount);
        OnResourcesChanged?.Invoke();
        OnResourceGained?.Invoke();
    }

    public void AddExp(int amount)
    {
        if (amount <= 0) return;

        Exp += amount;
        CurrentLevelExp += amount;
        WandUnlockManager.RecordExpCollected(amount);

        while (CurrentLevelExp >= ExpToNextLevel)
        {
            CurrentLevelExp -= ExpToNextLevel;
            Level++;

            UpdateExpRequirement();

            ParticleEffectPlayer.Instance?.PlayEffect(5f, Color.limeGreen);
            SoundFXManager.Instance?.PlaySound("LevelUp", 0.5f, 0, 40);
            TextPopup.Instance?.ShowPopup("Sakero Leveled Up!");
            Debug.Log($"Level Up! Level {Level}");
        }

        OnResourcesChanged?.Invoke();
        OnResourceGained?.Invoke();
    }

    private void UpdateExpRequirement()
    {
        double rawRequired = baseExpRequired * Math.Pow(expGrowth, Level - 1);

        if (double.IsNaN(rawRequired) || double.IsInfinity(rawRequired) || rawRequired >= int.MaxValue)
            ExpToNextLevel = int.MaxValue;
        else
            ExpToNextLevel = Mathf.Max(1, (int)Math.Round(rawRequired));
    }

    public bool SpendMana(int amount)
    {
        if (amount < 0 || Mana < amount)
            return false;

        Mana -= amount;
        OnResourcesChanged?.Invoke();

        return true;
    }

    public bool SpendExp(int amount)
    {
        if (amount < 0 || Exp < amount)
            return false;

        Exp -= amount;
        OnResourcesChanged?.Invoke();

        return true;
    }

    public void AddUpgradePoints(int amount)
    {
        if (amount <= 0) return;

        UpgradePoints += amount;
        WandUnlockManager.RecordGemsCollected(amount);
        SoundFXManager.Instance?.PlaySound("Gem", 0.8f, 0.2f, 40);
        OnResourcesChanged?.Invoke();
        OnResourceGained?.Invoke();
    }

    public bool SpendUpgradePoints(int amount)
    {
        if (amount < 0 || UpgradePoints < amount)
            return false;

        UpgradePoints -= amount;
        SoundFXManager.Instance?.PlaySound("Upgrade", 0.25f, 0.3f, 40);
        OnResourcesChanged?.Invoke();

        return true;
    }
}