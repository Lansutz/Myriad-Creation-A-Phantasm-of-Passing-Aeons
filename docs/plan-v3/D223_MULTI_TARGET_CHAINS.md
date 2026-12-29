# D223 多目标条件（目标数量门槛）与多目标延迟链传播

> 状态：核心与无 Unity 验证通过；真实 Unity/PlayMode/UI 未做（D213）。  
> 续接：`D222_MULTI_TARGET_EVENTS.md`。

## 1. 问题

D222 已支持多目标入队与 `AllTargets` 逐目标效果，但仍有两个缺口：

- 条件/权重只读主目标，无法要求「至少两名邻国才召开区域磋商」；
- `ScheduleEvent` 触发的后续事件只继承主目标（`targetCharacterId/targetRealmId`），多目标事件链在延迟节点会退化为单目标。

## 2. 设计

### 2.1 目标数量门槛 `TargetCountAtLeast = 23`

- `EventConditionKind.TargetCountAtLeast = 23`：`threshold` 为最少目标数；`negate` 仍由外层统一处理。
- `EventConditionEvaluator.EvaluateAll/Evaluate/EvaluateRaw` 与 `EventDirector.EvaluateWeight` 增可选末尾参数 `IList<EventActorFacts> allTargets = null`（旧调用全部兼容）：
  - 有目标清单时按清单数量判断；无清单时按主目标 `isAlive ? 1 : 0` 判断。
- `TryEnqueueMulti` 将裁剪、去重后的 `selectedTargets` 传入 `EvaluateWeight`，条件看到的是本次事件实际选中的目标数；世界层候选评估也传入 `targetFactsList`。

### 2.2 多目标延迟链 `ScheduledChoiceEvent.targetCharacterIds/targetRealmIds`

- `ScheduledChoiceEvent` 增 `List<int> targetCharacterIds`、`List<int> targetRealmIds`（首项镜像旧 `targetCharacterId/targetRealmId`）。
- `EventDirector.Schedule` 原签名保留（包装为单目标 `ScheduleMulti`）；新增 `ScheduleMulti(definition, realmId, actorCharacterId, IList<int> targetCharacterIds, IList<int> targetRealmIds, dueDay, priority)`：
  - 同事件+政权+角色去重、上限 `MaxScheduled` 不变；
  - 目标人物按 id 去重、最多 8 个，目标政权按相同下标跟随；空清单时主字段为 -1。
- `Reschedule` 使用 `CloneScheduled` 保留两个清单；`Capture/Restore` 同样经 `CloneScheduled` 往返，旧档缺清单时为空列表、主字段仍可用。
- 世界层：
  - `ApplySingleChoiceEventEffect` 的 `ScheduleEvent`：后续事件 `targetPolicy != None` 时继承当前结果的全部目标清单（无清单回退主目标），`targetPolicy == None` 清空；调用 `ScheduleMulti`。
  - `TryEnqueueScheduledChoiceEvent`：按 `scheduled.targetCharacterIds/targetRealmIds` 逐目标重建人物/政权事实（最多 `maxTargets` 个，跳过不存在/死亡；存储政权缺失时回退人物当前政权），调用 `TryEnqueueMulti`；队列满时 `Reschedule` 仍保留清单。

### 2.3 内容

`diplomacy.regional_consultation` 条件补 `{ kind: 23, threshold: 2 }`：至少两名邻国目标才成立，避免只有一名邻国时「区域磋商」名不副实。

## 3. 验证与边界

- `verifier/v51`（`MultiTargetChainCheck`）覆盖：`TargetCountAtLeast` 枚举值与 0/1/2/3/4 目标、无清单回退、`negate`；`EvaluateWeight` 带/不带清单；`ScheduleMulti` 去重/截断/主目标镜像/安排去重；`CollectDueScheduled` → `Reschedule` 保留清单；捕获/恢复与旧单目标 `Schedule` 兼容；内容条件与 23 条接线断言。
- `KnowledgeAndEventTests` 增 `TargetCountCondition_AndMultiTargetSchedule_PersistRoundTrip`。
- 边界：尚未做「每个目标分别进行一次选项检定/独立结果」、多国组织事件、旗标过期清理、可交互 UI 控件；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。
