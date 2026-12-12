
using UnityEngine;

public class RewardPopupManager : MonoBehaviour
{
    public static RewardPopupManager Instance { get; private set; }

    [Header("Popup")]
    [SerializeField] private RewardPopup popupPrefab;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void ShowReward(Vector3 position, string message)
    {
        if (popupPrefab == null || ObjectPoolManager.Instance == null)
            return;

        GameObject popupObject = ObjectPoolManager.Instance.GetObject(
            popupPrefab.gameObject,
            position,
            Quaternion.identity
        );

        if (popupObject == null)
            return;

        RewardPopup popup = popupObject.GetComponent<RewardPopup>();

        if (popup != null)
            popup.Show(position, message);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
