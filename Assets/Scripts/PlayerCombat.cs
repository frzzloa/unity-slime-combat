using UnityEngine;

/// <summary>
/// 连击窗口控制（AnimationEvent 端）。
/// 挂在 Player 的 Mannequin 上，读 PlayerController 的按键状态。
/// </summary>
public class PlayerCombat : MonoBehaviour
{
    [Tooltip("连击窗口开启之前多少秒内的按键算有效")]
    [SerializeField] private float preBufferTime = 0.3f;

    private Animator animator;
    private PlayerController controller;

    void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponent<PlayerController>();
    }

    // ── 以下由 AnimationEvent 调用 ──

    public void OpenComboWindow()
    {
        animator.SetBool("ComboWindow", true);

        float elapsed = Time.time - controller.AttackPressedTime;
        if (controller != null && elapsed <= preBufferTime)
        {
            animator.SetTrigger("MeleeAttackA");
            Debug.Log($"[INPUT] OpenComboWindow.SetTrigger MeleeAttackA | time={Time.time:F3} | buffered={elapsed:F3}s");
            controller.AttackPressedTime = float.NegativeInfinity;
        }
        else
        {
            Debug.Log($"[INPUT] OpenComboWindow NO TRIGGER | time={Time.time:F3} | elapsed={elapsed:F3}s (buffer={preBufferTime})");
        }
    }

    public void CloseComboWindow()
    {
        animator.SetBool("ComboWindow", false);
    }
}
