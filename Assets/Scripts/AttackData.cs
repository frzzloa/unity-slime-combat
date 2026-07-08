using UnityEngine;

/// <summary>
/// 单次攻击动作的伤害区间配置。一个 AttackData 对应一个攻击动画。
/// 每个攻击动作的 AnimationEvent 开头调用 SetAttackIndex(int) 选择对应的 AttackData。
/// </summary>
[CreateAssetMenu(menuName = "Combat/AttackData", fileName = "AttackData_New")]
public class AttackData : ScriptableObject
{
    [Tooltip("该攻击动作的伤害区间列表")]
    public HitInterval[] intervals = new HitInterval[]
    {
        new HitInterval { damage = 10, reactionType = HitReactionType.Light_Front }
    };
}
