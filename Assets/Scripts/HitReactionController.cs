using UnityEngine;
using System.Collections;
using NodeCanvas.Framework;

/// <summary>
/// 受击反应控制器。
/// - 触发 Animator 受击动画（Root Motion 由 HitReactionRootMotion SMB 管理）
/// - 设置黑板 isHitReacting 阻止行为树在受击期间行动
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(HealthComponent))]
public class HitReactionController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private HealthComponent health;

    [Header("Blackboard (AI 专用)")]
    [SerializeField] private string hitReactingKey = "isHitReacting";

    private Blackboard blackboard;

    private void OnValidate()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (health == null) health = GetComponent<HealthComponent>();
    }

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (health == null) health = GetComponent<HealthComponent>();
    }

    private void Start()
    {
        var owner = GetComponent<GraphOwner>();
        if (owner != null)
            blackboard = owner.blackboard as Blackboard;

        if (animator != null && animator.layerCount > 2)
            animator.SetLayerWeight(2, 1f);
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnDamaged.AddListener(OnDamaged);
            health.OnDeath.AddListener(OnDeath);
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnDamaged.RemoveListener(OnDamaged);
            health.OnDeath.RemoveListener(OnDeath);
        }
    }

    private void OnDamaged(DamageInfo info)
    {
        // 触发受击动画（Root Motion 由 HitReactionRootMotion SMB 接管）
        if (animator != null && info.reactionType != HitReactionType.None)
        {
            animator.SetInteger("HitType", (int)info.reactionType);
            animator.SetTrigger("Hit");
        }

        // 锁定行为树
        if (blackboard != null)
            blackboard.SetVariableValue(hitReactingKey, true);

        // 受击播完后恢复
        StopAllCoroutines();
        StartCoroutine(WaitHitAnimationEnd());
    }

    private IEnumerator WaitHitAnimationEnd()
    {
        yield return null;

        while (animator != null)
        {
            var state = animator.GetCurrentAnimatorStateInfo(2);
            if (state.shortNameHash != 0 && state.normalizedTime >= 1f)
                break;
            yield return null;
        }

        if (blackboard != null)
            blackboard.SetVariableValue(hitReactingKey, false);
    }

    private void OnDeath()
    {
        if (animator != null)
            animator.SetTrigger("Death");

        if (blackboard != null)
            blackboard.SetVariableValue(hitReactingKey, true);
    }
}
