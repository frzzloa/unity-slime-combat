using UnityEngine;
using UnityEngine.AI;
using System.Collections;

/// <summary>
/// 减速陷阱。史莱姆形态左键放置，敌人踩到后减速一段时间，陷阱消失。
/// 纯逻辑陷阱（不阻碍移动），通过 NavMeshAgent.speed 实现减速。
/// </summary>
public class SlowTrap : MonoBehaviour
{
    [Header("Slow")]
    [Tooltip("减速倍率（0.3 = 降为原速度的 30%）")]
    [SerializeField] private float slowFactor = 0.3f;
    [Tooltip("减速持续时间（秒）")]
    [SerializeField] private float slowDuration = 3f;

    [Header("Trap")]
    [Tooltip("无人触碰时自动销毁时间（秒）")]
    [SerializeField] private float lifetime = 10f;
    [Tooltip("触发半径")]
    [SerializeField] private float radius = 0.375f;

    [Header("Visual")]
    [SerializeField] private Color trapColor = new Color(0.2f, 0.5f, 1f, 0.6f);

    [Header("Material")]
    [Tooltip("如果设置，使用此材质代替默认的半透明蓝色")]
    [SerializeField] private Material materialOverride;

    [Header("VFX")]
    [SerializeField] private GameObject burstPrefab;
    [SerializeField] private float burstDestroyDelay = 3f;

    private bool triggered;

    /// <summary>
    /// 在 Start 之前设置材质（由 PlayerController 调用）
    /// </summary>
    public void SetMaterial(Material mat)
    {
        materialOverride = mat;
    }

    public void SetBurstPrefab(GameObject prefab)
    {
        burstPrefab = prefab;
    }

    private void Start()
    {
        BuildVisual();
        Destroy(gameObject, lifetime);
    }

    private void BuildVisual()
    {
        // 碰撞体：扁平圆柱（贴地圆盘，所见即所得）
        var triggerCol = gameObject.AddComponent<CapsuleCollider>();
        triggerCol.isTrigger = true;
        triggerCol.radius = radius;
        triggerCol.height = 0.1f;
        triggerCol.direction = 1; // Y-axis

        // 视觉：压扁的球体 = 椭球粘液块，没有棱角
        var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        blob.name = "Visual";
        blob.transform.SetParent(transform, false);
        blob.transform.localPosition = Vector3.zero;
        blob.transform.localScale = new Vector3(radius * 2f, radius * 0.5f, radius * 2f);

        Destroy(blob.GetComponent<SphereCollider>());

        var renderer = blob.GetComponent<MeshRenderer>();
        if (materialOverride != null)
        {
            renderer.sharedMaterial = materialOverride;
        }
        else
        {
            var mat = renderer.material;
            mat.color = trapColor;
            mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[SlowTrap] TriggerEnter: {other.name} root={other.transform.root.name}");

        // 跳过触发器（如敌人 AI 警戒范围球），只响应实体碰撞
        if (other.isTrigger) return;

        if (triggered) return;

        var agent = other.GetComponentInParent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.Log($"[SlowTrap] 跳过: {other.name} 没有 NavMeshAgent");
            return;
        }

        var health = other.GetComponentInParent<HealthComponent>();
        if (health == null)
        {
            Debug.Log($"[SlowTrap] 跳过: {other.name} 没有 HealthComponent");
            return;
        }

        Debug.Log($"[SlowTrap] 检测到 team={health.Team} (Player={Faction.Player}, Enemy={Faction.Enemy})");

        if (health.Team != Faction.Enemy)
        {
            Debug.Log($"[SlowTrap] 跳过: {other.name} 不是敌人 (team={health.Team})");
            return;
        }

        triggered = true;

        Debug.Log($"[SlowTrap] 碰到了！敌人={other.transform.root.name}, 速度 {agent.speed} -> {agent.speed * slowFactor}");

        // 视觉隐藏
        GetComponent<CapsuleCollider>().enabled = false;
        foreach (var r in GetComponentsInChildren<Renderer>())
            r.enabled = false;

        // 减速
        SpawnBurst();
        StartCoroutine(ApplySlow(agent));

        // 每触发一次，史莱姆倒计时 -1s
        var player = GameObject.Find("Player");
        var dfc = player?.GetComponent<DualFormController>();
        if (dfc != null)
        {
            dfc.ReduceSlimeTimer(1f);
            Debug.Log($"[SlowTrap] 史莱姆倒计时 -1s");
        }
        else
        {
            Debug.LogWarning("[SlowTrap] 找不到 DualFormController");
        }
    }

    private IEnumerator ApplySlow(NavMeshAgent agent)
    {
        float originalSpeed = agent.speed;
        agent.speed *= slowFactor;

        yield return new WaitForSeconds(slowDuration);

        if (agent != null)
            agent.speed = originalSpeed;

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        // 自然消失时也播放 burst（未触发的情况）
        if (!triggered && burstPrefab != null)
            SpawnBurst();
    }

    private void SpawnBurst()
    {
        if (burstPrefab == null) return;
        var burst = Instantiate(burstPrefab, transform.position, Quaternion.Euler(-90f, 0f, 0f));
        burst.transform.localScale = Vector3.one * 1.2f;
        Destroy(burst, burstDestroyDelay);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, radius);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.05f, radius);
    }
}
