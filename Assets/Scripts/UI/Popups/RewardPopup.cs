
using UnityEngine;
using UnityEngine.Serialization;
using TMPro;

public class RewardPopup : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text rewardText;

    [Header("Reward Colors")]
    [FormerlySerializedAs("blocksColor")]
    [SerializeField] private Color manaColor = Color.orange;
    [SerializeField] private Color expColor = Color.green;
    [SerializeField] private Color upgradePointColor = Color.red;

    [Header("Animation")]
    [SerializeField] private float floatSpeed = 1f;
    [SerializeField] private float lifetime = 1f;

    private float timer;
    private bool isPlaying;
    private bool hasReturned;

    private string manaColorTag;
    private string expColorTag;
    private string gemsColorTag;

    private void Awake()
    {
        CacheColorTags();
    }

    private void CacheColorTags()
    {
        manaColorTag = $"<color=#{ColorUtility.ToHtmlStringRGB(manaColor)}>Mana</color>";
        expColorTag = $"<color=#{ColorUtility.ToHtmlStringRGB(expColor)}>EXP</color>";
        gemsColorTag = $"<color=#{ColorUtility.ToHtmlStringRGB(upgradePointColor)}>Gems</color>";
    }

    public void Show(Vector3 position, string message)
    {
        transform.position = position;

        timer = 0f;
        hasReturned = false;
        isPlaying = true;

        if (string.IsNullOrEmpty(manaColorTag))
            CacheColorTags();

        rewardText.richText = true;
        rewardText.text = ApplyRewardColors(message);
        rewardText.color = Color.white;
    }

    private string ApplyRewardColors(string message)
    {
        if (string.IsNullOrEmpty(message))
            return message;

        if (message.IndexOf("Mana", System.StringComparison.Ordinal) >= 0)
            message = message.Replace("Mana", manaColorTag);

        if (message.IndexOf("EXP", System.StringComparison.Ordinal) >= 0)
            message = message.Replace("EXP", expColorTag);

        if (message.IndexOf("Gems", System.StringComparison.Ordinal) >= 0)
            message = message.Replace("Gems", gemsColorTag);

        return message;
    }

    private void Update()
    {
        if (!isPlaying || hasReturned)
            return;

        timer += Time.deltaTime;

        transform.position += Vector3.up * (floatSpeed * Time.deltaTime);

        Color color = Color.white;
        color.a = lifetime > 0f
            ? Mathf.Lerp(1f, 0f, timer / lifetime)
            : 0f;

        rewardText.color = color;

        if (timer >= lifetime)
        {
            hasReturned = true;
            isPlaying = false;

            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.ReturnObject(gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}
