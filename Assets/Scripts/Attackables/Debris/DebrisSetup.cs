using UnityEngine;

[RequireComponent(typeof(DebrisMovement))]
[RequireComponent(typeof(AttackableHealth))]
[RequireComponent(typeof(AttackableReward))]
[RequireComponent(typeof(Debris))]
public class DebrisSetup : MonoBehaviour
{
    private Debris debris;

    public DebrisData DebrisData { get; private set; }
    public float HealthMultiplier { get; private set; } = 1f;

    private void Awake()
    {
        debris = GetComponent<Debris>();
    }

    public void Initialize(DebrisData data, float healthMultiplier)
    {
        if (data == null)
            return;

        DebrisData = data;
        HealthMultiplier = healthMultiplier;

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();

        if (sr != null && data.sprite != null)
            sr.sprite = data.sprite;

        float speed = Random.Range(
            data.MinFallSpeed,
            data.MaxFallSpeed
        );

        GetComponent<DebrisMovement>().Initialize(speed);

        AttackableHealth health = GetComponent<AttackableHealth>();

        if (health != null)
        {
            float scaledHealth = data.MaxHealth * healthMultiplier;
            health.InitializeHealth(scaledHealth);
        }

        AttackableReward reward = GetComponent<AttackableReward>();

        if (reward != null)
            reward.Initialize(data.type, data.BaseReward);

        DebrisSpawner.Instance?.RegisterDebris(debris);
    }

    private void OnDisable()
    {
        DebrisSpawner.Instance?.UnregisterDebris(debris);
    }
}