using UnityEngine;
using UnityEngine.InputSystem;

public enum SakeroEmotionID
{
    Rage = 0,
    Zeal = 1,
    Serenity = 2,
    Resolve = 3,
    Boredom = 4,
    Bliss = 5
}

[CreateAssetMenu(
    fileName = "NewSakeroEmotion",
    menuName = "Sakero/Emotion Data"
)]
public class SakeroEmotionData : ScriptableObject
{
    [Header("Identity")]
    public SakeroEmotionID emotionID;
    public string emotionName;

    [TextArea(2, 4)]
    public string description;

    public Sprite icon;
    public Sprite cooldownBackgroundSprite;

    [Header("Timing")]
    [Min(0.1f)] public float duration = 5f;
    [Min(0.1f)] public float cooldown = 180f;

    [Header("Effect")]
    [Min(0f)] public float effectMultiplier = 1.5f;

    [Header("Feedback")]
    public Color effectColor = Color.white;
    public string activationPopup = "Sakero activated an emotion!";
    public string activationSound = "Utility";
    public string readySound = "UtilityReady";

    [Header("Optional Hotkey Override")]
    public Key hotkeyOverride = Key.None;

    public virtual void OnActivated(TowerUtilities utilities)
    {
    }

    public virtual void OnDeactivated(TowerUtilities utilities)
    {
    }
}