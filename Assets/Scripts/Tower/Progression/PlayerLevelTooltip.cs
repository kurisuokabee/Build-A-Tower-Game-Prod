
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
    [SerializeField] private float healthIncreasePerLevel = 0.12f;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (TooltipManager.Instance == null)
            return;

        int baseLevel = PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.Level
            : 1;

        int attunementLevel = PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.AttunementBonusLevel
            : (AttunementManager.Instance != null ? AttunementManager.Instance.AttunementLevel : 0);

        int abyssBonusLevel = PlayerEconomy.Instance != null
            ? PlayerEconomy.Instance.AbyssBonusLevel
            : (AbyssManager.Instance != null ? Mathf.Max(0, AbyssManager.Instance.GetCurrentAbyssLevel() - 1) : 0);

        int level = baseLevel + attunementLevel + abyssBonusLevel;

        int manaBonus = 6 * level;
        int expBonus = 9 * level;

        int sections = TowerBuilding.Instance != null
            ? TowerBuilding.Instance.Sections.Count
            : 0;

        float debrisHealthMultiplier;
        float spawnInterval;

        if (DebrisSpawner.Instance != null)
        {
            debrisHealthMultiplier =
                DebrisSpawner.Instance.GetHealthMultiplier(level, sections);
            spawnInterval =
                DebrisSpawner.Instance.GetSpawnInterval(level);
        }
        else
        {
            debrisHealthMultiplier =
                Mathf.Pow(1f + healthIncreasePerLevel, Mathf.Max(0, level - 1)) *
                (1f + sections * 0.05f);

            float progress = Mathf.InverseLerp(
                1,
                Mathf.Max(1, levelForMaximumSpawnRate),
                level
            );

            spawnInterval = Mathf.Lerp(
                startingSpawnInterval,
                minimumSpawnInterval,
                progress
            );
        }

        // Horde Enemy Scaling
        float enemySpawnInterval = EnemySpawner.Instance != null
            ? EnemySpawner.Instance.GetSpawnInterval(level)
            : Mathf.Max(2f, 13f - (level * 0.75f));

        float enemySpawnRate = 1f / enemySpawnInterval;

        float enemyHealthMultiplier = EnemySpawner.Instance != null
            ? EnemySpawner.Instance.GetHealthMultiplier(level, sections)
            : Mathf.Pow(1.16f, Mathf.Max(0, level - 1)) * (1f + sections * 0.08f);

        float enemyDamageMultiplier = EnemySpawner.Instance != null
            ? EnemySpawner.Instance.GetDamageMultiplier(level, sections)
            : Mathf.Pow(1.12f, Mathf.Max(0, level - 1)) * (1f + sections * 0.03f);

        string description =
            $"Base Level: {baseLevel}\n" +
            $"Attunement Level: +{attunementLevel}\n" +
            $"Abyss Level: +{abyssBonusLevel}\n" +
            $"Total Level: {level}\n\n" +
            $"Mana Reward: +{manaBonus}\n" +
            $"EXP Reward: +{expBonus}\n\n" +
            $"Debris HP: x{debrisHealthMultiplier:F2}\n" +
            $"Debris Spawn Rate: {1f / spawnInterval:F2} per second\n\n" +
            $"Enemy HP: x{enemyHealthMultiplier:F2}\n" +
            $"Enemy Damage: x{enemyDamageMultiplier:F2}\n" +
            $"Enemy Spawn Rate: {enemySpawnRate:F2} per second";

        if (EnemySpawner.Instance != null && EnemySpawner.Instance.IsSwarmEnabled)
        {
            EnemySpawner.Instance.GetSwarmCountRange(
                level,
                out int swarmMin,
                out int swarmMax
            );

            description += $"\nEnemy Swarm: {swarmMin} - {swarmMax} enemies";
        }

        if (UpdraftSpawner.Instance != null)
        {
            UpdraftSpawner.Instance.GetBurstCountRange(
                level,
                out int updraftMin,
                out int updraftMax
            );

            description += $"\n\nUpdraft Burst: {updraftMin} - {updraftMax} entities";
        }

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

    private void OnDisable()
    {
        TooltipManager.Instance?.HideTooltip(this);
    }
}
