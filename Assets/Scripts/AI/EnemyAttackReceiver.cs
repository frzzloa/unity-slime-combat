using UnityEngine;

/// <summary>
/// 敌人攻击 AnimationEvent 接收器。
/// 提供动画事件所需方法：Enable/DisableAttackHitbox、Open/CloseComboWindow。
/// </summary>
public class EnemyAttackReceiver : MonoBehaviour
{
    private MeleeHitbox hitbox;
    private Animator animator;

    void Awake()
    {
        hitbox = GetComponentInChildren<MeleeHitbox>();
        animator = GetComponent<Animator>();
    }

    // ── AnimationEvent 调用 ──

    public void EnableAttackHitbox()
    {
        if (hitbox != null) hitbox.EnableHitbox();
    }

    public void DisableAttackHitbox()
    {
        if (hitbox != null) hitbox.DisableHitbox();
    }

    public void OpenComboWindow()
    {
        // 敌人连击由 BT 的 EnemyAttackAction 控制，这里只开窗口让动画过渡
        if (animator != null)
            animator.SetBool("ComboWindow", true);
    }

    public void CloseComboWindow()
    {
        if (animator != null)
            animator.SetBool("ComboWindow", false);
    }
}
