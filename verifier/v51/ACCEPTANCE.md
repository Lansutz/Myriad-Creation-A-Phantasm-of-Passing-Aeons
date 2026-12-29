# v51 多目标条件与延迟链验收（D223）

## 范围

- `EventConditionKind.TargetCountAtLeast=23`：`EventConditionEvaluator.EvaluateAll/Evaluate/EvaluateRaw` 与 `EventDirector.EvaluateWeight` 增可选 `IList<EventActorFacts> allTargets = null`；有清单按清单数量、无清单按主目标存活 0/1 判定，`negate` 照常反转。
- `TryEnqueueMulti` 传裁剪去重后的目标清单；世界层候选权重评估传 `targetFactsList`。
- `ScheduledChoiceEvent` 增 `targetCharacterIds/targetRealmIds`；`Schedule` 原签名包装 `ScheduleMulti`；`ScheduleMulti` 按人物 id 去重、最多 8 个目标、目标政权同下标、首项镜像主字段、同事件+政权+角色去重。
- `Reschedule` 与 `Capture/Restore` 经 `CloneScheduled` 保留多目标清单；旧单目标安排旧档缺清单时按主字段回退。
- 世界层：`ApplySingleChoiceEventEffect` 的 `ScheduleEvent` 将当前结果全部目标传给 `ScheduleMulti`（后续目标策略 None 清空）；`TryEnqueueScheduledChoiceEvent` 按清单逐目标重建事实并 `TryEnqueueMulti`（最多 `maxTargets`，跳过死亡，存储政权缺失回退人物政权）。
- 内容：`diplomacy.regional_consultation` 条件增 `{ kind: 23, threshold: 2 }`。
- 测试：`KnowledgeAndEventTests` 增 `TargetCountCondition_AndMultiTargetSchedule_PersistRoundTrip`。
- 边界：每目标分别检定/独立结果、多国组织事件、旗标过期清理、UI 控件绘制未做；真实 Unity/PlayMode/整世界存档/WebGL/独立复核未做；D215 兵种仍独立待办。

## 必须满足

1. `TargetCountAtLeast` 枚举值为 23；1 个目标不满足 `threshold=2`，2/3 个满足；无清单仅主目标按 1 计；`negate` 正常反转。
2. `EvaluateWeight` 带/不带目标清单分别按清单数与主目标数判定；`TryEnqueueMulti` 传裁剪后的清单。
3. `ScheduleMulti` 去重、最多 8 个、首项镜像主目标；`Schedule` 旧入口填充单项目标清单；同事件+政权+角色去重。
4. 多目标延迟安排在 `CollectDueScheduled`、`Reschedule`、`Capture/Restore` 后保留清单；旧单目标安排恢复保留主目标。
5. 内容 JSON 合法并含 `"kind": 23` 与 `"threshold": 2`；无皇帝/可汗硬编码。
6. 接线断言覆盖 v51 验证器全部 23 条 wiring。
7. v51 Debug/Release `MULTI_TARGET_CHAIN_CHECK_OK assertions=182 wiring=23`；v46–v50 仍通过；v33–v51 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1591`；轨迹入 `verifier/runs/v51-runs.log`。
