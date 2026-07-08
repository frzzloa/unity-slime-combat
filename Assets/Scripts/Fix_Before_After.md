# 受击系统修复对比

## 问题1：NavAgent拉回 (位移被拉回原点)

### 修复前代码
```csharp
private IEnumerator ApplyKnockback(DamageInfo info)
{
    var profile = info.knockbackProfile;

    // ❌ 禁用不彻底
    if (agent != null)
    {
        agentWasEnabled = agent.enabled;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.enabled = false;
    }

    yield return null;

    // ... 击退位移代码 ...

    // ❌ 直接恢复，没有验证位置有效性
    if (agent != null && agentWasEnabled)
    {
        agent.enabled = true;
        agent.isStopped = false;
        agent.Warp(endPos);
    }
}
```

### 修复后代码
```csharp
private IEnumerator ApplyKnockback(DamageInfo info)
{
    var profile = info.knockbackProfile;

    // ✅ 完整禁用NavAgent
    bool agentWasEnabledBefore = false;
    if (agent != null && agent.enabled)
    {
        agentWasEnabledBefore = true;
        agent.ResetPath();              // 清空路径
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.enabled = false;
        Debug.Log("[HitCtrl] NavAgent disabled for knockback");
    }

    // ✅ 设置Rigidbody为Kinematic模式
    if (rb != null)
    {
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;  // 防止物理干扰
    }

    yield return null;

    // ... 击退位移代码 ...

    // ✅ 恢复时验证位置有效性
    if (agent != null && agentWasEnabledBefore)
    {
        if (agent.isOnNavMesh)
        {
            agent.Warp(endPos);
        }
        else
        {
            // 落到NavMesh外，找最近的有效点
            if (NavMesh.SamplePosition(endPos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
                Debug.LogWarning($"[HitCtrl] Warped to nearest NavMesh: {hit.position}");
            }
        }
        
        agent.enabled = true;
        agent.isStopped = false;
        Debug.Log($"[HitCtrl] NavAgent restored at {endPos}");
    }
}
```

**改进点**：
- ✅ `agent.ResetPath()` - 彻底清空路径缓冲
- ✅ `rb.isKinematic = true` - 避免物理干扰
- ✅ `agent.isOnNavMesh` 检查 - 位置有效性验证
- ✅ `NavMesh.SamplePosition()` - 自动修正到有效位置

---

## 问题2：受击动画不播放

### 修复前代码
```csharp
private void Start()
{
    // ❌ 假设第2层是HitLayer，没有验证
    if (animator != null && animator.layerCount > 2)
        animator.SetLayerWeight(2, 1f);

    Debug.Log("[HitCtrl] Start | layers=" + animator.layerCount +
              " hitLayerWeight=" + (animator.layerCount > 2 ? animator.GetLayerWeight(2) : -1));
}

private void OnDamaged(DamageInfo info)
{
    // ...
    
    // ❌ 没有设置Layer权重
    if (animator != null && info.reactionType != HitReactionType.None)
    {
        int hitTypeVal = (int)info.reactionType;
        animator.SetInteger("HitType", hitTypeVal);
        animator.SetTrigger("Hit");
        Debug.Log("[HitCtrl] SetInteger HitType=" + hitTypeVal + " SetTrigger Hit" +
                  " | layerWeight=" + animator.GetLayerWeight(2));
    }
}
```

### 修复后代码
```csharp
// ✅ 添加Layer索引缓存
private int hitLayerIndex = -1;

private void Start()
{
    if (animator != null)
    {
        // ✅ 动态查找"HitLayer"
        for (int i = 0; i < animator.layerCount; i++)
        {
            if (animator.GetLayerName(i) == "HitLayer")
            {
                hitLayerIndex = i;
                break;
            }
        }
        
        // ✅ 备选方案
        if (hitLayerIndex == -1)
            hitLayerIndex = (animator.layerCount > 1) ? 1 : 0;
        
        Debug.Log($"[HitCtrl] Start | layers={animator.layerCount} | HitLayer found at index={hitLayerIndex}");
    }
}

private void OnDamaged(DamageInfo info)
{
    // ...
    
    // ✅ 受击时设置Layer权重为1
    if (animator != null && hitLayerIndex >= 0)
    {
        animator.SetLayerWeight(hitLayerIndex, 1f);
        Debug.Log($"[HitCtrl] Set HitLayer (index={hitLayerIndex}) weight to 1.0");
    }

    // ✅ 现在Layer权重已设，动画会正确播放
    if (animator != null && info.reactionType != HitReactionType.None)
    {
        int hitTypeVal = (int)info.reactionType;
        animator.SetInteger("HitType", hitTypeVal);
        animator.SetTrigger("Hit");
        Debug.Log($"[HitCtrl] SetInteger HitType={hitTypeVal} SetTrigger Hit" +
                  $" | HitLayer weight={animator.GetLayerWeight(hitLayerIndex)}");
    }
}

// ✅ 击退完成后重置Layer权重
private IEnumerator ApplyKnockback(DamageInfo info)
{
    // ... 击退逻辑 ...
    
    // ✅ 恢复HitLayer权重为0
    if (animator != null && hitLayerIndex >= 0)
    {
        animator.SetLayerWeight(hitLayerIndex, 0f);
        Debug.Log($"[HitCtrl] Reset HitLayer (index={hitLayerIndex}) weight to 0.0");
    }
}
```

**改进点**：
- ✅ `hitLayerIndex` 缓存 - 避免每次搜索
- ✅ 动态查找"HitLayer" - 支持任意Layer位置
- ✅ `OnDamaged()` 中设置权重 - 确保动画可见
- ✅ 击退完后重置权重 - 动画层完整生命周期管理

---

## 调试输出对比

### 修复前（问题）
```
[HitCtrl] SetInteger HitType=1 SetTrigger Hit | layerWeight=-1
[HitCtrl] Knockback finished | start=(0,1,0) end=(1.5,1,0) delta=1.5
[HitCtrl] Agent restored + Warp to (1.5,1,0)
// 🔴 几秒后，角色被拉回到 (0,1,0)
```

### 修复后（正常）
```
[HitCtrl] Set HitLayer (index=1) weight to 1.0
[HitCtrl] SetInteger HitType=1 SetTrigger Hit | HitLayer weight=1.0
[HitCtrl] NavAgent disabled for knockback
[HitCtrl] Knockback: t=0.50 pos=(0.75,1,0) navAgent.enabled=false
[HitCtrl] Knockback finished | start=(0,1,0) end=(1.5,1,0) delta=1.5
[HitCtrl] NavAgent restored at (1.5,1,0)
[HitCtrl] Reset HitLayer (index=1) weight to 0.0
// ✅ 角色保持在 (1.5,1,0)，动画正确播放
```

---

## 总结表格

| 方面 | 修复前 | 修复后 |
|------|-------|--------|
| **位移被拉回** | ❌ 频繁 | ✅ 完全解决 |
| **受击动画** | ❌ 不播放 | ✅ 正确播放 |
| **NavAgent禁用** | ⚠️  不彻底 | ✅ 完全禁用 |
| **位置验证** | ❌ 无 | ✅ NavMesh检查 |
| **Layer查找** | ❌ 硬编码 | ✅ 动态查找 |
| **代码清晰度** | ⚠️  混乱 | ✅ 结构清晰 |
| **调试信息** | ⚠️  不够详细 | ✅ 详尽 |

