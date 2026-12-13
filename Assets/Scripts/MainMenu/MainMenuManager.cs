using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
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
    [FormerlySerializedAs("prestigeSelectionPanel")]
    [SerializeField] private GameObject attunementSelectionPanel;

    [Header("Save System")]
    [SerializeField] private Button continueButton;
    [SerializeField] private string gameplaySceneName = "Gameplay";

    [Header("Selection Managers")]
    [SerializeField] private SakeroEmotionSelectionManager emotionSelectionManager;
    [SerializeField] private TowerSectionSelectionManager towerSelectionManager;

    [Header("Start Game Transition")]
    [SerializeField] private SakeroFallingAnimation menuSakero;
    [SerializeField] private GameObject uiRootToHide;
    [SerializeField] private Camera mainCamera;
    [SerializeField, Min(0.1f)] private float moveToCenterDuration = 1f;
    [SerializeField, Min(0f)] private float centerHoldDuration = 3f;
    [SerializeField, Min(0.1f)] private float fallBelowDuration = 0.8f;
    [SerializeField, Min(0f)] private float belowCameraOffset = 2f;

    private bool isTransitioningToGameplay;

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
        if (isTransitioningToGameplay)
            return;

        if (!ValidateEmotionSelection() || !ValidateTowerSelection())
            return;

        SaveSystem.ClearLoaded();

        BeginStartGameTransition(gameplaySceneName);
    }

    public void BeginStartGameTransition(string targetSceneName)
    {
        if (isTransitioningToGameplay)
            return;

        isTransitioningToGameplay = true;
        Time.timeScale = 1f;

        StartCoroutine(PlayStartGameTransition(targetSceneName));
    }

    private IEnumerator PlayStartGameTransition(string targetSceneName)
    {
        SetAllPanels(false);

        if (uiRootToHide != null)
            uiRootToHide.SetActive(false);

        TooltipManager.Instance?.HideTooltipImmediately();

        if (menuSakero == null)
            menuSakero = FindAnyObjectByType<SakeroFallingAnimation>();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (menuSakero == null || mainCamera == null)
        {
            SceneManager.LoadScene(targetSceneName);
            yield break;
        }

        menuSakero.gameObject.SetActive(true);

        Transform sakeroTransform = menuSakero.transform;
        Vector3 startPos = sakeroTransform.position;
        float viewportZ = mainCamera.WorldToViewportPoint(startPos).z;

        Vector3 centerPos = mainCamera.ViewportToWorldPoint(
            new Vector3(0.5f, 0.5f, viewportZ)
        );
        centerPos.z = startPos.z;

        Vector3 belowPos = mainCamera.ViewportToWorldPoint(
            new Vector3(0.5f, 0f, viewportZ)
        );
        belowPos.x = centerPos.x;
        belowPos.y -= belowCameraOffset;
        belowPos.z = startPos.z;

        // Wait one frame so the button click that started the game does not trigger skip.
        yield return null;

        // Phase 1: Lerp Sakero to the center of the screen.
        float timer = 0f;

        while (timer < moveToCenterDuration)
        {
            if (IsSkipPressed())
            {
                SceneManager.LoadScene(targetSceneName);
                yield break;
            }

            timer += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timer / moveToCenterDuration));
            menuSakero.SetBaseWorldPosition(Vector3.Lerp(startPos, centerPos, t));

            yield return null;
        }

        menuSakero.SetBaseWorldPosition(centerPos);

        // Phase 2: Hold falling animation in the center.
        timer = 0f;

        while (timer < centerHoldDuration)
        {
            if (IsSkipPressed())
            {
                SceneManager.LoadScene(targetSceneName);
                yield break;
            }

            timer += Time.deltaTime;
            yield return null;
        }

        // Phase 3: Drop below the camera, then switch scenes.
        menuSakero.SetPositionControlEnabled(false);

        SoundFXManager.Instance?.PlaySound("SakeroFall", 0.8f, 0f, 30);

        Vector3 dropStartPos = sakeroTransform.position;
        timer = 0f;

        while (timer < fallBelowDuration)
        {
            if (IsSkipPressed())
            {
                SceneManager.LoadScene(targetSceneName);
                yield break;
            }

            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / fallBelowDuration);
            float eased = t * t;

            sakeroTransform.position = Vector3.Lerp(dropStartPos, belowPos, eased);

            yield return null;
        }

        sakeroTransform.position = belowPos;
        SceneManager.LoadScene(targetSceneName);
    }

    private static bool IsSkipPressed()
    {
        return Mouse.current != null &&
               Mouse.current.leftButton.wasPressedThisFrame;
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

    public void ShowAttunementSelection()
    {
        if (!ValidateTowerSelection())
            return;

        SetAllPanels(false);
        attunementSelectionPanel.SetActive(true);
        ResetPointer();
    }

    public void ShowPrestigeSelection() => ShowAttunementSelection();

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

        if (attunementSelectionPanel != null)
            attunementSelectionPanel.SetActive(active);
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