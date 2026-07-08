using UnityEngine;

/// <summary>
/// 双形态控制器。管理 人形态 ↔ 史莱姆形态 的自动切换逻辑。
/// 
/// 切换规则：
/// - 人形态 → 史莱姆：累计造成伤害 ≥ 50 或 累计受到伤害 ≥ 100（致命），或按 E 键
/// - 史莱姆 → 人形态：停留 8 秒后自动切回，生命值恢复至满
/// - 史莱姆形态不可主动切回人形态
/// 
/// 使用已有的 PlayerController 切换逻辑（视觉/碰撞体变化）。
/// </summary>
[RequireComponent(typeof(HealthComponent))]
public class DualFormController : MonoBehaviour
{
    [Header("Thresholds")]
    [Tooltip("人形态累计造成多少伤害后自动切为史莱姆")]
    [SerializeField] private float damageDealtThreshold = 50f;

    [Tooltip("人形态累计受到多少伤害（致命）后自动切为史莱姆")]
    [SerializeField] private float damageReceivedThreshold = 100f;

    [Tooltip("史莱姆形态持续多少秒后自动切回人形态")]
    [SerializeField] private float slimeDuration = 8f;

    [Header("References")]
    [SerializeField] private PlayerController playerController;

    private HealthComponent healthComponent;

    private float cumulativeDamageDealt;
    private float cumulativeDamageReceived;
    private float slimeTimer;
    private bool isSlimeForm;

    public bool IsSlimeForm => isSlimeForm;

    /// <summary>史莱姆形态倒计时进度（0=即将到期, 1=刚开始）。非史莱姆形态返回 0。</summary>
    public float SlimeTimerProgress => isSlimeForm ? Mathf.Clamp01(slimeTimer / slimeDuration) : 0f;

    /// <summary>减少史莱姆形态剩余时间（秒）。仅史莱姆形态有效。</summary>
    public void ReduceSlimeTimer(float seconds)
    {
        if (isSlimeForm)
            slimeTimer = Mathf.Max(0f, slimeTimer - seconds);
    }

    private void Awake()
    {
        healthComponent = GetComponent<HealthComponent>();

        if (playerController == null)
            playerController = GetComponent<PlayerController>();
    }

    private void Start()
    {
        // 监听玩家受到伤害
        healthComponent.OnDamaged.AddListener(OnPlayerDamaged);

        // 监听玩家造成伤害（由 MeleeHitbox 的静态事件触发）
        MeleeHitbox.OnPlayerDamageDealt += OnPlayerDamageDealt;
    }

    private void Update()
    {
        if (!isSlimeForm) return;

        slimeTimer -= Time.deltaTime;
        if (slimeTimer <= 0f)
            RevertToHuman();
    }

    /// <summary>
    /// 当玩家受到伤害时回调。
    /// 如果累计受到伤害 ≥ 阈值 且 当前 HP 已归零（即本应死亡），则切换为史莱姆并回满血量。
    /// </summary>
    private void OnPlayerDamaged(DamageInfo info)
    {
        cumulativeDamageReceived += info.damage;
        Debug.Log("[DualForm] Damaged! dmg=" + info.damage + " cumulative=" + cumulativeDamageReceived + " HP=" + healthComponent.CurrentHealth + " isSlime=" + isSlimeForm);

        if (!isSlimeForm && healthComponent.CurrentHealth <= 0)
        {
            Debug.Log("[DualForm] SWITCH TO SLIME!");
            healthComponent.Heal(healthComponent.MaxHealth);
            SwitchToSlime();
        }
    }

    /// <summary>
    /// 当玩家（通过 MeleeHitbox）造成伤害时回调。
    /// 如果累计造成伤害 ≥ 阈值，切换为史莱姆。
    /// </summary>
    private void OnPlayerDamageDealt(int damage, GameObject target)
    {
        cumulativeDamageDealt += damage;

        if (!isSlimeForm && cumulativeDamageDealt >= damageDealtThreshold)
            SwitchToSlime();
    }

    /// <summary>
    /// 从人形态切换到史莱姆形态。可由自动条件或玩家按 E 触发。
    /// </summary>
    public void SwitchToSlime()
    {
        if (isSlimeForm) return;

        isSlimeForm = true;
        slimeTimer = slimeDuration;
        ResetCumulativeStats();

        playerController?.SwitchToSlimeForm();
    }

    /// <summary>
    /// 从史莱姆形态切回人形态。仅在 8 秒计时器到期时自动调用。
    /// </summary>
    private void RevertToHuman()
    {
        if (!isSlimeForm) return;

        isSlimeForm = false;
        slimeTimer = 0f;
        ResetCumulativeStats();

        playerController?.SwitchToHumanForm();

        // 切回人形态时恢复满血
        if (healthComponent != null)
        {
            int amount = healthComponent.MaxHealth - healthComponent.CurrentHealth;
            if (amount > 0)
                healthComponent.Heal(amount);
        }
    }

    /// <summary>
    /// 外部（如 PlayerController）调用，检查当前是否允许从人形态切到史莱姆。
    /// </summary>
    public bool CanManualToggle()
    {
        return !isSlimeForm;
    }

    private void ResetCumulativeStats()
    {
        cumulativeDamageDealt = 0f;
        cumulativeDamageReceived = 0f;
    }

    private void OnDestroy()
    {
        if (healthComponent != null)
            healthComponent.OnDamaged.RemoveListener(OnPlayerDamaged);

        MeleeHitbox.OnPlayerDamageDealt -= OnPlayerDamageDealt;
    }

#if UNITY_EDITOR
    private void OnGUI()
    {
        if (!Application.isPlaying) return;

        GUILayout.BeginArea(new Rect(10, 10, 300, 200));
        GUILayout.Label($"<b>DualFormController</b>", new GUIStyle(GUI.skin.label) { richText = true });
        GUILayout.Label($"形态: {(isSlimeForm ? "史莱姆" : "人形态")}");
        GUILayout.Label($"累计造成伤害: {cumulativeDamageDealt:F0} / {damageDealtThreshold}");
        GUILayout.Label($"累计受到伤害: {cumulativeDamageReceived:F0} / {damageReceivedThreshold}");
        if (isSlimeForm)
            GUILayout.Label($"史莱姆剩余: {slimeTimer:F1}s");
        GUILayout.EndArea();
    }
#endif
}
