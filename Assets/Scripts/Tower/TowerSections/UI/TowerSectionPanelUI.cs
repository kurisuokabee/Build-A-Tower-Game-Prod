using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class TowerSectionPanelUI : MonoBehaviour
{
    [Header("Views")]
    [SerializeField] private GameObject towerSectionsView;
    [SerializeField] private GameObject towerStatsView;

    [Header("Switch Button")]
    [SerializeField] private Button switchViewButton;
    [SerializeField] private TMP_Text switchButtonText;

    private TowerSectionUI[] sectionUIs;
    private SakeroCombatUpgradeUI combatUpgradeUI;

    private bool showingStats;

    private void Start()
    {
        if (switchViewButton != null)
            switchViewButton.onClick.AddListener(ToggleView);

        RefreshInputReferences();
        ShowSectionsView();
    }

    private void Update()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameState.Playing)
            return;

        if (AbyssManager.Instance != null &&
            AbyssManager.Instance.IsBossDialoguePlaying)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.backquoteKey.wasPressedThisFrame)
            ToggleView();

        // Tower section conjure and upgrade shortcuts.
        if (sectionUIs != null)
        {
            foreach (TowerSectionUI sectionUI in sectionUIs)
            {
                if (sectionUI != null)
                    sectionUI.HandleKeyboardInput();
            }
        }

        // Sakero combat upgrade shortcut.
        if (combatUpgradeUI != null)
            combatUpgradeUI.HandleKeyboardInput();
    }

    private void RefreshInputReferences()
    {
        sectionUIs = FindObjectsByType<TowerSectionUI>(
            FindObjectsInactive.Include
        );

        combatUpgradeUI = FindAnyObjectByType<SakeroCombatUpgradeUI>(
            FindObjectsInactive.Include
        );
    }

    private void OnDestroy()
    {
        if (switchViewButton != null)
            switchViewButton.onClick.RemoveListener(ToggleView);
    }

    private void ToggleView()
    {
        if (showingStats)
            ShowSectionsView();
        else
            ShowStatsView();
    }

    private void ShowSectionsView()
    {
        showingStats = false;

        if (towerSectionsView != null)
            towerSectionsView.SetActive(true);

        if (towerStatsView != null)
            towerStatsView.SetActive(false);

        if (switchButtonText != null)
            switchButtonText.text = "Stats";
    }

    private void ShowStatsView()
    {
        showingStats = true;

        if (towerSectionsView != null)
            towerSectionsView.SetActive(false);

        if (towerStatsView != null)
            towerStatsView.SetActive(true);

        if (switchButtonText != null)
            switchButtonText.text = "Sections";
    }
}