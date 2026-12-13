
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

public enum GameState
{
    Playing,
    Paused,
    Won
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI Panels")]
    [SerializeField] private GameObject pauseMenuContainer;
    [SerializeField] private GameObject pausePanel;
    [FormerlySerializedAs("prestigeConfirmationPanel")]
    [SerializeField] private GameObject attunementConfirmationPanel;
    [SerializeField] private GameObject canvas;
    [SerializeField] private GameObject restartConfirmationPanel;

    [Header("Pause Panel Buttons")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [FormerlySerializedAs("prestigeButton")]
    [SerializeField] private Button attunementButton;
    [SerializeField] private Button saveAndQuitButton;
    [SerializeField] private Button restartButton;

    [Header("Restart Confirmation Buttons")]
    [SerializeField] private Button confirmRestartButton;
    [SerializeField] private Button cancelRestartButton;

    [Header("Attunement Confirmation Buttons")]
    [FormerlySerializedAs("confirmPrestigeButton")]
    [SerializeField] private Button confirmAttunementButton;
    [FormerlySerializedAs("cancelPrestigeButton")]
    [SerializeField] private Button cancelAttunementButton;
    [FormerlySerializedAs("confirmPrestigeLockedPanel")]
    [SerializeField] private GameObject confirmAttunementLockedPanel;
    [FormerlySerializedAs("prestigeWarningText")]
    [FormerlySerializedAs("confirmPrestigeLockedText")]
    [SerializeField] private TMP_Text attunementWarningText;

    [Header("Attunement Settings")]
    [FormerlySerializedAs("minPrestigeLevel")]
    [SerializeField, Min(1)] private int minAttunementLevel = 10;

    [Header("Ending Transition")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private string endingSceneName = "EndingCutscene";

    public GameState CurrentState { get; private set; }

    public bool IsAttunementUnlocked =>
        BossUnlockManager.IsBossDefeated(1);

    public bool CanAttune =>
        IsAttunementUnlocked &&
        PlayerEconomy.Instance != null &&
        PlayerEconomy.Instance.Level >= minAttunementLevel;

    private bool isAttunementConfirmationOpen;
    private bool isRestartConfirmationOpen;
    private string baseAttunementWarningText;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        if (pauseButton != null)
            pauseButton.onClick.AddListener(TogglePause);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (attunementButton != null)
            attunementButton.onClick.AddListener(OpenAttunementConfirmation);

        if (saveAndQuitButton != null)
            saveAndQuitButton.onClick.AddListener(SaveAndQuit);

        if (confirmAttunementButton != null)
            confirmAttunementButton.onClick.AddListener(ConfirmAttunement);

        if (cancelAttunementButton != null)
            cancelAttunementButton.onClick.AddListener(CancelAttunement);

        if (restartButton != null)
            restartButton.onClick.AddListener(OpenRestartConfirmation);

        if (confirmRestartButton != null)
            confirmRestartButton.onClick.AddListener(ConfirmRestart);

        if (cancelRestartButton != null)
            cancelRestartButton.onClick.AddListener(CancelRestart);
    }

    private void OnDisable()
    {
        if (pauseButton != null)
            pauseButton.onClick.RemoveListener(TogglePause);

        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(ResumeGame);

        if (attunementButton != null)
            attunementButton.onClick.RemoveListener(OpenAttunementConfirmation);

        if (saveAndQuitButton != null)
            saveAndQuitButton.onClick.RemoveListener(SaveAndQuit);

        if (confirmAttunementButton != null)
            confirmAttunementButton.onClick.RemoveListener(ConfirmAttunement);

        if (cancelAttunementButton != null)
            cancelAttunementButton.onClick.RemoveListener(CancelAttunement);

        if (restartButton != null)
            restartButton.onClick.RemoveListener(OpenRestartConfirmation);

        if (confirmRestartButton != null)
            confirmRestartButton.onClick.RemoveListener(ConfirmRestart);

        if (cancelRestartButton != null)
            cancelRestartButton.onClick.RemoveListener(CancelRestart);
    }

    private void Start()
    {
        isAttunementConfirmationOpen = false;
        isRestartConfirmationOpen = false;

        if (attunementConfirmationPanel != null)
            attunementConfirmationPanel.SetActive(false);

        if (restartConfirmationPanel != null)
            restartConfirmationPanel.SetActive(false);

        if (fadeImage != null)
        {
            SetFadeAlpha(0f);
            fadeImage.gameObject.SetActive(false);
        }

        SetGameState(GameState.Playing);
    }

    private void Update()
    {
        if (AbyssManager.Instance != null &&
            AbyssManager.Instance.IsBossDialoguePlaying)
        {
            return;
        }

        if (Keyboard.current == null ||
            !Keyboard.current.pKey.wasPressedThisFrame)
            return;

        TogglePause();
    }

    public void TogglePause()
    {
        if (AbyssManager.Instance != null &&
            AbyssManager.Instance.IsBossDialoguePlaying)
        {
            return;
        }

        if (isAttunementConfirmationOpen || isRestartConfirmationOpen)
            return;

        if (CurrentState == GameState.Playing)
            PauseGame();
        else if (CurrentState == GameState.Paused)
            ResumeGame();
    }

    public void SetGameState(GameState newState)
    {
        CurrentState = newState;

        Time.timeScale = newState == GameState.Paused ||
                         newState == GameState.Won
            ? 0f
            : 1f;

        if (pausePanel != null)
            pausePanel.SetActive(newState == GameState.Paused);
    }

    public void PauseGame()
    {
        if (CurrentState != GameState.Playing)
            return;

        SetGameState(GameState.Paused);
    }

    public void ResumeGame()
    {
        if (CurrentState != GameState.Paused ||
            isAttunementConfirmationOpen ||
            isRestartConfirmationOpen)
            return;

        SetGameState(GameState.Playing);
    }

    public void WinGame()
    {
        if (CurrentState != GameState.Playing)
            return;

        CurrentState = GameState.Won;
        Time.timeScale = 0f;

        if (PlayerEconomy.Instance != null &&
            AttunementManager.Instance != null)
        {
            AttunementManager.Instance.AddAttunementResources(
                PlayerEconomy.Instance.Mana,
                PlayerEconomy.Instance.Exp
            );
        }

        SaveSystem.DeleteSave();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(false);

        if (canvas != null)
            canvas.SetActive(false);

        StartCoroutine(LoadEndingCutscene());
    }

    private IEnumerator LoadEndingCutscene()
    {
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            SetFadeAlpha(0f);

            float timer = 0f;

            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;

                float alpha = Mathf.Clamp01(timer / fadeDuration);
                SetFadeAlpha(alpha);

                yield return null;
            }

            SetFadeAlpha(1f);
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(endingSceneName);
    }

    private void SetFadeAlpha(float alpha)
    {
        if (fadeImage == null)
            return;

        Color color = fadeImage.color;
        color.a = alpha;
        fadeImage.color = color;
    }

    private void OpenAttunementConfirmation()
    {
        if (CurrentState != GameState.Paused ||
            isAttunementConfirmationOpen ||
            isRestartConfirmationOpen)
            return;

        isAttunementConfirmationOpen = true;

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(false);

        if (attunementConfirmationPanel != null)
            attunementConfirmationPanel.SetActive(true);

        RefreshAttunementConfirmationState();
    }

    private void RefreshAttunementConfirmationState()
    {
        bool canAttune = CanAttune;

        if (confirmAttunementButton != null)
            confirmAttunementButton.interactable = canAttune;

        if (confirmAttunementLockedPanel != null)
            confirmAttunementLockedPanel.SetActive(!canAttune);

        if (attunementWarningText != null)
        {
            if (baseAttunementWarningText == null)
                baseAttunementWarningText = attunementWarningText.text;

            bool needsLevel = PlayerEconomy.Instance == null ||
                              PlayerEconomy.Instance.Level < minAttunementLevel;

            if (!needsLevel)
            {
                attunementWarningText.text = baseAttunementWarningText;
            }
            else
            {
                string lockMessage = $"Reach Level {minAttunementLevel} in this run to Attune.";

                attunementWarningText.text = string.IsNullOrEmpty(baseAttunementWarningText)
                    ? lockMessage
                    : $"{baseAttunementWarningText}\n\n{lockMessage}";
            }
        }
    }

    private void CancelAttunement()
    {
        if (!isAttunementConfirmationOpen)
            return;

        isAttunementConfirmationOpen = false;

        if (attunementConfirmationPanel != null)
            attunementConfirmationPanel.SetActive(false);

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(true);
    }

    private void ConfirmAttunement()
    {
        if (!isAttunementConfirmationOpen || !CanAttune)
            return;

        if (PlayerEconomy.Instance == null ||
            AttunementManager.Instance == null)
        {
            Debug.LogError(
                "Cannot Attune: PlayerEconomy or AttunementManager is missing."
            );
            return;
        }

        int currentMana = PlayerEconomy.Instance.Mana;
        int currentExp = PlayerEconomy.Instance.Exp;

        AttunementManager.Instance.AddAttunementResources(
            currentMana,
            currentExp
        );

        SaveSystem.DeleteSave();

        isAttunementConfirmationOpen = false;

        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void SaveAndQuit()
    {
        if (CurrentState != GameState.Paused)
            return;

        if (!SaveSystem.Save())
        {
            Debug.LogError(
                "Save failed. Returning to the Main Menu was cancelled."
            );
            return;
        }

        SaveSystem.ClearLoaded();

        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void OpenRestartConfirmation()
    {
        if (CurrentState != GameState.Paused ||
            isAttunementConfirmationOpen ||
            isRestartConfirmationOpen)
            return;

        isRestartConfirmationOpen = true;

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(false);

        if (restartConfirmationPanel != null)
            restartConfirmationPanel.SetActive(true);
    }

    private void CancelRestart()
    {
        if (!isRestartConfirmationOpen)
            return;

        isRestartConfirmationOpen = false;

        if (restartConfirmationPanel != null)
            restartConfirmationPanel.SetActive(false);

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(true);
    }

    private void ConfirmRestart()
    {
        if (!isRestartConfirmationOpen)
            return;

        isRestartConfirmationOpen = false;

        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }
}
