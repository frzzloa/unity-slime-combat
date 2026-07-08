using UnityEngine;

/// <summary>
/// 受击动作类型。攻击方在 HitInterval 中指定，通过 DamageInfo 传给受击方。
/// </summary>
public enum HitReactionType
{
    None,
    Light_Front,
    Light_Back,
    Light_Left,
    Light_Right,
    Heavy_Front,
    Heavy_Back,
    Heavy_Left,
    Heavy_Right,
    KnockUp,
    KnockDown,
    Death
}

/// <summary>
/// 伤害数据结构。用 struct 避免 GC 分配。
/// </summary>
public struct DamageInfo
{
    public int damage;
    public Vector3 knockbackDirection;
    public HitReactionType reactionType;
    public GameObject source;

    public static DamageInfo Create(
        int damage,
        Vector3 knockbackDir,
        HitReactionType reactionType = HitReactionType.None,
        GameObject source = null)
    {
        return new DamageInfo
        {
            damage = damage,
            knockbackDirection = knockbackDir,
            reactionType = reactionType,
            source = source
        };
    }
}
