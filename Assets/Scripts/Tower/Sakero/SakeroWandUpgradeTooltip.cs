
using System.Collections;
using UnityEngine;

public class SakeroWandUpgradeTooltip : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SakeroWandUpgradeTree upgradeTree;
    [SerializeField] private Collider2D sakeroCollider;
    [SerializeField] private Camera mainCamera;

    [Header("Tooltip Settings")]
    [SerializeField] private float hideDelay = 0.15f;

    private bool isHovered;
    private bool tooltipVisible;
    private Coroutine hideCoroutine;

    private void Awake()
    {
        if (upgradeTree == null)
            upgradeTree = GetComponent<SakeroWandUpgradeTree>();

        if (sakeroCollider == null)
            sakeroCollider = GetComponent<Collider2D>();

        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void Update()
    {
        if (mainCamera == null || sakeroCollider == null)
            return;

        Vector2 mousePosition =
            mainCamera.ScreenToWorldPoint(Input.mousePosition);

        bool hovering = sakeroCollider.OverlapPoint(mousePosition);

        if (hovering)
        {
            if (!isHovered)
            {
                isHovered = true;

                if (hideCoroutine != null)
                {
                    StopCoroutine(hideCoroutine);
                    hideCoroutine = null;
                }

                ShowUpgradeTooltip();
            }
        }
        else if (isHovered)
        {
            isHovered = false;

            if (hideCoroutine != null)
                StopCoroutine(hideCoroutine);

            hideCoroutine = StartCoroutine(HideAfterDelay());
        }
    }

    private void ShowUpgradeTooltip()
    {
        if (upgradeTree == null ||
            upgradeTree.SelectedUpgrade == SakeroWandUpgradeTree.UpgradeChoice.None ||
            TooltipManager.Instance == null)
        {
            return;
        }

        SakeroWandUpgradeTree.UpgradeInfo info =
            upgradeTree.GetUpgradeInfo(upgradeTree.SelectedUpgrade);

        if (info == null)
            return;

        TooltipManager.Instance.ShowUpgradeTooltip(
            info.upgradeName,
            info.description,
            this
        );

        tooltipVisible = true;
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSecondsRealtime(hideDelay);

        HideUpgradeTooltip();
        hideCoroutine = null;
    }

    private void HideUpgradeTooltip()
    {
        if (!tooltipVisible)
            return;

        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);

        tooltipVisible = false;
    }

    private void OnDisable()
    {
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }

        isHovered = false;
        HideUpgradeTooltip();
    }
}
