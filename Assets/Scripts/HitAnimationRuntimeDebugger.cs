using UnityEngine;
using UnityEngine.Animations;

/// <summary>
/// 实时运行时动画诊断工具
/// 在 Play Mode 中按键查看当前 Animator 的确切状态
/// </summary>
public class HitAnimationRuntimeDebugger : MonoBehaviour
{
    private Animator animator;
    private const string LOG_PREFIX = "[🎬 AnimDebug]";

    private void Start()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError($"{LOG_PREFIX} 未找到 Animator 组件");
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
        {
            DumpCompleteAnimatorState();
        }
        if (Input.GetKeyDown(KeyCode.K))
        {
            DumpLayerWeights();
        }
        if (Input.GetKeyDown(KeyCode.J))
        {
            DumpCurrentStates();
        }
        if (Input.GetKeyDown(KeyCode.H))
        {
            PrintHelp();
        }
    }

    private void PrintHelp()
    {
        Debug.Log($"{LOG_PREFIX} ========== 快捷键说明 ==========");
        Debug.Log($"{LOG_PREFIX} L - 完整 Animator 状态转储");
        Debug.Log($"{LOG_PREFIX} K - Layer 权重信息");
        Debug.Log($"{LOG_PREFIX} J - 当前播放的动画状态");
        Debug.Log($"{LOG_PREFIX} H - 显示此帮助");
    }

    private void DumpCompleteAnimatorState()
    {
        Debug.Log($"\n{LOG_PREFIX} ========== 完整 Animator 状态 ==========");
        
        if (animator == null)
        {
            Debug.LogError($"{LOG_PREFIX} Animator 为 null");
            return;
        }

        Debug.Log($"{LOG_PREFIX} [基础信息]");
        Debug.Log($"{LOG_PREFIX}   - 层数: {animator.layerCount}");
        Debug.Log($"{LOG_PREFIX}   - ApplyRootMotion: {animator.applyRootMotion}");
        Debug.Log($"{LOG_PREFIX}   - IsInitialized: {animator.isInitialized}");

        Debug.Log($"{LOG_PREFIX} [各层状态]");
        for (int i = 0; i < animator.layerCount; i++)
        {
            var layerName = animator.GetLayerName(i);
            var weight = animator.GetLayerWeight(i);
            var stateInfo = animator.GetCurrentAnimatorStateInfo(i);
            var nextStateInfo = animator.GetNextAnimatorStateInfo(i);

            Debug.Log($"{LOG_PREFIX}   Layer {i}: '{layerName}'");
            Debug.Log($"{LOG_PREFIX}     ├─ 权重: {weight:F4}");
            Debug.Log($"{LOG_PREFIX}     ├─ 当前状态 Hash: {stateInfo.fullPathHash} (Name: {stateInfo.shortNameHash})");
            Debug.Log($"{LOG_PREFIX}     ├─ 归一化时间: {stateInfo.normalizedTime:F4}");
            Debug.Log($"{LOG_PREFIX}     ├─ 循环次数: {(int)stateInfo.normalizedTime}");
            Debug.Log($"{LOG_PREFIX}     └─ 在转换中: {animator.IsInTransition(i)}");
            
            if (animator.IsInTransition(i))
            {
                Debug.Log($"{LOG_PREFIX}       └─> 下一状态 Hash: {nextStateInfo.fullPathHash}");
            }
        }

        Debug.Log($"{LOG_PREFIX} [参数信息]");
        for (int i = 0; i < animator.parameterCount; i++)
        {
            var param = animator.GetParameter(i);
            string value = param.type switch
            {
                AnimatorControllerParameterType.Float => animator.GetFloat(param.name).ToString("F4"),
                AnimatorControllerParameterType.Int => animator.GetInteger(param.name).ToString(),
                AnimatorControllerParameterType.Bool => animator.GetBool(param.name).ToString(),
                AnimatorControllerParameterType.Trigger => $"(Trigger - {(animator.GetBool(param.name) ? "ON" : "OFF")})",
                _ => "Unknown"
            };
            Debug.Log($"{LOG_PREFIX}   - {param.name} ({param.type}): {value}");
        }

        Debug.Log($"{LOG_PREFIX} ========== 诊断完成 ==========\n");
    }

    private void DumpLayerWeights()
    {
        Debug.Log($"\n{LOG_PREFIX} ========== Layer 权重分析 ==========");
        if (animator == null) return;

        float totalWeight = 0;
        for (int i = 0; i < animator.layerCount; i++)
        {
            var weight = animator.GetLayerWeight(i);
            totalWeight += weight;
            Debug.Log($"{LOG_PREFIX} Layer {i} '{animator.GetLayerName(i)}': {weight:F4}");
        }

        Debug.Log($"{LOG_PREFIX} 总权重: {totalWeight:F4} {(totalWeight > 1.01f ? "⚠️ 超出 1.0!" : "")}");
        
        // 关键检查
        if (animator.layerCount > 1)
        {
            var baseLayerWeight = animator.GetLayerWeight(0);
            var hitLayerWeight = animator.GetLayerWeight(1);
            
            Debug.Log($"{LOG_PREFIX} [关键检查]");
            Debug.Log($"{LOG_PREFIX} Base Layer 权重: {baseLayerWeight:F4}");
            Debug.Log($"{LOG_PREFIX} Hit Layer 权重: {hitLayerWeight:F4}");
            
            if (baseLayerWeight > 0.99f && hitLayerWeight > 0.99f)
            {
                Debug.LogWarning($"{LOG_PREFIX} ⚠️ 两层权重都是 1.0，可能导致 Hit Layer 被覆盖！");
            }
            else if (hitLayerWeight < 0.01f)
            {
                Debug.LogWarning($"{LOG_PREFIX} ⚠️ Hit Layer 权重接近 0，受击动画不可见！");
            }
        }
    }

    private void DumpCurrentStates()
    {
        Debug.Log($"\n{LOG_PREFIX} ========== 当前播放状态 ==========");
        if (animator == null) return;

        for (int i = 0; i < animator.layerCount; i++)
        {
            var stateInfo = animator.GetCurrentAnimatorStateInfo(i);
            var layerName = animator.GetLayerName(i);
            
            // 反向查找状态名称（Unity 没有直接 API）
            // 这里只能通过 hash 值来识别，需要在 Inspector 中对比
            Debug.Log($"{LOG_PREFIX} Layer {i} '{layerName}':");
            Debug.Log($"{LOG_PREFIX}   State Hash: {stateInfo.fullPathHash}");
            Debug.Log($"{LOG_PREFIX}   Normalized Time: {stateInfo.normalizedTime:F4}");
            Debug.Log($"{LOG_PREFIX}   Speed: {stateInfo.speed:F4}");
            
            var hitReactionController = GetComponent<HitReactionController>();
            if (hitReactionController != null)
            {
                // 你可以在这里添加特定的状态检查逻辑
            }
        }
    }
}
