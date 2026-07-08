using UnityEngine;

/// <summary>
/// 挂在每个 Player_Attack_02~04 状态上。
/// 进入时立刻关 ComboWindow——上段攻击的窗口带到这边来，先关了，
/// 本段自己的 OpenComboWindow 事件会在正确帧位重新打开。
/// </summary>
public class ResetComboOnEnter : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.SetBool("ComboWindow", false);
    }
}
