using System.Collections.Generic;
using UnityEngine;

public class Abyss3AttackController : MonoBehaviour
{
    [Header("Minion Spawning")]
    [SerializeField] private EnemyData[] minionEnemies;
    [SerializeField, Min(0.1f)] private float minSpawnInterval = 2f;
    [SerializeField, Min(0.1f)] private float maxSpawnInterval = 4f;

    [Header("Tower")]
    [SerializeField] private TowerBuilding tower;

    private Abyss3Boss boss;
    private float spawnTimer;
    private float currentSpawnInterval;
    private readonly List<Abyss3Minion> spawnedMinions = new();

    private void Awake()
    {
        boss = GetComponent<Abyss3Boss>();

        if (tower == null)
            tower = TowerBuilding.Instance;
    }

    private void OnEnable()
    {
        if (tower == null)
            tower = TowerBuilding.Instance;

        spawnTimer = 0f;
        spawnedMinions.Clear();
        ResetSpawnTimer();
    }

    private void OnDisable()
    {
        CleanupMinions();
    }

    private void CleanupMinions()
    {
        for (int i = 0; i < spawnedMinions.Count; i++)
        {
            Abyss3Minion minion = spawnedMinions[i];

            if (minion == null || !minion.BelongsTo(boss))
                continue;

            minion.ClearBoss();

            if (!minion.gameObject.activeInHierarchy)
                continue;

            if (minion.TryGetComponent(out PooledObject pooled))
                pooled.ReturnToPool();
            else if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.ReturnObject(minion.gameObject);
            else
                minion.gameObject.SetActive(false);
        }

        spawnedMinions.Clear();
    }

    private void Update()
    {
        if (boss == null || boss.IsDefeated)
            return;

        if (minionEnemies == null || minionEnemies.Length == 0)
            return;

        spawnTimer += Time.deltaTime;

        if (spawnTimer >= currentSpawnInterval)
        {
            spawnTimer = 0f;

            SpawnMinion();
            ResetSpawnTimer();
        }
    }

    private void SpawnMinion()
    {
        EnemyData data = GetRandomMinionData();

        if (data == null || data.prefab == null)
            return;

        GameObject enemyObj = ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.GetObject(
                data.prefab,
                transform.position,
                Quaternion.identity)
            : Instantiate(data.prefab, transform.position, Quaternion.identity);

        if (enemyObj == null)
            return;
        SoundFXManager.Instance?.PlaySound("BossProjectile", 0.2f, 0.2f, 90);
        Abyss3Minion minion = enemyObj.GetComponent<Abyss3Minion>();
        
        if (minion == null)
            minion = enemyObj.AddComponent<Abyss3Minion>();

        minion.Initialize(boss);
        spawnedMinions.Add(minion);

        TowerSection target = FindTarget(enemyObj.transform.position);

        EnemySetup setup = enemyObj.GetComponent<EnemySetup>();

        if (setup != null)
            setup.Initialize(data, target);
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

    private EnemyData GetRandomMinionData()
    {
        if (minionEnemies == null || minionEnemies.Length == 0)
            return null;

        float totalWeight = 0f;

        for (int i = 0; i < minionEnemies.Length; i++)
        {
            if (minionEnemies[i] != null && minionEnemies[i].prefab != null)
                totalWeight += Mathf.Max(0f, minionEnemies[i].spawnWeight);
        }

        if (totalWeight <= 0f)
            return minionEnemies[Random.Range(0, minionEnemies.Length)];

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        for (int i = 0; i < minionEnemies.Length; i++)
        {
            EnemyData candidate = minionEnemies[i];

            if (candidate == null || candidate.prefab == null)
                continue;

            float weight = Mathf.Max(0f, candidate.spawnWeight);

            if (weight <= 0f)
                continue;

            cumulative += weight;

            if (roll <= cumulative)
                return candidate;
        }

        return minionEnemies[minionEnemies.Length - 1];
    }

    private void ResetSpawnTimer()
    {
        float min = Mathf.Min(minSpawnInterval, maxSpawnInterval);
        float max = Mathf.Max(minSpawnInterval, maxSpawnInterval);

        currentSpawnInterval = Random.Range(min, max);
    }
}