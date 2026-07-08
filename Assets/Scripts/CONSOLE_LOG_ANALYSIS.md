# Unity 控制台日志分析报告

**分析时间**: 2026-07-07 21:41:32  
**项目**: Unity_mcp_test  
**总日志数**: 100 条（最新 100 条）  

---

## 📊 日志统计

| 类型 | 数量 | 状态 |
|------|------|------|
| **Log** | 73 | ✅ 正常 |
| **Error** | 13 | ⚠️ 需要关注 |
| **Warning** | 0 | ✅ 正常 |
| **总计** | 86 | - |

---

## 🔴 **关键错误汇总**

### **错误 1: Setting linear/angular velocity of a kinematic body** (8 次)

**错误信息**:
```
Error: Setting linear velocity of a kinematic body is not supported.
Error: Setting angular velocity of a kinematic body is not supported.
File: Assets/Scripts/HitReactionController.cs
Line: 174-175
```

**根本原因**:
```csharp
rb.isKinematic = true;      // Rigidbody 设为 Kinematic
rb.linearVelocity = Vector3.zero;  // ❌ 不能在 Kinematic 状态下设置速度
rb.angularVelocity = Vector3.zero; // ❌ 不能在 Kinematic 状态下设置角速度
```

**Kinematic 物体的特性**:
- ✅ 可以直接设置 `transform.position`
- ✅ 不受物理引擎影响
- ❌ **不能设置速度**（这是物理属性，不是运动学属性）

**修复方案**:
删除这两行代码，因为 Kinematic 模式下不需要也不能设置速度。

---

### **错误 2: SetDestination on inactive NavMeshAgent** (多次)

**错误信息**:
```
Error: "SetDestination" can only be called on an active agent that has been placed on a NavMesh.
File: Assets/ParadoxNotion/NodeCanvas/Modules/BehaviourTrees/BehaviourTree.cs
Line: 84
Stack: Patrol.OnUpdate() → SetDestination()
```

**根本原因**:
- AI 的巡逻行为树在尝试调用 `SetDestination()`
- 但 NavMeshAgent 在此时被禁用了（击退期间）
- NodeCanvas 的巡逻任务没有检查 agent 的活动状态

**为什么会发生**:
```
Timeline:
Frame N:   受击触发 → agent.enabled = false
Frame N+1: AI 巡逻行为树继续执行 → SetDestination() ❌
          （NodeCanvas 任务没有检查 agent 状态）
```

**修复方案**:
1. 在 AI 巡逻脚本中添加状态检查
2. 或者改进击退逻辑，使用"禁用 AI 的巡逻任务"而不是"禁用 NavAgent"

---

## ✅ **正常日志分析**

### **受击系统流程（完整）**

```
[HitCtrl] Set HitLayer (index=1) weight to 1.0
└─ ✅ HitLayer 权重已设置为 1.0（可见）

[HitCtrl] SetInteger HitType=3 SetTrigger Hit | HitLayer weight=1
└─ ✅ 动画参数设置正确
  ├─ HitType = 3（Light_Left）
  ├─ Trigger = Hit
  └─ HitLayer 权重 = 1

[HitCtrl] [P1] NavAgent disabled
└─ ✅ NavAgent 已禁用

[HP] Enemy_00 took 20 dmg (80/100) reaction=Light_Left
└─ ✅ 伤害计算正确

[HitCtrl] [P1] Waited 1 frame for NavAgent to release Transform
└─ ✅ 等待 1 帧（时序同步）

❌ Setting linear velocity... (错误发生在这里)
❌ Setting angular velocity... (错误发生在这里)

[HitCtrl] [P2] Starting knockback | start=(3.35, 0.08, -4.05) direction=(0.75, 0.06, -0.66)
└─ ✅ 击退开始（位置正确）

[HitCtrl] [P2] Knockback finished | distance=0.00m
└─ ⚠️ **距离为 0.00m** - 意味着没有实际位移

[HitCtrl] [P3] Waited 1 frame for system stabilization
└─ ✅ 系统稳定等待

[HitCtrl] [P4] NavAgent Warp to valid position: (3.35, 0.08, -4.05)
└─ ✅ NavAgent 已 Warp

[HitCtrl] [P4] NavAgent re-enabled at (3.35, 0.08, -4.05)
└─ ✅ NavAgent 已重新启用

[HitCtrl] [P5] HitLayer weight reset to 0.0
└─ ✅ HitLayer 权重重置

[HitCtrl] ========== KNOCKBACK SEQUENCE COMPLETE ==========
└─ ✅ 完整序列执行
```

---

## 🎯 **核心问题揭示**

### **问题 1：击退位移距离为 0.00m** ⭐ **最重要**

**观察到的日志**:
```
[HitCtrl] [P2] Knockback finished | distance=0.00m
```

**为什么会这样？**

查看代码的位移循环（第 182-200 行），击退应该在这里发生：

```csharp
while (elapsed < profile.duration)
{
    elapsed += Time.deltaTime;
    float t = Mathf.Clamp01(elapsed / profile.duration);
    
    float h = profile.horizontalCurve.Evaluate(t);  // 曲线值
    float v = profile.verticalCurve.Evaluate(t);    // 曲线值
    
    Vector3 target = startPos
                   + dir * (h * profile.distance)   // 应该在这里产生位移
                   + Vector3.up * (v * profile.distance);
    
    transform.position = target;  // 直接设置位置
    yield return null;
}
```

**但为什么距离是 0.00m？**

可能的原因：
1. ❓ `profile.distance` = 0（击退距离配置为 0）
2. ❓ `profile.horizontalCurve.Evaluate(t)` 始终返回 0
3. ❓ 循环没有执行（elapsed >= profile.duration，立即退出）

**需要检查**:
- KnockbackProfile 的 `distance` 值
- AnimationCurve 的配置
- profile.duration 的值

---

### **问题 2：受击动画不播放** ⭐ **需要验证**

**从日志看**:
```
[HitCtrl] Set HitLayer (index=1) weight to 1.0  ✅
[HitCtrl] SetInteger HitType=3 SetTrigger Hit   ✅
```

所有参数都设置了，但没有看到"动画开始播放"的日志。

**可能原因**:
1. **Animator 的 Transition 条件不匹配**
   - 代码设置: `SetTrigger("Hit")` + `HitType=3`
   - Controller 期望: 不同的条件组合？
   
2. **Layer 1 不是 HitLayer**
   - 日志显示 "index=1"，但这是否真的是 HitLayer？
   - 需要验证 Animator Controller 的层结构

3. **没有动画机的参数转移日志**
   - 只有参数设置的日志，没有"进入动画状态"的日志

---

## 📋 **诊断清单**

### 立即需要检查的项目

- [ ] **1. KnockbackProfile 配置**
  - profile.distance 的值是多少？
  - profile.duration 的值是多少？
  - profile.horizontalCurve 和 verticalCurve 的曲线形状

- [ ] **2. Animator Controller 配置**
  - HitLayer 确实在 index=1 吗？
  - Transition 条件是什么？
  - Base Layer 和 HitLayer 的混合模式是什么？

- [ ] **3. 受击动画状态**
  - 动画机是否真的进入了 Hit 状态？
  - 可以在 Play Mode 暂停，检查 Animator 窗口中的当前状态

- [ ] **4. Rigidbody 设置**
  - Body Type: Dynamic 还是 Kinematic？
  - 是否在受击时动态切换？

---

## 🔧 **立即可执行的修复**

### 修复 1：删除不支持的速度设置

**文件**: `HitReactionController.cs` 第 174-175 行

**删除这两行**:
```csharp
// ❌ 这两行是错的，Kinematic 物体不支持速度
rb.linearVelocity = Vector3.zero;
rb.angularVelocity = Vector3.zero;
```

**理由**:
- Kinematic RB 不需要设置速度（不受物理引擎控制）
- 直接设置 `transform.position` 已经足够了

---

### 修复 2：保护 AI 巡逻任务

**文件**: AI 巡逻脚本（目前未知）

**添加检查**:
```csharp
NavMeshAgent agent = GetComponent<NavMeshAgent>();
if (agent != null && agent.isOnNavMesh && agent.enabled)
{
    agent.SetDestination(targetPos);  // 只在这时调用
}
```

---

## 📊 **性能指标**

| 指标 | 值 | 评价 |
|------|-----|------|
| 受击序列完整性 | 100% | ✅ 所有阶段执行 |
| 错误数量 | 13 | ⚠️ 需要修复 |
| 击退距离 | 0.00m | 🔴 关键问题 |
| HitLayer 权重设置 | 成功 | ✅ 正确 |
| NavAgent 恢复 | 成功 | ✅ 正确 |

---

## 🎯 **下一步行动**

**优先级 P1（立即修复）**:
1. 删除行 174-175 的速度设置
2. 检查 KnockbackProfile 的 distance 配置
3. 验证击退曲线是否正确

**优先级 P2（诊断）**:
1. 在 Play Mode 中检查 Animator 当前状态
2. 验证 HitLayer 的 Transition 条件
3. 检查受击动画是否真的播放了

**优先级 P3（优化）**:
1. 添加 AI 任务的 NavAgent 状态检查
2. 完善错误处理

---

## 📝 **日志示例**

### 完整的击退序列（两次击中）

```
[HitCtrl] Set HitLayer (index=1) weight to 1.0
[HitCtrl] SetInteger HitType=3 SetTrigger Hit | HitLayer weight=1
[HitCtrl] [P1] NavAgent disabled
[HP] Enemy_00 took 20 dmg (80/100) reaction=Light_Left
[HitCtrl] [P1] Waited 1 frame for NavAgent to release Transform
❌ Setting linear velocity of a kinematic body is not supported.
❌ Setting angular velocity of a kinematic body is not supported.
[HitCtrl] [P2] Starting knockback | start=(3.35, 0.08, -4.05) direction=(0.75, 0.06, -0.66)
[HitCtrl] [P2] Knockback finished | distance=0.00m
[HitCtrl] [P3] Waited 1 frame for system stabilization
[HitCtrl] [P4] NavAgent Warp to valid position: (3.35, 0.08, -4.05)
[HitCtrl] [P4] NavAgent re-enabled at (3.35, 0.08, -4.05)
[HitCtrl] [P5] HitLayer weight reset to 0.0
[HitCtrl] ========== KNOCKBACK SEQUENCE COMPLETE ==========
```

---

**总结**: 系统框架是正确的，但有两个问题需要立即修复：
1. ❌ Kinematic RB 的速度设置错误
2. ❌ 击退距离为 0（可能配置问题）

