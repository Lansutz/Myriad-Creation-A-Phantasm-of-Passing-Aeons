# v89 验收记录（D261 军队特质/修正与专门兵种特化，2027-01-02）

## 结果

- 验证器：`verifier/v89/ArmyModifierCheck.csproj`（`AssemblyName=ArmyModifierCheck`，纯核心，不依赖 Unity）
- Debug：`ARMY_MODIFIER_CHECK_OK assertions=153`，exit=0
- Release：`ARMY_MODIFIER_CHECK_OK assertions=153`，exit=0
- 回归：`verifier/v86` `UNIT_COMBAT_CHECK_OK assertions=193 data=14`；`verifier/v87` `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`；`verifier/v88` `UNIT_CLASSIFICATION_CHECK_OK assertions=194`（均 Debug/Release exit=0）
- 全量回归：v23–v89 共 65 个验证器 × Debug/Release = 130 项全部 exit=0（日志 `verifier/runs/v89-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1600`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0
- EditMode：新增 `MyriadCreation/Assets/Tests/EditMode/ArmyModifierRulesTests.cs`（3 用例：永久槽与专门兵种特化槽上限、短期修正刷新/到期/拒绝未知、山地特化地形权衡与强行军叠加）；无 Unity 环境，未执行 Test Runner。

## 覆盖内容（153 断言）

1. **数据/目录一致**：读取真实 `Base/Unit/ArmyModifiers.json`，5 条 id 与 `ArmyModifierCatalog` 内置默认目录一一对应；`mountain_specialist`/`combined_arms_doctrine` 为长期、`forced_march`/`victory_fervor`/`camp_fever` 为短期且带默认天数；仅 `mountain_specialist` 为 `isSpecialization=true`；`Mountain` 覆盖值 +0.25/+0.15/−0.20，基础 −0.10/−0.05/+0.05；`Resolve` 按地形返回覆盖/基础（命中覆盖替换而非叠加）。
2. **长期特质槽**：`mountain_specialist` 可加入（`isSpecialization` 占专门兵种槽）；重复加入拒绝；第二/第三个普通长期特质可加入，第 4 个超过 `MaxPermanentTraits=3` 拒绝；再加第二个专门兵种特化拒绝（“专门兵种特化槽已满”）；移除后可重新加入；短期 id 不能走长期接口、未知 id 拒绝。
3. **短期修正**：`forced_march` 默认 20 天；施加默认与显式 30 天时同 id 刷新取 `max` 而非叠加（列表仍 1 条）；`TickDay(1)` 剩余 29；`TickDay` 至 ≤0 移除；施加 8 个不同短期 id 后第 9 个拒绝（`MaxTemporaryModifiers=8`），但刷新已有 id 允许；长期 id 不可短期施加。
4. **效果与封顶**：单山地专精 Mountain 1.25/1.15/0.80、Plain 0.90/0.95/1.05；`combined_arms_doctrine` +5% 与山地特化相加为 1.30（Mountain）/0.95（Plain）；`forced_march` 速度 ×1.20、战力 −10%、补给 +25%；`victory_fervor` 战力 ×1.10；`camp_fever` 战力 ×0.85/速度 ×0.90/补给 +5%；极端叠加（多正/负修正组合）三项均被钳制到 ±0.40（乘区 0.60–1.40）；过期（remainingDays=0）与未知 id 安全忽略。
5. **文化层 vs 特化层**：用真实 `Units.json`/`Traditions.json`/`Ethos.json` 构造 Laethis 文化（ethos_scholarly + 4 传统）→ 101 重装步兵 `UnitCultureProfile`： 文化战力乘区 1.15（全域无地形）；101 山地最终 1.15×1.25=1.4375、平原 1.15×0.90=1.035；102 钢甲步兵文化同样 1.15，山地/平原乘积同构；101 在山地 1.4375 显著高于 Laethis 普通 101 山地 1.15，证明特化层与文化层独立。
6. **源码接线**：`Army.cs` 含 `traitIds`/`temporaryModifiers`、`MaxPermanentTraits` 相关调用、`ArmyModifierRules.TickDay`、`GetPowerMultiplier`/`GetSpeedMultiplier`/`GetSupplyMultiplier`、`GetCurrentTerrain`；`ArmySaveData.cs` 含 `traitIds`/`temporaryModifierIds`/`temporaryModifierDays` 与 `ToArmy`/`FromArmy` 复制；`ContentDefinitionIndex.cs` 含 `ArmyModifiers.json` provider、`LoadArmyModifiers` 与 `ArmyModifierCatalog.ResetContent()`；`GameEnums.TerrainTacticType.Mountain==2` 与 JSON 地形 int 对齐。

## 未验收 / 顺延

- 真实 Unity `COMPILE_OK`/EditMode/PlayMode、整世界存档、WebGL 无环境执行；`Army.cs`/`ArmySaveData.cs`/`ContentDefinitionIndex.cs`/`ArmyModifierRulesTests.cs` 未被任何 pure verifier 编译，仅经 v89 源码断言与人工复查；`ArmyModifiers.json` 经 `ContentDefinitionIndex` 的 Unity `JsonUtility` 加载未实跑。
- 尚无通过事件/决议/训练/征召 UI 获取长期特质或施加/清除短期修正的玩法入口、AI 评分、本地化与冷却/成本；`Army` 目前只提供 API 与规则/数据。
- 未做团/营级（per-regiment）特质下沉（按用户要求保持人口块）；未做特质对维护费/征兵费/补员/组织恢复等其他字段的影响；仅战力、行军速度、补给消耗三项。
- 海战特质、修正来源/互斥、Mod 字段校验手册、UI 展示顺延。

## D262 迁移说明（2027-01-02）

- D262 将术语统一为“军务修正 / 常设教范（Doctrine）/ 临时军况（Condition）”，`Army.traitIds`→`doctrineIds`、`Army.temporaryModifiers`→`conditions`，`ArmyModifiers.json` 扩为 23 条（8 地形专精 + 8 地形适应 + 4 通用教范 + 3 通用军况）；`verifier/v89/Program.cs` 同步重写为适配后的 D261 基线回归，输出 `ARMY_MODIFIER_CHECK_OK assertions=235`（Debug/Release）。D262 的完整断言见 `verifier/v90/ACCEPTANCE.md` 与 `docs/plan-v3/D262_ARMY_MODIFIER_SYSTEM.md`；上文为 D261 初版记录，保留作历史。

## D263 迁移说明（2027-01-02）

- D263 引入 `TerrainCategory` 9 类与 `ArmyModifierContext`，`ArmyModifiers.json` 27 条、删除旧的 Fortress/Amphibious 地形与 `TerrainTacticType`；`verifier/v89/Program.cs` 已同步迁移为 `ARMY_MODIFIER_CHECK_OK assertions=263`（Debug/Release）。D263 完整验收见 `verifier/v91/ACCEPTANCE.md` 与 `docs/plan-v3/D263_TERRAIN_CATEGORY_BIOME_MAPPING_CRYO_GEOLOGY.md`。
