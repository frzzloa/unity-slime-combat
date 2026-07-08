using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 受击状态专用 SMB：进状态开 Root Motion + 暂停 NavMeshAgent 位置更新。
/// 挂在 Hit Layer 的每个受击动画 State 上。
/// </summary>
public class HitReactionRootMotion : StateMachineBehaviour
{
    private static int s_ActiveCount;
    private static bool s_WasRootMotionEnabledBeforeHit;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (s_ActiveCount == 0)
            s_WasRootMotionEnabledBeforeHit = animator.applyRootMotion;

        s_ActiveCount++;
        animator.applyRootMotion = true;

        var agent = animator.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
            agent.updatePosition = false;
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        s_ActiveCount--;

        if (s_ActiveCount <= 0)
        {
            s_ActiveCount = 0;

            if (!s_WasRootMotionEnabledBeforeHit)
                animator.applyRootMotion = false;

            var agent = animator.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled)
            {
                agent.updatePosition = true;
                agent.Warp(animator.transform.position);
            }
        }
    }
}
