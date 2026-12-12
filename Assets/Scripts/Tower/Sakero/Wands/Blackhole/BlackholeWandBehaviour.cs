
using UnityEngine;

public class BlackholeWandBehaviour : WandAttackBehaviour
{
    [Header("Blackhole")]
    [SerializeField] private BlackholeEffect blackholePrefab;

    private BlackholeEffect blackhole;
    private float attackTimer;

    private float lastDamage = -1f;
    private float lastAttackSpeed = -1f;
    private bool lastSingularity;
    private bool lastEventHorizon;

    private bool lastSerenityActive;
    private float lastSerenityRange = -1f;

    private void Update()
    {
        if (Wand == null)
            return;

        if (blackhole == null)
        {
            attackTimer += Time.deltaTime;

            float attackInterval =
                1f / Mathf.Max(0.01f, Wand.CurrentAttacksPerSecond);

            if (attackTimer >= attackInterval)
            {
                attackTimer = 0f;
                SpawnBlackhole();
            }

            return;
        }

        Vector3 position = Wand.transform.position;
        position.y += 2f;

        blackhole.transform.position = position;

        RefreshBlackholeSettings();
    }

    public override void Attack(AttackableHealth target)
    {
        // The blackhole attacks automatically above Sakero.
    }

    private void SpawnBlackhole()
    {
        if (blackholePrefab == null)
            return;

        Vector3 position = Wand.transform.position;
        position.y += 2f;

        GameObject blackholeObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    blackholePrefab.gameObject,
                    position,
                    Quaternion.identity
                )
                : Instantiate(
                    blackholePrefab.gameObject,
                    position,
                    Quaternion.identity
                );

        if (blackholeObject == null)
            return;

        blackhole = blackholeObject.GetComponent<BlackholeEffect>();

        if (blackhole == null)
        {
            ReturnBlackhole(blackholeObject);
            return;
        }

        RefreshBlackholeSettings(true);

        SoundFXManager.Instance?.PlaySound("BlackholeSpawn", 0.4f, 0.3f, 140);
    }

    private void RefreshBlackholeSettings(bool force = false)
    {
        float damage = Wand.CurrentDamage;
        float attackSpeed = Wand.CurrentAttacksPerSecond;
        bool singularity = Wand.HasLeftUpgrade;
        bool eventHorizon = Wand.HasRightUpgrade;

        bool serenityActive =   
            TowerUtilities.Instance != null &&
            TowerUtilities.Instance.IsSerenityActive;

        float serenityRange = serenityActive
            ? Wand.SerenityRange
            : 0f;

        // Update the blackhole's radius.
        blackhole.SetSerenityRange(serenityRange);
        blackhole.SetSerenityActive(serenityActive);

        if (!force &&
            Mathf.Approximately(damage, lastDamage) &&
            Mathf.Approximately(attackSpeed, lastAttackSpeed) &&
            singularity == lastSingularity &&
            eventHorizon == lastEventHorizon &&
            serenityActive == lastSerenityActive &&
            Mathf.Approximately(serenityRange, lastSerenityRange))
        {
            return;
        }

        blackhole.Initialize(
            damage,
            attackSpeed,
            true,
            singularity,
            eventHorizon
        );

        lastDamage = damage;
        lastAttackSpeed = attackSpeed;
        lastSingularity = singularity;
        lastEventHorizon = eventHorizon;
        lastSerenityActive = serenityActive;
        lastSerenityRange = serenityRange;
    }

    public override void HandleTowerImpact(
        TowerSection section,
        AttackableHealth target)
    {
        if (blackhole == null || target == null)
            return;

        if (!blackhole.IsTargetInsideRadius(target))
            return;

        target.TakeDamage(Wand.CurrentDamage);
    }

    
    private void ReturnBlackhole(GameObject blackholeObject)
    {
        if (blackholeObject == null)
            return;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(blackholeObject);
        else
            Destroy(blackholeObject);
    }

    private void OnDisable()
    {
        if (blackhole != null)
        {
            ReturnBlackhole(blackhole.gameObject);
            blackhole = null;
        }

        attackTimer = 0f;

        lastDamage = -1f;
        lastAttackSpeed = -1f;
        lastSerenityRange = -1f;
    }
}
