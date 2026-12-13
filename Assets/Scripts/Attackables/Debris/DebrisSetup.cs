using UnityEngine;

[RequireComponent(typeof(DebrisMovement))]
[RequireComponent(typeof(AttackableHealth))]
[RequireComponent(typeof(AttackableReward))]
[RequireComponent(typeof(Debris))]
public class DebrisSetup : MonoBehaviour
{
    private Debris debris;
    private SpriteRenderer cachedSpriteRenderer;
    private DebrisMovement cachedMovement;
    private AttackableHealth cachedHealth;
    private AttackableReward cachedReward;

    public DebrisData DebrisData { get; private set; }
    public float HealthMultiplier { get; private set; } = 1f;

    private void Awake()
    {
        debris = GetComponent<Debris>();
        cachedSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        cachedMovement = GetComponent<DebrisMovement>();
        cachedHealth = GetComponent<AttackableHealth>();
        cachedReward = GetComponent<AttackableReward>();
    }

    public void Initialize(DebrisData data, float healthMultiplier)
    {
        if (data == null)
            return;

        DebrisData = data;
        HealthMultiplier = healthMultiplier;

        if (cachedSpriteRenderer != null && data.sprite != null)
            cachedSpriteRenderer.sprite = data.sprite;

        float speed = Random.Range(
            data.MinFallSpeed,
            data.MaxFallSpeed
        );

        if (cachedMovement != null)
            cachedMovement.Initialize(speed);

        if (cachedHealth != null)
        {
            float scaledHealth = data.MaxHealth * healthMultiplier;
            cachedHealth.InitializeHealth(scaledHealth);
        }

        if (cachedReward != null)
            cachedReward.Initialize(data.type, data.BaseReward);

        DebrisSpawner.Instance?.RegisterDebris(debris);
    }

    private void OnDisable()
    {
        DebrisSpawner.Instance?.UnregisterDebris(debris);
    }
}