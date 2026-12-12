using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    [Header("Main Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Selection Panels")]
    [SerializeField] private GameObject emotionSelectionPanel;
    [SerializeField] private GameObject wandSelectionPanel;
    [SerializeField] private GameObject towerSectionSelectionPanel;
    [SerializeField] private GameObject prestigeSelectionPanel;

    [Header("Save System")]
    [SerializeField] private Button continueButton;
    [SerializeField] private string gameplaySceneName = "Gameplay";

    [Header("Selection Managers")]
    [SerializeField] private SakeroEmotionSelectionManager emotionSelectionManager;
    [SerializeField] private TowerSectionSelectionManager towerSelectionManager;

    private void Start()
    {
        ShowMainMenu();
        SetupContinueButton();
    }

    private void SetupContinueButton()
    {
        if (continueButton == null)
            return;

        continueButton.gameObject.SetActive(SaveSystem.HasSave());
    }

    public void StartNewGame()
    {
        if (!ValidateEmotionSelection() || !ValidateTowerSelection())
            return;

        SaveSystem.ClearLoaded();

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void ContinueGame()
    {
        if (!SaveSystem.LoadForContinue())
        {
            Debug.LogWarning("No valid save file found.");
            SetupContinueButton();
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    private bool ValidateEmotionSelection()
    {
        if (emotionSelectionManager == null)
        {
            Debug.LogWarning("Sakero Emotion Selection Manager is not assigned.");
            return false;
        }

        if (!emotionSelectionManager.SaveLoadout())
        {
            Debug.LogWarning(
                $"Please select exactly {SakeroEmotionLoadout.SlotCount} unique Sakero emotions."
            );
            return false;
        }

        return true;
    }

    private bool ValidateTowerSelection()
    {
        if (towerSelectionManager == null)
        {
            Debug.LogWarning("Tower Section Selection Manager is not assigned.");
            return false;
        }

        if (!towerSelectionManager.SaveLoadout())
        {
            Debug.LogWarning("Please select exactly four unique tower sections.");
            return false;
        }

        return true;
    }

    public void ShowMainMenu()
    {
        SetAllPanels(false);
        mainMenuPanel.SetActive(true);
        ResetPointer();
    }

    public void ShowSettings()
    {
        SetAllPanels(false);
        settingsPanel.SetActive(true);
        ResetPointer();
    }

    public void ShowEmotionSelection()
    {
        SetAllPanels(false);

        if (emotionSelectionPanel != null)
            emotionSelectionPanel.SetActive(true);

        ResetPointer();
    }

    public void ShowWandSelection()
    {
        if (!ValidateEmotionSelection())
            return;

        SetAllPanels(false);
        wandSelectionPanel.SetActive(true);
        ResetPointer();
    }

    public void ShowTowerSectionSelection()
    {
        SetAllPanels(false);
        towerSectionSelectionPanel.SetActive(true);
        ResetPointer();
    }

    public void ShowPrestigeSelection()
    {
        if (!ValidateTowerSelection())
            return;

        SetAllPanels(false);
        prestigeSelectionPanel.SetActive(true);
        ResetPointer();
    }

    private void SetAllPanels(bool active)
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(active);

        if (settingsPanel != null)
            settingsPanel.SetActive(active);

        if (emotionSelectionPanel != null)
            emotionSelectionPanel.SetActive(active);

        if (wandSelectionPanel != null)
            wandSelectionPanel.SetActive(active);

        if (towerSectionSelectionPanel != null)
            towerSectionSelectionPanel.SetActive(active);

        if (prestigeSelectionPanel != null)
            prestigeSelectionPanel.SetActive(active);
    }

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void ResetPointer()
    {
        StartCoroutine(ResetPointerState());
    }

    private IEnumerator ResetPointerState()
    {
        yield return null;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
}