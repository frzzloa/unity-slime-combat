using UnityEngine;
using NodeCanvas.Framework;
using ParadoxNotion.Design;

/// <summary>
/// 敌人攻击动作：触发攻击动画 + 攻击过程中自动转向玩家。
/// 在 NodeCanvas BT 的攻击占位节点使用，替代 Animator Set Trigger + Wait。
/// </summary>
[Category("Combat")]
public class EnemyAttackAction : ActionTask<Transform>
{
    [RequiredField]
    public BBParameter<GameObject> target;
    public BBParameter<string> triggerName = "MeleeAttackA";
    public BBParameter<float> attackDuration = 1.5f;
    public BBParameter<float> lookAtRange = 5f;
    public BBParameter<float> rotateSpeed = 10f;

    private Animator animator;
    private MeleeHitbox hitbox;
    private float elapsed;
    private static int comboIndex;

    protected override string info => $"Attack {triggerName} → {target}";

    protected override void OnExecute()
    {
        animator = agent.GetComponent<Animator>();
        hitbox = agent.GetComponentInChildren<MeleeHitbox>();

        // 循环切换攻击招式
        if (hitbox != null)
        {
            hitbox.SetAttackIndex(comboIndex);
            comboIndex = (comboIndex + 1) % 4;
        }

        var sfx = Resources.Load<AudioClip>("Audio/Attack_Swing");
        if (sfx != null) AudioSource.PlayClipAtPoint(sfx, agent.position);
        if (animator != null)
            animator.SetTrigger(triggerName.value);
        elapsed = 0f;
    }

    protected override void OnUpdate()
    {
        elapsed += Time.deltaTime;

        // 攻击过程中持续转向目标
        if (target.value != null && animator != null)
        {
            Vector3 dir = target.value.transform.position - agent.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f && dir.sqrMagnitude < lookAtRange.value * lookAtRange.value)
            {
                Quaternion rot = Quaternion.LookRotation(dir.normalized);
                agent.rotation = Quaternion.Slerp(agent.rotation, rot, rotateSpeed.value * Time.deltaTime);
            }
        }

        if (elapsed >= attackDuration.value)
        {
            EndAction(true);
        }
    }
}
