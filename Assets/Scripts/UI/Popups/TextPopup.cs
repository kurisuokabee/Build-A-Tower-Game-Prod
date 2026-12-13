
using System.Collections;
using TMPro;
using UnityEngine;

public class TextPopup : MonoBehaviour
{   
    public static TextPopup Instance { get; private set; }

    [Header("Popup Settings")]
    [SerializeField] private TextMeshProUGUI popupText;
    [SerializeField] private float popupDuration = 1.2f;
    [SerializeField] private float popupMoveDistance = 30f;

    private RectTransform popupRect;
    private Vector2 originalPosition;
    private Coroutine popupCoroutine;
    private string persistentMessage;

    public bool IsAnimating => popupCoroutine != null;

    private void Awake()
    {
        Instance = this;

        if (popupText == null) return;

        popupRect = popupText.rectTransform;
        originalPosition = popupRect.anchoredPosition;
        popupText.gameObject.SetActive(false);
    }

    public void ShowPopup(string message)
    {
        if (popupText == null) return;

        if (popupCoroutine != null)
            StopCoroutine(popupCoroutine);

        popupText.text = message;
        popupCoroutine = StartCoroutine(AnimatePopup());
    }

    public void ShowConjuresRemaining(int remaining)
    {
        ShowPopup($"{Mathf.Max(0, remaining)} conjures until the abyss awakens");
    }

    public void ShowPersistentText(string message)
    {
        StopPopupAnimation();
        persistentMessage = message;

        if (popupText == null) return;

        popupText.text = message;
        popupText.alpha = 1f;
        popupRect.anchoredPosition = originalPosition;
        popupText.gameObject.SetActive(true);
    }

    public void ClearPersistentText()
    {
        persistentMessage = null;

        if (IsAnimating || popupText == null)
            return;

        popupText.alpha = 1f;
        popupRect.anchoredPosition = originalPosition;
        popupText.gameObject.SetActive(false);
    }

    public void HidePopup()
    {
        StopPopupAnimation();
        persistentMessage = null;

        if (popupText == null) return;

        popupText.alpha = 1f;
        popupRect.anchoredPosition = originalPosition;
        popupText.gameObject.SetActive(false);
    }

    private IEnumerator AnimatePopup()
    {
        popupText.gameObject.SetActive(true);
        popupRect.anchoredPosition = originalPosition;
        popupText.alpha = 1f;

        float timer = 0f;

        Vector2 start = originalPosition;
        Vector2 end = start + Vector2.up * popupMoveDistance;

        while (timer < popupDuration)
        {
            timer += Time.deltaTime;

            float t = popupDuration > 0f
                ? Mathf.Clamp01(timer / popupDuration)
                : 1f;

            popupRect.anchoredPosition = Vector2.Lerp(start, end, t);
            popupText.alpha = 1f - t;

            yield return null;
        }

        popupText.alpha = 1f;
        popupRect.anchoredPosition = originalPosition;

        if (!string.IsNullOrEmpty(persistentMessage))
        {
            popupText.text = persistentMessage;
            popupText.gameObject.SetActive(true);
        }
        else
        {
            popupText.gameObject.SetActive(false);
        }

        popupCoroutine = null;
    }

    private void StopPopupAnimation()
    {
        if (popupCoroutine == null) return;

        StopCoroutine(popupCoroutine);
        popupCoroutine = null;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
