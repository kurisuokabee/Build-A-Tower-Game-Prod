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

    private readonly List<EnemyData> availableEnemies = new();
    private readonly List<SpawnArea> validSpawnAreas = new();
    private readonly HashSet<EnemySetup> activeHordeEnemies = new();
    private bool isHordeActive;
    private float spawnTimer;

    private float cachedDifficulty = -1f;
    private float cachedSpawnInterval;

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

        if (SaveSystem.LoadedData != null)
            StartCoroutine(RestoreSavedEnemies());
    }

    private void Update()
    {
        if (!isHordeActive)
        {
            spawnTimer = 0f;
            return;
        }

        if (tower == null || tower.Sections.Count == 0)
        {
            spawnTimer = 0f;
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
    }

    private void RefreshDifficulty()
    {
        float difficulty = PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.Level
            : 1f;

        if (Mathf.Approximately(difficulty, cachedDifficulty))
            return;

        cachedDifficulty = difficulty;

        cachedSpawnInterval = Mathf.Max(
            2f,
            13f - (difficulty * 0.75f)
        );
    }

    private void CacheAvailableEnemies()
    {
        availableEnemies.Clear();

        if (enemies == null)
            return;

        foreach (EnemyData data in enemies)
        {
            if (data != null && data.prefab != null)
                availableEnemies.Add(data);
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

    private TowerSection FindTarget(Vector3 enemyPosition)
    {
        if (tower == null || tower.Sections.Count == 0)
            return null;

        TowerSection closest = null;
        float closestDistance = float.MaxValue;

        foreach (TowerSection section in tower.Sections)
        {
            if (section == null || !section.gameObject.activeInHierarchy)
                continue;

            float distance =
                (section.transform.position - enemyPosition).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = section;
            }
        }

        return closest;
    }

    private void SpawnHordeEnemy(float difficulty)
    {
        if (availableEnemies.Count == 0 || validSpawnAreas.Count == 0)
            return;

        EnemyData data = availableEnemies[
            Random.Range(0, availableEnemies.Count)
        ];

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

        AttackableHealth health =
            enemyObj.GetComponent<AttackableHealth>();

        if (health != null)
        {
            float scaledHealth = health.MaxHealth *
                (1f + difficulty / 2f * 0.15f);

            health.InitializeHealth(scaledHealth);
        }

        TowerSection target = FindTarget(spawnPosition);

        EnemySetup setup = enemyObj.GetComponent<EnemySetup>();

        if (setup != null)
            setup.Initialize(data, target, true);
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
                setup.Initialize(data, target, true);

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
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}