
using UnityEngine;

public class SakeroWandUpgradeIndicator : MonoBehaviour
{
    [Header("Indicator")]
    [SerializeField] private GameObject indicator;

    private PlayerEconomy playerEconomy;
    private int lastUpgradePoints = -1;

    private void OnEnable()
    {
        TrySubscribeEconomy();

        SakeroWandUpgradeTree.OnAnyUpgradeStateChanged += RefreshIndicator;

        lastUpgradePoints = -1;
        RefreshIndicator();
    }

    private void Start()
    {
        TrySubscribeEconomy();
        RefreshIndicator();
    }

    private void TrySubscribeEconomy()
    {
        if (playerEconomy != null)
            return;

        playerEconomy = PlayerEconomy.Instance;

        if (playerEconomy != null)
            playerEconomy.OnResourcesChanged += HandleResourcesChanged;
    }

    private void OnDisable()
    {
        if (playerEconomy != null)
        {
            playerEconomy.OnResourcesChanged -= HandleResourcesChanged;
            playerEconomy = null;
        }

        SakeroWandUpgradeTree.OnAnyUpgradeStateChanged -= RefreshIndicator;
    }

    private void HandleResourcesChanged()
    {
        if (playerEconomy == null)
            return;

        if (playerEconomy.UpgradePoints == lastUpgradePoints)
            return;

        lastUpgradePoints = playerEconomy.UpgradePoints;
        RefreshIndicator();
    }

    private void RefreshIndicator()
    {
        if (indicator == null)
            return;

        var upgradeTrees = SakeroWandUpgradeTree.ActiveTrees;

        bool hasAvailableUpgrade = false;

        for (int i = 0; i < upgradeTrees.Count; i++)
        {
            SakeroWandUpgradeTree tree = upgradeTrees[i];

            if (tree != null &&
                (tree.CanAffordUpgrade(SakeroWandUpgradeTree.UpgradeChoice.Left) ||
                 tree.CanAffordUpgrade(SakeroWandUpgradeTree.UpgradeChoice.Right)))
            {
                hasAvailableUpgrade = true;
                break;
            }
        }

        if (indicator.activeSelf != hasAvailableUpgrade)
            indicator.SetActive(hasAvailableUpgrade);
    }
}
