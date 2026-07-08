using UnityEngine;
using NodeCanvas.Framework;

/// <summary>
/// 从黑板读 alertLevel 同步 Animator IsCombat。
/// Start 时确保武器挂在右手（始终战斗态，无拔刀动画）。
/// </summary>
public class AIAlertManager : MonoBehaviour
{
    [SerializeField] private string alertLevelKey = "alertLevel";

    private Blackboard blackboard;
    private Animator animator;
    private float currentAlertLevel;

    void Awake()
    {
        var owner = GetComponent<GraphOwner>();
        if (owner != null)
            blackboard = owner.blackboard as Blackboard;
    }

    void Start()
    {
        animator = GetComponent<Animator>();

        if (blackboard != null)
            blackboard.SetVariableValue(alertLevelKey, 0f);

        // 始终战斗态：武器挂右手
        AttachWeaponToRightHand();
    }

    private void AttachWeaponToRightHand()
    {
        Transform sword = null, rightHand = null;
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Katana_sword") sword = t;
            if (t.name == "DEF-hand.R") rightHand = t;
        }
        if (sword == null || rightHand == null || sword.parent == rightHand) return;

        sword.SetParent(rightHand);
        sword.localPosition = new Vector3(0.033f, -0.034f, -0.08f);
        sword.localRotation = Quaternion.Euler(-128.575f, -14.291f, -99.186f);
    }

    void Update()
    {
        if (blackboard == null) return;

        float bbLevel = 0f;
        var v = blackboard.GetVariable(alertLevelKey, null);
        if (v != null) bbLevel = (float)v.value;

        if (Mathf.Approximately(bbLevel, currentAlertLevel)) return;

        currentAlertLevel = bbLevel;
        if (animator != null)
            animator.SetFloat("IsCombat", bbLevel > 0f ? 1f : 0f);
    }
}
