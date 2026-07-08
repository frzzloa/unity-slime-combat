/// <summary>
/// 伤害接口。所有可被攻击的对象必须实现此接口。
/// </summary>
public interface IDamageable
{
    /// <summary>受到伤害</summary>
    void TakeDamage(DamageInfo damage);

    /// <summary>所属阵营，用于防友伤</summary>
    Faction Team { get; }

    /// <summary>是否已死亡</summary>
    bool IsDead { get; }
}

/// <summary>
/// 阵营枚举
/// </summary>
public enum Faction
{
    Player,
    Enemy,
    Neutral
}
