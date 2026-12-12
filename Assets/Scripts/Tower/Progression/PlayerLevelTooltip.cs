
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerLevelTooltip : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("Tooltip Content")]
    [SerializeField] private string tooltipTitle = "Player Level Bonuses";

    [Header("Debris Spawn Settings")]
    [SerializeField] private float startingSpawnInterval = 0.5f;
    [SerializeField] private float minimumSpawnInterval = 0.2f;
    [SerializeField] private int levelForMaximumSpawnRate = 15;

    [Header("Debris Health Settings")]
    [SerializeField] private float healthIncreasePerLevel = 0.1f;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (TooltipManager.Instance == null)
            return;

        int level = PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.Level
            : 1;

        int blocksBonus = 6 * level;
        int expBonus = 9 * level;

        float debrisHealthMultiplier =
            1f + Mathf.Max(0, level - 1) * healthIncreasePerLevel;

        float progress = Mathf.InverseLerp(
            1,
            Mathf.Max(1, levelForMaximumSpawnRate),
            level
        );

        // Horde Enemy Scaling
        float enemySpawnInterval = Mathf.Max(2f, 13f - (level * 0.75f));

        float enemySpawnRate = 1f / enemySpawnInterval;

        float enemyHealthMultiplier = 1f + (level / 2f * 0.05f);

        float spawnInterval = Mathf.Lerp(
            startingSpawnInterval,
            minimumSpawnInterval,
            progress
        );

        string description =
            $"Mana Reward: +{blocksBonus}\n" +
            $"EXP Reward: +{expBonus}\n\n" +
            $"Debris HP: x{debrisHealthMultiplier:F2}\n" +
            $"Debris Spawn Rate: {1f / spawnInterval:F2} per second\n\n" +
            $"Enemy HP: x{enemyHealthMultiplier:F2}\n" +
            $"Enemy Spawn Rate: {enemySpawnRate:F2} per second" ;
           

        TooltipManager.Instance.ShowTooltip(
            tooltipTitle,
            description,
            this
        );
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipManager.Instance == null)
            return;

        TooltipManager.Instance.HideTooltip(this);
    }
}
