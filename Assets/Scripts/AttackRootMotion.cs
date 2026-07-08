using UnityEngine;

/// <summary>
/// 攻击状态专用：进状态开 Root Motion，离状态关 Root Motion。
/// 使用引用计数防止连击切换时旧状态的 OnStateExit 踩掉新状态的 Root Motion。
/// Locomotion 不受影响。
/// </summary>
public class AttackRootMotion : StateMachineBehaviour
{
    /// <summary>当前有多少个攻击状态同时处于活跃（含过渡期）。</summary>
    private static int s_ActiveCount;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        s_ActiveCount++;
        animator.applyRootMotion = true;

        var pc = animator.GetComponent<PlayerController>();
        if (pc != null) pc.IsAttacking = true;

        // Debug: 进入攻击状态
        var si = animator.GetCurrentAnimatorStateInfo(0);
        float elapsed = pc != null ? Time.time - pc.AttackPressedTime : -1f;
        Debug.Log($"[RM] ENTER layer={layerIndex} hash={stateInfo.shortNameHash} " +
                  $"| baseLayer={si.shortNameHash} norm={si.normalizedTime:F3} " +
                  $"| ComboWindow={animator.GetBool("ComboWindow")} " +
                  $"IsCombat={animator.GetFloat("IsCombat"):F1} " +
                  $"| lastPress={elapsed:F3}s ago count={s_ActiveCount} " +
                  $"| time={Time.time:F3}");
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        s_ActiveCount--;

        if (s_ActiveCount <= 0)
        {
            s_ActiveCount = 0;
            animator.applyRootMotion = false;
            animator.ResetTrigger("MeleeAttackA");

            var pc = animator.GetComponent<PlayerController>();
            if (pc != null) pc.IsAttacking = false;

            Debug.Log($"[RM] LAST EXIT hash={stateInfo.shortNameHash} | reset MeleeAttackA | time={Time.time:F3}");
        }
    }
}
