using UnityEngine;

public class BlizzardWandBehaviour : WandAttackBehaviour
{
    [Header("Blizzard")]
    [SerializeField] private BlizzardEffect blizzardPrefab;
    [SerializeField] private Vector3 positionOffset;

    [Header("Mini Cursor Blizzard")]
    [SerializeField, Min(0.1f)] private float miniBlizzardRadius = 3.5f;
    [SerializeField, Range(0.1f, 2f)] private float miniBlizzardDamageMultiplier = 0.5f;

    [Header("Serenity Attack")]
    [SerializeField] private IceWandProjectile serenityProjectilePrefab;

    [Header("Tower Impact - Freeze")]
    [SerializeField, Range(0f, 1f)]
    private float towerFreezeChance = 0.15f;

    [SerializeField, Min(0f)]
    private float towerFreezeDuration = 1.5f;

    private BlizzardEffect blizzard;
    private BlizzardEffect miniBlizzard;

    public override bool UsesAutomaticTargeting => true;

    public override void Initialize(SakeroWand wand)
    {
        base.Initialize(wand);
        SpawnBlizzard();
        SpawnMiniBlizzard();
    }

    private void Update()
    {
        if (Wand == null)
            return;

        if (blizzard == null)
            SpawnBlizzard();

        if (miniBlizzard == null)
            SpawnMiniBlizzard();

        if (blizzard != null)
        {
            blizzard.transform.position =
                Wand.transform.position + positionOffset;

            blizzard.SetDamage(Wand.CurrentDamage);
            blizzard.SetAttackSpeed(Wand.CurrentAttacksPerSecond);

            blizzard.SetUpgrades(
                Wand.HasLeftUpgrade,
                Wand.HasRightUpgrade
            );
        }

        if (miniBlizzard != null)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState == GameState.Playing)
            {
                Vector3 cursorPos = Wand.GetMouseWorldPosition();
                cursorPos.z = Wand.transform.position.z;
                miniBlizzard.transform.position = cursorPos;
            }

            miniBlizzard.SetRadius(miniBlizzardRadius);
            miniBlizzard.SetDamage(Wand.CurrentDamage * miniBlizzardDamageMultiplier);
            miniBlizzard.SetAttackSpeed(Wand.CurrentAttacksPerSecond);

            miniBlizzard.SetUpgrades(
                Wand.HasLeftUpgrade,
                Wand.HasRightUpgrade
            );
        }
    }

    public override void Attack(AttackableHealth target)
    {
        if (target == null || !target.IsAlive ||
            serenityProjectilePrefab == null || Wand == null)
        {
            return;
        }

        Vector3 spawnPosition =
            Wand.GetProjectileSpawnPosition(target);

        GameObject projectileObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    serenityProjectilePrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                )
                : Instantiate(
                    serenityProjectilePrefab.gameObject,
                    spawnPosition,
                    Quaternion.identity
                );

        if (projectileObject == null)
            return;

        if (!projectileObject.TryGetComponent(out IceWandProjectile projectile))
        {
            Debug.LogWarning(
                "Serenity projectile is missing IceWandProjectile."
            );

            ReturnBlizzard(projectileObject);
            return;
        }

        SoundFXManager.Instance?.PlaySound(
            "IceAttack", 0.5f, 0.2f, 180
        );

        projectile.Initialize(
            target,
            Wand.CurrentDamage,
            false,
            0.85f,
            0.25f,
            1f,
            false,
            0.2f,
            1.5f,
            serenityProjectilePrefab,
            3,
            4f,
            0.5f
        );
    }

    public override void AutoAttack()
    {
        // Normal attacks are handled by the Blizzard aura.
    }

    private void SpawnBlizzard()
    {
        if (blizzard != null || blizzardPrefab == null || Wand == null)
            return;

        GameObject blizzardObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    blizzardPrefab.gameObject,
                    Wand.transform.position + positionOffset,
                    Quaternion.identity
                )
                : Instantiate(
                    blizzardPrefab.gameObject,
                    Wand.transform.position + positionOffset,
                    Quaternion.identity
                );

        if (blizzardObject == null)
            return;

        if (!blizzardObject.TryGetComponent(out BlizzardEffect effect))
        {
            Debug.LogWarning(
                "Blizzard prefab is missing BlizzardEffect."
            );

            ReturnBlizzard(blizzardObject);
            return;
        }

        blizzard = effect;

        blizzard.Initialize(
            Wand.CurrentDamage,
            Wand.HasLeftUpgrade,
            Wand.HasRightUpgrade
        );
    }

    private void SpawnMiniBlizzard()
    {
        if (miniBlizzard != null || blizzardPrefab == null || Wand == null)
            return;

        Vector3 cursorPos = Wand.GetMouseWorldPosition();
        cursorPos.z = Wand.transform.position.z;

        GameObject blizzardObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    blizzardPrefab.gameObject,
                    cursorPos,
                    Quaternion.identity
                )
                : Instantiate(
                    blizzardPrefab.gameObject,
                    cursorPos,
                    Quaternion.identity
                );

        if (blizzardObject == null)
            return;

        if (!blizzardObject.TryGetComponent(out BlizzardEffect effect))
        {
            Debug.LogWarning(
                "Blizzard prefab is missing BlizzardEffect."
            );

            ReturnBlizzard(blizzardObject);
            return;
        }

        miniBlizzard = effect;
        miniBlizzard.SetRadius(miniBlizzardRadius);

        miniBlizzard.Initialize(
            Wand.CurrentDamage * miniBlizzardDamageMultiplier,
            Wand.HasLeftUpgrade,
            Wand.HasRightUpgrade
        );
    }

    public override void HandleTowerImpact(
        TowerSection section,
        AttackableHealth target)
    {
        if (target == null || !target.IsAlive)
            return;

        if (Random.value > towerFreezeChance)
            return;

        if (!target.TryGetComponent(out BlizzardFreezeEffect freeze))
            freeze = target.gameObject.AddComponent<BlizzardFreezeEffect>();

        freeze.ApplyFreeze(towerFreezeDuration);
    }

    private void ReturnBlizzard(GameObject blizzardObject)
    {
        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(blizzardObject);
        else
            Destroy(blizzardObject);
    }

    private void OnDisable()
    {
        if (blizzard != null)
        {
            ReturnBlizzard(blizzard.gameObject);
            blizzard = null;
        }

        if (miniBlizzard != null)
        {
            ReturnBlizzard(miniBlizzard.gameObject);
            miniBlizzard = null;
        }
    }
}