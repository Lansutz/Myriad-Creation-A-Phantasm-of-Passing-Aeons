# D261 军队特质/修正（长期+短期）与专门兵种特化（2027-01-02）

> 用户意见：
> 1. 编制不必继续细化，暂时保持“人口块”形式；营/团式编制过于复杂、优化不便；
> 2. 军队应有类似特质/修正的东西，分长期（永久）与短期；
> 3. 主要想表达“专门兵种”（如特种山地兵）：它和文化传统给本文化所有部队加一点属性不同，是“特化”。
> 按大宪章 §0.6–0.7 全流程：盘点现有 Army/文化/质量/存档管线 → 检索学术与参考游戏（研究笔记 §25）→ 设计三轴+长短期规则 → 实现 → v89/全量回归/A2 → 文档与索引 → 提交推送。

## 1. 盘点与边界

- D260 末状态：`Army.unitCounts` 是 `unitId → 人口块数`（`ManpowerPerBlock=100`），`Army.training` 连续 0–100 派生 `UnitQualityGrade`，文化传统/气质经 `GameWorld.ResolveUnitCultureProfile` → `UnitCultureProfile` 给兵种乘区。没有 per-regiment/per-battalion 实体，也没有军队特质/修正字段。
- 用户明确拒绝把编制细化到团/营（“营团式”），所以本批**不**给 `unitCounts` 增加每块质量/特质，也不新增团/营类；专门兵种挂在整支 `Army` 上，需要拆分时用多支军队表达。
- 现有 `Army.save` 只持久化稳定状态（`ArmySaveData`：unitCounts、位置、组织/士气/补给/训练等）；`Army` 未标 `[Serializable]`，DTO 拍平数组。新字段必须延续这一模式并向后兼容旧档。
- 现有日结 `Army.DailyTick` 负责补给/训练/行军推进；`CombatManager` 通过 `Army.CalculateCombatPowerAgainst` 取战力；`Army.MoveTick` 负责行军。以上是特质/修正的三个自然作用点（战力、补给、速度），全部已有纯核心验证器可覆盖（v86/v87/v88/v89）。

## 2. 资料证据与批判性取舍（详见研究笔记 §25）

| 证据 | 对 Myriad 的约束 |
|---|---|
| FM 3-97.6：陆军不例行山地训练；山地作战需专门装备/训练/高山适应；山地极影响机动与补给 | 专门兵种 = 集中训练/装备得来的地形特化，收益与代价并存；不是文化传统式全民小百分比 |
| FM 3-97.61 登山技能分级（Basic/Assault Climber/Mountain Leader）；第 10 山地师的志愿选拔、Camp Hale 集中训练、冬季装备/条令改革；山岳战补给困难 | 长期特质应由制度/训练/事件获得并维持；山地特化要绑定补给/机动代价 |
| CK3 Modifiers：永久修正 vs 带持续时间（30/50 年）的临时修正，与 Traits 并列 | 长短期要分字段/分语义：长期特质持久，短期修正按日倒计时到期 |
| EU4 修正有 additive/multiplicative 规范与上限；地形/损耗/强制行军等机制分明 | 每层效果需明确加算/乘算与钳制；短期状态要有代价（如强行军+速度-战力+补给） |
| 参考游戏不足：CK3 临时修正以年计，Myriad 以日结战役尺度，用 remainingDays 更合适；EU4 多为全国修正，Myriad 这里永久特质只挂单支军队，避免“一次选择=全国永久叠乘” | 修正只作用于单支军队；不引入无限叠层；同 id 刷新取 max |

## 3. 设计：军队层的“三轴 + 长短期”

### 3.1 三层职责（互不写入对方字段，最终相乘）

1. **文化层** `UnitCultureProfile`（D259）：文化/族群传统与气质 `effects`，对本文化所有兵种给小幅、全域、无地形的乘区（如 Laethis `levy +0.15` 对所有重装步兵，战力封顶 +35%）。
2. **质量层** `UnitQualityRules`（D260）：`Army.training` 连续 0–100 的五档名与连续修正（战力 ×0.85–1.15、组织损失 ×1.0–0.5、溃退 ±0.10、追击 ×0.8–1.2）。
3. **军队特质/修正层** `ArmyModifierRules`（D261，本批）：挂在单支 Army 上的集中修正，分长期永久特质与短期带天数修正；按地形（Mountain/Plain/...）取基础或覆盖值；三项（战力、速度、补给消耗）合计各自封顶 ±40%。

最终战力（`Army.CalculateCombatPowerAgainst`）= 兵种/克制/地形评估（`UnitCombatRules.EvaluatePower`，内含文化乘区）× 质量乘区 × 军队特质/修正乘区 × 组织/士气/补给状态。军队特质不传入 `UnitCombatRules`/`UnitCultureProfile`，因此不会污染文化或质量数据。

### 3.2 长期特质（永久） vs 短期修正

- **长期特质**：`Army.traitIds: List<string>`；槽上限 `MaxPermanentTraits=3`；其中 `isSpecialization=true` 的专门兵种特化最多 `MaxSpecializations=1`；不随日递减；可增删（`AddPermanentTrait/RemovePermanentTrait`）；拒绝重复、拒绝短期 id 混入、拒绝未知 id。
- **短期修正**：`Army.temporaryModifiers: List<ArmyModifierState>`（`modifierId` + `remainingDays`）；`MaxTemporaryModifiers=8`；同 id 再次施加为“刷新”：取 `max(当前剩余, 新持续时间)`，**不叠层**；`ApplyTemporary(id, durationDays=0)` 用定义 `defaultDurationDays`；`Army.DailyTick` 在当日效果结算后调用 `ArmyModifierRules.TickDay` 逐日 -1，≤0 自动移除。满槽时新 id 拒绝，但刷新已有 id 仍允许。
- **定义模式**（`ArmyModifierDef` / `ArmyModifiers.json`）：基础 `powerBonus / speedBonus / supplyConsumptionDelta` + 可选 `terrainOverrides`（命中地形时**替换**基础三项，不叠加基础值）。`isSpecialization` 仅长期有效；短期 `defaultDurationDays > 0`。
- **数据表**（`Base/Unit/ArmyModifiers.json` 5 条，同时 `ArmyModifierCatalog` 内置同值默认，ContentDefinitionIndex 读 Base/Mods 覆盖）：
  - `mountain_specialist` 山地战专精（长期、专门兵种）：基础 −10% 战力 / −5% 速度 / +5% 补给；Mountain 覆盖 +25% 战力 / +15% 速度 / −20% 补给。
  - `combined_arms_doctrine` 协同战法（长期、普通教范）：+5% 战力。
  - `forced_march` 强行军（短期 20 日）：−10% 战力 / +20% 速度 / +25% 补给。
  - `victory_fervor` 士气高涨（短期 15 日）：+10% 战力。
  - `camp_fever` 营中疫病（短期 30 日）：−15% 战力 / −10% 速度 / +5% 补给。
- **封顶**：`PowerBonusCap=0.40f`、`SpeedBonusCap=0.40f`、`SupplyDeltaCap=0.40f`；加算合计钳制 `[−cap,+cap]`，乘区 `0.60..1.40`；未知/过期/零天条目安全跳过。

### 3.3 专门兵种（山地兵）与文化传统的区别（示例）

| 场景 | Laethis 文化（`levy +0.15`） | 加挂 `mountain_specialist` | 最终乘积（101 重装步兵） |
|---|---|---|---|
| Mountain | ×1.15（全域生效） | ×1.25（山地集中） | 1.15×1.25 = **1.4375** |
| Plain | ×1.15（仍生效） | ×0.90（出山代价） | 1.15×0.90 = **1.035** |

文化传统是“细水长流、所有部队、所有地形”；山地战专精是“集中、条件性、有代价”，且只对挂该特质的单支军队生效。102 钢甲步兵同理（文化 `levy` 也对它生效）。

### 3.4 集成点

- `Army.CalculateCombatPowerAgainst`：`num *= ... * UnitQualityRules.PowerMultiplier(training) * ArmyModifierRules.GetPowerMultiplier(traitIds, temporaryModifiers, terrain)`。
- `Army.DailyTick`：补给消耗乘 `ArmyModifierRules.GetSupplyMultiplier(..., currentTerrain)`；日末 `ArmyModifierRules.TickDay(temporaryModifiers)`；`GetCurrentTerrain(tiles)` 越界/空安全回退 Plain。
- `Army.MoveTick`：`moveProgress += num * num2 * num3 * ArmyModifierRules.GetSpeedMultiplier(..., GetCurrentTerrain(tiles))`。
- `Army` 公共 API：`traitIds`/`temporaryModifiers`、`AddPermanentTrait/RemovePermanentTrait/ApplyTemporaryModifier/RemoveTemporaryModifier/TickTemporaryModifiers`、`GetArmyModifierPowerMultiplier/SpeedMultiplier/SupplyMultiplier(terrain)`。
- 存档：`ArmySaveData` 新增 `traitIds[]`、`temporaryModifierIds[]`、`temporaryModifierDays[]`；`FromArmy`/`ToArmy` 双向转换，旧档缺字段回退空列表；不升 SaveVersion，JsonUtility 可序列化字符串/整型数组。
- 内容管线：`ContentDefinitionIndex` 注册 `ArmyModifier` provider，读取 `Unit/ArmyModifiers.json`（Base→Mods 合并），`ResetContent` 复位内置默认目录；不改 `UnitCatalog`/`UnitDef`。

## 4. 实现文件

- 新增：`MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/ArmyModifierDef.cs`（+meta：`ArmyModifierTerrainEntry/ArmyModifierContentDef/ArmyModifierDef/ArmyModifierCatalog`）；`.../Simulation/MyriadCreation.Simulation.Units/ArmyModifierRules.cs`（+meta：`ArmyModifierState` + 纯规则）；`MyriadCreation/Assets/StreamingAssets/Base/Unit/ArmyModifiers.json`；`MyriadCreation/Assets/Tests/EditMode/ArmyModifierRulesTests.cs`（+meta）；`verifier/v89/ArmyModifierCheck.csproj`、`Program.cs`。
- 修改：`Army.cs`（字段/API/战力/补给/行军/日结倒计时）；`ArmySaveData.cs`（3 个新字段 + 双向转换）；`ContentDefinitionIndex.cs`（provider、wrapper、加载、Reset）；`verifier/v89` 文档等。
- 未改：`Units.json`、`Traditions.json`、`Ethos.json`、`UnitDef.cs`、`UnitCombatRules.cs`、`UnitCultureProfile.cs`、`UnitQualityRules.cs`、`CombatManager.cs`（战力/文化/质量既有逻辑保持）。

## 5. 验证

- `verifier/v89`（纯核心）：读取真实 `ArmyModifiers.json`/`Units.json`/`Traditions.json`/`Ethos.json`，断言 JSON↔Catalog 一致（5 条）、长期槽 3/特化槽 1/短期槽 8、刷新取 max 不叠层、逐日到期、地形覆盖（Mountain +25%/+15%/−20%，Plain −10%/−5%/+5%）、教范叠加、强行军/士气/疫病效果、±40% 封顶、过期/未知 id 忽略、文化 Laethis ×山地专精 1.4375/1.035 对比、102 同效、以及 Army/ContentDefinitionIndex/ArmySaveData 源码接线；Debug `ARMY_MODIFIER_CHECK_OK assertions=153`（Release 见日志）。
- EditMode 新增 `ArmyModifierRulesTests`（3 用例：永久槽与特化限制、短期刷新/到期、山地专精地形权衡与强行军叠加）。
- 全量回归 v23–v89（65 个验证器 × Debug/Release = 130 项）与 A2 见 `verifier/runs/v89-runs.log`、`verifier/v89/ACCEPTANCE.md`。

## 6. 未完成 / 顺延

-  Traits/修正的**获取与界面**：本批只落数据/规则/存档/战斗/行军/日结，不含通过决议/事件/训练获得或移除特质的 UI、AI 评分与本地化文本；后续可在事件/决议效果中调用 `Army.AddPermanentTrait`/`ApplyTemporaryModifier`。
- 未做 per-regiment 质量/特质（按用户意见保持人口块）；未来若要“同一军队内一部分山地兵”，需另立大系统设计，当前用分军表达。
- 未做特质/修正对征兵/维护费/补员/战损/组织恢复等其他字段的影响；当前仅战力、行军速度、补给消耗三项，超过 ±40% 封顶不叠加。
- 未做海战特质（水师/陆战队等）、AI 自动管理短期修正、修正来源/冷却/互斥、Mod 校验手册；真实 Unity `COMPILE_OK`/EditMode/PlayMode 未执行。
- `ArmyModifierCatalog` 的 JSON 加载通过 `ContentDefinitionIndex` 静态源码检查验证，未在 Unity 中实际运行 ContentDefinitionIndex.Initialize；`ArmySaveData` 改动未被独立 pure verifier 编译（仅源码断言 + EditMode 测试），Unity 编译/存档往返需后续 Unity 环境确认。
