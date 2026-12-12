using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WandUnlockOverlay : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("Unlock Requirement")]
    [SerializeField] private WandUnlockCondition unlockCondition =
        WandUnlockCondition.DefeatBoss1;

    [Header("Lock Overlay")]
    [SerializeField] private GameObject lockOverlay;
    [SerializeField] private Button targetButton;

    [Header("Progress Text (Optional)")]
    [SerializeField] private TMP_Text progressText;

    [Header("Tooltip")]
    [SerializeField] private string lockedTooltipTitle = "Locked Wand";
    [TextArea(2, 5)]
    [SerializeField] private string lockedTooltipDescription;
    [SerializeField] private bool appendProgressToTooltip = true;

    private bool isPointerOver;

    private void Start()
    {
        RefreshLock();
    }

    private void OnEnable()
    {
        WandUnlockManager.OnConditionUnlocked += HandleConditionUnlocked;
        WandUnlockManager.OnUnlocksChanged += RefreshLock;
        RefreshLock();
    }

    private void OnDisable()
    {
        WandUnlockManager.OnConditionUnlocked -= HandleConditionUnlocked;
        WandUnlockManager.OnUnlocksChanged -= RefreshLock;

        isPointerOver = false;
        HideTooltip();
    }

    private void HandleConditionUnlocked(WandUnlockCondition unlockedCondition)
    {
        if (unlockedCondition == unlockCondition)
            RefreshLock();
    }

    public void RefreshLock()
    {
        bool unlocked = WandUnlockManager.IsConditionMet(unlockCondition);

        if (lockOverlay != null)
            lockOverlay.SetActive(!unlocked);

        if (targetButton != null)
            targetButton.interactable = unlocked;

        if (progressText != null)
        {
            progressText.gameObject.SetActive(!unlocked);

            if (!unlocked)
            {
                progressText.text =
                    WandUnlockManager.GetRequirementText(unlockCondition);
            }
        }

        if (unlocked)
        {
            HideTooltip();
        }
        else if (isPointerOver)
        {
            ShowTooltip();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerOver = true;

        if (!WandUnlockManager.IsConditionMet(unlockCondition))
            ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;
        HideTooltip();
    }

    private void ShowTooltip()
    {
        if (TooltipManager.Instance == null)
            return;

        string title = string.IsNullOrWhiteSpace(lockedTooltipTitle)
            ? "Locked Wand"
            : lockedTooltipTitle;

        TooltipManager.Instance.ShowTooltip(
            title,
            BuildTooltipDescription(),
            this
        );
    }

    private string BuildTooltipDescription()
    {
        string requirement =
            WandUnlockManager.GetRequirementText(unlockCondition);

        if (string.IsNullOrWhiteSpace(lockedTooltipDescription))
            return requirement;

        if (!appendProgressToTooltip || string.IsNullOrWhiteSpace(requirement))
            return lockedTooltipDescription;

        return $"{lockedTooltipDescription}\n\n{requirement}";
    }

    private void HideTooltip()
    {
        if (TooltipManager.Instance != null)
            TooltipManager.Instance.HideTooltip(this);
    }
}