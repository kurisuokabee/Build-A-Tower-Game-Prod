
public interface IWhirlwindAffectable
{
    void ApplyWhirlwindBuff(
        float speedMultiplier,
        float damageMultiplier,
        float explosionRadiusBonus
    );

    void RemoveWhirlwindBuff();
}
