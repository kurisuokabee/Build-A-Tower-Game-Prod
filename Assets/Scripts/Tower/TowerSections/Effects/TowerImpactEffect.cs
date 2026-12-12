using UnityEngine;

public class TowerImpactEffect : MonoBehaviour
{
    public static TowerImpactEffect Instance { get; private set; }

    private TowerBuilding building;
    private SakeroWand sakeroWand;

    private void Awake()
    {
        Instance = this;
        building = TowerBuilding.Instance;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void RefreshWand()
    {
        if (building == null)
            building = TowerBuilding.Instance;

        if (building == null || building.StartingBase == null)
        {
            sakeroWand = null;
            return;
        }

        if (sakeroWand == null ||
            !sakeroWand.gameObject.activeInHierarchy)
        {
            sakeroWand =
                building.StartingBase.GetComponentInChildren<SakeroWand>();
        }
    }

    public void HandleImpact(
        TowerSection section,
        AttackableHealth target)
    {
        if (section == null ||
            target == null ||
            !target.IsAlive)
            return;

        if (building == null)
            building = TowerBuilding.Instance;

        if (building == null ||
            building.GetSectionUnderSakero() != section)
            return;

        RefreshWand();

        if (sakeroWand == null ||
            sakeroWand.AttackBehaviour == null)
            return;

        sakeroWand.AttackBehaviour.HandleTowerImpact(
            section,
            target
        );
    }
}