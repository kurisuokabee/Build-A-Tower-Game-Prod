using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DebrisSpawner : MonoBehaviour
{
    public static DebrisSpawner Instance { get; private set; }

    [Header("Debris Data Types")]
    [SerializeField] private DebrisData[] debrisDatas;

    [Header("Spawn Areas")]
    [SerializeField] private SpawnArea[] spawnAreas;

    [Header("Spawn Difficulty")]
    [SerializeField, Min(0.1f)] private float startingSpawnInterval = 0.5f;
    [SerializeField, Min(0.1f)] private float minimumSpawnInterval = 0.2f;
    [SerializeField] private int levelForMaximumSpawnRate = 15;

    [Header("Debris Health Scaling")]
    [SerializeField, Min(0f)] private float healthIncreasePerLevel = 0.12f;
    [SerializeField, Min(0f)] private float healthIncreasePerSection = 0.05f;

    [Header("Initial Debris")]
    [SerializeField, Min(0)] private int initialDebrisCount = 10;
    [SerializeField] private float initialSpawnBottomY = -3f;
    [SerializeField] private float initialSpawnTopOffset = 2f;

    private readonly List<DebrisData> availableDebris = new();
    private readonly List<SpawnArea> validSpawnAreas = new();

    private readonly HashSet<Debris> activeDebris = new();
    private readonly List<Debris> debrisClearBuffer = new();

    private float totalSpawnWeight;
    private float cachedSpawnInterval;
    private float cachedHealthMultiplier;

    private int cachedPlayerLevel = -1;
    private int cachedSectionCount = -1;

    private bool isSpawningEnabled = true;
    private float spawnTimer;

    public float CurrentHealthMultiplier
    {
        get
        {
            RefreshCachedValues();
            return cachedHealthMultiplier;
        }
    }

    public DebrisData PickRandomDebrisData()
    {
        return ChooseDebrisData();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        CacheAvailableDebris();
        CacheValidSpawnAreas();
    }

    private void Start()
    {
        if (ObjectPoolManager.Instance == null)
        {
            Debug.LogError("ObjectPoolManager is missing!");
            enabled = false;
            return;
        }

        if (validSpawnAreas.Count == 0)
        {
            Debug.LogError("DebrisSpawner has no valid SpawnAreas!", this);
            enabled = false;
            return;
        }

        StartCoroutine(SpawnInitialDebrisWhenReady());
    }

    private IEnumerator SpawnInitialDebrisWhenReady()
    {
        while (AbyssManager.Instance != null && !AbyssManager.Instance.IsInitialized)
            yield return null;

        RefreshCachedValues();

        if (isSpawningEnabled)
            SpawnInitialDebris();
    }

    private void Update()
    {
        if (!isSpawningEnabled)
            return;

        RefreshCachedValues();

        float spawnRateMultiplier =
            TowerUtilities.Instance != null &&
            TowerUtilities.Instance.IsBoredomActive
                ? Mathf.Max(0.1f, TowerUtilities.Instance.BoredomSpawnRateMultiplier)
                : 1f;

        spawnTimer += Time.deltaTime * spawnRateMultiplier;

        while (spawnTimer >= cachedSpawnInterval)
        {
            spawnTimer -= cachedSpawnInterval;
            SpawnDebris();
        }
    }

    private int GetPlayerLevel()
    {
        return PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.EffectiveLevel
            : 1;
    }

    private int GetTowerSectionCount()
    {
        return TowerBuilding.Instance != null
            ? TowerBuilding.Instance.Sections.Count
            : 0;
    }

    private void RefreshCachedValues()
    {
        int level = GetPlayerLevel();
        int sections = GetTowerSectionCount();

        bool levelChanged = level != cachedPlayerLevel;
        bool sectionsChanged = sections != cachedSectionCount;

        if (levelChanged)
        {
            cachedSpawnInterval = GetSpawnInterval(level);
            cachedPlayerLevel = level;
        }

        if (levelChanged || sectionsChanged)
        {
            cachedHealthMultiplier = GetHealthMultiplier(
                level,
                sections
            );

            cachedSectionCount = sections;
        }
    }

    public float GetSpawnInterval(int level)
    {
        float progress = Mathf.InverseLerp(
            1,
            Mathf.Max(1, levelForMaximumSpawnRate),
            level
        );

        return Mathf.Lerp(
            startingSpawnInterval,
            minimumSpawnInterval,
            progress
        );
    }

    public float GetHealthMultiplier(int level, int sections)
    {
        float levelMultiplier = Mathf.Pow(
            1f + healthIncreasePerLevel,
            Mathf.Max(0, level - 1)
        );

        float sectionMultiplier =
            1f + Mathf.Max(0, sections) * healthIncreasePerSection;

        return levelMultiplier * sectionMultiplier;
    }

    private void CacheAvailableDebris()
    {
        availableDebris.Clear();
        totalSpawnWeight = 0f;

        if (debrisDatas == null)
            return;

        foreach (DebrisData data in debrisDatas)
        {
            if (data == null || data.prefab == null)
                continue;

            availableDebris.Add(data);
            totalSpawnWeight += Mathf.Max(0f, data.spawnWeight);
        }
    }

    private void CacheValidSpawnAreas()
    {
        validSpawnAreas.Clear();

        if (spawnAreas == null)
            return;

        foreach (SpawnArea area in spawnAreas)
        {
            if (area != null)
                validSpawnAreas.Add(area);
        }
    }

    private SpawnArea GetRandomSpawnArea()
    {
        if (validSpawnAreas.Count == 0)
            return null;

        return validSpawnAreas[
            Random.Range(0, validSpawnAreas.Count)
        ];
    }

    private void SpawnInitialDebris()
    {
        for (int i = 0; i < initialDebrisCount; i++)
        {
            SpawnArea area = GetRandomSpawnArea();

            if (area == null)
                return;

            float topY =
                area.transform.position.y + initialSpawnTopOffset;

            Vector3 spawnPos = area.GetRandomPositionInRange(
                initialSpawnBottomY,
                topY
            );

            SpawnDebrisAt(spawnPos);
        }
    }

    public void RespawnInitialDebris()
    {
        RefreshCachedValues();
        SpawnInitialDebris();
    }

    private void SpawnDebris()
    {
        SpawnArea area = GetRandomSpawnArea();

        if (area == null)
            return;

        SpawnDebrisAt(area.GetRandomPosition());
    }

    private void SpawnDebrisAt(Vector3 spawnPos)
    {
        DebrisData data = ChooseDebrisData();

        if (data == null)
            return;

        if (ObjectPoolManager.Instance == null)
            return;

        GameObject debrisObj = ObjectPoolManager.Instance.GetObject(
            data.prefab,
            spawnPos,
            Quaternion.identity
        );

        if (debrisObj == null)
            return;

        DebrisSetup setup = debrisObj.GetComponent<DebrisSetup>();

        if (setup != null)
        {
            setup.Initialize(data, cachedHealthMultiplier);
        }
        else
        {
            Debug.LogWarning(
                $"Debris prefab '{data.prefab.name}' is missing DebrisSetup.",
                debrisObj
            );
        }
    }

    private DebrisData ChooseDebrisData()
    {
        if (availableDebris.Count == 0)
            return null;

        if (totalSpawnWeight <= 0f)
        {
            return availableDebris[
                Random.Range(0, availableDebris.Count)
            ];
        }

        float roll = Random.Range(0f, totalSpawnWeight);

        foreach (DebrisData data in availableDebris)
        {
            roll -= Mathf.Max(0f, data.spawnWeight);

            if (roll <= 0f)
                return data;
        }

        return availableDebris[availableDebris.Count - 1];
    }

    public void SetSpawningEnabled(bool enabled)
    {
        isSpawningEnabled = enabled;
    }

    public void RegisterDebris(Debris debris)
    {
        if (debris != null)
            activeDebris.Add(debris);
    }

    public void UnregisterDebris(Debris debris)
    {
        if (debris != null)
            activeDebris.Remove(debris);
    }

    public void ClearAllDebris()
    {
        debrisClearBuffer.Clear();

        foreach (Debris debris in activeDebris)
        {
            if (debris != null && debris.gameObject.activeInHierarchy)
                debrisClearBuffer.Add(debris);
        }

        foreach (Debris debris in debrisClearBuffer)
        {
            if (debris == null)
                continue;

            PooledObject pooled = debris.GetComponent<PooledObject>();

            if (pooled != null)
                pooled.ReturnToPool();
            else
                ObjectPoolManager.Instance?.ReturnObject(debris.gameObject);
        }

        debrisClearBuffer.Clear();
    }

    public void SpawnResourceDebrisAt(
        Vector3 spawnPosition,
        float healthMultiplier)
    {
        DebrisData data = ChooseDebrisData();

        if (data == null)
            return;

        GameObject debrisObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.GetObject(
                data.prefab,
                spawnPosition,
                Quaternion.identity
            )
            : Instantiate(
                data.prefab,
                spawnPosition,
                Quaternion.identity
            );

        if (debrisObj == null)
            return;

        DebrisSetup setup = debrisObj.GetComponent<DebrisSetup>();

        if (setup != null)
        {
            setup.Initialize(data, healthMultiplier);
        }
        else
        {
            Debug.LogWarning(
                $"Debris prefab '{data.prefab.name}' is missing DebrisSetup.",
                debrisObj
            );
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}