# v90 验收记录（D262 军务修正体系：全地形长短期/术语/成本与设计原则，2027-01-02）

## 结果

- 验证器：`verifier/v90/ArmyDoctrineCheck.csproj`（`AssemblyName=ArmyDoctrineCheck`，纯核心，不依赖 Unity）
- Debug：`ARMY_DOCTRINE_CHECK_OK assertions=654`，exit=0
- Release：`ARMY_DOCTRINE_CHECK_OK assertions=654`，exit=0
- 更新后的 D261 基线 `verifier/v89`：`ARMY_MODIFIER_CHECK_OK assertions=235`（Debug/Release exit=0；23 条数据/术语迁移后断言）
- 相关回归：v86 `UNIT_COMBAT_CHECK_OK assertions=193 data=14`；v87 `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`；v88 `UNIT_CLASSIFICATION_CHECK_OK assertions=194`（均 Debug/Release）
- 全量回归：v23–v90 共 66 个验证器 × Debug/Release = 132 项全部 exit=0（日志 `verifier/runs/v90-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1600`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0
- EditMode：`MyriadCreation/Assets/Tests/EditMode/ArmyModifierRulesTests.cs` 更新为 4 用例（教范槽/唯一地形专精；军况刷新/到期/唯一地形适应；8 地形长短期成对；国库+训练门槛采购）；无 Unity 环境，未执行 Test Runner。

## 覆盖内容（654 断言）

1. **JSON↔内置目录（23 条）**：真实 `Base/Unit/ArmyModifiers.json` 与 `ArmyModifierCatalog` 逐条一致（modifierId/displayName/permanent/isSpecialization/terrain/defaultDurationDays/treasuryCost/minTraining/power/speed/supply/terrainOverrides）；分类计数 8 地形专精 + 8 地形适应 + 4 通用教范 + 3 通用军况；8 个地形的 `_specialist`/`_adaptation` 成对且可由 `GetTerrainSpecializationId`/`GetTerrainAdaptationId` 解析；地形专精成本 120/训练门槛 40/基础负代价；地形适应默认 14 天/成本 30/基础全零；通用教范成本 80/门槛 30；camp_fever 成本 0。
2. **常设教范槽与训练门槛**：教范槽 3、重复“已拥有该教范”、临时不可混入、未知拒绝；第 4 个教范“教范槽已满”；移除普通教范后第二地形专精“地形专精槽已满”；训练 39.9/40 与 29.9/30 边界（“军队训练不足（需 40/30）”）。
3. **临时军况槽与地形适应槽**：默认天数 14/20/15/30；只能有 1 个地形适应（“地形适应槽已满”）；重复刷新取 max 不缩短、可延长；注入 4 个非地形军况使槽到 8，第 9 个新 id “军况槽已满”，满槽刷新已有项允许；3 日逐日倒计时到期数量/剩余正确；null/空列表安全；`CanAcquireCondition` 国库 29/30 边界、camp_fever“该军况不可主动采购”、教范“不是临时军况”、未知“未知军务修正”；`ResetContent` 恢复 23 条。
4. **8 地形效果与封顶**：遍历 8 地形——专精偏好地形正战力/省补给、离开偏好地形负战力/增补给；适应偏好地形正战力、离开偏好地形三项全零；专精+适应偏好地形合计与 ±40% 钳制。抽查：山地专精 Mountain 1.25/1.15/0.80、Plain 0.90/0.95/1.05；山地专精+山地适应 Mountain 1.35、Plain 0.90；要塞专精+攻坚准备 Fortress 1.40 封顶；协同战法 Mountain 1.30；辎重教范 0.95 速度/0.88 补给；就粮 0.96 战力；疾行 1.10 速度/1.08 补给；强行军 1.20 速度、士气高涨 1.10、营中疫病 0.85；过期/未知忽略；封顶测试注入 cap_pos/cap_neg 验证三项 ±40%（含负向战力/速度封顶、补给 −30% 未被顶、临时定义不可当教范）。
5. **AI/UI 助手**：遍历 8 地形，`RecommendDoctrine(terrain,100,empty)==terrain_specialist`、`RecommendCondition(terrain,empty,1000)==terrain_adaptation`；已拥有专精后推荐次优且不同；国库 0 无军况推荐；训练 20 无教范推荐；`ScoreModifier` 随地形变化；`Describe(mountain_specialist, Mountain)` 含“山地战专精（常设教范·地形专精） 战力+25% 速度+15% 补给消耗-20%”；适应说明含“临时军况·地形适应”。
6. **文化层独立性**：真实 Laethis 传统/气质 → 101 山地文化 +15%；文化×山地专精 1.15×1.25=1.4375；平原 1.15×0.90=1.035；文化×（专精+适应）1.15×1.35=1.5525；102 钢甲步兵文化同样 +15%。
7. **源码接线**：`Army.cs` 含 `List<string> doctrineIds`、`List<ArmyModifierState> conditions`、无旧 `traitIds`/`temporaryModifiers`、战力/补给/行军/日结调用新 API、`TryAcquireDoctrine(RealmData realm`/`TryAcquireCondition(RealmData realm`、`RealmTreasury.TrySpend`、`!tile.isLand`→Amphibious 与 `tile.isRiver`→River、无 Regiment/Battalion；`ArmySaveData.cs` 含新 `doctrineIds`/`conditionIds`/`conditionDays` 与旧 `traitIds`/`temporaryModifierIds`/`temporaryModifierDays` 回退（`PickLegacy(doctrineIds, traitIds)`、`conditionIds != null && conditionIds.Length > 0 ? conditionIds : temporaryModifierIds`）、`army.doctrineIds`/`army.conditions`；`ContentDefinitionIndex.cs` 含 `Unit/ArmyModifiers.json`/`LoadFromContent(parsed)`/`ResetContent()`；`ArmyModifierRules.cs` 含 `MaxDoctrines=3`/`MaxSpecializations=1`/`MaxConditions=8`/`MaxTerrainAdaptations=1`/三项 Cap/`RecommendDoctrine`/`RecommendCondition`/`ScoreModifier`/`Describe`；JSON 含 16 个地形 id。

## 未验收 / 顺延

- 真实 Unity `COMPILE_OK`/EditMode/PlayMode、整世界存档无环境；`Army.cs`/`ArmySaveData.cs` 改动未编译于 Unity；`JsonUtility` 读取 23 条新字段（terrain/treasuryCost/minTraining）与旧档回退未在 Unity 实跑。
- 无 UI/本地化/事件军队目标接线；`Recommend*`/`Describe` 仅纯逻辑就绪，未接入 AIController（无军队行动循环）或界面。
- 未改维护费/征兵/补员/组织恢复/海战/海军；未做战斗荣誉获取；数值（120/80/30 成本、40/30 门槛、地形覆盖数值）为初版平衡值。
- 团/营级编制不引入（用户明确要求保持人口块）；v89 为适配 D262 术语/数据已重写断言（235 断言），其历史 `verifier/v89/ACCEPTANCE.md` 记录 D261 初版验收，D262 迁移见本文件与 D262 设计文档。

## D263 迁移说明（2027-01-02）

- D263 删除 `TerrainTacticType`，地形改为 `GameEnums.TerrainCategory` 9 类（新增 Hill/Cold/Coast，移除 Fortress/Amphibious），新增 `ArmyModifierContext { Field, Fortified }`；`ArmyModifiers.json` 由 23 条扩为 27 条：原 `fortress_specialist/fortress_adaptation` 改为 `siege_specialist/siege_adaptation`（terrain=-1、context=Fortified），删 `amphibious_*`，新增 `hill_*/cold_*/coast_*` 6 条。
- `verifier/v90/Program.cs` 已适配 27 条/context/9 地形/2 攻坚情境与地形-情境互斥断言，现输出 `ARMY_DOCTRINE_CHECK_OK assertions=815`（Debug/Release）；v89 同步迁移为 `ARMY_MODIFIER_CHECK_OK assertions=263`；v91 覆盖 D263 完整断言（`TERRAIN_DYNAMICS_CHECK_OK assertions=2490`）。上文为 D262 交付时记录，保留作历史。
