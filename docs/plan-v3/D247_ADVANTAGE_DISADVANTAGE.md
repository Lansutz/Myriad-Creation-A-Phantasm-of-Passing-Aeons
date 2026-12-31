# D247 优势/劣势骰（掷两次取高/取低）与选项/事件接线（2026-12-31）

> 按大宪章 §0.6–0.7 执行：先盘点现有 TRPG 骰点/选项/事件结构，再批判性借鉴 D&D 优势/劣势。

## 1. 现有模块与缺口

- `Simulation.Planning/TabletopDice.cs` 的 `TabletopDiceExpression` 只支持 `NdM+K` 普通求和，分布与掷点均按单次掷骰；无法表达 D&D/BG3 常见“优势/劣势 = 掷两次取高/取低”。
- `TabletopChoiceOption`/`EventOptionDefinition` 已有 `diceOverride`、情境修正、目标修正，但没有行动方/对手的优势/劣势字段；预览与事件 JSON 无法声明该状态。

## 2. 设计（对照 D&D 规则并泛化）

- D&D 5e/2024：优势/劣势时额外掷一颗 d20，优势取高、劣势取低；多个优势不叠加，优势与劣势并存则抵消为普通检定<RichMediaReference>["https://www.dndbeyond.com/sources/basic-rules/using-ability-scores"]</RichMediaReference><RichMediaReference>["https://www.dndbeyond.com/sources/dnd/free-rules/playing-the-game"]</RichMediaReference>。
- 我们保留“整次检定掷两次取高/取低、加值只加一次、不叠加单个状态”的语义，但**泛化到任意 NdM 表达式**（对两次总和取高/低，再加 `bonus`），以复用现有骰点系统而非写死 d20：
  1. `TabletopRollMode { Normal, Advantage, Disadvantage }`；`TabletopDiceExpression.rollMode`（默认 Normal）。
  2. `Roll`：Normal 掷一次；优势/劣势分别独立掷两次 `NdM` 取 `Max/Min` 后加一次 `bonus`（确定性 RNG，同种子可复现）。
  3. `BuildDistribution`：普通掷骰分布精确；优势/劣势按两次独立分布逐点合并 `max/min`，得到精确逐点概率、区间、均值；不引入近似。
  4. `TabletopCheckProfile.EffectiveDice` 保留 `rollMode`；`CharacterCheckProfiles.Build/BuildFromValues` 增加可选 `rollMode`（Normal 时保留 `diceOverride` 自带模式）。
  5. `TabletopChoiceOption` 增 `rollMode`（行动方）与 `targetRollMode`（拼点对手）；`TabletopChoicePreview` 暴露 `rollMode/targetRollMode`；单检应用行动方模式，拼点双方各自应用，结算/后果预览/拼点概率自动沿用现有分布逻辑。
  6. `EventOptionDefinition` 增同名字段并在 `ToChoiceOption` 复制；JSON 使用数字枚举（0/1/2），默认 0 不影响现有事件。

## 3. 测试与验证

- EditMode 新增 `RollMode_AdvantageDisadvantageDistributionAndRolls`：d20 优势/劣势精确点概率、均值、加值平移、预览携带并应用模式、EffectiveDice 保留模式、事件选项转换复制字段。
- 新增 `verifier/v75/RollModeCheck`：普通/优势/劣势 d20 精确分布（P(20)=39/400、P(1)=1/400、劣势 P(10)=21/400、均值 13.825/7.175）、加值只加一次、2d6 泛化、掷点同种子可复现且优势≥劣势、预览成功率关系、拼点双方模式、事件选项复制；Debug/Release 均 `ROLL_MODE_CHECK_OK assertions=34 wiring=5`。
- 回归 v33–v75 Debug/Release 全过、A2 正常。

## 4. 未完成

- 尚未在 Base 事件 JSON 中实际使用优势/劣势内容（字段已就绪）；多个优势/劣势来源的自动抵消规则未接入角色/事件条件层，目前由选项显式声明。
- 被动检定、团体检定仍待后续；真实 Unity 验收仍在 D213 收口；D215 兵种系统改进独立顺延。
