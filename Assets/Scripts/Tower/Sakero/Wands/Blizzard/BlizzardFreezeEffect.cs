
using UnityEngine;

public class BlizzardFreezeEffect : MonoBehaviour
{
    private AttackableHealth health;
    private float freezeTimer;

    public bool IsFrozen => freezeTimer > 0f;

    private void Awake()
    {
        health = GetComponent<AttackableHealth>();
    }

    private void OnEnable()
    {
        freezeTimer = 0f;
    }

    private void Update()
    {
        if (freezeTimer <= 0f)
            return;

        freezeTimer -= Time.deltaTime;

        if (freezeTimer < 0f)
            freezeTimer = 0f;
    }

    public void ApplyFreeze(float duration)
    {
        if (duration <= 0f)
            return;

        if (health == null)
            health = GetComponent<AttackableHealth>();

        if (health == null || !health.IsAlive)
            return;

        freezeTimer = Mathf.Max(freezeTimer, duration);
        health.ApplyStun(duration);
    }

    public void ResetFreeze()
    {
        freezeTimer = 0f;
    }
}
