
using System.Collections.Generic;
using UnityEngine;

public class TowerBuilding : MonoBehaviour
{
    [System.Serializable]
    public class PrestigeSectionPrefab
    {
        public TowerUpgradeID sectionId;
        public TowerSection prefab;
    }

    public static TowerBuilding Instance { get; private set; }

    [Header("Tower Sections")]
    [SerializeField] private TowerSection startingBase;
    public TowerSection StartingBase => startingBase;

    [Header("Build Cost Scaling")]
    [SerializeField] private int buildCostIncreasePerSection = 25;

    [Header("Prestige Starting Sections")]
    [SerializeField] private List<PrestigeSectionPrefab> prestigePrefabs = new();

    private Vector3 startingPosition;

    private readonly List<TowerSection> sections = new();
    private readonly Dictionary<TowerUpgradeID, TowerSection> prestigePrefabLookup = new();

    private int[] bonuses = System.Array.Empty<int>();

    private int successfulBuilds;

    public IReadOnlyList<TowerSection> Sections => sections;
    public int SuccessfulBuilds => successfulBuilds;

    public event System.Action OnTowerSectionsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        startingPosition = transform.position;

        foreach (PrestigeSectionPrefab entry in prestigePrefabs)
        {
            if (entry == null || entry.prefab == null)
                continue;

            if (!prestigePrefabLookup.ContainsKey(entry.sectionId))
                prestigePrefabLookup.Add(entry.sectionId, entry.prefab);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        if (SaveSystem.LoadedData != null)
        {
            ApplySaveData(SaveSystem.LoadedData.towerSections);

            RestoreSuccessfulBuilds(
                SaveSystem.LoadedData.successfulBuilds
            );
        }
        else
        {
            ApplyPrestigeLoadout();
            RebuildTower();
        }

        CameraControls cameraControls =
            FindAnyObjectByType<CameraControls>();

        if (cameraControls != null)
            cameraControls.RepositionForStartingTower(this);

        RefreshTemporaryUpgrades();
        OnTowerSectionsChanged?.Invoke();
    }

    public int GetCurrentBuildCost(TowerSection section)
    {
        if (section == null)
            return 0;

        return section.BlockCost +
            buildCostIncreasePerSection * successfulBuilds;
    }

    
    public bool BuildTowerSection(TowerSection section)
    {
        if (section == null)
            return false;

        int insertIndex = sections.Count == 0 ? 0 : 1;

        return InsertTowerSection(insertIndex, section);
    }


    private void ApplyPrestigeStartingLevel(TowerSection section)
    {
        if (section == null || section.Data == null)
            return;

        PrestigeManager prestige = PrestigeManager.Instance;

        if (prestige == null)
            return;

        int startingLevel = prestige.GetStartingLevel(
            section.Data.towerUpgradeID
        );

        section.RestorePermanentUpgradeLevel(startingLevel);
    }

    private void ApplyPrestigeLoadout()
    {
        PrestigeManager prestige = PrestigeManager.Instance;

        if (prestige == null)
            return;

        List<(TowerSection prefab, int startingLevel)> loadout = new();

        foreach (PrestigeSectionPrefab entry in prestigePrefabs)
        {
            if (entry == null || entry.prefab == null)
                continue;

            if (entry.prefab.Data == null ||
                entry.prefab.Data.towerUpgradeID != entry.sectionId)
            {
                Debug.LogWarning(
                    $"Prestige prefab mismatch for {entry.sectionId}!"
                );

                continue;
            }

            int quantity = prestige.GetStartingQuantity(entry.sectionId);
            int startingLevel = prestige.GetStartingLevel(entry.sectionId);

            for (int i = 0; i < quantity; i++)
            {
                loadout.Add((entry.prefab, startingLevel));
            }
        }

        // Shuffle the starting sections.
        for (int i = 0; i < loadout.Count; i++)
        {
            int randomIndex = Random.Range(i, loadout.Count);

            (loadout[i], loadout[randomIndex]) =
                (loadout[randomIndex], loadout[i]);
        }

        // Instantiate in randomized order.
        foreach (var item in loadout)
        {
            TowerSection section = Instantiate(item.prefab);

            if (section == null)
                continue;

            section.transform.SetParent(transform);

            section.RestorePermanentUpgradeLevel(item.startingLevel);

            sections.Add(section);
        }
    }

    public bool InsertTowerSection(int index, TowerSection section)
    {
        if (AbyssManager.Instance != null &&
            !AbyssManager.Instance.CanBuildMoreSections)
        {
            Debug.Log("Reached the build limit!");
            return false;
        }

        if (section == null)
            return false;

        PlayerEconomy economy = PlayerEconomy.Instance;

        if (economy == null)
            return false;

        int buildCost = GetCurrentBuildCost(section);

        if (economy.Mana < buildCost)
        {
            Debug.Log($"Not enough Blocks! Cost: {buildCost}");
            return false;
        }

        index = Mathf.Clamp(index, 0, sections.Count);

        if (!economy.SpendMana(buildCost))
            return false;

        ApplyPrestigeStartingLevel(section);

        section.transform.SetParent(transform);
        sections.Insert(index, section);

        successfulBuilds++;

        RebuildTower();
        RefreshTemporaryUpgrades();

        OnTowerSectionsChanged?.Invoke();

        AbyssManager.Instance?.RefreshProgressUI();
        AbyssManager.Instance?.ShowBuildLimitPopup();

        return true;
    }

    private void RebuildTower()
    {
        if (startingBase == null)
            return;

        float totalHeight = 0f;

        foreach (TowerSection section in sections)
        {
            if (section != null)
                totalHeight += section.height;
        }

        transform.position = startingPosition + new Vector3(
            0f,
            totalHeight,
            0f
        );

        startingBase.transform.SetParent(transform);

        startingBase.transform.localPosition = new Vector3(
            0f,
            startingBase.height / 2f,
            0f
        );

        float currentY = 0f;

        for (int i = 0; i < sections.Count; i++)
        {
            TowerSection section = sections[i];

            if (section == null)
                continue;

            currentY -= section.height / 2f;

            section.transform.localPosition = new Vector3(
                0f,
                currentY,
                0f
            );

            currentY -= section.height / 2f;
        }
    }

    public TowerSection GetSectionUnderSakero()
    {
        if (sections.Count == 0)
            return null;

        return sections[0];
    }

    public int GetInsertionIndex(float mouseY)
    {
        for (int i = 0; i < sections.Count; i++)
        {
            TowerSection section = sections[i];

            if (section == null)
                continue;

            float sectionTop =
                section.transform.position.y + section.height / 2f;

            if (mouseY > sectionTop)
                return i;
        }

        return sections.Count;
    }

    public Vector3 GetInsertionPosition(int index)
    {
        float y = 0f;

        for (int i = sections.Count - 1; i >= index; i--)
        {
            if (sections[i] != null)
                y += sections[i].height;
        }

        return transform.position + new Vector3(0f, y, 0f);
    }

    public float GetTopY()
    {
        if (startingBase == null)
            return transform.position.y;

        return startingBase.transform.position.y
            + startingBase.height / 2f;
    }

    public float GetBottomY()
    {
        return transform.position.y;
    }

    public TowerSection GetSectionAtPosition(
        Vector3 position,
        TowerSection ignoreSection = null)
    {
        foreach (TowerSection section in sections)
        {
            if (section == null || section == ignoreSection)
                continue;

            Vector3 sectionPosition = section.transform.position;

            bool insideX =
                Mathf.Abs(position.x - sectionPosition.x)
                <= section.width / 2f;

            bool insideY =
                Mathf.Abs(position.y - sectionPosition.y)
                <= section.height / 2f;

            if (insideX && insideY)
                return section;
        }

        return null;
    }

    public void SwapTowerSections(
        TowerSection first,
        TowerSection second)
    {
        int firstIndex = sections.IndexOf(first);
        int secondIndex = sections.IndexOf(second);

        if (firstIndex < 0 || secondIndex < 0)
            return;

        sections[firstIndex] = second;
        sections[secondIndex] = first;

        RebuildTower();
        RefreshTemporaryUpgrades();
    }

    public bool HasSection(TowerUpgradeID upgradeID)
    {
        foreach (TowerSection section in sections)
        {
            if (section != null &&
                section.Data != null &&
                section.Data.towerUpgradeID == upgradeID)
            {
                return true;
            }
        }

        return false;
    }

    public void TriggerAdjacentSections(TowerSection source)
    {
        if (source == null)
            return;

        int index = sections.IndexOf(source);

        if (index < 0)
            return;

        if (index > 0)
        {
            TowerSection below = sections[index - 1];

            if (below != null)
                below.TriggerAttackImmediately();
        }

        if (index < sections.Count - 1)
        {
            TowerSection above = sections[index + 1];

            if (above != null)
                above.TriggerAttackImmediately();
        }
    }

    public void RefreshTemporaryUpgrades()
    {
        if (bonuses.Length != sections.Count)
            bonuses = new int[sections.Count];
        else
            System.Array.Clear(bonuses, 0, bonuses.Length);

        for (int i = 0; i < sections.Count; i++)
        {
            TowerSection section = sections[i];

            if (section == null || !section.isActiveAndEnabled)
                continue;

            // Upgrading Spear behavior.
            if (section is TowerSpear spear &&
                spear.GrantsAdjacentUpgrade)
            {
                if (i > 0 &&
                    sections[i - 1] != null &&
                    sections[i - 1].isActiveAndEnabled)
                {
                    bonuses[i - 1] += 5;
                }

                if (i < sections.Count - 1 &&
                    sections[i + 1] != null &&
                    sections[i + 1].isActiveAndEnabled)
                {
                    bonuses[i + 1] += 5;
                }
            }

            // Alliance behavior.
            if (section is TowerFlail flail &&
                flail.GrantsAlliance &&
                i > 0 &&
                i < sections.Count - 1)
            {
                TowerSection below = sections[i - 1];
                TowerSection above = sections[i + 1];

                if (IsAllianceNeighbor(below) &&
                    IsAllianceNeighbor(above))
                {
                    bonuses[i] += 2;
                    bonuses[i - 1] += 7;
                    bonuses[i + 1] += 7;
                }
            }
        }

        for (int i = 0; i < sections.Count; i++)
        {
            if (sections[i] != null)
                sections[i].SetTemporaryLevelBonus(bonuses[i]);
        }
    }

    private bool IsAllianceNeighbor(TowerSection section)
    {
        if (section == null || !section.isActiveAndEnabled ||
            section.Data == null)
        {
            return false;
        }

        TowerUpgradeID id = section.Data.towerUpgradeID;

        return id == TowerUpgradeID.Spear ||
            id == TowerUpgradeID.Flail;
    }

    public List<TowerSectionSaveData> CreateSaveData()
    {
        List<TowerSectionSaveData> data = new();

        foreach (TowerSection section in sections)
        {
            if (section == null || section.Data == null)
                continue;

            TowerSectionUpgradeTree tree =
                section.GetComponent<TowerSectionUpgradeTree>();

            data.Add(new TowerSectionSaveData
            {
                sectionId = section.Data.towerUpgradeID,
                level = section.PermanentUpgradeLevel,

                selectedBranch = tree != null
                    ? tree.SelectedBranch
                    : TowerSectionUpgradeTree.UpgradeChoice.None,

                selectedSpecialization = tree != null
                    ? tree.SelectedSpecialization
                    : TowerSectionUpgradeTree.UpgradeChoice.None
            });
        }

        return data;
    }

    public void ApplySaveData(List<TowerSectionSaveData> data)
    {
        if (data == null)
            return;

        // Remove existing sections.
        foreach (TowerSection section in sections)
        {
            if (section != null)
                Destroy(section.gameObject);
        }

        sections.Clear();

        foreach (TowerSectionSaveData savedSection in data)
        {
            if (!prestigePrefabLookup.TryGetValue(
                savedSection.sectionId,
                out TowerSection prefab))
            {
                Debug.LogWarning(
                    $"Missing tower prefab for {savedSection.sectionId}."
                );

                continue;
            }

            TowerSection section = Instantiate(prefab, transform);

            if (section == null)
                continue;

            section.RestorePermanentUpgradeLevel(savedSection.level);

            TowerSectionUpgradeTree tree =
                section.GetComponent<TowerSectionUpgradeTree>();

            if (tree != null)
            {
                tree.RestoreUpgradeChoices(
                    savedSection.selectedBranch,
                    savedSection.selectedSpecialization,
                    false
                );
            }

            sections.Add(section);
        }

        RebuildTower();
        RefreshTemporaryUpgrades();

        OnTowerSectionsChanged?.Invoke();
        AbyssManager.Instance?.RefreshProgressUI();
    }

    public void RestoreSuccessfulBuilds(int value)
    {
        successfulBuilds = Mathf.Max(0, value);
    }
}
