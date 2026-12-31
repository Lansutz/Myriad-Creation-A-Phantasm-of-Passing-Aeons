# D251 多来源优势/劣势抵消（2027-01-01）

> 延续 D247 优势/劣势骰；按大宪章 §0.6–0.7 补齐“来源合并”。

## 1. 现状与缺口

- D247 的 `TabletopDiceExpression.rollMode` 只能表达一条结果（普通/优势/劣势），`CharacterCheckProfiles.Build/BuildFromValues` 也只接受单个 `rollMode`。
- 后续特质/状态/环境将同时给出多条优势/劣势来源；若无统一合并规则，调用方各自折叠会出现顺序依赖或叠穿。

## 2. 设计

- 新文件 `TabletopRollModeRules.cs`：`TabletopRollModeSource { sourceId, mode }`、`TabletopRollModeResolution { mode, hasAdvantageSource, hasDisadvantageSource, cancelled, reason, advantageSourceIds, disadvantageSourceIds }`。
- `Resolve(IEnumerable<TabletopRollMode>)` / `Resolve(IEnumerable<TabletopRollModeSource>)` / `Resolve(explicitMode, additionalModes)`：任意优势来源 + 任意劣势来源 ⇒ Normal 且 `cancelled=true, reason="cancelled_advantage_and_disadvantage"`；仅优势 ⇒ Advantage；仅劣势 ⇒ Disadvantage；无 ⇒ Normal（reason 分别为 advantage/disadvantage/normal）。Normal 来源与 null 条目忽略；保留来源 id 便于审计。
- `CharacterCheckProfiles.Build/BuildFromValues` 末尾加可选参数 `additionalRollModes`，经 `TabletopRollModeRules.Resolve(rollMode, additionalRollModes).mode` 合并后写入骰子。D247 现有单值调用行为不变。

## 3. 测试与验证

- EditMode `RollModeSources_AnyAdvantageAndAnyDisadvantageCancelRegardlessOfCount`。
- `verifier/v79/RollModeSourcesCheck`：空/单优势/单劣势/双优势不叠加/一优一劣/两劣一优仍抵消/来源 id 与 null 忽略/显式模式参与/两个画像构建器均接线；Debug/Release `ROLL_MODE_SOURCES_CHECK_OK assertions=14 wiring=2`。
- v33–v79 全量 Debug/Release 与 A2 随后执行。

## 4. 未完成

- 特质/关系/事件选项尚未生成具体来源列表（本批为合并规则与画像入口）；事件 UI 展示“抵消原因”未做；真实 Unity 与 D215 顺延。
