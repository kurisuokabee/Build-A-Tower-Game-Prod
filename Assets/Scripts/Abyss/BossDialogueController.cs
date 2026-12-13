
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class BossDialogueController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject dialogueBox;
    [SerializeField] private TextMeshProUGUI dialogueText;

    [Header("Dialogue Timing")]
    [SerializeField] private float typingSpeed = 0.04f;
    [SerializeField] private float delayBetweenLines = 1.5f;

    [Header("World Position")]
    [SerializeField] private Vector3 positionOffset = new Vector3(0f, 2f, 0f);

    private string[] dialogueLines;
    private bool isPlaying;
    private bool isTyping;
    private bool skipRequested;

    private int currentLineIndex;
    private Coroutine dialogueCoroutine;

    public bool IsPlaying => isPlaying;

    public void PlayDialogue(BossData bossData, Transform bossTransform)
    {
        if (bossData == null ||
            bossData.dialogueLines == null ||
            bossData.dialogueLines.Length == 0 ||
            dialogueBox == null ||
            dialogueText == null ||
            bossTransform == null)
        {
            return;
        }

        if (dialogueCoroutine != null)
            StopCoroutine(dialogueCoroutine);

        dialogueLines = bossData.dialogueLines;
        currentLineIndex = 0;
        isPlaying = true;

        Time.timeScale = 0f;

        dialogueBox.transform.position =
            bossTransform.position + positionOffset;

        dialogueBox.SetActive(true);
        dialogueText.text = string.Empty;

        dialogueCoroutine = StartCoroutine(PlayDialogueSequence());
    }

    private void Update()
    {
        if (!isPlaying || Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (isTyping)
            {
                skipRequested = true;
            }
            else
            {
                SkipToNextLine();
            }
        }
    }

    private IEnumerator PlayDialogueSequence()
    {
        while (currentLineIndex < dialogueLines.Length)
        {
            string line = dialogueLines[currentLineIndex];

            dialogueText.text = string.Empty;
            isTyping = true;
            skipRequested = false;

            foreach (char character in line)
            {
                if (skipRequested)
                    break;

                dialogueText.text += character;

                yield return new WaitForSecondsRealtime(typingSpeed);
            }

            dialogueText.text = line;
            isTyping = false;

            yield return new WaitForSecondsRealtime(delayBetweenLines);

            currentLineIndex++;
        }

        EndDialogue();
    }

    private void SkipToNextLine()
    {
        if (currentLineIndex >= dialogueLines.Length - 1)
        {
            EndDialogue();
            return;
        }

        currentLineIndex++;

        if (dialogueCoroutine != null)
            StopCoroutine(dialogueCoroutine);

        dialogueCoroutine = StartCoroutine(PlayDialogueSequence());
    }

    private void EndDialogue()
    {
        if (dialogueCoroutine != null)
        {
            StopCoroutine(dialogueCoroutine);
            dialogueCoroutine = null;
        }

        isPlaying = false;
        isTyping = false;
        skipRequested = false;

        if (dialogueBox != null)
            dialogueBox.SetActive(false);

        if (GameManager.Instance == null ||
            GameManager.Instance.CurrentState != GameState.Paused)
        {
            Time.timeScale = 1f;
        }
    }

    private void OnDisable()
    {
        bool wasPlaying = isPlaying;

        if (dialogueCoroutine != null)
        {
            StopCoroutine(dialogueCoroutine);
            dialogueCoroutine = null;
        }

        isPlaying = false;
        isTyping = false;
        skipRequested = false;

        if (wasPlaying)
        {
            if (dialogueBox != null)
                dialogueBox.SetActive(false);

            if (GameManager.Instance == null ||
                GameManager.Instance.CurrentState != GameState.Paused)
            {
                Time.timeScale = 1f;
            }
        }
    }
}
