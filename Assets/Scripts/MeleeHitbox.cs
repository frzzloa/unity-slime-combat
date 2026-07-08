using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 伤害区间配置。每个区间代表攻击动画中的一次伤害判定窗口。
/// </summary>
[System.Serializable]
public struct HitInterval
{
    [Tooltip("伤害值")]
    public int damage;

    [Tooltip("受击动作类型（决定受击方播放什么动画）")]
    public HitReactionType reactionType;
}

/// <summary>
/// 近战攻击碰撞盒。挂在角色前方的空节点上。
/// 每个攻击动作的 AnimationEvent 开头调 SetAttackIndex(int) 选择 AttackData。
/// 伤害区间用 EnableHitbox(int) 选择 intervalIndex。
/// </summary>
public class MeleeHitbox : MonoBehaviour
{
    /// <summary>当玩家（Faction.Player）造成伤害时触发。参数：伤害值, 目标GameObject</summary>
    public static System.Action<int, GameObject> OnPlayerDamageDealt;

    [Header("Attack Data")]
    [Tooltip("所有攻击动作的数据列表，attackIndex 对应数组索引")]
    [SerializeField] private AttackData[] attackDataList;

    [Header("Shape")]
    [Tooltip("Box 半尺寸: X=宽 Y=高 Z=深")]
    [SerializeField] private Vector3 halfExtents = new Vector3(0.8f, 1.0f, 1.5f);

    [Header("Target")]
    [Tooltip("检测的目标层级")]
    [SerializeField] private LayerMask targetLayers = 1;

    [Header("Owner")]
    [Tooltip("攻击者 Transform，用于计算方向和阵营")]
    [SerializeField] private Transform owner;

    private bool isActive;
    private int currentAttackIndex;
    private int currentIntervalIndex;
    private readonly Collider[] hitBuffer = new Collider[16];
    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private Faction ownerFaction;

    private void Awake()
    {
        if (owner == null)
            owner = transform.root;

        var h = owner != null ? owner.GetComponent<HealthComponent>() : null;
        ownerFaction = h != null ? h.Team : Faction.Enemy;
    }

    private void Update()
    {
        if (!isActive) return;
        if (attackDataList == null || attackDataList.Length == 0) return;
        if (currentAttackIndex >= attackDataList.Length) return;

        var data = attackDataList[currentAttackIndex];
        if (data == null || data.intervals == null || data.intervals.Length == 0) return;
        if (currentIntervalIndex >= data.intervals.Length) return;

        int count = Physics.OverlapBoxNonAlloc(
            transform.position, halfExtents, hitBuffer,
            transform.rotation, targetLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            var target = hitBuffer[i].GetComponentInParent<IDamageable>();
            if (target == null) continue;
            if (hitTargets.Contains(target)) continue;
            if (target.Team == ownerFaction) continue;
            if (target.IsDead) continue;

            hitTargets.Add(target);

            var interval = data.intervals[currentIntervalIndex];
            Vector3 dir = (hitBuffer[i].transform.position - owner.position).normalized;
            var info = DamageInfo.Create(
                damage: interval.damage,
                knockbackDir: dir,
                reactionType: interval.reactionType,
                source: owner.gameObject
            );
            target.TakeDamage(info);

            // 玩家造成伤害时通知 DualFormController
            if (ownerFaction == Faction.Player)
                OnPlayerDamageDealt?.Invoke(interval.damage, hitBuffer[i].gameObject);
        }
    }

    public void SetAttackIndex(int attackIndex = 0)
    {
        currentAttackIndex = attackIndex;
    }

    public void EnableHitbox(int intervalIndex = 0)
    {
        currentIntervalIndex = Mathf.Clamp(intervalIndex, 0, 99);
        isActive = true;
        hitTargets.Clear();
    }

    public void DisableHitbox()
    {
        isActive = false;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isActive ? Color.red : new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);
    }
#endif
}
