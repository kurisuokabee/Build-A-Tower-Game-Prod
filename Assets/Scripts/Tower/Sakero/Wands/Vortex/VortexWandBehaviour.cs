
using UnityEngine;

public class VortexWandBehaviour : WandAttackBehaviour
{
    [Header("Vortex")]
    [SerializeField] private VortexEffect vortexPrefab;

    private VortexEffect cursorVortex;
    private VortexEffect serenityVortex;

    private bool wasSerenityActive;

    private void Update()
    {
        if (Wand == null)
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
                Vector3 position = Wand.transform.position;
                position.y += 2f;

                serenityVortex.transform.position = position;
                SyncVortexStats(serenityVortex);
            }

            return;
        }

        if (wasSerenityActive)
        {
            DestroySerenityVortex();
            wasSerenityActive = false;
        }

        AttackableHealth target = Wand.GetHoveredTarget();

        if (target == null)
        {
            DestroyCursorVortex();
            return;
        }

        FollowCursorVortex();
    }

    public override void Attack(AttackableHealth target)
    {
        // Vortex positioning and attacks are handled by VortexEffect.
    }

    public override void HandleTowerImpact(
        TowerSection section,
        AttackableHealth target)
    {
        if (section == null || target == null || !target.IsAlive)
            return;

        CreateImpactVortex(target.transform.position);
    }

    private void SpawnSerenityVortex()
    {
        DestroySerenityVortex();

        Vector3 position = Wand.transform.position;
        position.y += 2f;

        serenityVortex = SpawnVortex(position, true);

        if (serenityVortex != null)
        {
            serenityVortex.SetRadius(Wand.SerenityRange);
            serenityVortex.SetPersistent(true);
        }
    }

    private void FollowCursorVortex()
    {
        Vector3 position = Wand.GetMouseWorldPosition();

        if (cursorVortex == null)
            cursorVortex = SpawnVortex(position, true);

        if (cursorVortex != null)
        {
            cursorVortex.transform.position = position;
            SyncVortexStats(cursorVortex);
        }
    }

    private void SyncVortexStats(VortexEffect vortex)
    {
        if (vortex == null || Wand == null)
            return;

        vortex.SetDamageStats(
            Wand.CurrentDamage,
            Wand.CurrentAttacksPerSecond
        );

        vortex.SetUpgrades(
            Wand.HasLeftUpgrade,
            Wand.HasRightUpgrade
        );
    }

    private void CreateImpactVortex(Vector3 position)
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
            Wand.CurrentDamage,
            Wand.CurrentAttacksPerSecond
        );

        vortex.SetPersistent(persistent);
        vortex.SetUpgrades(
            Wand.HasLeftUpgrade,
            Wand.HasRightUpgrade
        );

        return vortex;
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

    private void ReturnVortex(GameObject vortexObject)
    {
        if (vortexObject == null)
            return;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.ReturnObject(vortexObject);
        else
            Destroy(vortexObject);
    }

    private void OnDisable()
    {
        DestroyCursorVortex();
        DestroySerenityVortex();

        wasSerenityActive = false;
    }
}
