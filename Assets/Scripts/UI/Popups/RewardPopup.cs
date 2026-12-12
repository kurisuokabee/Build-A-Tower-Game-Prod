
using UnityEngine;
using TMPro;

public class RewardPopup : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text rewardText;

    [Header("Reward Colors")]
    [SerializeField] private Color blocksColor = Color.orange;
    [SerializeField] private Color expColor = Color.green;
    [SerializeField] private Color upgradePointColor = Color.red;

    [Header("Animation")]
    [SerializeField] private float floatSpeed = 1f;
    [SerializeField] private float lifetime = 1f;

    private float timer;
    private bool isPlaying;
    private bool hasReturned;

    private Color originalColor;

    public void Show(Vector3 position, string message)
    {
        transform.position = position;

        timer = 0f;
        hasReturned = false;
        isPlaying = true;

        rewardText.richText = true;
        rewardText.text = ApplyRewardColors(message);
        rewardText.color = Color.white;
    }

    private string ApplyRewardColors(string message)
    {
        string blocksHex = ColorUtility.ToHtmlStringRGB(blocksColor);
        string expHex = ColorUtility.ToHtmlStringRGB(expColor);
        string upgradeHex = ColorUtility.ToHtmlStringRGB(upgradePointColor);

        message = message.Replace(
            "Mana",
            $"<color=#{blocksHex}>Mana</color>"
        );

        message = message.Replace(
            "EXP",
            $"<color=#{expHex}>EXP</color>"
        );

        message = message.Replace(
            "Gems",
            $"<color=#{upgradeHex}>Gems</color>"
        );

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
