# D252 选项层优劣势来源接线（2027-01-01）

> 承接 D251 多来源抵消规则；按大宪章 §0.6–0.7 把规则接到事件选项与预览/结算。

## 1. 现状与缺口

- D251 的 `TabletopRollModeRules` 只有画像构建器可选参数入口，事件 JSON 选项无法声明“额外优势/劣势来源”，`TabletopChoicePreview.rollMode` 也只显示原始单值。
- 若调用方自己合并，会出现预览与结算不一致的风险。

## 2. 设计

- `TabletopChoiceOption.additionalRollModes: List<TabletopRollMode>`。
- `TabletopChoicePreview.rollModeResolution` 暴露合并结论（mode/cancelled/source ids）；`rollMode` 改为合并后的生效模式。
- `BuildPreview`：`TabletopRollModeRules.Resolve(option.rollMode, option.additionalRollModes)` 一次决定；`actorProfile` 用生效模式构建；若 `diceOverride.HasValue` 且显式来源把结果抵消为 Normal，则覆盖 `actorProfile.dice.rollMode` 并重建 `distribution`，保证档位/概率一致（预览与 `Resolve` 共用同一 preview）。
- `EventOptionDefinition.additionalRollModes: List<int>`（0/1/2），`Validate` 拒绝越界值；`ToChoiceOption` 复制并转换。
- 顺带修复 D249 遗留：`EventOptionDefinition` 上方的 `[Serializable]` 特性此前被误挂到 `EventMessageTier` 枚举，已归还给 `EventOptionDefinition`。

## 3. 测试与验证

- EditMode `ChoiceAdditionalRollModes_CancelExplicitAdvantageAndCopyFromEventOptions`。
- `verifier/v80/ChoiceRollModeWiringCheck`：显式优势+附加劣势抵消、纯优势不叠加、`diceOverride` 优+显式劣势抵消并清模式、重建分布为普通（P(20)=0.05）、事件选项 List<int> 转换、越界值校验拒绝、源码接线；Debug/Release `CHOICE_ROLL_MODE_WIRING_CHECK_OK assertions=11 wiring=2`。
- v33–v80 全量 Debug/Release 与 A2 随后执行。

## 4. 未完成

- 特质/关系/状态尚未自动生成 `additionalRollModes`；目标侧（拼点对手）附加来源未做；UI 抵消说明未做；真实 Unity 与 D215 顺延。
