
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CutsceneManager : MonoBehaviour
{
    [System.Serializable]
    public class CutsceneLine
    {
        [TextArea(2, 5)]
        public string dialogue;
    }

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private GameObject dialogueBox;
    [SerializeField] private GameObject continueIcon;

    [Header("Fade")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 1.5f;

    [Header("Dialogue")]
    [SerializeField] private CutsceneLine[] dialogueLines;
    [SerializeField] private float typingSpeed = 0.04f;

    private int currentLine;
    private bool isTyping;
    private bool isPlaying;
    private Coroutine typingCoroutine;

    private void Start()
    {
        Cursor.visible = false;

        currentLine = 0;
        isPlaying = false;

        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 1f;
            fadeImage.color = color;
        }

        StartCoroutine(FadeIn());
    }

    private void Update()
    {
        if (!isPlaying || Keyboard.current == null)
            return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (isTyping)
                FinishTyping();
            else
                ShowNextLine();
        }
    }

    private void ShowNextLine()
    {
        if (currentLine >= dialogueLines.Length)
        {
            EndCutscene();
            return;
        }

        if (dialogueBox != null)
            dialogueBox.SetActive(true);

        if (continueIcon != null)
            continueIcon.SetActive(false);

        dialogueText.text = "";

        typingCoroutine = StartCoroutine(
            TypeDialogue(dialogueLines[currentLine].dialogue)
        );

        currentLine++;
    }

    private IEnumerator TypeDialogue(string dialogue)
    {
        isTyping = true;

        foreach (char character in dialogue)
        {
            dialogueText.text += character;
            yield return new WaitForSecondsRealtime(typingSpeed);
        }

        isTyping = false;
        typingCoroutine = null;

        if (continueIcon != null)
            continueIcon.SetActive(true);
    }

    private void FinishTyping()
    {
        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);

        dialogueText.text = dialogueLines[currentLine - 1].dialogue;

        isTyping = false;
        typingCoroutine = null;

        if (continueIcon != null)
            continueIcon.SetActive(true);
    }

    private void EndCutscene()
    {
        if (!isPlaying)
            return;

        isPlaying = false;

        if (dialogueBox != null)
            dialogueBox.SetActive(false);

        if (continueIcon != null)
            continueIcon.SetActive(false);

        StartCoroutine(FadeOutAndReturnToMenu());
    }

    private IEnumerator FadeIn()
    {
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);

            float timer = 0f;

            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;

                float alpha = 1f - Mathf.Clamp01(timer / fadeDuration);

                Color color = fadeImage.color;
                color.a = alpha;
                fadeImage.color = color;

                yield return null;
            }

            Color finalColor = fadeImage.color;
            finalColor.a = 0f;
            fadeImage.color = finalColor;

            fadeImage.gameObject.SetActive(false);
        }

        isPlaying = true;
        ShowNextLine();
    }

    private IEnumerator FadeOutAndReturnToMenu()
    {
        Debug.Log("Ending cutscene completed.");

        MusicManager.Instance?.FadeOutMusic(fadeDuration);

        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);

            float startAlpha = fadeImage.color.a;
            float timer = 0f;

            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;

                float alpha = Mathf.Lerp(
                    startAlpha,
                    1f,
                    Mathf.Clamp01(timer / fadeDuration)
                );

                Color color = fadeImage.color;
                color.a = alpha;
                fadeImage.color = color;

                yield return null;
            }

            Color finalColor = fadeImage.color;
            finalColor.a = 1f;
            fadeImage.color = finalColor;
        }
        else
        {
            yield return new WaitForSecondsRealtime(fadeDuration);
        }

        SaveSystem.ClearLoaded();
        SceneManager.LoadScene("MainMenu");
    }
}
