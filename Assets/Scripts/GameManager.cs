
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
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
    [SerializeField] private GameObject prestigeConfirmationPanel;
    [SerializeField] private GameObject canvas;
    [SerializeField] private GameObject restartConfirmationPanel;

    [Header("Pause Panel Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button prestigeButton;
    [SerializeField] private Button saveAndQuitButton;
    [SerializeField] private Button restartButton;

    [Header("Restart Confirmation Buttons")]
    [SerializeField] private Button confirmRestartButton;
    [SerializeField] private Button cancelRestartButton;

    [Header("Prestige Confirmation Buttons")]
    [SerializeField] private Button confirmPrestigeButton;
    [SerializeField] private Button cancelPrestigeButton;

    [Header("Ending Transition")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private string endingSceneName = "EndingCutscene";

    public GameState CurrentState { get; private set; }

    private bool isPrestigeConfirmationOpen;
    private bool isRestartConfirmationOpen;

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
        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (prestigeButton != null)
            prestigeButton.onClick.AddListener(OpenPrestigeConfirmation);

        if (saveAndQuitButton != null)
            saveAndQuitButton.onClick.AddListener(SaveAndQuit);

        if (confirmPrestigeButton != null)
            confirmPrestigeButton.onClick.AddListener(ConfirmPrestige);

        if (cancelPrestigeButton != null)
            cancelPrestigeButton.onClick.AddListener(CancelPrestige);

        if (restartButton != null)
            restartButton.onClick.AddListener(OpenRestartConfirmation);

        if (confirmRestartButton != null)
            confirmRestartButton.onClick.AddListener(ConfirmRestart);

        if (cancelRestartButton != null)
            cancelRestartButton.onClick.AddListener(CancelRestart);
    }

    private void OnDisable()
    {
        if (resumeButton != null)
            resumeButton.onClick.RemoveListener(ResumeGame);

        if (prestigeButton != null)
            prestigeButton.onClick.RemoveListener(OpenPrestigeConfirmation);

        if (saveAndQuitButton != null)
            saveAndQuitButton.onClick.RemoveListener(SaveAndQuit);

        if (confirmPrestigeButton != null)
            confirmPrestigeButton.onClick.RemoveListener(ConfirmPrestige);

        if (cancelPrestigeButton != null)
            cancelPrestigeButton.onClick.RemoveListener(CancelPrestige);

        if (restartButton != null)
            restartButton.onClick.RemoveListener(OpenRestartConfirmation);

        if (confirmRestartButton != null)
            confirmRestartButton.onClick.RemoveListener(ConfirmRestart);

        if (cancelRestartButton != null)
            cancelRestartButton.onClick.RemoveListener(CancelRestart);
    }

    private void Start()
    {
        isPrestigeConfirmationOpen = false;
        isRestartConfirmationOpen = false;

        if (prestigeConfirmationPanel != null)
            prestigeConfirmationPanel.SetActive(false);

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

        if (isPrestigeConfirmationOpen || isRestartConfirmationOpen)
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
            isPrestigeConfirmationOpen ||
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

    private void OpenPrestigeConfirmation()
    {
        if (CurrentState != GameState.Paused ||
            isPrestigeConfirmationOpen ||
            isRestartConfirmationOpen)
            return;

        isPrestigeConfirmationOpen = true;

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(false);

        if (prestigeConfirmationPanel != null)
            prestigeConfirmationPanel.SetActive(true);
    }

    private void CancelPrestige()
    {
        if (!isPrestigeConfirmationOpen)
            return;

        isPrestigeConfirmationOpen = false;

        if (prestigeConfirmationPanel != null)
            prestigeConfirmationPanel.SetActive(false);

        if (pauseMenuContainer != null)
            pauseMenuContainer.SetActive(true);
    }

    private void ConfirmPrestige()
    {
        if (!isPrestigeConfirmationOpen)
            return;

        if (PlayerEconomy.Instance == null ||
            PrestigeManager.Instance == null)
        {
            Debug.LogError(
                "Cannot Prestige: PlayerEconomy or PrestigeManager is missing."
            );
            return;
        }

        int currentMana = PlayerEconomy.Instance.Mana;
        int currentExp = PlayerEconomy.Instance.Exp;

        PrestigeManager.Instance.AddPrestigeResources(
            currentMana,
            currentExp
        );

        SaveSystem.DeleteSave();

        isPrestigeConfirmationOpen = false;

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
            isPrestigeConfirmationOpen ||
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
