
using System;
using System.Collections.Generic;
using UnityEngine;

public class SakeroWandUpgradeTree : MonoBehaviour
{
    private static readonly List<SakeroWandUpgradeTree> activeTrees = new();
    public static IReadOnlyList<SakeroWandUpgradeTree> ActiveTrees => activeTrees;

    public enum UpgradeChoice
    {
        None,
        Left,
        Right
    }

    private SakeroWand wand;

    private SakeroWand Wand =>
        wand != null ? wand : (wand = GetComponent<SakeroWand>());

    public static event Action OnAnyUpgradeStateChanged;

    public UpgradeChoice SelectedUpgrade { get; private set; }

    private void Awake()
    {
        wand = GetComponent<SakeroWand>();
    }

    private void OnEnable()
    {
        if (!activeTrees.Contains(this))
            activeTrees.Add(this);
    }

    private void Start()
    {
        OnAnyUpgradeStateChanged?.Invoke();
    }

    private void OnDisable()
    {
        activeTrees.Remove(this);
    }

    public WandData.UpgradeInfo GetUpgradeInfo(UpgradeChoice choice)
    {
        if (wand == null || wand.Data == null)
            return null;

        return choice switch
        {
            UpgradeChoice.Left => wand.Data.LeftUpgrade,
            UpgradeChoice.Right => wand.Data.RightUpgrade,
            _ => null
        };
    }

    public bool CanAffordUpgrade(UpgradeChoice choice)
    {
        WandData.UpgradeInfo info = GetUpgradeInfo(choice);

        return SelectedUpgrade == UpgradeChoice.None &&
               info != null &&
               PlayerEconomy.Instance != null &&
               PlayerEconomy.Instance.UpgradePoints >= info.upgradePointCost;
    }

    public bool ChooseUpgrade(UpgradeChoice choice)
    {
        if (!CanAffordUpgrade(choice))
            return false;

        WandData.UpgradeInfo info = GetUpgradeInfo(choice);

        if (!PlayerEconomy.Instance.SpendUpgradePoints(info.upgradePointCost))
            return false;

        SelectedUpgrade = choice;

        ApplyUpgrade();

        Wand?.OnWandUpgraded();

        OnAnyUpgradeStateChanged?.Invoke();

        Debug.Log($"{Wand.name} selected {info.upgradeName}!");

        return true;
    }

    public void RestoreSavedUpgrade(UpgradeChoice choice)
    {
        if (choice == UpgradeChoice.None)
            return;

        SelectedUpgrade = choice;
        ApplyUpgrade();
        Wand?.RefreshBaseSprite();
        OnAnyUpgradeStateChanged?.Invoke();
    }

    private void ApplyUpgrade()
    {
        SakeroWand targetWand = Wand;

        if (targetWand == null)
            return;

        targetWand.SetLeftUpgradeEnabled(
            SelectedUpgrade == UpgradeChoice.Left
        );

        targetWand.SetRightUpgradeEnabled(
            SelectedUpgrade == UpgradeChoice.Right
        );
    }
}
