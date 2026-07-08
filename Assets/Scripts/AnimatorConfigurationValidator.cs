using UnityEngine;

/// <summary>
/// Animator 配置检查和诊断工具
/// 用于验证受击动画系统的正确配置
/// 
/// 在 Inspector 中调用 ValidateAnimatorConfiguration() 方法
/// 或者在 Play Mode 按 A 键进行完整诊断
/// </summary>
public class AnimatorConfigurationValidator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private HitReactionController hitController;

    private void OnValidate()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        if (hitController == null)
            hitController = GetComponent<HitReactionController>();
    }

    private void Update()
    {
        // 按 A 键进行完整诊断
        if (Input.GetKeyDown(KeyCode.A))
        {
            ValidateAnimatorConfiguration();
        }
    }

    public void ValidateAnimatorConfiguration()
    {
        if (animator == null)
        {
            Debug.LogError("[ANIM_VALIDATE] No Animator found!");
            return;
        }

        Debug.Log("\n========== ANIMATOR CONFIGURATION VALIDATION ==========");

        // 1. 检查 Layer 配置
        ValidateLayers();

        // 2. 检查参数
        ValidateParameters();

        // 3. 检查 Transition 条件
        ValidateTransitions();

        // 4. 当前运行时状态
        if (Application.isPlaying)
        {
            ValidateRuntimeState();
        }

        Debug.Log("========== VALIDATION COMPLETE ==========\n");
    }

    private void ValidateLayers()
    {
        Debug.Log("\n[LAYER] Checking Animator Layers...");
        Debug.Log($"[LAYER] Total layers: {animator.layerCount}");

        for (int i = 0; i < animator.layerCount; i++)
        {
            string layerName = animator.GetLayerName(i);
            float weight = animator.GetLayerWeight(i);
            int stateCount = 0;

            // 尝试获取该 Layer 的状态信息
            var stateInfo = animator.GetCurrentAnimatorStateInfo(i);

            Debug.Log($"[LAYER] Layer {i}: \"{layerName}\" (weight={weight:F2})");

            // 关键检查
            if (layerName == "HitLayer")
            {
                Debug.Log($"[LAYER]   ✅ HitLayer found at index {i}");

                if (weight != 0f && !Application.isPlaying)
                {
                    Debug.LogWarning($"[LAYER]   ⚠️  HitLayer weight should be 0 at start (currently {weight})");
                }
            }

            if (i == 0)
            {
                Debug.Log($"[LAYER]   ℹ️  Base Layer (index 0)");
            }
        }

        // 检查 HitLayer 是否缺失
        bool hitLayerExists = false;
        for (int i = 0; i < animator.layerCount; i++)
        {
            if (animator.GetLayerName(i) == "HitLayer")
            {
                hitLayerExists = true;
                break;
            }
        }

        if (!hitLayerExists)
        {
            Debug.LogError("[LAYER] ❌ HitLayer NOT FOUND! Create it in Animator Controller.");
        }
    }

    private void ValidateParameters()
    {
        Debug.Log("\n[PARAM] Checking Animator Parameters...");
        Debug.Log($"[PARAM] Total parameters: {animator.parameterCount}");

        string[] requiredParams = { "HitType", "Hit", "Death", "Speed" };
        bool allParamsPresent = true;

        foreach (var paramName in requiredParams)
        {
            bool found = false;
            for (int i = 0; i < animator.parameterCount; i++)
            {
                var param = animator.GetParameter(i);
                if (param.name == paramName)
                {
                    found = true;
                    Debug.Log($"[PARAM] ✅ {paramName} (type: {param.type})");
                    break;
                }
            }

            if (!found)
            {
                Debug.LogError($"[PARAM] ❌ {paramName} NOT FOUND!");
                allParamsPresent = false;
            }
        }

        if (allParamsPresent)
        {
            Debug.Log("[PARAM] ✅ All required parameters present");
        }
        else
        {
            Debug.LogError("[PARAM] ❌ Some parameters are missing!");
        }
    }

    private void ValidateTransitions()
    {
        Debug.Log("\n[TRANSITION] Checking Layer Transitions...");

        // 获取 HitLayer
        int hitLayerIndex = -1;
        for (int i = 0; i < animator.layerCount; i++)
        {
            if (animator.GetLayerName(i) == "HitLayer")
            {
                hitLayerIndex = i;
                break;
            }
        }

        if (hitLayerIndex == -1)
        {
            Debug.LogError("[TRANSITION] HitLayer not found, cannot validate transitions");
            return;
        }

        // 这里我们无法直接访问 StateMachine，只能通过运行时检查
        Debug.Log("[TRANSITION] ℹ️  Cannot directly access StateMachine from script");
        Debug.Log("[TRANSITION] Please manually verify in Animator window:");
        Debug.Log("[TRANSITION]   - Any State → Hit_Light/Heavy transitions exist");
        Debug.Log("[TRANSITION]   - Transition conditions use: Trigger(Hit) + HitType parameter");
        Debug.Log("[TRANSITION]   - \"Can Transition To Self\" is UNCHECKED");
        Debug.Log("[TRANSITION]   - Exit Time is 1.0");
    }

    private void ValidateRuntimeState()
    {
        Debug.Log("\n[RUNTIME] Checking runtime state...");

        if (!Application.isPlaying)
        {
            Debug.Log("[RUNTIME] Not in Play Mode");
            return;
        }

        // 获取各 Layer 的当前状态
        for (int i = 0; i < animator.layerCount; i++)
        {
            var stateInfo = animator.GetCurrentAnimatorStateInfo(i);
            string layerName = animator.GetLayerName(i);
            float weight = animator.GetLayerWeight(i);

            Debug.Log($"[RUNTIME] Layer {i} \"{layerName}\":");
            Debug.Log($"[RUNTIME]   State: {stateInfo.fullPathHash}");
            Debug.Log($"[RUNTIME]   Weight: {weight:F2}");
            Debug.Log($"[RUNTIME]   Normalized Time: {stateInfo.normalizedTime:F2}");
        }

        // 检查参数值
        Debug.Log($"\n[RUNTIME] Parameter Values:");
        for (int i = 0; i < animator.parameterCount; i++)
        {
            var param = animator.GetParameter(i);
            string value = GetParameterValue(param.name);
            Debug.Log($"[RUNTIME]   {param.name} = {value}");
        }
    }

    private string GetParameterValue(string paramName)
    {
        // 首先查找参数索引和类型
        for (int i = 0; i < animator.parameterCount; i++)
        {
            var param = animator.GetParameter(i);
            if (param.name == paramName)
            {
                // 根据参数类型获取值
                switch (param.type)
                {
                    case AnimatorControllerParameterType.Int:
                        try
                        {
                            int intVal = animator.GetInteger(paramName);
                            return intVal.ToString();
                        }
                        catch { return "Error"; }

                    case AnimatorControllerParameterType.Float:
                        try
                        {
                            float floatVal = animator.GetFloat(paramName);
                            return floatVal.ToString("F2");
                        }
                        catch { return "Error"; }

                    case AnimatorControllerParameterType.Bool:
                        try
                        {
                            bool boolVal = animator.GetBool(paramName);
                            return boolVal.ToString();
                        }
                        catch { return "Error"; }

                    case AnimatorControllerParameterType.Trigger:
                        return "Trigger";

                    default:
                        return "Unknown";
                }
            }
        }

        return "N/A";
    }

    /// <summary>
    /// 实时监控受击流程
    /// </summary>
    public void MonitorHitSequence()
    {
        if (animator == null) return;

        Debug.Log("\n========== HIT SEQUENCE MONITOR ==========");

        int hitLayerIndex = -1;
        for (int i = 0; i < animator.layerCount; i++)
        {
            if (animator.GetLayerName(i) == "HitLayer")
            {
                hitLayerIndex = i;
                break;
            }
        }

        if (hitLayerIndex >= 0)
        {
            var baseState = animator.GetCurrentAnimatorStateInfo(0);
            var hitState = animator.GetCurrentAnimatorStateInfo(hitLayerIndex);

            Debug.Log($"Base Layer state: {baseState.shortNameHash} (weight={animator.GetLayerWeight(0):F2})");
            Debug.Log($"Hit Layer state: {hitState.shortNameHash} (weight={animator.GetLayerWeight(hitLayerIndex):F2})");

            int hitType = animator.GetInteger("HitType");
            Debug.Log($"HitType parameter: {hitType}");
            Debug.Log($"Hit trigger: (check if just set)");
        }

        Debug.Log("========== END MONITOR ==========\n");
    }
}
