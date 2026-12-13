using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance { get; private set; }

    [Header("Enemy Data")]
    [SerializeField] private EnemyData[] enemies;

    [Header("Spawn Areas")]
    [SerializeField] private SpawnArea[] spawnAreas;

    [Header("Tower")]
    [SerializeField] private TowerBuilding tower;

    [Header("Spawn Rate Settings")]
    [SerializeField, Min(0.1f)] private float baseSpawnInterval = 13f;
    [SerializeField, Min(0.1f)] private float minSpawnInterval = 2f;
    [SerializeField, Min(0f)] private float spawnIntervalReductionPerLevel = 0.75f;

    [Header("Health Scaling")]
    [SerializeField, Min(0f)] private float healthGrowthPerLevel = 0.16f;
    [SerializeField, Min(0f)] private float healthIncreasePerSection = 0.08f;

    [Header("Damage Scaling")]
    [SerializeField, Min(0f)] private float damageGrowthPerLevel = 0.12f;
    [SerializeField, Min(0f)] private float damageIncreasePerSection = 0.03f;

    [Header("Enemy Swarm Event")]
    [SerializeField] private bool enableSwarmEvent = true;
    [SerializeField, Min(1f)] private float minSwarmInterval = 60f;
    [SerializeField, Min(1f)] private float maxSwarmInterval = 120f;
    [SerializeField, Range(0f, 1f)] private float swarmTriggerChance = 1f;
    [SerializeField, Min(1)] private int minSwarmCount = 5;
    [SerializeField, Min(1)] private int maxSwarmCount = 10;
    [SerializeField, Min(0.01f)] private float minSwarmStaggerDelay = 0.15f;
    [SerializeField, Min(0.01f)] private float maxSwarmStaggerDelay = 0.4f;

    [Header("Swarm Level Scaling")]
    [SerializeField, Min(0f)] private float minSwarmIncreasePerLevel = 0.5f;
    [SerializeField, Min(0f)] private float maxSwarmIncreasePerLevel = 0.5f;
    [Tooltip("Maximum swarm count cap (0 = no cap).")]
    [SerializeField, Min(0)] private int maxSwarmCap = 0;

    [Header("Swarm Feedback")]
    [SerializeField] private string swarmAlertMessage = "An enemy swarm is approaching!";
    [SerializeField] private string swarmSfxName = "";
    [SerializeField, Range(0f, 1f)] private float swarmSfxVolume = 0.6f;
    [SerializeField, Range(0, 255)] private int swarmSfxPriority = 45;

    private readonly List<EnemyData> availableEnemies = new();
    private readonly List<SpawnArea> validSpawnAreas = new();
    private readonly HashSet<EnemySetup> activeHordeEnemies = new();
    private float totalSpawnWeight;
    private bool isHordeActive;
    private float spawnTimer;
    private float nextSwarmTimer;
    private Coroutine activeSwarmCoroutine;

    private float cachedDifficulty = -1f;
    private float cachedSpawnInterval;

    private const float CooldownAfterOtherEvent = 15f;

    public bool IsSwarmEnabled => enableSwarmEvent;
    public bool IsSwarmActive => activeSwarmCoroutine != null;

    private bool IsBossBlocking =>
        AbyssManager.Instance != null &&
        (AbyssManager.Instance.IsBossEventActive ||
         AbyssManager.Instance.IsBossCountdownActive);

    private bool IsOtherEventActive =>
        UpdraftSpawner.Instance != null &&
        UpdraftSpawner.Instance.IsEventActive;

    public void DelayNextSwarmIfSoon(float minDelay)
    {
        if (nextSwarmTimer < minDelay)
            nextSwarmTimer = minDelay;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        CacheAvailableEnemies();
        CacheValidSpawnAreas();
    }

    public void RegisterEnemy(EnemySetup enemy)
    {
        if (enemy != null && enemy.IsHordeEnemy)
            activeHordeEnemies.Add(enemy);
    }

    public void UnregisterEnemy(EnemySetup enemy)
    {
        if (enemy != null)
            activeHordeEnemies.Remove(enemy);
    }

    private void Start()
    {
        RefreshDifficulty();
        ScheduleNextSwarm();

        if (SaveSystem.LoadedData != null)
            StartCoroutine(RestoreSavedEnemies());
    }

    private void Update()
    {
        if (!isHordeActive)
        {
            spawnTimer = 0f;
            CancelActiveSwarm();
            return;
        }

        if (tower == null || tower.Sections.Count == 0)
        {
            spawnTimer = 0f;
            CancelActiveSwarm();
            return;
        }

        RefreshDifficulty();

        float spawnRateMultiplier =
            TowerUtilities.Instance != null &&
            TowerUtilities.Instance.IsBoredomActive
                ? Mathf.Max(0.1f, TowerUtilities.Instance.BoredomSpawnRateMultiplier)
                : 1f;

        spawnTimer += Time.deltaTime * spawnRateMultiplier;

        while (spawnTimer >= cachedSpawnInterval)
        {
            spawnTimer -= cachedSpawnInterval;
            SpawnHordeEnemy(cachedDifficulty);
        }

        UpdateSwarmTimer();
    }

    private void UpdateSwarmTimer()
    {
        if (!enableSwarmEvent)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
        {
            return;
        }

        if (IsBossBlocking)
        {
            CancelActiveSwarm();
            return;
        }

        if (activeSwarmCoroutine != null)
            return;

        if (IsOtherEventActive)
        {
            DelayNextSwarmIfSoon(CooldownAfterOtherEvent);
            return;
        }

        nextSwarmTimer -= Time.deltaTime;

        if (nextSwarmTimer <= 0f)
        {
            ScheduleNextSwarm();

            if (swarmTriggerChance >= 1f || Random.value <= swarmTriggerChance)
                TriggerSwarmEvent();
        }
    }

    [ContextMenu("Trigger Enemy Swarm Now")]
    public void TriggerSwarmEvent()
    {
        if (!Application.isPlaying ||
            !isHordeActive ||
            IsBossBlocking ||
            IsOtherEventActive ||
            tower == null ||
            tower.Sections.Count == 0 ||
            availableEnemies.Count == 0 ||
            validSpawnAreas.Count == 0)
        {
            return;
        }

        CancelActiveSwarm();
        UpdraftSpawner.Instance?.DelayNextEventIfSoon(CooldownAfterOtherEvent);
        activeSwarmCoroutine = StartCoroutine(SwarmBurstRoutine());
    }

    private IEnumerator SwarmBurstRoutine()
    {
        if (!string.IsNullOrEmpty(swarmAlertMessage))
            TextPopup.Instance?.ShowPopup(swarmAlertMessage);

        if (!string.IsNullOrEmpty(swarmSfxName))
        {
            SoundFXManager.Instance?.PlaySound(
                swarmSfxName,
                swarmSfxVolume,
                0.1f,
                swarmSfxPriority
            );
        }

        int level = PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.EffectiveLevel
            : 1;

        GetSwarmCountRange(level, out int minCount, out int maxCount);
        int spawnCount = Random.Range(minCount, maxCount + 1);

        float minDelay = Mathf.Min(minSwarmStaggerDelay, maxSwarmStaggerDelay);
        float maxDelay = Mathf.Max(minSwarmStaggerDelay, maxSwarmStaggerDelay);

        for (int i = 0; i < spawnCount; i++)
        {
            if (!isHordeActive || IsBossBlocking || tower == null || tower.Sections.Count == 0)
                break;

            RefreshDifficulty();
            SpawnHordeEnemy(cachedDifficulty);

            if (i < spawnCount - 1)
            {
                float delay = Random.Range(minDelay, maxDelay);
                yield return new WaitForSeconds(delay);
            }
        }

        activeSwarmCoroutine = null;
        UpdraftSpawner.Instance?.DelayNextEventIfSoon(CooldownAfterOtherEvent);
    }

    public void GetSwarmCountRange(int level, out int minCount, out int maxCount)
    {
        int bonusLevels = Mathf.Max(0, level - 1);

        int scaledMin = minSwarmCount + Mathf.FloorToInt(bonusLevels * minSwarmIncreasePerLevel);
        int scaledMax = maxSwarmCount + Mathf.FloorToInt(bonusLevels * maxSwarmIncreasePerLevel);

        minCount = Mathf.Min(scaledMin, scaledMax);
        maxCount = Mathf.Max(scaledMin, scaledMax);

        if (maxSwarmCap > 0)
        {
            minCount = Mathf.Min(minCount, maxSwarmCap);
            maxCount = Mathf.Min(maxCount, maxSwarmCap);
        }

        minCount = Mathf.Max(1, minCount);
        maxCount = Mathf.Max(minCount, maxCount);
    }

    private void ScheduleNextSwarm()
    {
        float minInterval = Mathf.Min(minSwarmInterval, maxSwarmInterval);
        float maxInterval = Mathf.Max(minSwarmInterval, maxSwarmInterval);
        nextSwarmTimer = Random.Range(minInterval, maxInterval);
    }

    private void CancelActiveSwarm()
    {
        if (activeSwarmCoroutine == null)
            return;

        StopCoroutine(activeSwarmCoroutine);
        activeSwarmCoroutine = null;
        UpdraftSpawner.Instance?.DelayNextEventIfSoon(CooldownAfterOtherEvent);
    }

    private void RefreshDifficulty()
    {
        float difficulty = PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.EffectiveLevel
            : 1f;

        if (Mathf.Approximately(difficulty, cachedDifficulty))
            return;

        cachedDifficulty = difficulty;

        cachedSpawnInterval = GetSpawnInterval(difficulty);
    }

    public float GetSpawnInterval(float level)
    {
        return Mathf.Max(
            minSpawnInterval,
            baseSpawnInterval - (level * spawnIntervalReductionPerLevel)
        );
    }

    public float GetHealthMultiplier(float level)
    {
        return GetHealthMultiplier(level, GetTowerSectionCount());
    }

    public float GetHealthMultiplier(float level, int sections)
    {
        float levelMultiplier = Mathf.Pow(
            1f + healthGrowthPerLevel,
            Mathf.Max(0f, level - 1f)
        );

        float sectionMultiplier =
            1f + Mathf.Max(0, sections) * healthIncreasePerSection;

        return levelMultiplier * sectionMultiplier;
    }

    private int GetTowerSectionCount()
    {
        TowerBuilding targetTower = tower != null ? tower : TowerBuilding.Instance;
        return targetTower != null ? targetTower.Sections.Count : 0;
    }

    public float GetDamageMultiplier(float level)
    {
        return GetDamageMultiplier(level, GetTowerSectionCount());
    }

    public float GetDamageMultiplier(float level, int sections)
    {
        float levelMultiplier = Mathf.Pow(
            1f + damageGrowthPerLevel,
            Mathf.Max(0f, level - 1f)
        );

        float sectionMultiplier =
            1f + Mathf.Max(0, sections) * damageIncreasePerSection;

        return levelMultiplier * sectionMultiplier;
    }

    public float CurrentHealthMultiplier
    {
        get
        {
            RefreshDifficulty();
            return GetHealthMultiplier(cachedDifficulty);
        }
    }

    public float CurrentDamageMultiplier
    {
        get
        {
            RefreshDifficulty();
            return GetDamageMultiplier(cachedDifficulty);
        }
    }

    public EnemyData PickRandomEnemyData()
    {
        return GetRandomEnemyData();
    }

    public TowerSection PickRandomTowerTarget()
    {
        return FindTarget(Vector3.zero);
    }

    private void OnValidate()
    {
        cachedDifficulty = -1f;
    }

    private void CacheAvailableEnemies()
    {
        availableEnemies.Clear();
        totalSpawnWeight = 0f;

        if (enemies == null)
            return;

        foreach (EnemyData data in enemies)
        {
            if (data != null && data.prefab != null)
            {
                availableEnemies.Add(data);
                totalSpawnWeight += Mathf.Max(0f, data.spawnWeight);
            }
        }
    }

    private EnemyData GetRandomEnemyData()
    {
        if (availableEnemies.Count == 0)
            return null;

        if (totalSpawnWeight <= 0f)
            return availableEnemies[Random.Range(0, availableEnemies.Count)];

        float roll = Random.Range(0f, totalSpawnWeight);
        float cumulative = 0f;

        for (int i = 0; i < availableEnemies.Count; i++)
        {
            EnemyData candidate = availableEnemies[i];
            float weight = Mathf.Max(0f, candidate.spawnWeight);

            if (weight <= 0f)
                continue;

            cumulative += weight;

            if (roll <= cumulative)
                return candidate;
        }

        return availableEnemies[availableEnemies.Count - 1];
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

    private TowerSection FindTarget(Vector3 enemyPosition)
    {
        if (tower == null || tower.Sections.Count == 0)
            return null;

        TowerSection selected = null;
        int activeCount = 0;

        for (int i = 0; i < tower.Sections.Count; i++)
        {
            TowerSection section = tower.Sections[i];

            if (section == null || !section.gameObject.activeInHierarchy)
                continue;

            activeCount++;

            if (Random.Range(0, activeCount) == 0)
                selected = section;
        }

        return selected;
    }

    private void SpawnHordeEnemy(float difficulty)
    {
        if (availableEnemies.Count == 0 || validSpawnAreas.Count == 0)
            return;

        EnemyData data = GetRandomEnemyData();

        if (data == null)
            return;

        SpawnArea area = validSpawnAreas[
            Random.Range(0, validSpawnAreas.Count)
        ];

        Vector3 spawnPosition = area.GetRandomPosition();

        GameObject enemyObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.GetObject(
                data.prefab,
                spawnPosition,
                Quaternion.identity)
            : Instantiate(data.prefab, spawnPosition, Quaternion.identity);

        if (enemyObj == null)
            return;

        TowerSection target = FindTarget(spawnPosition);

        EnemySetup setup = enemyObj.GetComponent<EnemySetup>();

        if (setup != null)
        {
            setup.Initialize(
                data,
                target,
                true,
                GetHealthMultiplier(difficulty),
                GetDamageMultiplier(difficulty)
            );
        }
    }

    public List<HordeEnemySaveData> CreateSaveData()
    {
        List<HordeEnemySaveData> saveData = new();

        foreach (EnemySetup setup in activeHordeEnemies)
        {
            if (setup == null ||
                !setup.IsHordeEnemy ||
                setup.EnemyData == null)
                continue;

            AttackableHealth health =
                setup.GetComponent<AttackableHealth>();

            if (health == null || !health.IsAlive)
                continue;

            saveData.Add(new HordeEnemySaveData
            {
                enemyDataName = setup.EnemyData.name,
                position = setup.transform.position,
                rotation = setup.transform.rotation,
                maxHealth = health.MaxHealth,
                currentHealth = health.CurrentHealth
            });
        }

        return saveData;
    }

    private IEnumerator RestoreSavedEnemies()
    {
        // Wait until the tower has finished restoring.
        yield return null;

        if (SaveSystem.LoadedData == null)
            yield break;

        List<HordeEnemySaveData> savedEnemies =
            SaveSystem.LoadedData.hordeEnemies;

        if (savedEnemies == null || savedEnemies.Count == 0)
            yield break;

        foreach (HordeEnemySaveData savedEnemy in savedEnemies)
        {
            if (savedEnemy == null)
                continue;

            EnemyData data = FindEnemyData(savedEnemy.enemyDataName);

            if (data == null)
            {
                Debug.LogWarning(
                    $"Could not restore enemy: {savedEnemy.enemyDataName}"
                );
                continue;
            }

            GameObject enemyObj = ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    data.prefab,
                    savedEnemy.position,
                    savedEnemy.rotation)
                : Instantiate(
                    data.prefab,
                    savedEnemy.position,
                    savedEnemy.rotation);

            if (enemyObj == null)
                continue;

            TowerSection target = FindTarget(savedEnemy.position);

            EnemySetup setup = enemyObj.GetComponent<EnemySetup>();

            if (setup != null)
                setup.Initialize(data, target, true, 1f, CurrentDamageMultiplier);

            AttackableHealth health =
                enemyObj.GetComponent<AttackableHealth>();

            if (health != null)
            {
                health.RestoreSavedHealth(
                    savedEnemy.maxHealth,
                    savedEnemy.currentHealth
                );
            }
        }
    }

    private EnemyData FindEnemyData(string dataName)
    {
        if (string.IsNullOrEmpty(dataName))
            return null;

        foreach (EnemyData data in availableEnemies)
        {
            if (data.name == dataName)
                return data;
        }

        return null;
    }

    public void SetHordeActive(bool active)
    {
        isHordeActive = active;
        spawnTimer = 0f;

        if (!active)
            CancelActiveSwarm();
    }

    private void OnDisable()
    {
        CancelActiveSwarm();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}