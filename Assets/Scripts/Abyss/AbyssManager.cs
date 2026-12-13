using System;
using TMPro;
using UnityEngine;
using System.Collections;

public class AbyssManager : MonoBehaviour
{
    public static AbyssManager Instance { get; private set; }

    [Header("Abyss Progression")]
    [SerializeField, Range(1, 4)] private int currentAbyssLevel = 1;
    [SerializeField] private BossData[] bossDatas;

    [Header("References")]
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private DebrisSpawner debrisSpawner;
    [SerializeField] private TowerBuilding towerBuilding;
    [SerializeField] private BossHealthBar bossHealthBar;
    [SerializeField] private TextMeshProUGUI bossNameText;

    [Header("Level 4 Win Condition")]
    [SerializeField] private float level4TargetHeight = 50f;

    [Header("Build Limits")]
    [SerializeField] private int[] buildLimits = { 5, 10, 15 };

    [Header("Build Limit Popup")]
    [SerializeField] private TextPopup buildLimitPopup;

    [Header("Boss Event UI")]
    [SerializeField] private TextMeshProUGUI bossAlertText;

    [Header("Boss Spawn Settings")]
    [SerializeField] private float bossSummonDelay = 5f;
    [SerializeField] private float bossSpawnHeightOffset = 3f;
    [SerializeField, Min(0f)] private float minBossRespawnDelay = 60f;
    [SerializeField, Min(0f)] private float maxBossRespawnDelay = 120f;

    [Header("Boss Dialogue")]
    [SerializeField] private BossDialogueController bossDialogueController;

    public bool IsBossDialoguePlaying =>
        bossDialogueController != null && bossDialogueController.IsPlaying;

    public event Action<int> OnAbyssLevelChanged;
    public event Action<float, float> OnBossTimerChanged;
    public event Action OnBossEventStarted;
    public event Action<bool> OnBossEventEnded;
    public event Action OnBuildLimitChanged;

    public bool IsBossEventActive { get; private set; }
    public bool IsBossCountdownActive => isBossCountdownActive;
    public bool IsInitialized => isInitialized;

    private bool isBossCountdownActive;

    private float bossTimer;
    private float bossTotalTime;
    private float bossRespawnCooldown;
    private bool isInitialized;
    private GameObject activeBossInstance;
    private int lastCountdownSecond;

    private Coroutine bossMusicCoroutine;
    private BossData activeBossData;
    private bool hasPlayedBossMusic;

    public int CurrentBuildLimit
    {
        get
        {
            if (currentAbyssLevel >= 4)
                return int.MaxValue;

            int index = currentAbyssLevel - 1;

            if (buildLimits == null ||
                index < 0 ||
                index >= buildLimits.Length)
                return 5;

            return buildLimits[index];
        }
    }

    public bool IsBuildLimitReached =>
        towerBuilding != null &&
        towerBuilding.Sections.Count >= CurrentBuildLimit &&
        currentAbyssLevel < 4;

    public bool CanBuildMoreSections =>
        currentAbyssLevel >= 4 ||
        towerBuilding == null ||
        towerBuilding.Sections.Count < CurrentBuildLimit;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        if (bossHealthBar != null)
            bossHealthBar.Hide();

        if (bossAlertText != null)
            bossAlertText.gameObject.SetActive(false);

        StartCoroutine(InitializeAfterTowerRestore());
    }

    private IEnumerator InitializeAfterTowerRestore()
    {
        // Wait for TowerBuilding.Start() to restore the tower.
        yield return null;

        if (SaveSystem.LoadedData != null)
        {
            RestoreAbyssLevel(
                SaveSystem.LoadedData.currentAbyssLevel
            );
        }
        else
        {
            InitializeCurrentLevel();
        }

        isInitialized = true;
        RefreshProgressUI();
    }

    private void Update()
    {
        if (!isInitialized)
            return;

        if (!IsBossEventActive &&
            !isBossCountdownActive &&
            currentAbyssLevel <= 3 &&
            towerBuilding != null &&
            towerBuilding.Sections.Count > CurrentBuildLimit)
        {
            SkipCurrentBoss();
            return;
        }

        if (bossRespawnCooldown > 0f)
        {
            bossRespawnCooldown = Mathf.Max(
                0f,
                bossRespawnCooldown - Time.deltaTime
            );
        }

        // Automatically start the boss countdown when the build limit is reached.
        if (!IsBossEventActive &&
            !isBossCountdownActive &&
            bossRespawnCooldown <= 0f &&
            IsBuildLimitReached &&
            currentAbyssLevel <= 3)
        {
            BeginBossCountdown();
        }

        // Boss summon countdown.
        if (isBossCountdownActive)
        {
            bossTimer -= Time.deltaTime;
            bossTimer = Mathf.Max(0f, bossTimer);

            int currentSecond = Mathf.CeilToInt(bossTimer);

            if (currentSecond < lastCountdownSecond && currentSecond > 0)
            {
                SoundFXManager.Instance?.PlaySound("Countdown", 0.7f, 0f, 20);
                lastCountdownSecond = currentSecond;
            }

            OnBossTimerChanged?.Invoke(bossTimer, bossTotalTime);

            if (bossTimer <= 0f)
            {
                SpawnBoss();
                return;
            }
        }

        // Active boss event timer.
        if (IsBossEventActive)
        {
            bossTimer -= Time.deltaTime;
            bossTimer = Mathf.Max(0f, bossTimer);

            OnBossTimerChanged?.Invoke(bossTimer, bossTotalTime);

            if (activeBossInstance == null ||
                !activeBossInstance.activeInHierarchy)
            {
                Debug.LogWarning("Boss became inactive. Ending boss event.");

                EndBossEvent(true);
                return;
            }

            if (bossTimer <= 0f)
            {
                EndBossEvent(false);
                return;
            }
        }

        // Level 4 win condition.
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState == GameState.Playing)
        {
            if (towerBuilding != null &&
                towerBuilding.GetTopY() >= level4TargetHeight)
            {
                if (enemySpawner != null)
                    enemySpawner.SetHordeActive(false);

                GameManager.Instance.WinGame();
            }
        }
    }

    private void SkipCurrentBoss()
    {
        int skippedLevel = currentAbyssLevel;
        int sectionCount = towerBuilding.Sections.Count;
        int requiredLimit = CurrentBuildLimit;

        Debug.Log(
            $"Skipping Boss {skippedLevel}. " +
            $"Tower sections: {sectionCount}, " +
            $"Build limit: {requiredLimit}."
        );

        currentAbyssLevel++;

        OnAbyssLevelChanged?.Invoke(currentAbyssLevel);

        if (currentAbyssLevel == 4)
        {
            if (debrisSpawner != null)
                debrisSpawner.SetSpawningEnabled(true);

            if (enemySpawner != null)
                enemySpawner.SetHordeActive(true);

            Debug.Log("All remaining bosses skipped. Level 4 Endless Horde started!");
        }

        RefreshProgressUI();
    }

    private void InitializeCurrentLevel()
    {
        if (enemySpawner != null)
            enemySpawner.SetHordeActive(true);

        if (debrisSpawner != null)
            debrisSpawner.SetSpawningEnabled(true);
    }

    private void BeginBossCountdown()
    {
        BossData data = GetCurrentBossData();

        if (data == null ||
            data.bossPrefab == null ||
            ObjectPoolManager.Instance == null)
        {
            Debug.LogWarning(
                "Cannot start boss countdown: Missing BossData or ObjectPoolManager."
            );
            return;
        }

        isBossCountdownActive = true;

        MusicManager.Instance?.StopGameplayMusic();

        bossTotalTime = Mathf.Max(0f, bossSummonDelay);
        bossTimer = bossTotalTime;
        lastCountdownSecond = Mathf.CeilToInt(bossTimer);

        if (debrisSpawner != null)
        {
            debrisSpawner.SetSpawningEnabled(false);
            debrisSpawner.ClearAllDebris();
        }

        RefreshBossUI();

        OnBossTimerChanged?.Invoke(bossTimer, bossTotalTime);

        Debug.Log(
            $"Boss for Abyss Level {currentAbyssLevel} approaching!"
        );

        if (bossTimer <= 0f)
            SpawnBoss();
    }

    private void SpawnBoss()
    {
        if (!isBossCountdownActive)
            return;

        isBossCountdownActive = false;

        BossData data = GetCurrentBossData();

        if (data == null ||
            data.bossPrefab == null ||
            ObjectPoolManager.Instance == null)
        {
            Debug.LogWarning(
                "Cannot spawn boss: Missing BossData or ObjectPoolManager."
            );

            RestoreDebris();
            RefreshProgressUI();
            MusicManager.Instance?.ResumeGameplayMusic();
            return;
        }

        IsBossEventActive = true;
        activeBossData = data;
        hasPlayedBossMusic = false;

        bossTotalTime = data.eventTimerLength;
        bossTimer = bossTotalTime;

        Vector3 spawnPos = GetBossSpawnPosition();

        activeBossInstance = ObjectPoolManager.Instance.GetObject(
            data.bossPrefab,
            spawnPos,
            Quaternion.identity
        );

        if (activeBossInstance == null)
        {
            Debug.LogWarning("Failed to spawn boss.");

            IsBossEventActive = false;
            activeBossData = null;
            hasPlayedBossMusic = false;

            RestoreDebris();
            RefreshProgressUI();
            MusicManager.Instance?.ResumeGameplayMusic();
            return;
        }

        BossController bossController =
            activeBossInstance.GetComponent<BossController>();

        if (bossController == null)
        {
            Debug.LogWarning("Boss prefab is missing BossController.");

            ObjectPoolManager.Instance.ReturnObject(activeBossInstance);
            activeBossInstance = null;

            IsBossEventActive = false;
            activeBossData = null;
            hasPlayedBossMusic = false;

            RestoreDebris();
            RefreshProgressUI();
            MusicManager.Instance?.ResumeGameplayMusic();
            return;
        }

        SoundFXManager.Instance?.PlaySound(data.spawnSFX, 0.25f, 0f, 20);
        bossController.Initialize(data);

        if (bossHealthBar != null)
            bossHealthBar.SetBoss(bossController);

        if (bossNameText != null)
            bossNameText.text = data.bossName;

        RefreshBossUI();

        OnBossTimerChanged?.Invoke(bossTimer, bossTotalTime);
        OnBossEventStarted?.Invoke();

        Debug.Log(
            $"Boss Event started for Abyss Level {currentAbyssLevel}!"
        );

        // Start dialogue, then play this boss's assigned music.
        if (bossDialogueController != null)
        {
            bossDialogueController.PlayDialogue(
                data,
                activeBossInstance.transform
            );

            if (bossDialogueController.IsPlaying)
            {
                bossMusicCoroutine = StartCoroutine(
                    PlayBossMusicAfterDialogue()
                );
            }
            else
            {
                PlayCurrentBossMusic();
            }
        }
        else
        {
            PlayCurrentBossMusic();
        }
    }

    private IEnumerator PlayBossMusicAfterDialogue()
    {
        while (bossDialogueController != null &&
               bossDialogueController.IsPlaying)
        {
            yield return null;
        }

        bossMusicCoroutine = null;

        if (IsBossEventActive)
            PlayCurrentBossMusic();
    }

    private void PlayCurrentBossMusic()
    {
        if (!IsBossEventActive ||
            activeBossData == null ||
            hasPlayedBossMusic)
            return;

        hasPlayedBossMusic = true;

        Debug.Log($"Starting boss music for {activeBossData.bossName}");

        MusicManager.Instance?.PlayBossMusic(activeBossData.bossMusic);
    }

    private void StopBossMusicCoroutine()
    {
        if (bossMusicCoroutine == null)
            return;

        StopCoroutine(bossMusicCoroutine);
        bossMusicCoroutine = null;
    }

    private void RefreshBossUI()
    {
        if (bossAlertText != null)
        {
            bossAlertText.gameObject.SetActive(isBossCountdownActive);

            if (isBossCountdownActive)
                bossAlertText.text = "SOMETHING IS APPROACHING!";
        }

        if (buildLimitPopup == null)
            return;

        if (currentAbyssLevel >= 4)
            buildLimitPopup.ShowPersistentText("Escape the abyss");
        else if (IsBossEventActive)
            buildLimitPopup.ShowPersistentText("Defeat the boss");
        else if (isBossCountdownActive)
            buildLimitPopup.HidePopup();
        else
            buildLimitPopup.ClearPersistentText();
    }

    public void ShowBuildLimitPopup()
    {
        if (buildLimitPopup == null ||
            currentAbyssLevel >= 4 ||
            IsBossEventActive ||
            isBossCountdownActive ||
            towerBuilding == null)
            return;

        int remaining = Mathf.Max(
            0,
            CurrentBuildLimit - towerBuilding.Sections.Count
        );

        buildLimitPopup.ShowConjuresRemaining(remaining);
    }

    public void RefreshProgressUI()
    {
        OnBuildLimitChanged?.Invoke();
        RefreshBossUI();
    }

    private void EndBossEvent(bool success)
    {
        if (!IsBossEventActive)
            return;

        IsBossEventActive = false;
        hasPlayedBossMusic = false;

        StopBossMusicCoroutine();

        MusicManager.Instance?.StopBossMusic();

        if (bossHealthBar != null)
            bossHealthBar.Hide();

        if (activeBossInstance != null)
        {
            if (activeBossInstance.activeInHierarchy)
            {
                PooledObject pooled =
                    activeBossInstance.GetComponent<PooledObject>();

                if (pooled != null)
                    pooled.ReturnToPool();
                else
                    ObjectPoolManager.Instance?.ReturnObject(activeBossInstance);
            }

            activeBossInstance = null;
        }

        BossData endedBossData = activeBossData;
        activeBossData = null;

        if (success)
        {
            bossRespawnCooldown = 0f;
            SoundFXManager.Instance?.PlaySound("BossVictory", 0.8f, 0f, 15);

            Debug.Log(
                $"Boss for Abyss Level {currentAbyssLevel} defeated!"
            );

            BossUnlockManager.UnlockBoss(currentAbyssLevel);

            currentAbyssLevel++;
            OnAbyssLevelChanged?.Invoke(currentAbyssLevel);

            if (currentAbyssLevel == 4)
            {
                if (debrisSpawner != null)
                    debrisSpawner.SetSpawningEnabled(true);

                if (enemySpawner != null)
                    enemySpawner.SetHordeActive(true);

                Debug.Log("Abyss Level 4 Endless Horde started!");
            }
            else
            {
                RestoreDebris();
                OnBuildLimitChanged?.Invoke();
            }

            MusicManager.Instance?.ResumeGameplayMusic();
        }
        else
        {
            SoundFXManager.Instance?.PlaySound("BossDespawn", 0.8f, 0f, 15);

            float minDelay = Mathf.Min(minBossRespawnDelay, maxBossRespawnDelay);
            float maxDelay = Mathf.Max(minBossRespawnDelay, maxBossRespawnDelay);
            bossRespawnCooldown = UnityEngine.Random.Range(minDelay, maxDelay);

            Debug.Log(
                $"Boss event timed out! Respawning in {bossRespawnCooldown:F1}s."
            );

            string timeoutMessage = GetBossTimeoutMessage(endedBossData);
            if (!string.IsNullOrEmpty(timeoutMessage))
            {
                if (TextPopup.Instance != null)
                    TextPopup.Instance.ShowPopup(timeoutMessage);
                else if (buildLimitPopup != null)
                    buildLimitPopup.ShowPopup(timeoutMessage);
            }

            RestoreDebris();
            OnBuildLimitChanged?.Invoke();

            MusicManager.Instance?.ResumeGameplayMusic();
        }

        RefreshBossUI();
        OnBossEventEnded?.Invoke(success);
    }

    private string GetBossTimeoutMessage(BossData data)
    {
        if (data != null && !string.IsNullOrWhiteSpace(data.timeoutMessage))
            return data.timeoutMessage;

        switch (currentAbyssLevel)
        {
            case 1:
                return "You're too slow!";
            case 2:
                return "Try to find me again!";
            case 3:
                return "HAHAHAHAHAHA!";
            default:
                return string.Empty;
        }
    }

    private void RestoreDebris()
    {
        if (currentAbyssLevel >= 4 || debrisSpawner == null)
            return;

        debrisSpawner.RespawnInitialDebris();
        debrisSpawner.SetSpawningEnabled(true);
    }

    private BossData GetCurrentBossData()
    {
        int index = currentAbyssLevel - 1;

        if (bossDatas != null &&
            index >= 0 &&
            index < bossDatas.Length)
        {
            return bossDatas[index];
        }

        return null;
    }

    public void DamageTower(int damageAmount)
    {
        if (PlayerEconomy.Instance == null || damageAmount <= 0)
            return;

        bool damageMana = UnityEngine.Random.value < 0.5f;

        int removeAmount;

        if (damageMana)
        {
            int currentMana = PlayerEconomy.Instance.Mana;
            removeAmount = Mathf.Min(currentMana, damageAmount);

            if (removeAmount <= 0)
                return;

            PlayerEconomy.Instance.SpendMana(removeAmount);
        }
        else
        {
            int currentExp = PlayerEconomy.Instance.Exp;
            removeAmount = Mathf.Min(currentExp, damageAmount);

            if (removeAmount <= 0)
                return;

            PlayerEconomy.Instance.SpendExp(removeAmount);
        }

        string resourceName = damageMana ? "Mana" : "EXP";

        Vector3 popupPosition = towerBuilding != null
            ? towerBuilding.transform.position
            : Vector3.zero;
        popupPosition.y += 2.5f;

        SoundFXManager.Instance?.PlaySound("SakeroHit", 0.5f, 0.2f, 50);

        if (RewardPopupManager.Instance != null)
        {
            RewardPopupManager.Instance.ShowReward(
                popupPosition,
                $"-{removeAmount} {resourceName}"
            );
        }
    }

    private Vector3 GetBossSpawnPosition()
    {
        if (towerBuilding == null ||
            towerBuilding.StartingBase == null)
        {
            return new Vector3(0f, 3f, 0f);
        }

        Vector3 towerPosition =
            towerBuilding.StartingBase.transform.position;

        return new Vector3(
            towerPosition.x,
            towerBuilding.GetTopY() + bossSpawnHeightOffset,
            towerPosition.z
        );
    }

    public int GetCurrentAbyssLevel()
    {
        return currentAbyssLevel;
    }

    public void RestoreAbyssLevel(int level)
    {
        currentAbyssLevel = Mathf.Clamp(level, 1, 4);

        isBossCountdownActive = false;
        IsBossEventActive = false;
        activeBossInstance = null;
        activeBossData = null;
        hasPlayedBossMusic = false;

        StopBossMusicCoroutine();

        bossTimer = 0f;
        bossTotalTime = 0f;

        OnAbyssLevelChanged?.Invoke(currentAbyssLevel);

        InitializeCurrentLevel();
        RefreshProgressUI();
    }
}