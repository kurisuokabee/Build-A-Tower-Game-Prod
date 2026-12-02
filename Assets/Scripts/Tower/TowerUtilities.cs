
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TowerUtilities : MonoBehaviour
{
    public static TowerUtilities Instance { get; private set; }

    [Header("Utility Buttons")]
    [SerializeField] private Button rageButton;
    [SerializeField] private Button zealButton;
    [SerializeField] private Button serenityButton;

    [Header("Cooldown Fill Images")]
    [SerializeField] private Image rageCooldownFill;
    [SerializeField] private Image zealCooldownFill;
    [SerializeField] private Image serenityCooldownFill;

    [Header("Cooldown Text")]
    [SerializeField] private TMP_Text rageCooldownText;
    [SerializeField] private TMP_Text zealCooldownText;
    [SerializeField] private TMP_Text serenityCooldownText;

    [Header("Rage")]
    [SerializeField] private float rageDuration = 10f;
    [SerializeField] private float rageCooldown = 180f;
    [SerializeField] private float rageMultiplier = 1.5f;

    [Header("Zeal")]
    [SerializeField] private float zealDuration = 5f;
    [SerializeField] private float zealCooldown = 240f;

    [Header("Serenity")]
    [SerializeField] private float serenityDuration = 3f;
    [SerializeField] private float serenityCooldown = 300f;

    [Header("Active Utility Effect")]
    [SerializeField] private ParticleSystem activeUtilityEffect;

    private float rageEndTime;
    private float zealEndTime;
    private float serenityEndTime;

    private float rageReadyTime;
    private float zealReadyTime;
    private float serenityReadyTime;    

    private bool rageWasReady;
    private bool zealWasReady;
    private bool serenityWasReady;

    public bool IsRageActive => Time.time < rageEndTime;
    public bool IsZealActive => Time.time < zealEndTime;
    public bool IsSerenityActive => Time.time < serenityEndTime;

    public float RageMultiplier => rageMultiplier;

    public float RageCooldownRemaining =>
        Mathf.Max(0f, rageReadyTime - Time.time);

    public float ZealCooldownRemaining =>
        Mathf.Max(0f, zealReadyTime - Time.time);

    public float SerenityCooldownRemaining =>
        Mathf.Max(0f, serenityReadyTime - Time.time);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (rageButton != null)
            rageButton.onClick.AddListener(UseRage);

        if (zealButton != null)
            zealButton.onClick.AddListener(UseZeal);

        if (serenityButton != null)
            serenityButton.onClick.AddListener(UseSerenity);

        InitializeFill(rageCooldownFill);
        InitializeFill(zealCooldownFill);
        InitializeFill(serenityCooldownFill);
    }

    private void Start()
    {
        if (SaveSystem.LoadedData != null &&
            SaveSystem.LoadedData.utilityCooldowns != null)
        {
            RestoreSaveData(
                SaveSystem.LoadedData.utilityCooldowns
            );
        }
        else
        {
            // New game: Start all utilities on cooldown.
            rageReadyTime = Time.time + rageCooldown;
            zealReadyTime = Time.time + zealCooldown;
            serenityReadyTime = Time.time + serenityCooldown;
        }

        UpdateButtonStates();
        UpdateCooldownFills();
        UpdateCooldownTexts();

        rageWasReady = RageCooldownRemaining <= 0f;
        zealWasReady = ZealCooldownRemaining <= 0f;
        serenityWasReady = SerenityCooldownRemaining <= 0f;
    }

    private void Update()
    {
        HandleUtilityInput();
        CheckUtilityReadySounds();

        UpdateButtonStates();
        UpdateCooldownFills();
        UpdateCooldownTexts();
        UpdateUtilityEffect();
    }

    private void InitializeFill(Image fill)
    {
        if (fill == null)
            return;

        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Vertical;
        fill.fillOrigin = (int)Image.OriginVertical.Bottom;
        fill.fillAmount = 0f;
    }

    private void UpdateUtilityEffect()
    {
        if (activeUtilityEffect == null)
            return;

        bool anyUtilityActive =
            IsRageActive ||
            IsZealActive ||
            IsSerenityActive;

        if (anyUtilityActive && !activeUtilityEffect.isPlaying)
            activeUtilityEffect.Play();
        else if (!anyUtilityActive && activeUtilityEffect.isPlaying)
            activeUtilityEffect.Stop();
    }

    private void HandleUtilityInput()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.CurrentState != GameState.Playing)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.rKey.wasPressedThisFrame)
            UseRage();

        if (Keyboard.current.zKey.wasPressedThisFrame)
            UseZeal();

        if (Keyboard.current.sKey.wasPressedThisFrame)
            UseSerenity();
    }

    private void UpdateButtonStates()
    {
        if (rageButton != null)
            rageButton.interactable = RageCooldownRemaining <= 0f;

        if (zealButton != null)
            zealButton.interactable = ZealCooldownRemaining <= 0f;

        if (serenityButton != null)
            serenityButton.interactable = SerenityCooldownRemaining <= 0f;
    }

    private void UpdateCooldownFills()
    {
        UpdateFill(rageCooldownFill, RageCooldownRemaining, rageCooldown);
        UpdateFill(zealCooldownFill, ZealCooldownRemaining, zealCooldown);
        UpdateFill(serenityCooldownFill, SerenityCooldownRemaining, serenityCooldown);
    }

    private void UpdateFill(Image fill, float remaining, float cooldown)
    {
        if (fill == null)
            return;

        fill.fillAmount = cooldown > 0f
            ? 1f - (remaining / cooldown)
            : 1f;
    }

    private void UpdateCooldownTexts()
    {
        UpdateCooldownText(rageCooldownText, "Rage", RageCooldownRemaining);
        UpdateCooldownText(zealCooldownText, "Zeal", ZealCooldownRemaining);
        UpdateCooldownText(serenityCooldownText, "Serenity", SerenityCooldownRemaining);
    }

    private void UpdateCooldownText(TMP_Text text, string utilityName, float remaining)
    {
        if (text == null)
            return;

        if (remaining > 0f)
        {
            text.text = $"{utilityName} {Mathf.CeilToInt(remaining)}s";
        }
        else
        {
            text.text = $"{utilityName} RDY";
        }
    }

    private void OnDestroy()
    {
        if (rageButton != null)
            rageButton.onClick.RemoveListener(UseRage);

        if (zealButton != null)
            zealButton.onClick.RemoveListener(UseZeal);

        if (serenityButton != null)
            serenityButton.onClick.RemoveListener(UseSerenity);

        if (Instance == this)
            Instance = null;
    }

    public void UseRage()
    {
        if (RageCooldownRemaining > 0f)
            return;

        rageEndTime = Time.time + rageDuration;
        rageReadyTime = Time.time + rageCooldown;

        Debug.Log($"Rage activated! {rageMultiplier}x attack speed and damage for {rageDuration} seconds.");
        ParticleEffectPlayer.Instance.PlayEffect(rageDuration, Color.red);
        TextPopup.Instance?.ShowPopup("Sakero Raged!");
        SoundFXManager.Instance.PlaySound("Utility", 0.5f);
        UpdateButtonStates();
    }

    public void UseZeal()
    {
        if (ZealCooldownRemaining > 0f)
            return;

        zealEndTime = Time.time + zealDuration;
        zealReadyTime = Time.time + zealCooldown;

        Debug.Log($"Zeal activated! Blocks and EXP rewards are doubled for {zealDuration} seconds.");
        TextPopup.Instance?.ShowPopup("Sakero is Zealous!");
        ParticleEffectPlayer.Instance.PlayEffect(zealDuration, Color.yellow);
        SoundFXManager.Instance.PlaySound("Utility", 0.5f);
        UpdateButtonStates();
    }

    public void UseSerenity()
    {
        if (SerenityCooldownRemaining > 0f)
            return;

        serenityEndTime = Time.time + serenityDuration;
        serenityReadyTime = Time.time + serenityCooldown;

        Debug.Log($"Serenity activated! Sakero attacks all targets for {serenityDuration} seconds.");
        ParticleEffectPlayer.Instance.PlayEffect(serenityDuration, Color.rebeccaPurple);
        TextPopup.Instance?.ShowPopup("Sakero reached Serenity!");
        SoundFXManager.Instance.PlaySound("Utility", 0.5f);
        UpdateButtonStates();
    }

    public UtilityCooldownSaveData CreateSaveData()
    {
        return new UtilityCooldownSaveData
        {
            rageRemaining = RageCooldownRemaining,
            zealRemaining = ZealCooldownRemaining,
            serenityRemaining = SerenityCooldownRemaining
        };
    }

    public void RestoreSaveData(UtilityCooldownSaveData data)
    {
        if (data == null)
            return;

        rageReadyTime = Time.time + Mathf.Max(0f, data.rageRemaining);
        zealReadyTime = Time.time + Mathf.Max(0f, data.zealRemaining);
        serenityReadyTime = Time.time + Mathf.Max(0f, data.serenityRemaining);
    }

    private void CheckUtilityReadySounds()
    {
        bool rageReady = RageCooldownRemaining <= 0f;
        bool zealReady = ZealCooldownRemaining <= 0f;
        bool serenityReady = SerenityCooldownRemaining <= 0f;

        if (rageReady && !rageWasReady)
            SoundFXManager.Instance.PlaySound("UtilityReady", 0.5f, 0, 40);

        if (zealReady && !zealWasReady)
            SoundFXManager.Instance.PlaySound("UtilityReady", 0.5f, 0, 40);

        if (serenityReady && !serenityWasReady)
            SoundFXManager.Instance.PlaySound("UtilityReady", 0.5f, 0, 40);

        rageWasReady = rageReady;
        zealWasReady = zealReady;
        serenityWasReady = serenityReady;
    }
}
