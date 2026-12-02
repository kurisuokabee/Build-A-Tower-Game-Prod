
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Button))]
public class AutoButtonSound : MonoBehaviour,
    IPointerEnterHandler,
    IPointerClickHandler
{
    [Header("Sound Settings")]
    [SerializeField] private string hoverSound = "hoverSound";
    [SerializeField] private string clickSound = "clickSound";
    [SerializeField] private string disabledClickSound = "disabledClickSound";

    [SerializeField, Range(0f, 1f)]
    private float hoverVolume = 0.25f;

    [SerializeField, Range(0f, 1f)]
    private float clickVolume = 0.25f;

    [SerializeField] private int soundPriority = 40;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        PlaySound(hoverSound, hoverVolume, 0.15f);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (button == null)
            return;

        if (!button.interactable)
        {
            PlaySound(disabledClickSound, clickVolume, 0.15f);
            return;
        }

        PlaySound(clickSound, clickVolume, 0.15f);
    }

    private void PlaySound(string sound, float volume, float cooldown)
    {
        if (SoundFXManager.Instance == null)
            return;

        SoundFXManager.Instance.PlaySound(
            sound,
            volume,
            cooldown,
            soundPriority
        );
    }
}
