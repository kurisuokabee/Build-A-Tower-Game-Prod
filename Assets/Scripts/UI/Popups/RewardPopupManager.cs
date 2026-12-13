
using System.Collections.Generic;
using UnityEngine;

public class RewardPopupManager : MonoBehaviour
{
    public static RewardPopupManager Instance { get; private set; }

    [Header("Popup")]
    [SerializeField] private RewardPopup popupPrefab;

    private readonly Dictionary<GameObject, RewardPopup> popupCache = new();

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

        if (!popupCache.TryGetValue(popupObject, out RewardPopup popup) || popup == null)
        {
            popup = popupObject.GetComponent<RewardPopup>();
            popupCache[popupObject] = popup;
        }

        if (popup != null)
            popup.Show(position, message);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
