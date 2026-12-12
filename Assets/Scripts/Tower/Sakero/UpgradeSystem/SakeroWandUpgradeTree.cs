
using System;
using UnityEngine;

public class SakeroWandUpgradeTree : MonoBehaviour
{
    public enum UpgradeChoice
    {
        None,
        Left,
        Right
    }

    private SakeroWand wand;

    public static event Action OnAnyUpgradeStateChanged;

    public UpgradeChoice SelectedUpgrade { get; private set; }

    private void Awake()
    {
        wand = GetComponent<SakeroWand>();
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

        OnAnyUpgradeStateChanged?.Invoke();

        Debug.Log($"{wand.name} selected {info.upgradeName}!");

        return true;
    }

    private void ApplyUpgrade()
    {
        if (wand == null)
            return;

        wand.SetLeftUpgradeEnabled(
            SelectedUpgrade == UpgradeChoice.Left
        );

        wand.SetRightUpgradeEnabled(
            SelectedUpgrade == UpgradeChoice.Right
        );
    }
}
