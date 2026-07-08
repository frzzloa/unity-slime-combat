using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 血量组件。挂到任意需要生命值的 GameObject 上。
/// 实现 IDamageable 接口，事件驱动 UI 更新。
/// 击退位移由 HitReactionController 处理（基于 KnockbackProfile 配置）。
/// </summary>
public class HealthComponent : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private Faction team = Faction.Enemy;

    [Header("Invincibility")]
    [Tooltip("受伤后的无敌帧时长（秒）")]
    [SerializeField] private float invincibilityDuration = 0.3f;

    [Header("Events")]
    public UnityEvent<int, int> OnHealthChanged;
    public UnityEvent<DamageInfo> OnDamaged;
    public UnityEvent OnDeath;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public Faction Team => team;
    public bool IsDead { get; private set; }
    public bool IsInvincible => Time.time < invincibleUntil;

    private int currentHealth;
    private float invincibleUntil;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(DamageInfo info)
    {
        // 防友伤
        if (info.source != null)
        {
            var other = info.source.GetComponent<IDamageable>();
            if (other != null && other.Team == team)
                return;
        }

        if (IsDead || IsInvincible)
            return;

        currentHealth = Mathf.Max(0, currentHealth - info.damage);
        invincibleUntil = Time.time + invincibilityDuration;

        OnDamaged?.Invoke(info);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        Debug.Log($"[HP] {name} took {info.damage} dmg ({currentHealth}/{maxHealth}) reaction={info.reactionType}");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void Revive(float healthPercent = 0.5f)
    {
        IsDead = false;
        currentHealth = Mathf.RoundToInt(maxHealth * healthPercent);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;
        currentHealth = 0;
        OnDeath?.Invoke();
        Debug.Log($"[HP] {name} died");
    }
}
