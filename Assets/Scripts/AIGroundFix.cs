using UnityEngine;
using UnityEngine.AI;

public class AIGroundFix : MonoBehaviour
{
    private Animator animator;
    private NavMeshAgent agent;
    private float currentSpeed, currentVelX, currentVelY;
    private float animDamp = 10f;

    void Awake()
    {
        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        // AIAlertManager 已处理初始状态和战斗态
        // AIGroundFix 只负责每帧的 NavMeshAgent → Animator 参数同步
    }

    // 敌人不需要收刀，但留空方法避免动画事件报 missing receiver
    public void OnDrawEvent() { }
    public void OnSheathEvent() { }


    

    void Update()
    {
        if (animator == null) return;

        animator.SetBool("IsGrounded", true);

        if (agent != null && agent.enabled)
        {
            Vector3 localVel = transform.InverseTransformDirection(agent.velocity);
            float targetSpeed = agent.velocity.magnitude > 0.1f ? 1.5f : 0f;
            float targetX = localVel.x;
            float targetY = localVel.z;

            float k = 1f - Mathf.Exp(-animDamp * Time.deltaTime);
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, k);
            currentVelX = Mathf.Lerp(currentVelX, targetX, k);
            currentVelY = Mathf.Lerp(currentVelY, targetY, k);

            animator.SetFloat("Speed", currentSpeed);
            animator.SetFloat("VelocityX", currentVelX);
            animator.SetFloat("VelocityY", currentVelY);
        }
    }
}
