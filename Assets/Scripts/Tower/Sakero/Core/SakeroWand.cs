using System.Collections.Generic;
using UnityEngine;

public class SakeroWand : MonoBehaviour
{
    public static SakeroWand ActiveWand { get; private set; }

    [Header("Wand Data")]
    [SerializeField] private WandData wandData;

    [Header("Attack Behaviour")]
    [SerializeField] private WandAttackBehaviour attackBehaviour;

    [Header("Targeting")]
    [SerializeField] protected LayerMask enemyLayer;
    [SerializeField, Min(0.01f)] private float cursorDetectionRadius = 0.2f;

    [Header("Serenity Settings")]
    [SerializeField, Range(0.1f, 1f)]
    private float serenityAttackSpeedMultiplier = 0.5f;

    [Header("Projectile")]
    [SerializeField] protected Transform muzzlePoint;
    [SerializeField] protected float projectileSpawnOffset = 0.3f;

    [Header("Visuals & Upgrade Effect")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite upgradedSprite;
    [SerializeField] private ParticleSystem upgradeEffectParticles;

    protected Camera mainCamera;

    private Sprite defaultSprite;
    private SakeroWandUpgradeTree cachedUpgradeTree;

    private float baseDamage;
    private float baseAttacksPerSecond;

    private float tickTimer;
    private readonly List<AttackableHealth> serenityTargets = new();
    private readonly List<Collider2D> hoverHitBuffer = new(16);
    private ContactFilter2D hoverContactFilter;

    public WandAttackBehaviour AttackBehaviour => attackBehaviour;

    public float CurrentDamage => baseDamage * GetResolveMultiplier();
    public float CurrentAttacksPerSecond => baseAttacksPerSecond * GetResolveMultiplier();

    public float SerenityRange =>
        wandData != null ? wandData.SerenityRange : 5f;

    public WandData Data => wandData;

    public bool HasLeftUpgrade { get; private set; }
    public bool HasRightUpgrade { get; private set; }

    public string LeftUpgradeName =>
        wandData != null && wandData.LeftUpgrade != null
            ? wandData.LeftUpgrade.upgradeName
            : "";

    public string RightUpgradeName =>
        wandData != null && wandData.RightUpgrade != null
            ? wandData.RightUpgrade.upgradeName
            : "";

    private void Awake()
    {
        ActiveWand = this;
        mainCamera = Camera.main;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            defaultSprite = spriteRenderer.sprite;

        cachedUpgradeTree = GetComponent<SakeroWandUpgradeTree>();

        hoverContactFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = enemyLayer,
            useTriggers = true
        };

        if (attackBehaviour == null)
            attackBehaviour = GetComponent<WandAttackBehaviour>();

        // Supports the existing test prefab setup.
        if (wandData != null)
            Initialize(wandData, false);
        else if (attackBehaviour != null)
            attackBehaviour.Initialize(this);
    }

    private void OnDestroy()
    {
        if (ActiveWand == this)
            ActiveWand = null;
    }

    private float GetResolveMultiplier()
    {
        if (TowerUtilities.Instance != null &&
            TowerUtilities.Instance.IsResolveActive)
        {
            return TowerUtilities.Instance.ResolveMultiplier;
        }

        return 1f;
    }

    public bool Initialize(WandData data, bool createBehaviour = true)
    {
        if (data == null)
        {
            Debug.LogError($"No WandData assigned to {gameObject.name}!", this);
            return false;
        }

        ActiveWand = this;
        wandData = data;
        baseDamage = data.BaseDamage;
        baseAttacksPerSecond = data.AttacksPerSecond;
        tickTimer = 0f;

        if (attackBehaviour == null)
            attackBehaviour = GetComponent<WandAttackBehaviour>();

        if (attackBehaviour == null && createBehaviour)
        {
            GameObject behaviourPrefab = data.AttackBehaviourPrefab;

            if (behaviourPrefab == null)
            {
                Debug.LogError(
                    $"No attack behaviour prefab assigned to {data.name}!",
                    this
                );
                return false;
            }

            GameObject behaviourObject = Instantiate(
                behaviourPrefab,
                transform
            );

            attackBehaviour =
                behaviourObject.GetComponent<WandAttackBehaviour>();

            if (attackBehaviour == null)
            {
                Debug.LogError(
                    $"The behaviour prefab {behaviourPrefab.name} has no WandAttackBehaviour component!",
                    behaviourObject
                );

                Destroy(behaviourObject);
                return false;
            }
        }

        if (attackBehaviour != null)
            attackBehaviour.Initialize(this);

        RefreshBaseSprite();

        return attackBehaviour != null;
    }

    public void OnWandUpgraded()
    {
        RefreshBaseSprite();
        PlayUpgradeEffect();
    }

    public void RefreshBaseSprite()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            return;

        if (defaultSprite == null)
            defaultSprite = spriteRenderer.sprite;

        Sprite targetSprite = ResolveCurrentSprite();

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

    private Sprite ResolveCurrentSprite()
    {
        if (cachedUpgradeTree == null)
            cachedUpgradeTree = GetComponent<SakeroWandUpgradeTree>();

        if (cachedUpgradeTree != null &&
            cachedUpgradeTree.SelectedUpgrade != SakeroWandUpgradeTree.UpgradeChoice.None)
        {
            WandData.UpgradeInfo upgradeInfo =
                cachedUpgradeTree.GetUpgradeInfo(cachedUpgradeTree.SelectedUpgrade);

            if (upgradeInfo != null && upgradeInfo.upgradedSprite != null)
                return upgradeInfo.upgradedSprite;

            if (wandData != null && wandData.UpgradedSprite != null)
                return wandData.UpgradedSprite;

            if (upgradedSprite != null)
                return upgradedSprite;
        }

        return defaultSprite;
    }

    public void SetLeftUpgradeEnabled(bool enabled)
    {
        HasLeftUpgrade = enabled;
    }

    public void SetRightUpgradeEnabled(bool enabled)
    {
        HasRightUpgrade = enabled;
    }

    private void Update()
    {
        if (attackBehaviour == null ||
            CurrentAttacksPerSecond <= 0f)
            return;

        bool serenityActive =
            TowerUtilities.Instance != null &&
            TowerUtilities.Instance.IsSerenityActive;

        if (serenityActive)
        {
            tickTimer += Time.deltaTime;

            float interval = 1f /
            (CurrentAttacksPerSecond *
            serenityAttackSpeedMultiplier *
            attackBehaviour.AttackSpeedMultiplier);

            while (tickTimer >= interval)
            {
                tickTimer -= interval;
                AttackAllTargets();
            }

            return;
        }

        // Automatic targeting for upgraded wands.
        if (attackBehaviour.UsesAutomaticTargeting)
        {
            tickTimer += Time.deltaTime;

            float interval = 1f /
                (CurrentAttacksPerSecond *
                attackBehaviour.AttackSpeedMultiplier);

            if (tickTimer >= interval)
            {
                tickTimer -= interval;
                attackBehaviour.AutoAttack();
            }

            return;
        }

        // Normal mouse-hover targeting.
        if (mainCamera == null)
            return;

        AttackableHealth target =
            GetHoveredEnemy(GetMouseWorldPosition());

        if (target == null)
        {
            tickTimer = 0f;
            return;
        }

        tickTimer += Time.deltaTime;

        float attackInterval = 1f /
            (CurrentAttacksPerSecond *
            attackBehaviour.AttackSpeedMultiplier);

        if (tickTimer >= attackInterval)
        {
            tickTimer -= attackInterval;
            PerformAttack(target);
        }
    }

    private void PerformAttack(AttackableHealth target)
    {
        if (attackBehaviour != null && target != null)
            attackBehaviour.Attack(target);
    }

    public Vector3 GetMouseWorldPosition()
    {
        if (mainCamera == null)
            return transform.position;

        Vector3 mousePosition = Input.mousePosition;
        mousePosition.z = -mainCamera.transform.position.z;

        return mainCamera.ScreenToWorldPoint(mousePosition);
    }

    public AttackableHealth GetHoveredTarget()
    {
        if (mainCamera == null)
            return null;

        return GetHoveredEnemy(GetMouseWorldPosition());
    }

    private AttackableHealth GetHoveredEnemy(Vector2 mousePosition)
    {
        hoverContactFilter.layerMask = enemyLayer;
        hoverHitBuffer.Clear();

        int hitCount = Physics2D.OverlapCircle(
            mousePosition,
            cursorDetectionRadius,
            hoverContactFilter,
            hoverHitBuffer
        );

        if (hitCount == 0)
            return null;

        AttackableHealth closestTarget = null;
        float closestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = hoverHitBuffer[i];

            if (hit == null)
                continue;

            BossShield shield = hit.GetComponentInParent<BossShield>();

            AttackableHealth target;

            if (shield != null)
            {
                target = shield.GetComponentInParent<Abyss1Boss>()?.Health;
            }
            else
            {
                target = hit.GetComponentInParent<AttackableHealth>();
            }

            if (target == null || !target.IsAlive)
                continue;

            float distance =
                ((Vector2)target.transform.position - mousePosition).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestTarget = target;
            }
        }

        return closestTarget;
    }

    private void AttackAllTargets()
    {
        var targets = AttackableTargetRegistry.Targets;

        float rangeSquared = SerenityRange * SerenityRange;
        Vector2 origin = transform.position;

        if (attackBehaviour.UsesSingleSerenityAttack)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                AttackableHealth target = targets[i];

                if (target == null ||
                    !target.gameObject.activeInHierarchy ||
                    !target.IsAlive)
                    continue;

                Vector2 offset =
                    (Vector2)target.transform.position - origin;

                if (offset.sqrMagnitude <= rangeSquared)
                {
                    attackBehaviour.SerenityAttack();
                    return;
                }
            }

            return;
        }

        serenityTargets.Clear();

        // Collect targets inside Sakero's Serenity range.
        for (int i = 0; i < targets.Count; i++)
        {
            AttackableHealth target = targets[i];

            if (target == null ||
                !target.gameObject.activeInHierarchy ||
                !target.IsAlive)
                continue;

            Vector2 offset =
                (Vector2)target.transform.position - origin;

            if (offset.sqrMagnitude <= rangeSquared)
                serenityTargets.Add(target);
        }

        // Let the attack behaviour add targets from its own ranges.
        attackBehaviour.CollectAdditionalSerenityTargets(
            serenityTargets
        );

        // Attack every collected target once.
        for (int i = 0; i < serenityTargets.Count; i++)
        {
            AttackableHealth target = serenityTargets[i];

            if (target == null ||
                !target.gameObject.activeInHierarchy ||
                !target.IsAlive)
                continue;

            PerformAttack(target);
        }
    }

    public Vector3 GetProjectileSpawnPosition(AttackableHealth target)
    {
        Vector3 spawnPosition = muzzlePoint != null
            ? muzzlePoint.position
            : transform.position;

        Vector2 direction =
            (Vector2)(target.transform.position - spawnPosition);

        if (direction.sqrMagnitude > 0f)
        {
            spawnPosition +=
                (Vector3)(direction.normalized * projectileSpawnOffset);
        }

        return spawnPosition;
    }

    public void ApplyUpgrade(
        float damageIncrease,
        float attackSpeedIncrease)
    {
        baseDamage += damageIncrease;
        baseAttacksPerSecond += attackSpeedIncrease;
    }

    public void ApplyPercentageUpgrade(float multiplier)
    {
        baseDamage *= multiplier;
        baseAttacksPerSecond *= multiplier;
    }

    public void InitializeWandData(WandData data)
    {
        Initialize(data, false);
    }
}