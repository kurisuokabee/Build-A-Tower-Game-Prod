
using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class BossTimerUI : MonoBehaviour
{
    private TMP_Text timerText;
    private AbyssManager abyssManager;
    private int lastDisplayedSeconds = -1;

    private void Awake()
    {
        timerText = GetComponent<TMP_Text>();
        timerText.enabled = false;
    }

    private void OnEnable()
    {
        SubscribeToEvents();
    }

    private void Start()
    {
        SubscribeToEvents();

        if (abyssManager != null &&
            (abyssManager.IsBossEventActive || abyssManager.IsBossCountdownActive))
        {
            ShowTimer();
        }
        else
        {
            HideTimer(false);
        }
    }

    private void OnDisable()
    {
        UnsubscribeFromEvents();
    }

    private void SubscribeToEvents()
    {
        if (abyssManager == null)
            abyssManager = AbyssManager.Instance;

        if (abyssManager == null)
            return;

        abyssManager.OnBossTimerChanged -= UpdateTimerDisplay;
        abyssManager.OnBossEventStarted -= ShowTimer;
        abyssManager.OnBossEventEnded -= HideTimer;

        abyssManager.OnBossTimerChanged += UpdateTimerDisplay;
        abyssManager.OnBossEventStarted += ShowTimer;
        abyssManager.OnBossEventEnded += HideTimer;
    }

    private void UnsubscribeFromEvents()
    {
        if (abyssManager == null)
            return;

        abyssManager.OnBossTimerChanged -= UpdateTimerDisplay;
        abyssManager.OnBossEventStarted -= ShowTimer;
        abyssManager.OnBossEventEnded -= HideTimer;
    }

    private void ShowTimer()
    {
        timerText.enabled = true;
    }

    private void HideTimer(bool success)
    {
        timerText.enabled = false;
        lastDisplayedSeconds = -1;
    }

    private void UpdateTimerDisplay(float timeRemaining, float totalTime)
    {
        if (!timerText.enabled)
            timerText.enabled = true;

        int seconds = Mathf.CeilToInt(timeRemaining);

        if (seconds == lastDisplayedSeconds)
            return;

        lastDisplayedSeconds = seconds;
        timerText.SetText("{0}s", seconds);
    }
}
