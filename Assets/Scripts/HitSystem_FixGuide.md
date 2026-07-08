# 受击系统修复指南

## 问题概述

原始实现中存在两个主要问题：

1. **NavAgent 拉回问题**：受击位移后被导航代理拉回原位置
2. **受击动画不播放**：动画 Layer 权重或参数设置错误

## 修复内容

### 修复 1：NavAgent 拉回问题

**原因**：
- NavMeshAgent 的内部状态残留，即使禁用也会在下次启用时强制修正位置
- Rigidbody 没有设置为 Kinematic，可能产生物理干扰

**解决方案**（`HitReactionController.cs`）：

1. **完全禁用 NavAgent**：
   ```csharp
   agent.ResetPath();      // 清空当前路径
   agent.isStopped = true; // 停止移动
   agent.velocity = Vector.zero;  // 清空速度
   agent.enabled = false;  // 完全禁用
   ```

2. **启用 Rigidbody Kinematic 模式**：
   ```csharp
   rb.isKinematic = true;  // 避免物理干扰
   ```

3. **使用 Warp 而不是直接设置位置**：
   ```csharp
   agent.Warp(endPos);  // 安全地同步位置
   ```

4. **处理 NavMesh 位置验证**：
   ```csharp
   if (agent.isOnNavMesh)
   {
       agent.Warp(endPos);
   }
   else
   {
       // 落到 NavMesh 外，找最近的有效点
       if (NavMesh.SamplePosition(endPos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
           agent.Warp(hit.position);
   }
   ```

### 修复 2：受击动画不播放

**原因**：
- Layer 权重判断逻辑错误：假设第 2 层（index=2）是 HitLayer，但没有验证
- 受击时没有主动增加 Layer 权重，依赖 Start() 的一次性设置
- Layer 索引查询不灵活

**解决方案**（`HitReactionController.cs`）：

1. **在 Start() 中动态查找 HitLayer 索引**：
   ```csharp
   for (int i = 0; i < animator.layerCount; i++)
   {
       if (animator.GetLayerName(i) == "HitLayer")
       {
           hitLayerIndex = i;
           break;
       }
   }
   // 备选方案
   if (hitLayerIndex == -1)
       hitLayerIndex = (animator.layerCount > 1) ? 1 : 0;
   ```

2. **受击时主动设置 Layer 权重**：
   ```csharp
   private void OnDamaged(DamageInfo info)
   {
       // 设置 HitLayer 权重为 1
       if (animator != null && hitLayerIndex >= 0)
       {
           animator.SetLayerWeight(hitLayerIndex, 1f);
       }
       
       // 触发 Animator 参数
       animator.SetInteger("HitType", (int)info.reactionType);
       animator.SetTrigger("Hit");
   }
   ```

3. **击退完成后重置 Layer 权重**：
   ```csharp
   // 在 ApplyKnockback 协程末尾
   animator.SetLayerWeight(hitLayerIndex, 0f);
   ```

## 动画机配置检查清单

在 Unity 编辑器中验证以下内容：

### 1. Layer 结构
- [ ] **Base Layer** (index=0)：包含 Idle, Run, Attack 等基础状态
- [ ] **HitLayer** (index=1)：包含 Light_Front, Light_Back, Heavy_Front 等受击动画
  - 默认权重应为 **0**（不播放）
  - 受击时由代码改为 **1**（播放）

### 2. Animator 参数
- [ ] **HitType** (Integer)：受击类型（对应 `HitReactionType` 枚举值）
- [ ] **Hit** (Trigger)：触发受击动画
- [ ] **Death** (Trigger)：触发死亡动画

### 3. HitLayer 状态机
```
任意状态 ---(Hit trigger 且 HitType=1)---> Light_Front
任意状态 ---(Hit trigger 且 HitType=2)---> Light_Back
任意状态 ---(Hit trigger 且 HitType=5)---> Heavy_Front
...
所有受击状态 ---(动画播完)---> 返回上一层
```

**关键**：设置"任意状态"转移的"Has Exit Time"选项：
- [ ] 受击状态 → 任意状态：**禁用** "Has Exit Time"（动画播完立即返回）
- [ ] 任意状态 → 受击状态：**禁用** "Has Exit Time"（立即触发）

### 4. KnockbackProfile 配置
为每个 HitInterval 配置击退曲线：

```
AttackData_01
├─ Interval 0 (Light_Front)
│  ├─ damage: 10
│  ├─ reactionType: Light_Front
│  └─ knockbackProfile: KB_Light_Default
│     ├─ duration: 0.3s
│     ├─ distance: 1.5m
│     ├─ horizontalCurve: 0→1（线性）
│     └─ verticalCurve: 0→0（无浮空）
│
└─ Interval 1 (Heavy_Front)
   ├─ damage: 20
   ├─ reactionType: Heavy_Front
   └─ knockbackProfile: KB_Heavy_Knockup
      ├─ duration: 0.5s
      ├─ distance: 2.0m
      ├─ horizontalCurve: 0→0.8（缓和）
      ├─ verticalCurve: 0→0.5→0（抛物线）
      └─ disableGravity: true
```

## 测试步骤

### 方法 1：使用 HitSystemDebugger

1. 将 `HitSystemDebugger.cs` 挂到场景中的任意物体
2. 在 Inspector 中：
   - 设置 **Test Target** = 被测试的角色
   - 设置 **Test Knockback Profile** = 某个 KB 资源
3. 进入 Play Mode
4. 按 **E 键** 触发测试受击
5. 观察 Console：
   ```
   [DEBUG] ====== TEST HIT TRIGGERED ======
   [HitCtrl] Set HitLayer (index=1) weight to 1.0
   [HitCtrl] SetInteger HitType=1 SetTrigger Hit
   [HitCtrl] NavAgent disabled for knockback
   [HitCtrl] Knockback: t=0.50 pos=(...) navAgent.enabled=false
   [HitCtrl] Knockback finished | start=(...) end=(...) delta=1.5
   [HitCtrl] NavAgent restored at (...)
   [HitCtrl] Reset HitLayer (index=1) weight to 0.0
   ```

### 方法 2：Inspector 中直接调用

1. 在 Play Mode 下选中有 `HitSystemDebugger` 的物体
2. 在 Inspector 中找到 **Quick Test Light** 按钮，点击
3. 观察角色是否：
   - ✅ 播放受击动画
   - ✅ 击退位移不被拉回
   - ✅ 击退完成后恢复到新位置

### 方法 3：自动化测试

```csharp
// 在某个测试脚本中
HealthComponent health = enemy.GetComponent<HealthComponent>();
KnockbackProfile kb = Resources.Load<KnockbackProfile>("KB_Light");

var damage = DamageInfo.Create(
    damage: 10,
    knockbackDir: Vector3.forward,
    reactionType: HitReactionType.Light_Front,
    knockbackProfile: kb
);

health.TakeDamage(damage);
```

## 预期行为

### 受击动画

**正确行为**：
1. 收到伤害 → 立即切换到 HitLayer 动画
2. 播放对应的受击动作（Light_Front/Heavy_Front 等）
3. 动画完成后自动返回主层

**错误行为**（需要修复）：
- ❌ 受击动画不播放（只看到基础动画）
- ❌ Layer 权重始终为 0
- ❌ Animator 参数没有传入

### 击退位移

**正确行为**：
1. 收到伤害 → NavAgent 禁用
2. 角色沿着击退方向移动（遵循曲线）
3. 击退完成 → 角色停在新位置
4. NavAgent 在新位置启用，继续寻路

**错误行为**（需要修复）：
- ❌ 击退位移后被拉回原位置
- ❌ 位移有明显的抖动/闪现
- ❌ NavAgent 在禁用前就开始纠正位置

## 常见问题排查

| 问题 | 原因 | 解决方案 |
|------|------|---------|
| 受击动画不播放 | Layer 权重为 0 | 检查 hitLayerIndex 是否正确，确保 OnDamaged 中设置了权重 |
| 动画卡住不回放 | 没有设置"任意状态"转移 | 在 HitLayer 中添加受击状态 → 任意状态的转移 |
| 位移被拉回 | NavAgent 启用后纠正位置 | 确保 Warp 前调用 agent.Warp()，检查 isOnNavMesh |
| 位移没有发生 | Rigidbody 被禁用或 Kinematic=false | 检查 rb.isKinematic，确保 transform.position 被正确设置 |
| 位移速度不对 | KnockbackProfile 曲线配置错误 | 检查 horizontalCurve 的 Y 轴范围 (0~1)，distance 值 |

## 性能优化建议

- [ ] 缓存 hitLayerIndex，避免每次 OnDamaged 都搜索（已实现）
- [ ] 使用对象池复用 DamageInfo（可选）
- [ ] 限制同时受击的数量（防止多重击退）

## 文件修改清单

- [x] `HitReactionController.cs` - 核心修复
- [x] `HitSystemDebugger.cs` - 新增调试工具

---

**最后更新**：2026-07-07
**修复版本**：1.1
