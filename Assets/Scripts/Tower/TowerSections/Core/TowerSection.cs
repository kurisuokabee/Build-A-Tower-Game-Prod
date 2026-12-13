using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TowerSection : MonoBehaviour
{
    [Header("Section Size")]
    public float height;
    public float width;

    [Header("Section Data")]
    [SerializeField] private TowerSectionData sectionData;

    [Header("Place Effect")]
    [SerializeField] private float placeEffectDuration = 0.25f;
    [SerializeField] private float placeEffectOvershoot = 1.3f;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Upgrade Effect")]
    [SerializeField] private ParticleSystem upgradeEffectParticles;

    public TowerSectionData Data => sectionData;

    public bool IsCreatedByCopy { get; private set; }
    public int MergeGroupId { get; private set; }
    public bool IsMerged => MergeGroupId > 0;

    public TowerUpgradeID UpgradeSourceID =>
        IsCreatedByCopy
            ? TowerUpgradeID.Copy
            : (sectionData != null ? sectionData.towerUpgradeID : default);

    public float AttackRange { get; private set; }
    public float AttacksPerSecond { get; private set; }
    public float Damage { get; private set; }
    public int PermanentUpgradeLevel { get; private set; }

    public bool CanAfford =>
        PlayerEconomy.Instance != null &&
        PlayerEconomy.Instance.Mana >= BlockCost;

    private TowerAttackBehaviour attackBehaviour;
    private GameObject attackBehaviourObject;
    private KnightsTowerBehaviour adjacentApostles;
    private TowerSectionUpgradeTree cachedUpgradeTree;

    private float attackTimer;
    private bool isTriggeredAttack;

    private int temporaryLevelBonus;
    private float temporaryDamageBonus;
    private float temporaryAttackSpeedBonus;

    public bool IsTriggeredAttack => isTriggeredAttack;

    public int TemporaryLevelBonus => temporaryLevelBonus;

    private bool AttackWithoutTargets =>
        attackBehaviour != null &&
        attackBehaviour.AttackWithoutTargets;

    private float AttackSpeedMultiplier =>
        attackBehaviour != null
            ? attackBehaviour.AttackSpeedMultiplier
            : 1f;

    public float BaseAttacksPerSecond =>
        sectionData != null ? sectionData.attacksPerSecond : 0f;

    private bool isInitialized;
    private Coroutine placeEffectCoroutine;
    private Vector3 baseLocalScale;
    private bool hasCachedBaseScale;

    public bool TargetsEnemiesOnly { get; private set; }

    public void MarkAsCreatedByCopy(bool createdByCopy = true)
    {
        IsCreatedByCopy = createdByCopy;
    }

    public void SetMergeGroupId(int groupId)
    {
        MergeGroupId = Mathf.Max(0, groupId);
    }

    public void SetTargetsEnemiesOnly(bool value)
    {
        TargetsEnemiesOnly = value;
    }

    public void SetAdjacentApostles(KnightsTowerBehaviour apostles)
    {
        adjacentApostles = apostles;
    }

    public bool CanTarget(AttackableHealth target)
    {
        if (target == null)
            return false;

        if (!TargetsEnemiesOnly)
            return true;

        return target.IsEnemy;
    }

    public void InitializeData(TowerSectionData data)
    {
        sectionData = data;
        InitializeSection();
    }

    private void InitializeSection()
    {
        if (isInitialized || sectionData == null)
            return;

        isInitialized = true;

        AttackRange = sectionData.attackRange;
        AttacksPerSecond = sectionData.attacksPerSecond;
        Damage = sectionData.damage;

        TowerSectionUpgradeIndicator indicator =
            GetComponent<TowerSectionUpgradeIndicator>();

        if (indicator != null)
            indicator.Initialize(sectionData);

        cachedUpgradeTree = GetComponent<TowerSectionUpgradeTree>();

        if (cachedUpgradeTree != null)
            cachedUpgradeTree.Initialize(sectionData);

        RefreshBaseSprite();

        SetupAttackBehaviour();
    }

    public void OnTreeUpgraded()
    {
        RefreshBaseSprite();
        PlayUpgradeEffect();
    }

    public void RefreshBaseSprite()
    {
        if (spriteRenderer == null || sectionData == null)
            return;

        Sprite targetSprite = ResolveCurrentBaseSprite();

        if (targetSprite != null)
            spriteRenderer.sprite = targetSprite;
    }

    public void PlayUpgradeEffect()
    {
        if (upgradeEffectParticles == null)
        {
            Transform particlesTransform = transform.Find("UpgradeParticles");
            if (particlesTransform != null)
                upgradeEffectParticles = particlesTransform.GetComponent<ParticleSystem>();
        }

        if (upgradeEffectParticles == null)
            return;

        upgradeEffectParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        upgradeEffectParticles.Play(true);
    }

    private Sprite ResolveCurrentBaseSprite()
    {
        if (sectionData == null)
            return null;

        if (cachedUpgradeTree == null)
            cachedUpgradeTree = GetComponent<TowerSectionUpgradeTree>();

        if (cachedUpgradeTree != null)
        {
            if (cachedUpgradeTree.HasChosenSpecialization)
            {
                Sprite specSprite = cachedUpgradeTree.GetUpgradeSprite(
                    cachedUpgradeTree.SelectedSpecialization
                );
                if (specSprite != null)
                    return specSprite;

                if (sectionData.fullyUpgradedSprite != null)
                    return sectionData.fullyUpgradedSprite;
            }

            if (cachedUpgradeTree.HasChosenBranch)
            {
                Sprite branchSprite = cachedUpgradeTree.GetUpgradeSprite(
                    cachedUpgradeTree.SelectedBranch
                );
                if (branchSprite != null)
                    return branchSprite;

                if (sectionData.upgradedSprite != null)
                    return sectionData.upgradedSprite;
            }
        }

        return sectionData.normalSprite;
    }

    private void SetupAttackBehaviour()
    {
        if (sectionData.attackBehaviourPrefab == null)
        {
            Debug.LogWarning(
                $"No attack behaviour prefab assigned to {sectionData.sectionName}.",
                this
            );
            return;
        }

        attackBehaviourObject = Instantiate(
            sectionData.attackBehaviourPrefab.gameObject,
            transform
        );

        attackBehaviour = attackBehaviourObject
            .GetComponent<TowerAttackBehaviour>();

        if (attackBehaviour == null)
        {
            Debug.LogError(
                "Attack behaviour prefab is missing TowerAttackBehaviour.",
                attackBehaviourObject
            );

            Destroy(attackBehaviourObject);
            attackBehaviourObject = null;
            return;
        }

        attackBehaviour.Initialize(this);
    }

    private void Update()
    {
        if (attackBehaviour == null ||
            EffectiveAttacksPerSecond <= 0f)
            return;

        attackTimer -= Time.deltaTime;

        if (attackTimer > 0f)
            return;

        IReadOnlyList<AttackableHealth> targets =
            attackBehaviour.FindTargets();

        if ((targets == null || targets.Count == 0) &&
            !AttackWithoutTargets)
            return;

        attackBehaviour.Attack(targets);
        attackTimer = 1f / EffectiveAttacksPerSecond;
    }

    public void ApplyWandImpact(AttackableHealth target)
    {
        if (TowerImpactEffect.Instance == null)
            return;

        TowerImpactEffect.Instance.HandleImpact(this, target);
    }

    public void ApplyDamageToTarget(
        AttackableHealth target,
        float damage,
        float rewardMultiplier = 1f)
    {
        if (target == null || !target.isActiveAndEnabled || !target.IsAlive)
            return;

        float finalDamage = damage;

        if (target.IsDebris && adjacentApostles != null)
        {
            finalDamage *= adjacentApostles.ApostlesDebrisDamageMultiplier;

            // Only roll when this hit will destroy the debris.
            if (finalDamage >= target.CurrentHealth &&
                Random.value < adjacentApostles.ApostlesExtraRewardChance)
            {
                rewardMultiplier = Mathf.Max(
                    rewardMultiplier,
                    adjacentApostles.ApostlesRewardMultiplier
                );
            }
        }

        bool trackKill = (target.IsEnemy || target.IsBoss) && sectionData != null;
        bool wasAlive = target.IsAlive;

        target.TakeDamage(finalDamage, rewardMultiplier);

        if (trackKill && wasAlive && !target.IsAlive)
            TowerSectionUnlockManager.RecordEnemyKill(sectionData.towerUpgradeID);
    }

    public void PlayPlaceEffect()
    {
        if (!hasCachedBaseScale)
        {
            baseLocalScale = transform.localScale;
            hasCachedBaseScale = true;
        }

        if (placeEffectCoroutine != null)
            StopCoroutine(placeEffectCoroutine);

        placeEffectCoroutine = StartCoroutine(PlaceEffect());
    }

    private IEnumerator PlaceEffect()
    {
        RefreshBaseSprite();

        Vector3 originalScale = baseLocalScale;

        transform.localScale = Vector3.zero;

        float timer = 0f;
        float halfDuration = placeEffectDuration * 0.5f;

        SoundFXManager.Instance?.PlaySound("SpawnTower", 0.5f, 0.2f, 50);

        while (timer < halfDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / halfDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.localScale =
                originalScale * Mathf.Lerp(1f, placeEffectOvershoot, t);

            yield return null;
        }

        timer = 0f;

        while (timer < halfDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / halfDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.localScale =
                originalScale * Mathf.Lerp(placeEffectOvershoot, 1f, t);

            yield return null;
        }

        SoundFXManager.Instance?.PlaySound("InsertTower", 0.5f, 0.2f, 50);

        transform.localScale = originalScale;
        placeEffectCoroutine = null;
    }

    public bool TriggerAttackImmediately()
    {
        if (!isActiveAndEnabled || attackBehaviour == null)
            return false;

        isTriggeredAttack = true;

        try
        {
            attackBehaviour.Attack(attackBehaviour.FindTargets());
        }
        finally
        {
            isTriggeredAttack = false;
        }

        return true;
    }

    public void TriggerBombardmentAttack(AttackableHealth target)
    {
        if (!isActiveAndEnabled ||
            attackBehaviour == null ||
            target == null ||
            !target.isActiveAndEnabled ||
            !target.IsAlive)
            return;

        List<AttackableHealth> targets = new List<AttackableHealth>(1)
        {
            target
        };

        isTriggeredAttack = true;

        try
        {
            attackBehaviour.Attack(targets);
        }
        finally
        {
            isTriggeredAttack = false;
        }
    }

    protected IReadOnlyList<AttackableHealth> FindNearestTargets(int count)
    {
        return AttackableTargetFinder.FindNearestTargets(
            transform.position,
            count,
            AttackRange,
            this
        );
    }

    public IReadOnlyList<AttackableHealth> GetNearestTargets(int count)
    {
        return FindNearestTargets(count);
    }

    public int BlockCost
    {
        get
        {
            if (sectionData == null)
                return 0;

            if (TowerSectionUpgrade.Instance == null)
                return sectionData.cost;

            return TowerSectionUpgrade.Instance.GetBuildCost(
                UpgradeSourceID,
                sectionData.cost
            );
        }
    }

    public void ApplyUpgrade()
    {
        RemoveTemporaryBonus();

        PermanentUpgradeLevel++;
        ApplyStatsForLevel(PermanentUpgradeLevel);

        ApplyTemporaryBonus();
    }

    public void RestorePermanentUpgradeLevel(int level)
    {
        RemoveTemporaryBonus();

        if (sectionData != null)
        {
            Damage = sectionData.damage;
            AttacksPerSecond = sectionData.attacksPerSecond;
        }

        PermanentUpgradeLevel = 0;

        for (int i = 1; i <= Mathf.Max(0, level); i++)
        {
            PermanentUpgradeLevel = i;
            ApplyStatsForLevel(i);
        }

        ApplyTemporaryBonus();
    }

    public void SetTemporaryLevelBonus(int levels)
    {
        RemoveTemporaryBonus();

        temporaryLevelBonus = Mathf.Max(0, levels);

        ApplyTemporaryBonus();
    }

    private void ApplyTemporaryBonus()
    {
        if (temporaryLevelBonus <= 0)
            return;

        float originalDamage = Damage;
        float originalAttackSpeed = AttacksPerSecond;

        ApplyUpgradeStats();

        float damagePerLevel = Damage - originalDamage;
        float attackSpeedPerLevel =
            AttacksPerSecond - originalAttackSpeed;

        Damage = originalDamage;
        AttacksPerSecond = originalAttackSpeed;

        temporaryDamageBonus =
            damagePerLevel * temporaryLevelBonus;

        temporaryAttackSpeedBonus =
            attackSpeedPerLevel * temporaryLevelBonus;

        Damage += temporaryDamageBonus;
        AttacksPerSecond += temporaryAttackSpeedBonus;
    }

    private void RemoveTemporaryBonus()
    {
        Damage -= temporaryDamageBonus;
        AttacksPerSecond -= temporaryAttackSpeedBonus;

        temporaryDamageBonus = 0f;
        temporaryAttackSpeedBonus = 0f;
    }

    public float EffectiveDamage
    {
        get
        {
            float multiplier =
                TowerUtilities.Instance != null &&
                TowerUtilities.Instance.IsRageActive
                    ? TowerUtilities.Instance.RageMultiplier
                    : 1f;

            return Damage * multiplier;
        }
    }

    public float EffectiveAttacksPerSecond
    {
        get
        {
            float rageMultiplier =
                TowerUtilities.Instance != null &&
                TowerUtilities.Instance.IsRageActive
                    ? TowerUtilities.Instance.RageMultiplier
                    : 1f;

            return AttacksPerSecond *
                rageMultiplier *
                AttackSpeedMultiplier;
        }
    }

    private void ApplyStatsForLevel(int level)
    {
        if (Data == null)
            return;

        if (level > 0 && level % 5 == 0)
        {
            float multiplier = 1f + Data.fifthLevelMultiplier;
            Damage *= multiplier;
            AttacksPerSecond *= multiplier;
        }
        else
        {
            ApplyUpgradeStats();
        }
    }

    private void ApplyUpgradeStats()
    {
        if (Data == null)
            return;

        Damage += Data.damageIncreasePerLevel;
        AttacksPerSecond += Data.attackSpeedIncreasePerLevel;
    }
}