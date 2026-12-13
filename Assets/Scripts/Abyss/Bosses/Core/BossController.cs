
using System;
using UnityEngine;

[RequireComponent(typeof(AttackableHealth))]
public class BossController : MonoBehaviour
{
    [Header("Boss References")]
    [SerializeField] private AttackableHealth health;
    [SerializeField] private AttackableReward attackableReward;

    public AttackableHealth Health => health;
    public bool IsDefeated { get; private set; }

    public event Action OnBossDefeated;

    protected virtual void Awake()
    {
        if (GetType() == typeof(BossController))
        {
            BossController[] controllers = GetComponents<BossController>();

            for (int i = 0; i < controllers.Length; i++)
            {
                if (controllers[i] != this)
                {
                    enabled = false;
                    return;
                }
            }
        }

        if (health == null)
            health = GetComponent<AttackableHealth>();

        if (attackableReward == null)
            attackableReward = GetComponent<AttackableReward>();
    }

    protected virtual void OnEnable()
    {
        IsDefeated = false;

        if (health != null)
            health.OnDied += HandleDefeated;
    }

    protected virtual void OnDisable()
    {
        if (health != null)
            health.OnDied -= HandleDefeated;
    }

    public virtual void Initialize(BossData data)
    {
        if (data == null || health == null)
            return;

        IsDefeated = false;

        health.InitializeHealth(data.MaxHealth);
        health.CanTakeDamage = true;

        if (attackableReward != null)
        {
            attackableReward.Initialize(
                data.expReward,
                data.manaReward,
                data.upgradePointsReward
            );
        }
    }

    private void HandleDefeated()
    {
        if (IsDefeated)
            return;

        IsDefeated = true;

        SoundFXManager.Instance?.PlaySound("BossDeath", 0.8f, 0f, 10);

        // Ensure the boss reward is granted.
        if (attackableReward != null)
            attackableReward.GiveReward();

        OnBossDefeated?.Invoke();

        OnDefeated();
    }

    protected virtual void OnDefeated()
    {
    }
}
