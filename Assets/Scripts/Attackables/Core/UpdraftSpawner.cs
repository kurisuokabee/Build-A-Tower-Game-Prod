using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UpdraftSpawner : MonoBehaviour
{
    public static UpdraftSpawner Instance { get; private set; }

    [Header("Spawn Areas (Below Tower)")]
    [SerializeField] private SpawnArea[] spawnAreas;

    [Header("References (Optional)")]
    [SerializeField] private TowerBuilding tower;

    [Header("Custom Spawn Pools (Optional - falls back to Debris/Enemy Spawners)")]
    [SerializeField] private DebrisData[] debrisDatas;
    [SerializeField] private EnemyData[] enemyDatas;

    [Header("Event Timing")]
    [SerializeField, Min(1f)] private float minEventInterval = 60f;
    [SerializeField, Min(1f)] private float maxEventInterval = 90f;
    [SerializeField, Range(0f, 1f)] private float eventTriggerChance = 1f;

    [Header("Burst Settings")]
    [SerializeField, Min(1)] private int minBurstCount = 8;
    [SerializeField, Min(1)] private int maxBurstCount = 15;
    [SerializeField, Range(0f, 1f)] private float enemySpawnChance = 0.2f;
    [SerializeField, Min(0.01f)] private float minStaggerDelay = 0.08f;
    [SerializeField, Min(0.01f)] private float maxStaggerDelay = 0.22f;

    [Header("Level Scaling")]
    [SerializeField, Min(0f)] private float minBurstIncreasePerLevel = 1f;
    [SerializeField, Min(0f)] private float maxBurstIncreasePerLevel = 1f;
    [Tooltip("Maximum burst count cap (0 = no cap).")]
    [SerializeField, Min(0)] private int maxBurstCap = 0;

    [Header("Updraft Launch Physics")]
    [SerializeField, Min(1f)] private float minLaunchSpeed = 14f;
    [SerializeField, Min(1f)] private float maxLaunchSpeed = 20f;
    [SerializeField, Min(0f)] private float horizontalSpread = 2.5f;
    [SerializeField, Min(0.5f)] private float updraftGravity = 14f;
    [SerializeField, Min(0f)] private float horizontalDrag = 1.5f;

    [Header("Feedback")]
    [SerializeField] private string alertMessage = "An updraft is rising!";
    [SerializeField] private string updraftSfxName = "Updraft";
    [SerializeField, Range(0f, 1f)] private float updraftSfxVolume = 0.6f;
    [SerializeField, Range(0, 255)] private int updraftSfxPriority = 45;

    private readonly List<SpawnArea> validSpawnAreas = new();
    private readonly List<DebrisData> customDebris = new();
    private readonly List<EnemyData> customEnemies = new();

    private float customDebrisTotalWeight;
    private float customEnemiesTotalWeight;

    private const float CooldownAfterOtherEvent = 15f;

    private float nextEventTimer;
    private Coroutine activeBurstCoroutine;

    public bool IsEventActive => activeBurstCoroutine != null;

    private bool IsBossBlocking =>
        AbyssManager.Instance != null &&
        (AbyssManager.Instance.IsBossEventActive ||
         AbyssManager.Instance.IsBossCountdownActive);

    private bool IsOtherEventActive =>
        EnemySpawner.Instance != null &&
        EnemySpawner.Instance.IsSwarmActive;

    public void DelayNextEventIfSoon(float minDelay)
    {
        if (nextEventTimer < minDelay)
            nextEventTimer = minDelay;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        CacheSpawnAreas();
        CacheCustomPools();
    }

    private void Start()
    {
        if (tower == null)
            tower = TowerBuilding.Instance;

        ScheduleNextEvent();
    }

    private void Update()
    {
        if (validSpawnAreas.Count == 0)
            return;

        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
        {
            return;
        }

        if (IsBossBlocking)
        {
            CancelActiveBurst();
            return;
        }

        if (activeBurstCoroutine != null)
            return;

        if (IsOtherEventActive)
        {
            DelayNextEventIfSoon(CooldownAfterOtherEvent);
            return;
        }

        nextEventTimer -= Time.deltaTime;

        if (nextEventTimer <= 0f)
        {
            ScheduleNextEvent();

            if (eventTriggerChance >= 1f || Random.value <= eventTriggerChance)
                TriggerUpdraftEvent();
        }
    }

    [ContextMenu("Trigger Updraft Now")]
    public void TriggerUpdraftEvent()
    {
        if (!Application.isPlaying || validSpawnAreas.Count == 0 || IsBossBlocking || IsOtherEventActive)
            return;

        CancelActiveBurst();
        EnemySpawner.Instance?.DelayNextSwarmIfSoon(CooldownAfterOtherEvent);
        activeBurstCoroutine = StartCoroutine(UpdraftBurstRoutine());
    }

    private IEnumerator UpdraftBurstRoutine()
    {
        if (!string.IsNullOrEmpty(alertMessage))
            TextPopup.Instance?.ShowPopup(alertMessage);

        if (!string.IsNullOrEmpty(updraftSfxName))
        {
            SoundFXManager.Instance?.PlaySound(
                updraftSfxName,
                updraftSfxVolume,
                0.1f,
                updraftSfxPriority
            );
        }

        int level = PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.EffectiveLevel
            : 1;

        GetBurstCountRange(level, out int minCount, out int maxCount);
        int spawnCount = Random.Range(minCount, maxCount + 1);

        float minDelay = Mathf.Min(minStaggerDelay, maxStaggerDelay);
        float maxDelay = Mathf.Max(minStaggerDelay, maxStaggerDelay);

        for (int i = 0; i < spawnCount; i++)
        {
            if (IsBossBlocking)
                break;

            SpawnSingleUpdraftEntity();

            if (i < spawnCount - 1)
            {
                float delay = Random.Range(minDelay, maxDelay);
                yield return new WaitForSeconds(delay);
            }
        }

        activeBurstCoroutine = null;
        EnemySpawner.Instance?.DelayNextSwarmIfSoon(CooldownAfterOtherEvent);
    }

    private void SpawnSingleUpdraftEntity()
    {
        SpawnArea area = validSpawnAreas[Random.Range(0, validSpawnAreas.Count)];

        if (area == null)
            return;

        Vector3 spawnPos = area.GetRandomPosition();

        bool canSpawnEnemy = HasTowerSections() && enemySpawnChance > 0f;
        bool spawnEnemy = canSpawnEnemy && Random.value < enemySpawnChance;

        if (spawnEnemy)
        {
            if (!TrySpawnEnemy(spawnPos))
                TrySpawnDebris(spawnPos);
        }
        else
        {
            TrySpawnDebris(spawnPos);
        }
    }

    private bool TrySpawnDebris(Vector3 spawnPos)
    {
        DebrisData data = ChooseDebrisData();

        if (data == null || data.prefab == null)
            return false;

        GameObject debrisObj = SpawnPooledOrInstantiate(data.prefab, spawnPos);

        if (debrisObj == null)
            return false;

        float healthMultiplier = DebrisSpawner.Instance != null
            ? DebrisSpawner.Instance.CurrentHealthMultiplier
            : 1f;

        DebrisSetup setup = debrisObj.GetComponent<DebrisSetup>();

        if (setup != null)
            setup.Initialize(data, healthMultiplier);

        LaunchEntity(debrisObj);
        return true;
    }

    private bool TrySpawnEnemy(Vector3 spawnPos)
    {
        EnemyData data = ChooseEnemyData();

        if (data == null || data.prefab == null)
            return false;

        TowerSection target = FindRandomTowerTarget();

        if (target == null)
            return false;

        GameObject enemyObj = SpawnPooledOrInstantiate(data.prefab, spawnPos);

        if (enemyObj == null)
            return false;

        float healthMultiplier = EnemySpawner.Instance != null
            ? EnemySpawner.Instance.CurrentHealthMultiplier
            : 1f;

        float damageMultiplier = EnemySpawner.Instance != null
            ? EnemySpawner.Instance.CurrentDamageMultiplier
            : 1f;

        EnemySetup setup = enemyObj.GetComponent<EnemySetup>();

        if (setup != null)
            setup.Initialize(data, target, true, healthMultiplier, damageMultiplier);

        LaunchEntity(enemyObj);
        return true;
    }

    private void LaunchEntity(GameObject obj)
    {
        if (obj == null)
            return;

        UpdraftLaunch launcher = obj.GetComponent<UpdraftLaunch>();

        if (launcher == null)
            launcher = obj.AddComponent<UpdraftLaunch>();

        float minSpeed = Mathf.Min(minLaunchSpeed, maxLaunchSpeed);
        float maxSpeed = Mathf.Max(minLaunchSpeed, maxLaunchSpeed);

        Vector2 velocity = new Vector2(
            Random.Range(-horizontalSpread, horizontalSpread),
            Random.Range(minSpeed, maxSpeed)
        );

        launcher.Launch(velocity, updraftGravity, horizontalDrag);
    }

    private GameObject SpawnPooledOrInstantiate(GameObject prefab, Vector3 position)
    {
        return ObjectPoolManager.Instance != null
            ? ObjectPoolManager.Instance.GetObject(prefab, position, Quaternion.identity)
            : Instantiate(prefab, position, Quaternion.identity);
    }

    private bool HasTowerSections()
    {
        if (tower == null)
            tower = TowerBuilding.Instance;

        return tower != null && tower.Sections.Count > 0;
    }

    private TowerSection FindRandomTowerTarget()
    {
        if (EnemySpawner.Instance != null)
            return EnemySpawner.Instance.PickRandomTowerTarget();

        if (tower == null)
            tower = TowerBuilding.Instance;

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

    private DebrisData ChooseDebrisData()
    {
        if (customDebris.Count > 0)
        {
            if (customDebrisTotalWeight <= 0f)
                return customDebris[Random.Range(0, customDebris.Count)];

            float roll = Random.Range(0f, customDebrisTotalWeight);

            for (int i = 0; i < customDebris.Count; i++)
            {
                roll -= Mathf.Max(0f, customDebris[i].spawnWeight);

                if (roll <= 0f)
                    return customDebris[i];
            }

            return customDebris[customDebris.Count - 1];
        }

        return DebrisSpawner.Instance != null
            ? DebrisSpawner.Instance.PickRandomDebrisData()
            : null;
    }

    private EnemyData ChooseEnemyData()
    {
        if (customEnemies.Count > 0)
        {
            if (customEnemiesTotalWeight <= 0f)
                return customEnemies[Random.Range(0, customEnemies.Count)];

            float roll = Random.Range(0f, customEnemiesTotalWeight);

            for (int i = 0; i < customEnemies.Count; i++)
            {
                roll -= Mathf.Max(0f, customEnemies[i].spawnWeight);

                if (roll <= 0f)
                    return customEnemies[i];
            }

            return customEnemies[customEnemies.Count - 1];
        }

        return EnemySpawner.Instance != null
            ? EnemySpawner.Instance.PickRandomEnemyData()
            : null;
    }

    public void GetBurstCountRange(int level, out int minCount, out int maxCount)
    {
        int bonusLevels = Mathf.Max(0, level - 1);

        int scaledMin = minBurstCount + Mathf.FloorToInt(bonusLevels * minBurstIncreasePerLevel);
        int scaledMax = maxBurstCount + Mathf.FloorToInt(bonusLevels * maxBurstIncreasePerLevel);

        minCount = Mathf.Min(scaledMin, scaledMax);
        maxCount = Mathf.Max(scaledMin, scaledMax);

        if (maxBurstCap > 0)
        {
            minCount = Mathf.Min(minCount, maxBurstCap);
            maxCount = Mathf.Min(maxCount, maxBurstCap);
        }

        minCount = Mathf.Max(1, minCount);
        maxCount = Mathf.Max(minCount, maxCount);
    }

    private void ScheduleNextEvent()
    {
        float minInterval = Mathf.Min(minEventInterval, maxEventInterval);
        float maxInterval = Mathf.Max(minEventInterval, maxEventInterval);
        nextEventTimer = Random.Range(minInterval, maxInterval);
    }

    private void CancelActiveBurst()
    {
        if (activeBurstCoroutine == null)
            return;

        StopCoroutine(activeBurstCoroutine);
        activeBurstCoroutine = null;
        EnemySpawner.Instance?.DelayNextSwarmIfSoon(CooldownAfterOtherEvent);
    }

    private void CacheSpawnAreas()
    {
        validSpawnAreas.Clear();

        if (spawnAreas == null)
            return;

        for (int i = 0; i < spawnAreas.Length; i++)
        {
            if (spawnAreas[i] != null)
                validSpawnAreas.Add(spawnAreas[i]);
        }
    }

    private void CacheCustomPools()
    {
        customDebris.Clear();
        customDebrisTotalWeight = 0f;

        if (debrisDatas != null)
        {
            for (int i = 0; i < debrisDatas.Length; i++)
            {
                if (debrisDatas[i] != null && debrisDatas[i].prefab != null)
                {
                    customDebris.Add(debrisDatas[i]);
                    customDebrisTotalWeight += Mathf.Max(0f, debrisDatas[i].spawnWeight);
                }
            }
        }

        customEnemies.Clear();
        customEnemiesTotalWeight = 0f;

        if (enemyDatas != null)
        {
            for (int i = 0; i < enemyDatas.Length; i++)
            {
                if (enemyDatas[i] != null && enemyDatas[i].prefab != null)
                {
                    customEnemies.Add(enemyDatas[i]);
                    customEnemiesTotalWeight += Mathf.Max(0f, enemyDatas[i].spawnWeight);
                }
            }
        }
    }

    private void OnDisable()
    {
        CancelActiveBurst();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
