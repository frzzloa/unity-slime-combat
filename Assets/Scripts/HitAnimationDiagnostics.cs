using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 受击动画系统诊断工具
/// 用途：快速检查 Animator 层级、参数和转换配置是否正确
/// 
/// 使用方法：
/// 1. 将此脚本挂到任何 GameObject 上
/// 2. 进入 Play Mode
/// 3. 按 P 键打印完整诊断报告
/// 4. 查看 Console 中的输出
/// </summary>
public class HitAnimationDiagnostics : MonoBehaviour
{
    private Animator targetAnimator;

    private void Awake()
    {
        // 自动查找场景中有 HitReactionController 的角色
        HitReactionController hitCtrl = FindObjectOfType<HitReactionController>();
        if (hitCtrl != null)
        {
            targetAnimator = hitCtrl.GetComponent<Animator>();
        }
    }

    private void Update()
    {
        // 按 P 键打印诊断信息
        if (Input.GetKeyDown(KeyCode.P))
        {
            RunFullDiagnostics();
        }
    }

    private void RunFullDiagnostics()
    {
        if (targetAnimator == null)
        {
            Debug.LogError("[HitDiag] No Animator found!");
            return;
        }

        Debug.Log("========== HIT ANIMATION SYSTEM DIAGNOSTICS ==========");
        DiagnoseLayerStructure();
        DiagnoseParameters();
        DiagnoseTransitions();
        Debug.Log("========== END DIAGNOSTICS ==========");
    }

    private void DiagnoseLayerStructure()
    {
        Debug.Log($"\n[LAYER STRUCTURE]");
        Debug.Log($"Total layers: {targetAnimator.layerCount}");

        for (int i = 0; i < targetAnimator.layerCount; i++)
        {
            string layerName = targetAnimator.GetLayerName(i);
            float weight = targetAnimator.GetLayerWeight(i);
            AnimatorControllerParameter[] layerParams = new AnimatorControllerParameter[0];

            Debug.Log($"  Layer {i}: '{layerName}' (weight={weight:F2})");

            if (layerName == "Hit Reaction" || layerName == "HitLayer")
            {
                Debug.Log($"    ✓ Hit layer found at index {i}");
            }

            // 显示当前状态
            if (targetAnimator.layerCount > i)
            {
                AnimatorStateInfo stateInfo = targetAnimator.GetCurrentAnimatorStateInfo(i);
                Debug.Log($"    Current state: {stateInfo.fullPathHash} | name tag: {stateInfo.tagHash}");
            }
        }

        // 检查是否缺少 Hit 层
        bool hasHitLayer = false;
        for (int i = 0; i < targetAnimator.layerCount; i++)
        {
            if (targetAnimator.GetLayerName(i).Contains("Hit"))
            {
                hasHitLayer = true;
                break;
            }
        }

        if (!hasHitLayer)
        {
            Debug.LogWarning($"  ✗ NO HIT LAYER FOUND! Only Base Layer exists.");
        }
    }

    private void DiagnoseParameters()
    {
        Debug.Log($"\n[ANIMATOR PARAMETERS]");
        Debug.Log($"Total parameters: {targetAnimator.parameterCount}");

        bool hasHit = false, hasHitType = false;

        for (int i = 0; i < targetAnimator.parameterCount; i++)
        {
            AnimatorControllerParameter param = targetAnimator.GetParameter(i);
            Debug.Log($"  Param {i}: '{param.name}' (type={param.type})");

            if (param.name == "Hit")
                hasHit = true;
            if (param.name == "HitType")
                hasHitType = true;
        }

        Debug.Log($"  Summary: Hit={hasHit}, HitType={hasHitType}");

        if (!hasHit || !hasHitType)
        {
            Debug.LogError($"  ✗ MISSING PARAMETERS! Hit={hasHit}, HitType={hasHitType}");
        }
        else
        {
            Debug.Log($"  ✓ Required parameters exist");
        }
    }

    private void DiagnoseTransitions()
    {
        Debug.Log($"\n[ANIMATOR TRANSITIONS]");
        Debug.Log("Checking Base Layer for Hit transitions...");

        // 这是一个基础诊断，真正的转换信息需要在 Animator 窗口中查看
        Debug.Log("  Note: Detailed transition info requires Animator window inspection");
        Debug.Log("  Open Locomotion.controller and check:");
        Debug.Log("    1. Base Layer: Any State → Hit states");
        Debug.Log("    2. Hit Reaction Layer: Any State → Hit_Combat_* states");
        Debug.Log("    3. Each Hit state has ExitTime transition to Exit");

        // 如果有 RuntimeAnimatorController，可以尝试获取一些信息
        RuntimeAnimatorController controller = targetAnimator.runtimeAnimatorController;
        if (controller != null)
        {
            Debug.Log($"  Controller: {controller.name}");
        }
    }

    public void TriggerTestHit()
    {
        if (targetAnimator != null)
        {
            Debug.Log("[HitDiag] Triggering test hit...");
            targetAnimator.SetInteger("HitType", 1);
            targetAnimator.SetTrigger("Hit");
            
            // 1 帧后检查状态
            StartCoroutine(CheckStateAfterFrame());
        }
    }

    private System.Collections.IEnumerator CheckStateAfterFrame()
    {
        yield return null;

        Debug.Log("\n[TEST HIT RESULT]");
        for (int i = 0; i < targetAnimator.layerCount; i++)
        {
            AnimatorStateInfo stateInfo = targetAnimator.GetCurrentAnimatorStateInfo(i);
            Debug.Log($"  Layer {i} current state: {stateInfo.fullPathHash}");
        }
    }
}
