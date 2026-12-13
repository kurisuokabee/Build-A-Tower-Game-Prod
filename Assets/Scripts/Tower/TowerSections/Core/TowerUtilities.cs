using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TowerUtilities : MonoBehaviour
{
    [System.Serializable]
    public class EmotionSlotUI
    {
        public Button button;
        public Image iconImage;
        public Image cooldownFill;
        public TMP_Text cooldownText;
        public TooltipTrigger tooltipTrigger;
        public Key hotkey = Key.None;
    }

    private class EmotionRuntimeState
    {
        public SakeroEmotionData data;
        public EmotionSlotUI ui;
        public Key hotkey;
        public float endTime;
        public float readyTime;
        public bool wasReady;
        public bool wasActive;

        public bool IsActive => data != null && Time.time < endTime;

        public float CooldownRemaining =>
            data != null ? Mathf.Max(0f, readyTime - Time.time) : 0f;
    }

    public static TowerUtilities Instance { get; private set; }
    public static event System.Action OnEmotionActivated;

    public static float CurrentBlissSpeedScale =>
        Instance != null ? Instance.BlissTimeScale : 1f;

    private static readonly Key[] DefaultSlotHotkeys =
    {
        Key.R,
        Key.Z,
        Key.S
    };

    [Header("Emotion Catalog")]
    [SerializeField] private List<SakeroEmotionData> allEmotions = new();

    [Header("Emotion UI Slots (3)")]
    [SerializeField] private EmotionSlotUI[] emotionSlots =
        new EmotionSlotUI[SakeroEmotionLoadout.SlotCount];

    [Header("Active Utility Effect")]
    [SerializeField] private ParticleSystem activeUtilityEffect;

    private readonly List<EmotionRuntimeState> activeSlots = new();
    private readonly Dictionary<SakeroEmotionID, EmotionRuntimeState>
        slotLookup = new();

    public bool IsRageActive => IsEmotionActive(SakeroEmotionID.Rage);
    public bool IsZealActive => IsEmotionActive(SakeroEmotionID.Zeal);
    public bool IsSerenityActive => IsEmotionActive(SakeroEmotionID.Serenity);
    public bool IsResolveActive => IsEmotionActive(SakeroEmotionID.Resolve);
    public bool IsBoredomActive => IsEmotionActive(SakeroEmotionID.Boredom);
    public bool IsBlissActive => IsEmotionActive(SakeroEmotionID.Bliss);

    public float RageMultiplier =>
        GetEmotionMultiplier(SakeroEmotionID.Rage, 1.5f);

    public float ZealMultiplier =>
        GetEmotionMultiplier(SakeroEmotionID.Zeal, 2f);

    public float ResolveMultiplier =>
        GetEmotionMultiplier(SakeroEmotionID.Resolve, 1.5f);

    public float BoredomSpawnRateMultiplier =>
        GetEmotionMultiplier(SakeroEmotionID.Boredom, 2f);

    public float BlissSpeedMultiplier
    {
        get
        {
            float raw = GetEmotionMultiplier(SakeroEmotionID.Bliss, 0.1f);

            // If left at default (>= 1) or set to 0, fall back to 0.1f (10% speed).
            if (raw <= 0f || raw >= 1f)
                return 0.1f;

            return Mathf.Clamp(raw, 0.01f, 0.99f);
        }
    }

    public float BlissTimeScale =>
        IsBlissActive ? BlissSpeedMultiplier : 1f;

    public float RageCooldownRemaining =>
        GetCooldownRemaining(SakeroEmotionID.Rage);

    public float ZealCooldownRemaining =>
        GetCooldownRemaining(SakeroEmotionID.Zeal);

    public float SerenityCooldownRemaining =>
        GetCooldownRemaining(SakeroEmotionID.Serenity);

    public float ResolveCooldownRemaining =>
        GetCooldownRemaining(SakeroEmotionID.Resolve);

    public float BoredomCooldownRemaining =>
        GetCooldownRemaining(SakeroEmotionID.Boredom);

    public float BlissCooldownRemaining =>
        GetCooldownRemaining(SakeroEmotionID.Bliss);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        SetupEquippedEmotions();
    }

    private void Start()
    {
        if (SaveSystem.LoadedData != null &&
            SaveSystem.LoadedData.utilityCooldowns != null)
        {
            RestoreSaveData(SaveSystem.LoadedData.utilityCooldowns);
        }
        else
        {
            // New game: Start all equipped emotions on cooldown.
            for (int i = 0; i < activeSlots.Count; i++)
            {
                EmotionRuntimeState slot = activeSlots[i];
                slot.readyTime = Time.time + slot.data.cooldown;
            }
        }

        UpdateSlotVisuals();

        for (int i = 0; i < activeSlots.Count; i++)
        {
            activeSlots[i].wasReady =
                activeSlots[i].CooldownRemaining <= 0f;
            activeSlots[i].wasActive = activeSlots[i].IsActive;
        }
    }

    private void Update()
    {
        HandleUtilityInput();
        UpdateEmotionLifecycles();
        CheckUtilityReadySounds();
        UpdateSlotVisuals();
        UpdateUtilityEffect();
    }

    private void SetupEquippedEmotions()
    {
        activeSlots.Clear();
        slotLookup.Clear();

        SakeroEmotionData[] equipped = null;
        bool loadedFromSave = false;

        if (SaveSystem.LoadedData != null &&
            SaveSystem.LoadedData.selectedEmotions != null &&
            SaveSystem.LoadedData.selectedEmotions.Count == SakeroEmotionLoadout.SlotCount)
        {
            equipped = new SakeroEmotionData[SakeroEmotionLoadout.SlotCount];
            loadedFromSave = true;

            for (int i = 0; i < SakeroEmotionLoadout.SlotCount; i++)
            {
                equipped[i] = SakeroEmotionLoadout.FindByID(
                    SaveSystem.LoadedData.selectedEmotions[i],
                    allEmotions
                );

                if (equipped[i] == null)
                {
                    loadedFromSave = false;
                    break;
                }
            }
        }

        if (!loadedFromSave && !SakeroEmotionLoadout.TryLoad(allEmotions, out equipped))
        {
            equipped = new SakeroEmotionData[SakeroEmotionLoadout.SlotCount];

            int count = 0;

            for (int i = 0; i < allEmotions.Count &&
                count < SakeroEmotionLoadout.SlotCount; i++)
            {
                if (allEmotions[i] != null)
                    equipped[count++] = allEmotions[i];
            }
        }

        int slotCount = emotionSlots != null ? emotionSlots.Length : 0;

        for (int i = 0; i < SakeroEmotionLoadout.SlotCount; i++)
        {
            SakeroEmotionData emotionData =
                i < equipped.Length ? equipped[i] : null;
            EmotionSlotUI slotUI = i < slotCount ? emotionSlots[i] : null;

            if (emotionData == null)
            {
                if (slotUI?.button != null)
                    slotUI.button.gameObject.SetActive(false);

                continue;
            }

            Key hotkey = ResolveSlotHotkey(i, slotUI, emotionData);

            EmotionRuntimeState state = new EmotionRuntimeState
            {
                data = emotionData,
                ui = slotUI,
                hotkey = hotkey
            };

            int runtimeIndex = activeSlots.Count;
            activeSlots.Add(state);
            slotLookup[emotionData.emotionID] = state;

            if (slotUI != null)
            {
                if (slotUI.button != null)
                {
                    slotUI.button.gameObject.SetActive(true);
                    slotUI.button.onClick.RemoveAllListeners();
                    slotUI.button.onClick.AddListener(
                        () => UseEmotionSlot(runtimeIndex)
                    );
                }

                if (slotUI.iconImage != null && emotionData.icon != null)
                    slotUI.iconImage.sprite = emotionData.icon;

                if (slotUI.cooldownFill != null &&
                    emotionData.cooldownBackgroundSprite != null)
                {
                    slotUI.cooldownFill.sprite =
                        emotionData.cooldownBackgroundSprite;
                }

                InitializeFill(slotUI.cooldownFill);

                if (slotUI.tooltipTrigger != null)
                {
                    string title = hotkey != Key.None
                        ? $"{emotionData.emotionName} ({hotkey})"
                        : emotionData.emotionName;

                    slotUI.tooltipTrigger.SetContent(
                        title,
                        emotionData.description
                    );
                }
            }
        }
    }

    private Key ResolveSlotHotkey(
        int slotIndex,
        EmotionSlotUI slotUI,
        SakeroEmotionData emotionData)
    {
        if (emotionData != null && emotionData.hotkeyOverride != Key.None)
            return emotionData.hotkeyOverride;

        if (slotUI != null && slotUI.hotkey != Key.None)
            return slotUI.hotkey;

        if (slotIndex >= 0 && slotIndex < DefaultSlotHotkeys.Length)
            return DefaultSlotHotkeys[slotIndex];

        return Key.None;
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

    private void UpdateEmotionLifecycles()
    {
        for (int i = 0; i < activeSlots.Count; i++)
        {
            EmotionRuntimeState slot = activeSlots[i];
            bool isActive = slot.IsActive;

            if (slot.wasActive && !isActive)
                slot.data.OnDeactivated(this);

            slot.wasActive = isActive;
        }
    }

    private void UpdateUtilityEffect()
    {
        if (activeUtilityEffect == null)
            return;

        bool anyUtilityActive = false;

        for (int i = 0; i < activeSlots.Count; i++)
        {
            if (activeSlots[i].IsActive)
            {
                anyUtilityActive = true;
                break;
            }
        }

        if (anyUtilityActive && !activeUtilityEffect.isPlaying)
            activeUtilityEffect.Play();
        else if (!anyUtilityActive && activeUtilityEffect.isPlaying)
            activeUtilityEffect.Stop();
    }

    private void HandleUtilityInput()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.CurrentState != GameState.Playing)
        {
            return;
        }

        if (Keyboard.current == null)
            return;

        for (int i = 0; i < activeSlots.Count; i++)
        {
            Key key = activeSlots[i].hotkey;

            if (key != Key.None && Keyboard.current[key].wasPressedThisFrame)
                UseEmotionSlot(i);
        }
    }

    private void UpdateSlotVisuals()
    {
        for (int i = 0; i < activeSlots.Count; i++)
        {
            EmotionRuntimeState slot = activeSlots[i];
            EmotionSlotUI ui = slot.ui;

            if (ui == null)
                continue;

            float remaining = slot.CooldownRemaining;

            if (ui.button != null)
                ui.button.interactable = remaining <= 0f;

            if (ui.cooldownFill != null)
            {
                ui.cooldownFill.fillAmount = slot.data.cooldown > 0f
                    ? 1f - (remaining / slot.data.cooldown)
                    : 1f;
            }

            if (ui.cooldownText != null)
            {
                ui.cooldownText.text = remaining > 0f
                    ? $"{Mathf.CeilToInt(remaining)}s"
                    : "READY";
            }
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < activeSlots.Count; i++)
        {
            if (activeSlots[i].ui?.button != null)
                activeSlots[i].ui.button.onClick.RemoveAllListeners();
        }

        if (Instance == this)
            Instance = null;
    }

    public bool IsEmotionActive(SakeroEmotionID emotionId)
    {
        return slotLookup.TryGetValue(emotionId, out EmotionRuntimeState slot) &&
               slot.IsActive;
    }

    public float GetEmotionMultiplier(
        SakeroEmotionID emotionId,
        float fallback = 1f)
    {
        return slotLookup.TryGetValue(emotionId, out EmotionRuntimeState slot)
            ? slot.data.effectMultiplier
            : fallback;
    }

    public float GetCooldownRemaining(SakeroEmotionID emotionId)
    {
        return slotLookup.TryGetValue(emotionId, out EmotionRuntimeState slot)
            ? slot.CooldownRemaining
            : 0f;
    }

    public void UseEmotion(SakeroEmotionID emotionId)
    {
        if (slotLookup.TryGetValue(emotionId, out EmotionRuntimeState slot))
            ActivateSlot(slot);
    }

    public void UseEmotionSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= activeSlots.Count)
            return;

        ActivateSlot(activeSlots[slotIndex]);
    }

    private void ActivateSlot(EmotionRuntimeState slot)
    {
        if (slot == null || slot.data == null || slot.CooldownRemaining > 0f)
            return;

        SakeroEmotionData data = slot.data;

        if (data.emotionID == SakeroEmotionID.Bliss &&
            (data.effectMultiplier <= 0f || data.effectMultiplier >= 1f))
        {
            Debug.LogWarning(
                $"Bliss '{data.name}' has effectMultiplier={data.effectMultiplier}. " +
                "Use a value between 0.01 and 0.99 (e.g. 0.1 for 10% speed). Falling back to 0.1.",
                data
            );
        }

        slot.endTime = Time.time + data.duration;
        slot.readyTime = Time.time + data.cooldown;
        slot.wasActive = true;

        data.OnActivated(this);

        ParticleEffectPlayer.Instance?.PlayEffect(
            data.duration,
            data.effectColor
        );

        if (!string.IsNullOrEmpty(data.activationPopup))
            TextPopup.Instance?.ShowPopup(data.activationPopup);

        if (!string.IsNullOrEmpty(data.activationSound))
            SoundFXManager.Instance?.PlaySound(data.activationSound, 0.5f, 0f, 40);

        UpdateSlotVisuals();
        OnEmotionActivated?.Invoke();
    }

    public void UseRage() => UseEmotion(SakeroEmotionID.Rage);
    public void UseZeal() => UseEmotion(SakeroEmotionID.Zeal);
    public void UseSerenity() => UseEmotion(SakeroEmotionID.Serenity);
    public void UseResolve() => UseEmotion(SakeroEmotionID.Resolve);
    public void UseBoredom() => UseEmotion(SakeroEmotionID.Boredom);
    public void UseBliss() => UseEmotion(SakeroEmotionID.Bliss);

    public List<SakeroEmotionID> GetEquippedEmotionIDs()
    {
        List<SakeroEmotionID> ids = new List<SakeroEmotionID>(activeSlots.Count);

        for (int i = 0; i < activeSlots.Count; i++)
        {
            if (activeSlots[i]?.data != null)
                ids.Add(activeSlots[i].data.emotionID);
        }

        return ids;
    }

    public UtilityCooldownSaveData CreateSaveData()
    {
        UtilityCooldownSaveData saveData = new UtilityCooldownSaveData
        {
            rageRemaining = RageCooldownRemaining,
            zealRemaining = ZealCooldownRemaining,
            serenityRemaining = SerenityCooldownRemaining,
            emotionCooldowns = new List<EmotionCooldownEntry>(activeSlots.Count)
        };

        for (int i = 0; i < activeSlots.Count; i++)
        {
            EmotionRuntimeState slot = activeSlots[i];

            saveData.emotionCooldowns.Add(new EmotionCooldownEntry
            {
                emotionId = slot.data.emotionID,
                remaining = slot.CooldownRemaining
            });
        }

        return saveData;
    }

    public void RestoreSaveData(UtilityCooldownSaveData data)
    {
        if (data == null)
            return;

        if (data.emotionCooldowns != null && data.emotionCooldowns.Count > 0)
        {
            for (int i = 0; i < data.emotionCooldowns.Count; i++)
            {
                EmotionCooldownEntry entry = data.emotionCooldowns[i];

                if (slotLookup.TryGetValue(
                    entry.emotionId,
                    out EmotionRuntimeState slot))
                {
                    slot.readyTime = Time.time + Mathf.Max(0f, entry.remaining);
                }
            }

            return;
        }

        // Backwards compatibility with older save files.
        if (slotLookup.TryGetValue(SakeroEmotionID.Rage, out EmotionRuntimeState rageSlot))
            rageSlot.readyTime = Time.time + Mathf.Max(0f, data.rageRemaining);

        if (slotLookup.TryGetValue(SakeroEmotionID.Zeal, out EmotionRuntimeState zealSlot))
            zealSlot.readyTime = Time.time + Mathf.Max(0f, data.zealRemaining);

        if (slotLookup.TryGetValue(SakeroEmotionID.Serenity, out EmotionRuntimeState serenitySlot))
            serenitySlot.readyTime = Time.time + Mathf.Max(0f, data.serenityRemaining);
    }

    private void CheckUtilityReadySounds()
    {
        for (int i = 0; i < activeSlots.Count; i++)
        {
            EmotionRuntimeState slot = activeSlots[i];
            bool isReady = slot.CooldownRemaining <= 0f;

            if (isReady && !slot.wasReady &&
                !string.IsNullOrEmpty(slot.data.readySound))
            {
                SoundFXManager.Instance?.PlaySound(
                    slot.data.readySound,
                    0.5f,
                    0f,
                    40
                );
            }

            slot.wasReady = isReady;
        }
    }
}