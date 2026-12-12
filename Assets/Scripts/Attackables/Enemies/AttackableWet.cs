
using UnityEngine;

public class AttackableWet : MonoBehaviour
{
    [Header("Wet Effect")]
    [SerializeField, Min(0f)] private float wetDuration = 5f;

    private float wetTimer;

    public bool IsWet => wetTimer > 0f;

    public float RemainingDuration => wetTimer;

    private void Update()
    {
        if (wetTimer <= 0f)
            return;

        wetTimer -= Time.deltaTime;

        if (wetTimer < 0f)
            wetTimer = 0f;
    }

    public void ApplyWet()
    {
        // Refresh Wet to its full duration.
        wetTimer = wetDuration;
    }

    public void ResetWet()
    {
        wetTimer = 0f;
    }

    private void OnDisable()
    {
        ResetWet();
    }
}
