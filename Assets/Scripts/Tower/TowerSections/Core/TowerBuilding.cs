using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class TowerBuilding : MonoBehaviour
{
    [System.Serializable]
    public class AttunementSectionData
    {
        public TowerSectionData data;
    }

    public static TowerBuilding Instance { get; private set; }

    [Header("Tower Sections")]
    [SerializeField] private TowerSection startingBase;
    [SerializeField] private TowerSection sectionPrefab;

    public TowerSection StartingBase => startingBase;
    public TowerSection SectionPrefab => sectionPrefab;

    [Header("Attunement Starting Sections")]
    [FormerlySerializedAs("prestigeSections")]
    [SerializeField] private List<AttunementSectionData> attunementSections = new();

    private Vector3 startingPosition;

    private readonly List<TowerSection> sections = new();
    private readonly List<TowerSectionData> unlockedCopyCandidates = new();
    private readonly HashSet<TowerUpgradeID> selectedLoadoutIDs = new();
    private readonly List<TowerSection> movingGroupBuffer = new();

    private readonly Dictionary<TowerUpgradeID, TowerSectionData>
        attunementDataLookup = new();

    private int[] bonuses = System.Array.Empty<int>();

    private int successfulBuilds;
    private int nextMergeGroupId = 1;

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

        foreach (AttunementSectionData entry in attunementSections)
        {
            if (entry == null || entry.data == null)
                continue;

            TowerUpgradeID id = entry.data.towerUpgradeID;

            if (!attunementDataLookup.ContainsKey(id))
                attunementDataLookup.Add(id, entry.data);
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
            ApplyAttunementLoadout();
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
        if (section == null || section.Data == null)
            return 0;

        int upgradedBaseCost = TowerSectionUpgrade.Instance != null
            ? TowerSectionUpgrade.Instance.GetBuildCost(
                section.UpgradeSourceID,
                section.Data.cost
            )
            : section.Data.cost;

        return upgradedBaseCost +
            section.Data.buildCostIncreasePerSection * successfulBuilds;
    }

    public int GetCurrentBuildCost(TowerSectionData data)
    {
        if (data == null)
            return 0;

        int upgradedBaseCost = TowerSectionUpgrade.Instance != null
            ? TowerSectionUpgrade.Instance.GetBuildCost(
                data.towerUpgradeID,
                data.cost
            )
            : data.cost;

        return upgradedBaseCost +
            data.buildCostIncreasePerSection * successfulBuilds;
    }

    private List<TowerSectionData> GetSectionCatalog()
    {
        return new List<TowerSectionData>(attunementDataLookup.Values);
    }

    public TowerSectionData GetSelectedSectionData(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= TowerSectionLoadout.SlotCount)
            return null;

        if (!TowerSectionLoadout.TryLoad(
            GetSectionCatalog(),
            out TowerSectionData[] selectedSections))
        {
            Debug.LogError("Could not load selected tower sections.");
            return null;
        }

        return selectedSections[slotIndex];
    }

    public TowerSectionData GetRandomUnlockedSectionData()
    {
        unlockedCopyCandidates.Clear();
        selectedLoadoutIDs.Clear();

        if (TowerSectionLoadout.TryLoad(
            GetSectionCatalog(),
            out TowerSectionData[] selectedSections))
        {
            for (int i = 0; i < selectedSections.Length; i++)
            {
                if (selectedSections[i] != null)
                    selectedLoadoutIDs.Add(selectedSections[i].towerUpgradeID);
            }
        }

        foreach (TowerSectionData data in attunementDataLookup.Values)
        {
            if (data == null ||
                data.towerUpgradeID == TowerUpgradeID.Copy ||
                !data.IsUnlocked ||
                selectedLoadoutIDs.Contains(data.towerUpgradeID))
            {
                continue;
            }

            unlockedCopyCandidates.Add(data);
        }

        if (unlockedCopyCandidates.Count == 0)
        {
            Debug.LogWarning(
                "No unlocked unselected tower sections available for Copy Section."
            );
            return null;
        }

        int randomIndex = Random.Range(0, unlockedCopyCandidates.Count);
        return unlockedCopyCandidates[randomIndex];
    }

    public TowerSectionData ResolveSectionDataForBuild(TowerSectionData requestedData)
    {
        if (requestedData == null)
            return null;

        if (requestedData.towerUpgradeID == TowerUpgradeID.Copy)
            return GetRandomUnlockedSectionData();

        return requestedData;
    }

    public bool BuildTowerSection(
        TowerSection section,
        int? buildCostOverride = null)
    {
        if (section == null)
            return false;

        int insertIndex = sections.Count == 0 ? 0 : 1;

        return InsertTowerSection(insertIndex, section, buildCostOverride);
    }

    private void ApplyStartingUpgradeLevels(TowerSection section)
    {
        if (section == null || section.Data == null)
            return;

        int totalLevel = 0;

        if (AttunementManager.Instance != null)
        {
            totalLevel += AttunementManager.Instance.GetStartingLevel(
                section.UpgradeSourceID
            );
        }

        if (TowerSectionUpgrade.Instance != null)
        {
            totalLevel += TowerSectionUpgrade.Instance.GetLevel(
                section.UpgradeSourceID
            );
        }

        section.RestorePermanentUpgradeLevel(totalLevel);
    }

    private void ApplyAttunementLoadout()
    {
        AttunementManager attunement = AttunementManager.Instance;

        if (attunement == null || sectionPrefab == null)
            return;

        if (!TowerSectionLoadout.TryLoad(
            GetSectionCatalog(),
            out TowerSectionData[] selectedSections))
        {
            Debug.LogError(
                "Invalid tower section loadout! Please select exactly four unique sections in the Main Menu."
            );

            return;
        }

        List<(TowerSectionData data, int startingLevel, bool createdByCopy)> loadout = new();

        foreach (TowerSectionData data in selectedSections)
        {
            if (data == null)
                continue;

            TowerUpgradeID id = data.towerUpgradeID;
            bool createdByCopy = id == TowerUpgradeID.Copy;
            int quantity = attunement.GetStartingQuantity(id);

            for (int i = 0; i < quantity; i++)
            {
                TowerSectionData resolvedData = ResolveSectionDataForBuild(data);

                if (resolvedData == null)
                    continue;

                int startingLevel = attunement.GetStartingLevel(id);

                loadout.Add((resolvedData, startingLevel, createdByCopy));
            }
        }

        // Shuffle starting sections.
        for (int i = 0; i < loadout.Count; i++)
        {
            int randomIndex = Random.Range(i, loadout.Count);

            (loadout[i], loadout[randomIndex]) =
                (loadout[randomIndex], loadout[i]);
        }

        // Spawn starting sections.
        foreach (var item in loadout)
        {
            TowerSection section = Instantiate(sectionPrefab, transform);

            if (section == null)
                continue;

            section.InitializeData(item.data);
            section.MarkAsCreatedByCopy(item.createdByCopy);
            section.RestorePermanentUpgradeLevel(item.startingLevel);

            sections.Add(section);
        }
    }

    public bool InsertTowerSection(
        int index,
        TowerSection section,
        int? buildCostOverride = null)
    {
        if (AbyssManager.Instance != null &&
            !AbyssManager.Instance.CanBuildMoreSections)
        {
            Debug.Log("Reached the build limit!");
            return false;
        }

        if (section == null || section.Data == null)
            return false;

        PlayerEconomy economy = PlayerEconomy.Instance;

        if (economy == null)
            return false;

        int buildCost = buildCostOverride ?? GetCurrentBuildCost(section);

        if (economy.Mana < buildCost)
        {
            Debug.Log($"Not enough Mana! Cost: {buildCost}");
            return false;
        }

        index = Mathf.Clamp(index, 0, sections.Count);

        // Avoid splitting an existing merged group when inserting a new section.
        if (index > 0 && index < sections.Count &&
            sections[index - 1] != null &&
            sections[index] != null &&
            sections[index - 1].IsMerged &&
            sections[index - 1].MergeGroupId == sections[index].MergeGroupId)
        {
            int groupId = sections[index].MergeGroupId;

            while (index < sections.Count &&
                   sections[index] != null &&
                   sections[index].MergeGroupId == groupId)
            {
                index++;
            }
        }

        if (!economy.SpendMana(buildCost))
            return false;

        ApplyStartingUpgradeLevels(section);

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
        int clampedIndex = Mathf.Clamp(index, 0, sections.Count);
        float y = 0f;

        for (int i = 0; i < clampedIndex; i++)
        {
            if (sections[i] != null)
                y -= sections[i].height;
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
        return startingPosition.y;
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

    public bool GetSectionGroupRange(
        TowerSection section,
        out int startIndex,
        out int endIndex)
    {
        startIndex = -1;
        endIndex = -1;

        if (section == null)
            return false;

        int index = sections.IndexOf(section);

        if (index < 0)
            return false;

        startIndex = index;
        endIndex = index;

        if (!section.IsMerged)
            return true;

        int groupId = section.MergeGroupId;

        while (startIndex > 0 &&
               sections[startIndex - 1] != null &&
               sections[startIndex - 1].MergeGroupId == groupId)
        {
            startIndex--;
        }

        while (endIndex < sections.Count - 1 &&
               sections[endIndex + 1] != null &&
               sections[endIndex + 1].MergeGroupId == groupId)
        {
            endIndex++;
        }

        return true;
    }

    public void GetSectionGroup(
        TowerSection section,
        List<TowerSection> results)
    {
        results.Clear();

        if (!GetSectionGroupRange(section, out int startIndex, out int endIndex))
            return;

        for (int i = startIndex; i <= endIndex; i++)
        {
            if (sections[i] != null)
                results.Add(sections[i]);
        }
    }

    public bool AreInSameGroup(TowerSection first, TowerSection second)
    {
        if (first == null || second == null)
            return false;

        if (first == second)
            return true;

        return first.IsMerged && first.MergeGroupId == second.MergeGroupId;
    }

    public bool AreAdjacentForMerge(TowerSection first, TowerSection second)
    {
        if (!GetSectionGroupRange(first, out int firstStart, out int firstEnd) ||
            !GetSectionGroupRange(second, out int secondStart, out int secondEnd))
        {
            return false;
        }

        if (firstStart == secondStart && firstEnd == secondEnd)
            return false;

        return firstEnd + 1 == secondStart || secondEnd + 1 == firstStart;
    }

    public bool MergeAdjacentSections(TowerSection first, TowerSection second)
    {
        if (!AreAdjacentForMerge(first, second))
            return false;

        GetSectionGroupRange(first, out int firstStart, out int firstEnd);
        GetSectionGroupRange(second, out int secondStart, out int secondEnd);

        int groupId = first.IsMerged
            ? first.MergeGroupId
            : (second.IsMerged ? second.MergeGroupId : nextMergeGroupId++);

        int mergedStart = Mathf.Min(firstStart, secondStart);
        int mergedEnd = Mathf.Max(firstEnd, secondEnd);

        for (int i = mergedStart; i <= mergedEnd; i++)
        {
            if (sections[i] != null)
                sections[i].SetMergeGroupId(groupId);
        }

        OnTowerSectionsChanged?.Invoke();
        return true;
    }

    public bool UnmergeSectionGroup(TowerSection section)
    {
        if (section == null || !section.IsMerged)
            return false;

        if (!GetSectionGroupRange(section, out int startIndex, out int endIndex))
            return false;

        for (int i = startIndex; i <= endIndex; i++)
        {
            if (sections[i] != null)
                sections[i].SetMergeGroupId(0);
        }

        OnTowerSectionsChanged?.Invoke();
        return true;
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
        OnTowerSectionsChanged?.Invoke();
    }

    public bool RelocateSectionOrGroup(
        TowerSection source,
        TowerSection target,
        bool insertBelowTarget)
    {
        if (source == null || target == null || AreInSameGroup(source, target))
            return false;

        if (!source.IsMerged && !target.IsMerged)
        {
            SwapTowerSections(source, target);
            return true;
        }

        if (!GetSectionGroupRange(source, out int srcStart, out int srcEnd) ||
            !GetSectionGroupRange(target, out int tgtStart, out int tgtEnd))
        {
            return false;
        }

        int groupCount = srcEnd - srcStart + 1;
        int rawInsertIndex = insertBelowTarget ? tgtEnd + 1 : tgtStart;

        int adjustedInsertIndex = rawInsertIndex > srcStart
            ? rawInsertIndex - groupCount
            : rawInsertIndex;

        adjustedInsertIndex = Mathf.Clamp(
            adjustedInsertIndex,
            0,
            sections.Count - groupCount
        );

        if (adjustedInsertIndex == srcStart)
            return false;

        movingGroupBuffer.Clear();

        for (int i = srcStart; i <= srcEnd; i++)
            movingGroupBuffer.Add(sections[i]);

        sections.RemoveRange(srcStart, groupCount);
        sections.InsertRange(adjustedInsertIndex, movingGroupBuffer);
        movingGroupBuffer.Clear();

        RebuildTower();
        RefreshTemporaryUpgrades();
        OnTowerSectionsChanged?.Invoke();
        return true;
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

    public bool HasAdjacentSection(
        TowerSection source,
        TowerUpgradeID targetId)
    {
        if (source == null)
            return false;

        int index = sections.IndexOf(source);

        if (index < 0)
            return false;

        if (index > 0 && IsSectionOfType(sections[index - 1], targetId))
            return true;

        if (index < sections.Count - 1 &&
            IsSectionOfType(sections[index + 1], targetId))
        {
            return true;
        }

        return false;
    }

    public bool HasBothAdjacentSections(
        TowerSection source,
        TowerUpgradeID targetId)
    {
        if (source == null)
            return false;

        int index = sections.IndexOf(source);

        if (index <= 0 || index >= sections.Count - 1)
            return false;

        return IsSectionOfType(sections[index - 1], targetId) &&
            IsSectionOfType(sections[index + 1], targetId);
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

    public void TriggerAdjacentBombardmentCannons(
        TowerSection source,
        AttackableHealth target)
    {
        if (source == null ||
            target == null ||
            !target.isActiveAndEnabled ||
            !target.IsAlive)
            return;

        int index = sections.IndexOf(source);

        if (index < 0)
            return;

        if (index > 0)
        {
            TowerSection below = sections[index - 1];

            if (IsCannon(below))
                below.TriggerBombardmentAttack(target);
        }

        if (index < sections.Count - 1)
        {
            TowerSection above = sections[index + 1];

            if (IsCannon(above))
                above.TriggerBombardmentAttack(target);
        }
    }

    private bool IsCannon(TowerSection section)
    {
        return IsSectionOfType(section, TowerUpgradeID.Cannon);
    }

    private bool IsSectionOfType(
        TowerSection section,
        TowerUpgradeID upgradeID)
    {
        return section != null &&
            section.isActiveAndEnabled &&
            section.Data != null &&
            section.Data.towerUpgradeID == upgradeID;
    }

    public void RefreshTemporaryUpgrades()
    {
        if (bonuses.Length != sections.Count)
            bonuses = new int[sections.Count];
        else
            System.Array.Clear(bonuses, 0, bonuses.Length);

        for (int i = 0; i < sections.Count; i++)
        {
            if (sections[i] != null)
            {
                sections[i].SetTargetsEnemiesOnly(false);
                sections[i].SetAdjacentApostles(null);
            }
        }

        for (int i = 0; i < sections.Count; i++)
        {
            TowerSection section = sections[i];

            if (section == null || !section.isActiveAndEnabled || section.Data == null)
                continue;

            TowerSectionUpgradeTree upgradeTree =
                section.GetComponent<TowerSectionUpgradeTree>();

            if (upgradeTree == null)
                continue;

            // Spear: Grants +5 levels to adjacent sections.
            bool grantsAdjacentUpgrade =
                section.Data.towerUpgradeID == TowerUpgradeID.Spear &&
                upgradeTree.SelectedBranch ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right &&
                upgradeTree.SelectedSpecialization ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right1;

            if (grantsAdjacentUpgrade)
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

            // Flail: Alliance bonus.
            bool grantsAlliance =
                section.Data.towerUpgradeID == TowerUpgradeID.Flail &&
                upgradeTree.SelectedBranch ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right &&
                upgradeTree.SelectedSpecialization ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right2;

            if (grantsAlliance &&
                i > 0 &&
                i < sections.Count - 1)
            {
                TowerSection below = sections[i - 1];
                TowerSection above = sections[i + 1];

                if (IsAllianceNeighbor(below) &&
                    IsAllianceNeighbor(above))
                {
                    bonuses[i] += 7;
                    bonuses[i - 1] += 7;
                    bonuses[i + 1] += 7;
                }
            }

            // Knight (Apostles): Cache reference on adjacent sections for fast debris bonus lookup.
            bool hasApostles =
                section.Data.towerUpgradeID == TowerUpgradeID.Knight &&
                upgradeTree.SelectedBranch ==
                    TowerSectionUpgradeTree.UpgradeChoice.Left &&
                upgradeTree.SelectedSpecialization ==
                    TowerSectionUpgradeTree.UpgradeChoice.Left1;

            if (hasApostles)
            {
                KnightsTowerBehaviour apostles =
                    section.GetComponentInChildren<KnightsTowerBehaviour>(true);

                if (apostles != null)
                {
                    if (i > 0 && sections[i - 1] != null)
                        sections[i - 1].SetAdjacentApostles(apostles);

                    if (i < sections.Count - 1 && sections[i + 1] != null)
                        sections[i + 1].SetAdjacentApostles(apostles);
                }
            }

            // Knight (Fiends): +7 levels and targets enemies only.
            bool hasFiends =
                section.Data.towerUpgradeID == TowerUpgradeID.Knight &&
                upgradeTree.SelectedBranch ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right &&
                upgradeTree.SelectedSpecialization ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right1;

            if (hasFiends)
            {
                if (i > 0 && sections[i - 1] != null)
                {
                    bonuses[i - 1] += 7;
                    sections[i - 1].SetTargetsEnemiesOnly(true);
                }

                if (i < sections.Count - 1 && sections[i + 1] != null)
                {
                    bonuses[i + 1] += 7;
                    sections[i + 1].SetTargetsEnemiesOnly(true);
                }
            }

            // Whirlwind (Sonic Arrow): When adjacent to two Arrow sections, grants both +5 levels.
            bool hasSonicArrow =
                section.Data.towerUpgradeID == TowerUpgradeID.Whirlwind &&
                upgradeTree.SelectedBranch ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right &&
                upgradeTree.SelectedSpecialization ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right1;

            if (hasSonicArrow &&
                i > 0 &&
                i < sections.Count - 1 &&
                IsSectionOfType(sections[i - 1], TowerUpgradeID.Arrow) &&
                IsSectionOfType(sections[i + 1], TowerUpgradeID.Arrow))
            {
                bonuses[i - 1] += 5;
                bonuses[i + 1] += 5;
            }

            // Whirlwind (Cannon Blast): When adjacent to two Cannon sections, grants both +5 levels.
            bool hasCannonBlast =
                section.Data.towerUpgradeID == TowerUpgradeID.Whirlwind &&
                upgradeTree.SelectedBranch ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right &&
                upgradeTree.SelectedSpecialization ==
                    TowerSectionUpgradeTree.UpgradeChoice.Right2;

            if (hasCannonBlast &&
                i > 0 &&
                i < sections.Count - 1 &&
                IsSectionOfType(sections[i - 1], TowerUpgradeID.Cannon) &&
                IsSectionOfType(sections[i + 1], TowerUpgradeID.Cannon))
            {
                bonuses[i - 1] += 5;
                bonuses[i + 1] += 5;
            }
        }

        for (int i = 0; i < sections.Count; i++)
        {
            if (sections[i] != null)
                sections[i].SetTemporaryLevelBonus(bonuses[i]);
        }

        for (int i = 0; i < sections.Count; i++)
        {
            if (sections[i] == null)
                continue;

            WhirlwindTowerBehaviour whirlwind =
                sections[i].GetComponentInChildren<WhirlwindTowerBehaviour>(true);

            if (whirlwind != null)
                whirlwind.RefreshActiveWhirlwindBuffs();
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
                isCreatedByCopy = section.IsCreatedByCopy,
                mergeGroupId = section.MergeGroupId,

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

        foreach (TowerSection section in sections)
        {
            if (section != null)
                Destroy(section.gameObject);
        }

        sections.Clear();
        nextMergeGroupId = 1;

        foreach (TowerSectionSaveData savedSection in data)
        {
            if (!attunementDataLookup.TryGetValue(
                savedSection.sectionId,
                out TowerSectionData sectionData))
            {
                Debug.LogWarning(
                    $"Missing tower section data for {savedSection.sectionId}."
                );

                continue;
            }

            if (sectionPrefab == null)
            {
                Debug.LogError("Missing reusable TowerSection prefab.");
                return;
            }

            TowerSection section = Instantiate(sectionPrefab, transform);

            if (section == null)
                continue;

            section.InitializeData(sectionData);
            section.MarkAsCreatedByCopy(savedSection.isCreatedByCopy);
            section.SetMergeGroupId(savedSection.mergeGroupId);
            section.RestorePermanentUpgradeLevel(savedSection.level);

            if (savedSection.mergeGroupId >= nextMergeGroupId)
                nextMergeGroupId = savedSection.mergeGroupId + 1;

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