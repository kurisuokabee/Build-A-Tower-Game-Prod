
using UnityEngine;
using UnityEngine.UI;

public class SakeroSpawner : MonoBehaviour
{
    public enum SpawnSelectionMode
    {
        PlayerPrefs,
        Inspector
    }

    [System.Serializable]
    public class SakeroOption
    {
        public WandData wandData;
        public Sprite cursorSprite;
    }

    [Header("Shared Sakero")]
    [SerializeField] private GameObject sharedSakeroPrefab;

    [Header("Wand Options")]
    [SerializeField] private SakeroOption[] sakeroOptions;

    [Header("Spawn Selection")]
    [SerializeField] private SpawnSelectionMode selectionMode =
        SpawnSelectionMode.PlayerPrefs;

    [SerializeField] private int inspectorWandIndex;

    [Header("Spawn Position")]
    [SerializeField] private Transform spawnPoint;

    [Header("Custom Cursor")]
    [SerializeField] private Image cursorImage;
    [SerializeField] private SakeroPlatformTooltip platformTooltip;

    private const string SelectedSakeroKey = "SelectedSakero";

    public static int CurrentSelectedIndex { get; private set; } = -1;

    private void Start()
    {
        SpawnSakero();
    }

    private void SpawnSakero()
    {
        if (sharedSakeroPrefab == null)
        {
            Debug.LogError("Shared Sakero prefab is missing!", this);
            return;
        }

        if (sakeroOptions == null || sakeroOptions.Length == 0)
        {
            Debug.LogError("No Sakero options assigned!", this);
            return;
        }

        int selectedIndex = selectionMode == SpawnSelectionMode.Inspector
            ? inspectorWandIndex
            : (SaveSystem.LoadedData != null && SaveSystem.LoadedData.selectedSakeroIndex >= 0
                ? SaveSystem.LoadedData.selectedSakeroIndex
                : PlayerPrefs.GetInt(SelectedSakeroKey, 0));

        selectedIndex = Mathf.Clamp(
            selectedIndex,
            0,
            sakeroOptions.Length - 1
        );

        CurrentSelectedIndex = selectedIndex;

        SakeroOption selected = sakeroOptions[selectedIndex];

        if (selected.wandData == null)
        {
            Debug.LogError("Selected WandData is missing!", this);
            return;
        }

        if (cursorImage != null)
            cursorImage.sprite = selected.cursorSprite;

        Transform parent = spawnPoint != null
            ? spawnPoint
            : transform;

        GameObject sakero = Instantiate(sharedSakeroPrefab, parent);

        sakero.transform.localPosition = new Vector3(0f, 1f, 0f);
        sakero.transform.localRotation = Quaternion.identity;

        SakeroWand wand = sakero.GetComponent<SakeroWand>();

        if (wand == null)
        {
            Debug.LogError(
                "Shared Sakero prefab is missing SakeroWand!",
                sakero
            );

            Destroy(sakero);
            return;
        }

        if (!wand.Initialize(selected.wandData))
        {
            Debug.LogError(
                $"Failed to initialize wand: {selected.wandData.name}",
                sakero
            );

            Destroy(sakero);
            return;
        }

        if (SaveSystem.LoadedData != null &&
            SaveSystem.LoadedData.sakeroWandUpgrade != SakeroWandUpgradeTree.UpgradeChoice.None)
        {
            SakeroWandUpgradeTree wandUpgradeTree =
                sakero.GetComponent<SakeroWandUpgradeTree>();

            if (wandUpgradeTree != null)
            {
                wandUpgradeTree.RestoreSavedUpgrade(
                    SaveSystem.LoadedData.sakeroWandUpgrade
                );
            }
        }

        if (platformTooltip != null)
            platformTooltip.Initialize(wand);

        SakeroCombatUpgrade upgrade =
            FindAnyObjectByType<SakeroCombatUpgrade>();

        if (upgrade != null)
            upgrade.SetSakeroWand(wand);
        else
            Debug.LogError("SakeroCombatUpgrade manager not found!");

        SakeroCombatUpgradeUI upgradeUI =
            FindAnyObjectByType<SakeroCombatUpgradeUI>();

        if (upgradeUI != null && upgrade != null)
            upgradeUI.Initialize(upgrade);
    }
}
