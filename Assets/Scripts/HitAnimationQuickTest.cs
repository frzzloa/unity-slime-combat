using UnityEngine;

/// <summary>
/// 快速测试脚本：按空格键触发受击，观察动画反应
/// </summary>
public class HitAnimationQuickTest : MonoBehaviour
{
    private Animator animator;
    private Rigidbody rb;
    private int testCount = 0;

    private void Start()
    {
        HitReactionController hitCtrl = FindObjectOfType<HitReactionController>();
        if (hitCtrl != null)
        {
            animator = hitCtrl.GetComponent<Animator>();
            rb = hitCtrl.GetComponent<Rigidbody>();

            Debug.Log("[QuickTest] Setup complete. Press SPACE to trigger hit test.");
            PrintAnimatorInfo();
        }
        else
        {
            Debug.LogError("[QuickTest] HitReactionController not found!");
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            testCount++;
            TestHit();
        }

        // 按 D 显示诊断信息
        if (Input.GetKeyDown(KeyCode.D))
        {
            PrintAnimatorInfo();
        }
    }

    private void TestHit()
    {
        if (animator == null) return;

        Debug.Log($"\n========== TEST HIT #{testCount} ==========");
        Debug.Log($"Before: Layer 0 state = {GetStateName(0)}, Layer 1 state = {GetStateName(1)}");

        // 设置参数
        animator.SetInteger("HitType", 1);
        animator.SetTrigger("Hit");

        Debug.Log("Triggered: SetInteger(HitType=1) + SetTrigger(Hit)");
    }

    private void LateUpdate()
    {
        // 在 LateUpdate 中检查转换是否发生
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Invoke(nameof(CheckTransitionAfterFrame), 0.016f);
        }
    }

    private void CheckTransitionAfterFrame()
    {
        if (animator == null) return;

        Debug.Log($"After: Layer 0 state = {GetStateName(0)}, Layer 1 state = {GetStateName(1)}");

        // 检查是否进入了 Hit 状态
        if (GetStateName(1).Contains("Hit"))
        {
            Debug.Log("✓ Hit layer state changed - animation should be playing");
        }
        else
        {
            Debug.LogWarning("✗ Hit layer state NOT changed - animation may not play!");
        }
    }

    private string GetStateName(int layer)
    {
        if (animator.layerCount <= layer) return "N/A";

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(layer);
        
        // 尝试从路径获取状态名
        string[] parts = stateInfo.ToString().Split(' ');
        if (parts.Length > 1)
            return parts[0];

        // 备用：显示哈希值
        return $"State(hash={stateInfo.fullPathHash})";
    }

    private void PrintAnimatorInfo()
    {
        if (animator == null) return;

        Debug.Log("\n========== ANIMATOR INFO ==========");
        Debug.Log($"Layers: {animator.layerCount}");

        for (int i = 0; i < animator.layerCount; i++)
        {
            Debug.Log($"  [{i}] {animator.GetLayerName(i)} (weight={animator.GetLayerWeight(i)})");
        }

        Debug.Log($"Parameters: {animator.parameterCount}");

        bool hasHit = false, hasHitType = false;
        for (int i = 0; i < animator.parameterCount; i++)
        {
            var p = animator.GetParameter(i);
            Debug.Log($"  {p.name} ({p.type})");

            if (p.name == "Hit") hasHit = true;
            if (p.name == "HitType") hasHitType = true;
        }

        Debug.Log($"\nStatus: Hit={hasHit}, HitType={hasHitType}");

        if (!hasHit || !hasHitType)
            Debug.LogError("Missing Hit or HitType parameter!");
    }
}
