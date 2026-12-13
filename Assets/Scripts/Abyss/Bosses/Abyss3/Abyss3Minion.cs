using UnityEngine;

public class Abyss3Minion : MonoBehaviour
{
    private Abyss3Boss boss;

    public void Initialize(Abyss3Boss bossController)
    {
        boss = bossController;
    }

    public bool BelongsTo(Abyss3Boss bossController)
    {
        return boss != null && boss == bossController;
    }

    public void ClearBoss()
    {
        boss = null;
    }

    public void RegisterKill()
    {
        if (boss != null && boss.gameObject.activeInHierarchy)
            boss.RegisterMinionKill();
    }

    private void OnDisable()
    {
        boss = null;
    }
}
