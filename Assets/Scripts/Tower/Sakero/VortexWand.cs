
using UnityEngine;

public class VortexWand : SakeroWand
{
    [Header("Vortex")]
    [SerializeField] private VortexEffect vortexPrefab;

    private VortexEffect cursorVortex;
    private VortexEffect serenityVortex;

    private bool hasLeftUpgrade;
    private bool hasRightUpgrade;
    private bool wasSerenityActive;

    public void SetLeftUpgradeEnabled(bool enabled)
    {
        hasLeftUpgrade = enabled;
    }

    public void SetRightUpgradeEnabled(bool enabled)
    {
        hasRightUpgrade = enabled;
    }

    protected override void Update()
    {
        if (mainCamera == null)
            return;

        bool serenityActive =
            TowerUtilities.Instance != null &&
            TowerUtilities.Instance.IsSerenityActive;

        if (serenityActive)
        {
            DestroyCursorVortex();

            if (!wasSerenityActive)
                SpawnSerenityVortex();

            wasSerenityActive = true;

            if (serenityVortex != null)
            {
                Vector3 vortexPosition = transform.position;
                vortexPosition.y += 2;

                serenityVortex.transform.position = vortexPosition;
            }

            return;
        }

        if (wasSerenityActive)
        {
            DestroySerenityVortex();
            wasSerenityActive = false;
        }

        AttackableHealth target =
            GetHoveredEnemy(GetMouseWorldPosition());

        if (target == null)
        {
            DestroyCursorVortex();
            return;
        }

        FollowCursorVortex();
    }

    private void SpawnSerenityVortex()
    {
        DestroySerenityVortex();

        Vector3 spawnPosition = transform.position;
            spawnPosition.y += 2;

            serenityVortex = SpawnVortex(
                spawnPosition,
                true
            );

        if (serenityVortex != null)
        {
            serenityVortex.SetRadius(serenityRange);
            serenityVortex.SetPersistent(true);
        }
    }

    protected override void AttackTarget(AttackableHealth target)
    {
        // Vortex positioning is handled in Update.
    }

    private void FollowCursorVortex()
    {
        if (cursorVortex == null)
        {
            cursorVortex = SpawnVortex(
                GetMouseWorldPosition(),
                true
            );
        }

        if (cursorVortex != null)
        {
            cursorVortex.transform.position =
                GetMouseWorldPosition();
        }
    }

    private void DestroyCursorVortex()
    {
        if (cursorVortex == null)
            return;

        ReturnVortex(cursorVortex.gameObject);
        cursorVortex = null;
    }

    private void DestroySerenityVortex()
    {
        if (serenityVortex == null)
            return;

        ReturnVortex(serenityVortex.gameObject);
        serenityVortex = null;
    }

    public void CreateImpactVortex(Vector3 position)
    {
        VortexEffect vortex = SpawnVortex(position, false);

        if (SoundFXManager.Instance != null)
        {
            SoundFXManager.Instance.PlaySound(
                "Vortex", 0.25f, 0.2f, 180
            );
        }

        if (vortex != null)
            vortex.PullTargetsOnce();
    }

    private VortexEffect SpawnVortex(
        Vector3 position,
        bool persistent)
    {
        if (vortexPrefab == null)
            return null;

        GameObject vortexObject =
            ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.GetObject(
                    vortexPrefab.gameObject,
                    position,
                    Quaternion.identity
                )
                : Instantiate(
                    vortexPrefab.gameObject,
                    position,
                    Quaternion.identity
                );

        if (vortexObject == null)
            return null;

        VortexEffect vortex =
            vortexObject.GetComponent<VortexEffect>();

        if (vortex == null)
        {
            Debug.LogWarning(
                "Vortex prefab is missing VortexEffect."
            );

            ReturnVortex(vortexObject);
            return null;
        }

        vortex.SetDamageStats(
            CurrentDamage,
            CurrentAttacksPerSecond
        );

        vortex.SetPersistent(persistent);
        vortex.SetUpgrades(
            hasLeftUpgrade,
            hasRightUpgrade
        );

        return vortex;
    }

    private void ReturnVortex(GameObject vortexObject)
    {
        if (vortexObject == null)
            return;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(vortexObject);
        else
            Destroy(vortexObject);
    }

    protected override void OnDisable()
    {
        DestroyCursorVortex();
        DestroySerenityVortex();

        wasSerenityActive = false;

        base.OnDisable();
    }
}
