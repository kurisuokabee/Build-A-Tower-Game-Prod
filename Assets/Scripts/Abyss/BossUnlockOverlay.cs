using UnityEngine;
using UnityEngine.UI;

public class BossUnlockOverlay : MonoBehaviour
{
    [Header("Unlock Requirement")]
    [SerializeField, Range(1, 3)]
    private int requiredBossDefeated = 1;

    [Header("Lock Overlay")]
    [SerializeField] private GameObject lockOverlay;

    private void Start()
    {
        RefreshLock();
    }

    private void OnEnable()
    {
        RefreshLock();
    }

    public void RefreshLock()
    {
        bool unlocked =
            BossUnlockManager.IsBossDefeated(requiredBossDefeated);

        if (lockOverlay != null)
            lockOverlay.SetActive(!unlocked);
    }
}