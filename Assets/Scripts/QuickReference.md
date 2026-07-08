# 受击系统 - 快速参考卡片

## 修复清单 ✅

### 1. HitReactionController.cs 核心修复
- [x] 增加 `hitLayerIndex` 缓存字段
- [x] Start() 动态查找 HitLayer
- [x] OnDamaged() 中设置 Layer 权重为 1.0
- [x] ApplyKnockback() 中增强 NavAgent 禁用
- [x] 添加 Rigidbody.isKinematic 控制
- [x] 增加 NavMesh 位置有效性检查
- [x] 击退完成后重置 Layer 权重为 0.0

### 2. 新增调试工具
- [x] HitSystemDebugger.cs（实时测试）
- [x] HitSystemTestSuite.cs（自动化测试）
- [x] HitSystem_FixGuide.md（配置指南）
- [x] Fix_Before_After.md（修复对比）

---

## 验证步骤 (3分钟快速检查)

### ✅ 检查 1: 动画机配置
1. 打开 `Assets/character/character_normal/Locomotion.controller`
2. 检查是否有 "HitLayer" (Layer 1 或其他位置)
3. 确认 HitLayer 默认权重 = 0
4. 确认有 "HitType" (Integer) 和 "Hit" (Trigger) 参数

### ✅ 检查 2: 场景配置
1. 在场景中找到可被攻击的角色
2. 确认有 HealthComponent 组件
3. 确认有 HitReactionController 组件
4. 确认在 HitReactionController 中分配了 KnockbackProfile

### ✅ 检查 3: 测试受击
1. Play Mode
2. 按 **E** 键触发受击
3. 观察 Console，应该看到:
   ```
   [HitCtrl] Set HitLayer (index=1) weight to 1.0
   [HitCtrl] SetInteger HitType=1 SetTrigger Hit
   [HitCtrl] NavAgent disabled for knockback
   ```
4. 验证角色:
   - ✅ 播放受击动画
   - ✅ 击退位移没有被拉回
   - ✅ 击退完成后停在新位置

---

## 常见问题速查

### 🔴 受击动画不播放

**检查项**:
```csharp
// 1. Layer权重是否设置
Debug.Log(animator.GetLayerWeight(hitLayerIndex));  // 应该 > 0

// 2. 参数是否传入
Debug.Log(animator.GetInteger("HitType"));  // 应该 > 0
Debug.Log(animator.GetBool("Hit"));  // 检查Trigger

// 3. HitLayer中是否有受击状态
```

**解决方案**:
- [ ] 确认 HitLayer 存在
- [ ] 确认 onDamaged() 中调用了 `animator.SetLayerWeight(hitLayerIndex, 1f)`
- [ ] 确认 HitLayer 中有对应的受击状态

### 🔴 位移被拉回

**检查项**:
```csharp
// 1. NavAgent是否禁用
Debug.Log(agent.enabled);  // 应该 false

// 2. Rigidbody是否Kinematic
Debug.Log(rb.isKinematic);  // 应该 true

// 3. 位置是否有效
Debug.Log(agent.isOnNavMesh);  // 应该 true
```

**解决方案**:
- [ ] 确认 ApplyKnockback() 中 `agent.enabled = false`
- [ ] 确认 `rb.isKinematic = true`
- [ ] 确认击退完成后调用了 `agent.Warp(endPos)`
- [ ] 检查 NavMesh 是否覆盖击退范围

### 🔴 位移完全不动

**检查项**:
```csharp
// 1. Rb是否被禁用
Debug.Log(rb.enabled);  // 应该 true

// 2. knockbackProfile是否null
Debug.Log(info.knockbackProfile);  // 不应该 null
```

**解决方案**:
- [ ] 确认 HitInterval 中分配了 KnockbackProfile
- [ ] 确认 KnockbackProfile 的 distance > 0
- [ ] 确认 knockbackDirection 不是零向量

---

## 关键代码片段

### 立即应用修复
如果只想快速测试修复，可以在 OnDamaged 中加这一行:

```csharp
private void OnDamaged(DamageInfo info)
{
    // ... 其他代码 ...
    
    // 🔧 立即设置Layer权重
    if (animator != null)
        animator.SetLayerWeight(1, 1f);  // 假设HitLayer在index=1
}
```

### 手动测试受击
```csharp
// 在任意脚本中执行此代码来触发测试受击
var health = target.GetComponent<HealthComponent>();
var kb = Resources.Load<KnockbackProfile>("KB_Light");
health.TakeDamage(DamageInfo.Create(
    damage: 10,
    knockbackDir: Vector3.forward,
    reactionType: HitReactionType.Light_Front,
    knockbackProfile: kb
));
```

---

## 文件清单

| 文件 | 作用 | 状态 |
|------|------|------|
| HitReactionController.cs | 核心修复 | ✅ 已修复 |
| HitSystemDebugger.cs | 实时调试 | ✅ 新增 |
| HitSystemTestSuite.cs | 自动测试 | ✅ 新增 |
| HitSystem_FixGuide.md | 完整指南 | ✅ 新增 |
| Fix_Before_After.md | 修复对比 | ✅ 新增 |

---

## 下一步操作

1. **立即验证**: 按 Play → 按 E 键测试
2. **检查日志**: 确认输出正确的调试信息
3. **配置 KnockbackProfile**: 如果还没有，创建几个测试用的 Profile
4. **微调参数**: 根据游戏需求调整击退距离、曲线等

---

**版本**: 1.1  
**日期**: 2026-07-07  
**状态**: ✅ 所有修复已完成

