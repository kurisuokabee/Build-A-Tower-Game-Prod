using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SakeroSelectionManager : MonoBehaviour
{
    [System.Serializable]
    public class SakeroOption
    {
        public string sakeroName;
        public Button selectionButton;
        public GameObject selectionHighlight;
        public WandUnlockCondition unlockCondition = WandUnlockCondition.None;
        public GameObject lockOverlay;
    }

    [Header("Sakero Options")]
    [SerializeField] private SakeroOption[] sakeroOptions;

    [Header("Start Game")]
    [SerializeField] private Button startGameButton;
    [SerializeField] private string gameplaySceneName = "TowerBuilding";

    [Header("Testing")]
    [SerializeField] private bool unlockAllWandsForTesting;

    private const string SelectedSakeroKey = "SelectedSakero";

    private int selectedIndex;

    private void Awake()
    {
        ApplyTestingUnlockState();

        for (int i = 0; i < sakeroOptions.Length; i++)
        {
            int index = i;

            if (sakeroOptions[i].selectionButton != null)
            {
                sakeroOptions[i].selectionButton.onClick.AddListener(
                    () => SelectSakero(index)
                );
            }
        }

        if (startGameButton != null)
            startGameButton.onClick.AddListener(StartGame);
    }

    private void Start()
    {
        if (sakeroOptions == null || sakeroOptions.Length == 0)
            return;

        selectedIndex = Mathf.Clamp(
            PlayerPrefs.GetInt(SelectedSakeroKey, 0),
            0,
            sakeroOptions.Length - 1
        );

        if (!IsOptionUnlocked(selectedIndex))
            selectedIndex = FindFirstUnlockedIndex();

        UpdateSelection();
    }

    private void OnEnable()
    {
        WandUnlockManager.OnUnlocksChanged += UpdateSelection;
        UpdateSelection();
    }

    private void OnDisable()
    {
        WandUnlockManager.OnUnlocksChanged -= UpdateSelection;
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            return;

        ApplyTestingUnlockState();
    }

    private void ApplyTestingUnlockState()
    {
        bool unlockAll = unlockAllWandsForTesting;
#if UNITY_EDITOR
        if (EditorGameState.ShouldUnlockAll)
            unlockAll = true;
        else if (EditorGameState.IsTestingLockedMode ||
                 EditorGameState.WasFreshStartThisSession)
            unlockAll = false;
#endif
        WandUnlockManager.SetUnlockAllForTesting(unlockAll);
    }

    [ContextMenu("Unlock All Wands (Save)")]
    private void UnlockAllWandsSaved()
    {
        WandUnlockManager.UnlockAll();
    }

    [ContextMenu("Reset Wand Unlocks")]
    private void ResetWandUnlocks()
    {
        unlockAllWandsForTesting = false;
        WandUnlockManager.SetUnlockAllForTesting(false);
        WandUnlockManager.ResetProgress();
        BossUnlockManager.ResetUnlocks();
        if (!IsOptionUnlocked(selectedIndex))
            selectedIndex = FindFirstUnlockedIndex();

        UpdateSelection();
    }

    private bool IsOptionUnlocked(int index)
    {
        if (sakeroOptions == null || index < 0 || index >= sakeroOptions.Length)
            return false;

        return WandUnlockManager.IsConditionMet(
            sakeroOptions[index].unlockCondition
        );
    }

    private int FindFirstUnlockedIndex()
    {
        for (int i = 0; i < sakeroOptions.Length; i++)
        {
            if (IsOptionUnlocked(i))
                return i;
        }

        return 0;
    }

    private void SelectSakero(int index)
    {
        if (!IsOptionUnlocked(index))
            return;

        selectedIndex = index;

        PlayerPrefs.SetInt(SelectedSakeroKey, selectedIndex);
        PlayerPrefs.Save();

        UpdateSelection();
    }

    private void UpdateSelection()
    {
        if (sakeroOptions == null)
            return;

        for (int i = 0; i < sakeroOptions.Length; i++)
        {
            bool unlocked = IsOptionUnlocked(i);

            if (sakeroOptions[i].selectionButton != null)
                sakeroOptions[i].selectionButton.interactable = unlocked;

            if (sakeroOptions[i].lockOverlay != null)
                sakeroOptions[i].lockOverlay.SetActive(!unlocked);

            if (sakeroOptions[i].selectionHighlight != null)
            {
                sakeroOptions[i].selectionHighlight.SetActive(
                    unlocked && i == selectedIndex
                );
            }
        }
    }

    private void StartGame()
    {
        if (sakeroOptions == null || sakeroOptions.Length == 0)
            return;

        if (!IsOptionUnlocked(selectedIndex))
            selectedIndex = FindFirstUnlockedIndex();

        PlayerPrefs.SetInt(SelectedSakeroKey, selectedIndex);
        PlayerPrefs.Save();

        Time.timeScale = 1f;

        MainMenuManager menuManager = FindAnyObjectByType<MainMenuManager>();

        if (menuManager != null)
            menuManager.BeginStartGameTransition(gameplaySceneName);
        else
            SceneManager.LoadScene(gameplaySceneName);
    }
}