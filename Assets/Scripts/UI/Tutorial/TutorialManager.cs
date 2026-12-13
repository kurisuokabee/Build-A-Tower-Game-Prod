using System;
using System.Collections;
using UnityEngine;

public class TutorialManager : MonoBehaviour
{
    public const string TutorialCompletedKey = "HasCompletedTutorial";

    public enum TutorialStep
    {
        GatherResources,
        CameraControls,
        ConjureSection,
        UpgradeStats,
        Specialize,
        Relocate,
        Emotions,
        EscapeAbyss
    }

    [Serializable]
    public class StepContent
    {
        public TutorialStep step;
        public string title;
        [TextArea(2, 4)] public string description;
    }

    [Header("References")]
    [SerializeField] private TutorialUI tutorialUI;

    [Header("Settings")]
    [SerializeField, Min(0f)] private float startDelay = 1.4f;
    [SerializeField, Min(0f)] private float hideDelay = 0.5f;
    [SerializeField, Min(0f)] private float nextStepDelay = 1f;
    [SerializeField, Min(1f)] private float finalStepDuration = 6f;
    [SerializeField] private bool forcePlayInEditor = false;

    [Header("Tutorial Steps")]
    [SerializeField] private StepContent[] steps =
    {
        new StepContent
        {
            step = TutorialStep.GatherResources,
            title = "Gather Resources",
            description = "Hover over falling debris to destroy it and collect Mana, EXP, and Gems."
        },
        new StepContent
        {
            step = TutorialStep.CameraControls,
            title = "Camera Controls",
            description = "Drag across the screen to pan the camera and scroll to zoom in or out."
        },
        new StepContent
        {
            step = TutorialStep.ConjureSection,
            title = "Conjure a Tower Section",
            description = "Spend Mana to conjure a Tower Section. Hover any button to see its details."
        },
        new StepContent
        {
            step = TutorialStep.UpgradeStats,
            title = "Upgrade Stats",
            description = "Spend EXP to level up your Tower Sections or Sakero's Wand. Hover the buttons for details."
        },
        new StepContent
        {
            step = TutorialStep.Specialize,
            title = "Specialize with Gems",
            description = "Click a Tower Section or Sakero to spend Gems and unlock special upgrade paths."
        },
        new StepContent
        {
            step = TutorialStep.Relocate,
            title = "Relocate & Merge",
            description = "Toggle Relocation Mode to move, swap, or merge your Tower Sections. Hover the button for details."
        },
        new StepContent
        {
            step = TutorialStep.Emotions,
            title = "Emotion Abilities",
            description = "Activate your Emotion abilities for temporary buffs. Hover them to see each effect."
        },
        new StepContent
        {
            step = TutorialStep.EscapeAbyss,
            title = "Escape the Abyss",
            description = "Keep conjuring up to the build limit to summon and defeat the Abyss Bosses!"
        }
    };

    private int currentStepIndex = -1;
    private bool isTutorialActive;
    private bool isTransitioningStep;
    private bool waitingForTwoSections;
    private Coroutine stepTransitionCoroutine;
    private Coroutine finalStepCoroutine;

    private TowerBuilding subscribedTower;
    private TowerSectionUpgrade subscribedSectionUpgrade;
    private TowerRelocationMode subscribedRelocationMode;

    public static bool HasCompletedTutorial =>
        PlayerPrefs.GetInt(TutorialCompletedKey, 0) == 1;

    public static void ResetTutorialProgress()
    {
        PlayerPrefs.DeleteKey(TutorialCompletedKey);
        PlayerPrefs.Save();
    }

    private void Start()
    {
        if (tutorialUI == null)
            return;

        if (!ShouldRunTutorial())
            return;

        StartCoroutine(BeginTutorialAfterDelay());
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    private bool ShouldRunTutorial()
    {
#if UNITY_EDITOR
        if (EditorGameState.IsAnyTestingMode)
            return false;

        if (forcePlayInEditor)
            return true;
#endif
        if (SaveSystem.LoadedData != null)
            return false;

        return !HasCompletedTutorial;
    }

    public void ReplayTutorial()
    {
        StopAllCoroutines();
        stepTransitionCoroutine = null;
        finalStepCoroutine = null;
        UnsubscribeEvents();
        isTransitioningStep = false;
        waitingForTwoSections = false;
        currentStepIndex = -1;
        StartTutorialNow();
    }

    private IEnumerator BeginTutorialAfterDelay()
    {
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        StartTutorialNow();
    }

    private void StartTutorialNow()
    {
        if (steps == null || steps.Length == 0 || tutorialUI == null)
            return;

        isTutorialActive = true;
        waitingForTwoSections = false;

        SubscribeEvents();
        ShowStepAtIndex(0);
    }

    private void SubscribeEvents()
    {
        UnsubscribeEvents();

        subscribedTower = TowerBuilding.Instance;
        if (subscribedTower != null)
            subscribedTower.OnTowerSectionsChanged += HandleTowerSectionsChanged;

        subscribedSectionUpgrade = TowerSectionUpgrade.Instance;
        if (subscribedSectionUpgrade != null)
            subscribedSectionUpgrade.OnUpgradesChanged += HandleStatUpgraded;

        subscribedRelocationMode = TowerRelocationMode.Instance;
        if (subscribedRelocationMode != null)
            subscribedRelocationMode.OnModeChanged += HandleRelocationModeChanged;

        PlayerEconomy.OnResourceGained += HandleResourceGained;
        SakeroCombatUpgrade.OnUpgradesChanged += HandleStatUpgraded;
        CameraControls.OnCameraControlled += HandleCameraControlled;
        TowerSectionSelection.OnAnySelected += HandleSelectionChanged;
        TowerUtilities.OnEmotionActivated += HandleEmotionActivated;
    }

    private void UnsubscribeEvents()
    {
        if (subscribedTower != null)
        {
            subscribedTower.OnTowerSectionsChanged -= HandleTowerSectionsChanged;
            subscribedTower = null;
        }

        if (subscribedSectionUpgrade != null)
        {
            subscribedSectionUpgrade.OnUpgradesChanged -= HandleStatUpgraded;
            subscribedSectionUpgrade = null;
        }

        if (subscribedRelocationMode != null)
        {
            subscribedRelocationMode.OnModeChanged -= HandleRelocationModeChanged;
            subscribedRelocationMode = null;
        }

        PlayerEconomy.OnResourceGained -= HandleResourceGained;
        SakeroCombatUpgrade.OnUpgradesChanged -= HandleStatUpgraded;
        CameraControls.OnCameraControlled -= HandleCameraControlled;
        TowerSectionSelection.OnAnySelected -= HandleSelectionChanged;
        TowerUtilities.OnEmotionActivated -= HandleEmotionActivated;
    }

    private void ShowStepAtIndex(int index)
    {
        if (!isTutorialActive)
            return;

        if (finalStepCoroutine != null)
        {
            StopCoroutine(finalStepCoroutine);
            finalStepCoroutine = null;
        }

        if (steps == null || index < 0 || index >= steps.Length)
        {
            CompleteTutorial();
            return;
        }

        currentStepIndex = index;
        StepContent content = steps[currentStepIndex];

        // Relocate prompt waits until the player has at least 2 tower sections.
        if (content.step == TutorialStep.Relocate && GetBuiltSectionCount() < 2)
        {
            waitingForTwoSections = true;
            tutorialUI.Hide();
            return;
        }

        waitingForTwoSections = false;

        tutorialUI.ShowStep(content.title, content.description);

        if (currentStepIndex == steps.Length - 1)
            finalStepCoroutine = StartCoroutine(CompleteAfterFinalStepDelay());
    }

    private IEnumerator CompleteAfterFinalStepDelay()
    {
        yield return new WaitForSeconds(finalStepDuration);
        finalStepCoroutine = null;
        CompleteTutorial();
    }

    public void AdvanceStep()
    {
        if (!isTutorialActive || isTransitioningStep)
            return;

        int nextIndex = currentStepIndex + 1;

        if (hideDelay <= 0f && nextStepDelay <= 0f)
        {
            ShowStepAtIndex(nextIndex);
            return;
        }

        isTransitioningStep = true;
        stepTransitionCoroutine = StartCoroutine(
            TransitionToNextStep(nextIndex)
        );
    }

    private IEnumerator TransitionToNextStep(int nextIndex)
    {
        if (hideDelay > 0f)
            yield return new WaitForSeconds(hideDelay);

        if (tutorialUI != null)
            tutorialUI.Hide();

        if (nextStepDelay > 0f)
            yield return new WaitForSeconds(nextStepDelay);

        stepTransitionCoroutine = null;
        isTransitioningStep = false;
        ShowStepAtIndex(nextIndex);
    }

    public void CompleteTutorial()
    {
        if (stepTransitionCoroutine != null)
        {
            StopCoroutine(stepTransitionCoroutine);
            stepTransitionCoroutine = null;
        }

        if (finalStepCoroutine != null)
        {
            StopCoroutine(finalStepCoroutine);
            finalStepCoroutine = null;
        }

        isTutorialActive = false;
        isTransitioningStep = false;
        waitingForTwoSections = false;
        currentStepIndex = -1;

        UnsubscribeEvents();

        if (tutorialUI != null)
            tutorialUI.Hide();

        PlayerPrefs.SetInt(TutorialCompletedKey, 1);
        PlayerPrefs.Save();
    }

    private bool IsCurrentStep(TutorialStep step)
    {
        return isTutorialActive &&
               !isTransitioningStep &&
               !waitingForTwoSections &&
               currentStepIndex >= 0 &&
               currentStepIndex < steps.Length &&
               steps[currentStepIndex].step == step;
    }

    private int GetBuiltSectionCount()
    {
        return TowerBuilding.Instance != null
            ? TowerBuilding.Instance.Sections.Count
            : 0;
    }

    private void HandleResourceGained()
    {
        if (IsCurrentStep(TutorialStep.GatherResources))
            AdvanceStep();
    }

    private void HandleCameraControlled()
    {
        if (IsCurrentStep(TutorialStep.CameraControls))
            AdvanceStep();
    }

    private void HandleTowerSectionsChanged()
    {
        if (!isTutorialActive)
            return;

        int count = GetBuiltSectionCount();

        if (waitingForTwoSections && count >= 2)
        {
            ShowStepAtIndex(currentStepIndex);
            return;
        }

        if (IsCurrentStep(TutorialStep.ConjureSection) && count >= 1)
            AdvanceStep();
    }

    private void HandleStatUpgraded()
    {
        if (IsCurrentStep(TutorialStep.UpgradeStats))
            AdvanceStep();
    }

    private void HandleSelectionChanged()
    {
        if (IsCurrentStep(TutorialStep.Specialize))
            AdvanceStep();
    }

    private void HandleRelocationModeChanged(bool enabled)
    {
        if (IsCurrentStep(TutorialStep.Relocate))
            AdvanceStep();
    }

    private void HandleEmotionActivated()
    {
        if (IsCurrentStep(TutorialStep.Emotions))
            AdvanceStep();
    }
}
