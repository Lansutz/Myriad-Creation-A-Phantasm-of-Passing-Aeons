# 文档架构（唯一入口）

> 2026-11-11。这份文件回答一个问题：**docs 里每个文件是干什么的、谁是权威、旧的在哪。**
> 规则：**新增/修改计划只能改"权威件"（3 份）；子计划必须先挂到 `SYSTEM_MASTER_PLAN` 的 WP 下**，否则不许新建文件。

## 1. 权威件（3 份，其余都不是"计划"）

| 文件 | 职责 | 谁能改 |
|---|---|---|
| `plan-v3/SYSTEM_MASTER_PLAN.md` | **唯一总纲**：系统清单 S1–S18、状态矩阵、里程碑 M0.5–M10、DAG、DoD、证据索引 | 只有里程碑/WP 变化时改 |
| `plan-v3/DESIGN_CHARTER.md` | 设计宪章：11 原则 + 4 条质量轴 + 术语禁令 + 重构约定 | 原则变化时改（很少） |
| `DECISIONS.md`（仓库根） | 决策台账 D1–D32：每条决定 + 理由 + 被否决方案 | 每次做决定追加 |

> 判定：**如果你想知道"我们到底在做什么"，只读这三份。** 其他都是材料。

## 2. 子计划（挂 WP，不是独立计划）

这些文件是某个 WP 的**施工细节**，必须能被总纲的 WP 编号索引到；**不允许自成体系**。

| 文件 | 挂在哪 | 一句话 |
|---|---|---|
| `INTEGRATION_PLAN.md` | WP1–WP6 | 跨系统耦合矩阵 + 六问门禁 + 四轴 + 命名事件 |
| `NAMING_SEMANTICS_SYSTEM.md` | P3.6 / S11（D203–D212） | 语言—命名—语义：语义概念目录与命名空间白名单、语言词库、姓名格式与合法组合校验（含 compound 复合语素、suffix 派生后缀、title 头衔词形来源）、人物名与聚落名消费者接线、头衔↔名字双向桥（TitleNaming/RealmTitleEvolution）、姓名格式原型库（NameFormatArchetypes.json，样本→抽象格式）、神职/神格语义（society.belief.office.*，神祇以神格而非专名入库）、古今文明姓名类型学样本、家庭上下文与派生方式（root/truncate + alternateForms）、姓前式显示、非人物命名消费者（D211）、头衔词形补全/Mod 语义合并/旧档迁移（D212，不内置虚构语言包） |
| `SEMANTICS_ROADMAP.md` | P3.6 / S11（D212 后规划） | 语义—命名后续路线图：D209 神职/神格进姓名语法（已完成）→ D210 家庭上下文/派生/姓前显示（已完成）→ D211 AnchorGenerator/物产消费者（已完成）→ D212 头衔词形/Mod/存档与内置语言政策（已完成）→ D214 语言引擎（已完成）→ D213 Unity 验收与独立复核 |
| `P12_LANGUAGE_UNIT_TRPG_ROADMAP.md` | P3.6 / S11（D214 起） | 用户手写三轨：D214 语言学自动化/可模组化内部引擎（已完成）→ D216/D216b 规划大系统 TRPG 检定/拼点与 CK3 风格选项层、科研/学习/密谋接线（已完成）→ D217/D218 知识分层与事件选项框架（核心验证通过，未验收）→ D219 事件链（核心验证通过）→ D220 跨政权目标（核心验证通过）→ D221 外交关系联动（核心验证通过）→ D222 多目标事件（核心验证通过）→ D223 多目标条件与延迟链（核心验证通过）→ D224 限时记忆旗标（核心验证通过）→ D225 选项逐目标独立检定（核心验证通过）→ D226 逐目标选项预览（核心验证通过）→ D227 盟友目标与同盟事件（核心验证通过）→ D228 事件外交动作效果（核心验证通过）→ D229 同盟类型参数与解除同盟效果（核心验证通过）→ D230 外交动作选项门槛预检（核心验证通过）→ D231 宣战效果与边境最后通牒（核心验证通过）→ D232 多国组织模型与组织议事（核心验证通过）→ D233 组织创设与共议组建（核心验证通过）→ D234 组织生命周期事件（核心验证通过）→ D235 组织领导权移交（核心验证通过）→ D236 组织领导权争夺（核心验证通过）→ D237 组织成员角色与授职（核心验证通过）→ D238 组织角色条件与主席议事（核心验证通过）→ D239 组织表决权重与动议核算（核心验证通过）→ D215 兵种系统改进（顺延下一批）；D213 收口仍未关闭 |
| `D217_KNOWLEDGE_AND_EVENTS_DESIGN.md` | P3.6 / S15 / S19（D217–D218） | 知识四层（正式关系/个人认识/政权人物知识/地图知识分层）与事件选项框架设计：CK3 缺陷对照、鬼谷式认识层、头衔挂接来源、待决收件箱与效果白名单、种子事件与边界 |
| `D219_EVENT_CHAINS_AND_INBOX.md` | P3.6 / S15（D219） | 事件链与记忆旗标：`scheduledOnly` 延迟后续事件、记忆旗标作用域与入档、队列满顺延、待决收件箱/历史/安排只读视图、陈情成功/失败两条种子链 |
| `D220_FOREIGN_REALM_EVENTS.md` | P3.6 / S15（D220） | 跨政权/外交事件：`ForeignRuler` 目标、`TargetRealm` 条件/效果主体、目标政权归属入队/结算/延迟安排/存档保留、外邦使者来访事件 |
| `D221_DIPLOMATIC_EVENT_LINKAGE.md` | P3.6 / S15（D221） | 外交关系联动：`NeighborRuler/HostileRuler` 目标、邻接缓存、`TargetRealm` 关系/战争/邻接条件、`DiplomacyRelation/DiplomacyTrust` 效果、边境摩擦事件 |
| `D222_MULTI_TARGET_EVENTS.md` | P3.6 / S15（D222） | 多目标事件：`maxTargets` 候选枚举与无放回抽样、目标清单入档、`AllTargets` 逐目标结算、区域磋商事件 |
| `D223_MULTI_TARGET_CHAINS.md` | P3.6 / S15（D223） | 多目标条件与延迟链：`TargetCountAtLeast` 门槛、`ScheduleMulti` 与延迟安排清单传播、区域磋商目标数门槛 |
| `D224_TIMED_MEMORY_FLAGS.md` | P3.6 / S15（D224） | 限时记忆旗标：到期日字典、`ExpireMemoryFlags` 每日清理、`SetMemoryFlag` 效果持续天数、到期记录入档、边境摩擦旗标示例 |
| `D225_PER_TARGET_RESOLUTION.md` | P3.6 / S15（D225） | 选项逐目标独立检定：`perTargetResolution`、`ResolvePerTarget`、全局/目标效果分流、`draft_pact` 每邻国独立掷点 |
| `D226_PER_TARGET_PREVIEW.md` | P3.6 / S15（D226） | 逐目标选项预览：`TabletopChoiceTargetEvaluation`、`EvaluateChoiceForTargets`、收件箱逐目标预览 |
| `D227_ALLIANCE_EVENTS.md` | P3.6 / S15（D227） | 盟友目标策略与同盟事件：`AllyRuler=10`、`TargetRealmAllied=24`、`isAlliedWithActor`、`diplomacy.alliance_council` |
| `D228_DIPLOMATIC_ACTION_EFFECTS.md` | P3.6 / S15（D228） | 事件外交动作效果：`DiplomacyEmbassy=14`、`DiplomacyAlliance=15`、遣使通好/同盟谈判事件 |
| `D229_ALLIANCE_TYPE_ACTIONS.md` | P3.6 / S15（D229） | 同盟类型参数化与解除同盟：`detail` 类型键、`DiplomacyBreakAlliance=16`、阵营峰会/同盟生隙 |
| `D230_DIPLOMATIC_OPTION_PRECHECK.md` | P3.6 / S15（D230） | 外交动作选项门槛预检：`AllianceTypeKeys`、`activeAllianceTypes`、外交管理器规则复用与禁用原因码 |
| `D231_WAR_ULTIMATUM.md` | P3.6 / S15（D231） | 宣战事件效果与停战条件：`DiplomacyWar=17`、`TargetRealmHasTruce=25`、`diplomacy.border_ultimatum` |
| `D232_DIPLOMATIC_ORGANIZATION_MODEL.md` | P3.6 / S15（D232） | 多国组织模型：`DiplomaticOrganizationManager`、存档、`TargetRealmSharesOrganization=26`、`OrganizationMemberRuler=11`、`diplomacy.organization_council` |
| `D233_ORGANIZATION_FOUND_EVENT.md` | P3.6 / S15（D233） | 组织创设效果：`OrganizationFound=18`、预检 `organization_exists`、`diplomacy.organization_proposal` |
| `D234_ORGANIZATION_LIFECYCLE_EVENTS.md` | P3.6 / S15（D234） | 组织退出/解散：`OrganizationLeave=19`、`OrganizationDissolve=20`、`organization_withdrawal/organization_crisis` |
| `D235_ORGANIZATION_LEADERSHIP.md` | P3.6 / S15（D235） | 组织领导权：`SetLeaderRealm`、`OrganizationTransferLeadership=21`、`diplomacy.organization_leadership` |
| `D236_ORGANIZATION_CHALLENGE.md` | P3.6 / S15（D236） | 组织领导权争夺：`OrganizationSeizeLeadership=22`、`target_not_organization_leader`、`diplomacy.organization_challenge`（拼点夺权） |
| `D237_ORGANIZATION_ROLE_EVENT.md` | P3.6 / S15（D237） | 组织成员角色：`SetMemberRole/GetMemberRole/GetMemberRealmIdsByRole`、`OrganizationAppointRole=23`、`diplomacy.organization_appointment` |
| `D238_ORGANIZATION_ROLE_CONDITION.md` | P3.6 / S15（D238） | 组织角色条件：`organizationRoles`、`TargetRealmHasOrganizationRole=27`、`diplomacy.organization_chair_consultation` |
| `D239_ORGANIZATION_VOTING.md` | P3.6 / S15（D239） | 组织表决：`votingWeight`、`TallyMotion`、`OrganizationSetVotingWeight=24`、`diplomacy.organization_weighting` |
| `D240_EVENT_SITUATION_DESIGN.md` | P3.6 / S15（D240） | 持续事态设计：进度钟、日漂移、阶段/解决/失败转变、`EventSituationDirector`；对应大宪章原则5/11 |
| `RESEARCH_NOTES_SYSTEM_DESIGN.md` | 资料笔记（非权威） | 大宪章参考游戏、历史模拟真实性/可玩性、MDA/系统耦合、涌现叙事与可解释 AI 资料 |
| `D241_SITUATION_WORLD_INTEGRATION.md` | P3.6 / S15（D241） | 持续事态目录/世界/存档接入：`SituationCatalog`、`Situations.json`、`TickEventSituations`、`EventSystemSaveData.situations` |
| `D242_SITUATION_EVENT_EFFECTS.md` | P3.6 / S15（D242） | 持续事态事件效果：`SituationStart=25`、`SituationAdjust=26`、选项预检原因码、`court.faction_tension/compromise` |
| `D243_SITUATION_APPROACHES.md` | P3.6 / S15（D243） | 持续事态应对方式：`SituationApproachDefinition`、`SituationSetApproach=27`、漂移分解、预算成本、结果编年史 |
| `D244_EVENT_SALIENCE_SELECTION.md` | P3.6 / S15（D244） | 事件候选显著性：`EventSaliencePolicy`、`EventCandidateSelector` 同类近期/待决重复衰减、逐候选评分明细与世界层可审计抽取 |
| `D245_EVENT_SALIENCE_CONFIG.md` | P3.6 / S15（D245） | 事件显著性配置化：`EventSaliencePolicy` 校验/克隆、`EventDefinition.salienceGroup`、`Events.json` 根 `saliencePolicy` + Mod 覆盖、世界层分组回落 |
| `D246_CHOICE_OUTCOME_PREVIEW.md` | P3.6 / S15（D246） | 选项后果预览：`TabletopChoiceOutcomePreview`、`outcomePreviews` 覆盖确定/单检四档/拼点胜败，复用 `FindBranch` 与保底码 |
| `D247_ADVANTAGE_DISADVANTAGE.md` | P3.6 / S15（D247） | 优势/劣势骰：`TabletopRollMode`、`TabletopDiceExpression.rollMode` 精确双掷取高/低、选项/事件字段与拼点双方模式接线 |
| `D248_SITUATION_APPROACH_PREVIEW.md` | P3.6 / S15（D248） | 事态应对方式取舍预览：`SituationApproachPreview`/`OptionPreview`、成本可负担性、当前/结束状态、预计到达两端天数与世界层国库包装 |
| `D249_EVENT_NOTIFICATION_TIER.md` | P3.6 / S15（D249） | 事件通知分级：`EventMessageTier`、`EventNotificationRules`、`EventDefinition.messageTier` 校验、收件箱 tier/escalated/reason |
| `D250_PASSIVE_AND_GROUP_CHECKS.md` | P3.6 / S15（D250） | 被动检定（10+修正±优劣势）与团体检定（至少半数、精确概率、逐人公开） |
| `D251_ROLL_MODE_SOURCES.md` | P3.6 / S15（D251） | 多来源优势/劣势抵消：`TabletopRollModeRules.Resolve`（不叠加、互抵、来源 id）与画像构建器接入 |
| `D252_CHOICE_ROLL_MODE_SOURCES.md` | P3.6 / S15（D252） | 选项层优劣势来源接线：`additionalRollModes`、`rollModeResolution`、diceOverride 残留清理、事件选项 JSON 校验 |
| `D253_CONDITION_ROLL_SOURCES.md` | P3.6 / S15（D253） | 角色状态优劣势来源：低健康→身体性检定劣势、高压力→心智/社交检定劣势，阈值可配并走多来源合并 |
| `D254_BASIC_ABILITY_CHECK_LAYER.md` | P3.6 / S15（D254） | 属性层校准：12 项基本能力+四组+专长派生检定画像，状态来源基本能力重载 |
| `D255_ATTRIBUTE_SYSTEM_MIGRATION.md` | P3.6 / S15（D255） | 属性体系全面迁移：选项/事件事实/世界层/规划快照/Events.json 改用 12 项基本能力+专长技能，旧属性枚举作兼容映射 |
| `D256_ATTRIBUTE_COMPLETION_AND_SPECIALTY_REFINEMENT.md` | P3.6 / S15（D256） | 属性迁移收尾与专长细化接入：门槛/规划硬编码旧属性全部迁移，快照/条件/选项接入专长实践与已解锁专精节点 |
| `D257_SPECIALTY_SKILL_TREES.md` | P3.6 / S15（D257） | 专长技能树层：六专精下 19 棵子专长树接入 `specialtySkill` 校验、TRPG 门槛/preview、专精节点归属与按树解锁，数值沿用父专精 |
| `D258_UNIT_SYSTEM_REDESIGN.md` | S9/P12（D258） | 兵种系统重设计：14 个既有兵种扩战术角色/克制/地形/装甲/冲击/混编协同；纯核心 `UnitCombatRules` 与确定性战斗、差异化伤亡、`cargoCapacity`/`terrainModifiers` 加载修复 |
| `D259_UNIT_CULTURE_DATA_LINKAGE.md` | S9/P12（D259） | 兵种—文化传统/族群气质/革新联动：纯核心 `UnitCultureProfile` 有封顶乘区接入战斗/行军/伤亡，传统固化专属/升级/族群互斥修复，革新 `unlockRefs` 补齐 14/14 兵种 |
| `D260_UNIT_CLASSIFICATION_REDESIGN.md` | S9/P12（D260） | 兵种分类学重设计：兵科/8 项纯战术职能/5 档兵员质量分轴，移除 EliteInfantry，102 改钢甲步兵，质量规则收口 `UnitQualityRules` |
| `D261_ARMY_MODIFIERS_AND_SPECIALIZATION.md` | S9/P12（D261） | 军队特质/修正（长期+短期）与专门兵种特化：保持人口块，`Army.traitIds`/`temporaryModifiers` + `ArmyModifierRules` + `ArmyModifiers.json` 5 条，山地战专精与文化全域小加成分层相乘，±40% 封顶 |
| `D262_ARMY_MODIFIER_SYSTEM.md` | S9/P12（D262） | 军务修正体系：术语改为常设教范（Doctrine）/临时军况（Condition）；8 地形×（专精+适应）16 条 + 4 通用教范 + 3 通用军况共 23 条；槽 3/8 与唯一地形专精/适应槽、成本 120/80/30 与训练门槛 40/30、国库扣款 API；地形识别补 River/Amphibious；评分/推荐/Describe；D260/D261 未完成项重规划表 |
| `D263_TERRAIN_CATEGORY_BIOME_MAPPING_CRYO_GEOLOGY.md` | S9/P12（D263） | 地形类别映射 + 冰冻圈 + 地质变迁第一步：删除旧 TerrainTacticType，9 类 TerrainCategory 全映射 92 群系；要塞改为攻坚情境而非地形；27 条军务修正；河/湖/海封冻与积雪；P7.5 百年陆地高程演化 + 气候脏块调度 |
| `D264_VERTICAL_LAYERS_HEIGHT_PARAMETER_PLAN.md` | S9/P12（D264） | 垂直层世界规划与参数基线（纯规划）：地表 `surfaceElevationMeters` 真值与高度口径修正；地下=通道+大型空洞、天空=浮空岛为主+飞行物高级选项（各最多 3 层，默认 0）；`VerticalScaleProfile` 由世界参数推导层界；地质默认 `Epoch`+开局 `Static/Dynamic`、开局设置字段（§5.5）；生成/侵蚀/板块/气候/海平面国际参数证据基线与 P1–P6 路线；civ-atlas/atlas-forge 许可与参考边界 |
| `D265_SEASONAL_CLIMATE_SYSTEM.md` | S9/P12（D265） | 季节气候系统第一步：`SeasonalClimateRules` 12 月温度/降水画像、≥5℃生长季、UNEP 干旱指数 5 级、Beck 2018 Köppen 31 类；TileData 6 字段与 PlanetClimateSimulator 年度/换季/旧档懒初始化；v92 2623 断言 |
| `D266_CONSOLE_SYSTEM.md` | S9/P12（D266） | 控制台系统与纯核心框架：`Core.Contracts/Console` 分词/注册/分派/补全/历史/会话/内置元命令；权限 flags 与异常隔离；v93 310 断言；后续 App `IConsoleService`、UI 面板与世界/层命令规划；D264 决策补充（地下通道+空洞、天空浮岛、世界参数联动垂直尺度、开局设置、地质 Epoch 默认） |
| `MOD_SEMANTICS_MERGE.md` | S11（D212） | 语义概念 Mod 加载顺序、按 `conceptId` 覆盖/追加 schema、示例与验证入口 |
| `NAME_SAVE_MIGRATION.md` | S11（D212） | 旧存档姓名迁移策略：存储字段不改写、显示字段默认值、旧占位名与新语言边界 |
| `RELIGION_V2.md` | WP2/WP3 | 宗教 v2：拆 CK3 五缺陷、教义组→档→参数→八接线点、数值三桶 |
| `CHARACTER_COUPLING.md` | WP1/WP4 | 人物互动收敛耦合：授权→代理→执行→结果→追责 |
| `BELIEF_SYSTEM_MODEL.md` | WP2/WP3 | 信仰实体分层（family/religion/denomination/faith/lineage 等） |
| `LAW_LIFECYCLE.md` | WP3 | 法律八态、习惯↔法两座桥、失效与效力四轴 |
| `RELATION_LAYER.md` | 横切 | `EntityRelation` 17 类、投影 vs 契约、六点缺口 |
| `PLAN_COVERAGE.md` | WP1 | PlanType 10→3–4 判决（D32） |
| `ARCHITECTURE_UNFINISHED.md` | WP6 | 架构六项未完成 + CK3 存档模型对照 |
| `FOUNDATION_FIXES.md` | 地基 | F1–F8 修复清单（含已完成的 F1） |
| `COVERAGE_GAP_AUDIT.md` | 待排期 | 覆盖缺口（信息/后勤/价格 P0） |
| `PERF_LESSONS_CK3.md` | 门禁 | 性能基准口径（100 年日耗时/内存/函数热点） |
| `DOC_DISPOSITION.md` | 历史 | 129 份旧文档的去向裁定 |

## 3. 证据与材料（只读，不进计划）

| 目录 | 内容 | 用途 |
|---|---|---|
| `plan-v3/audit/` | A–M 共 13 份域审计（逐条 `file:line`） | 状态矩阵的证据来源 |
| `plan-v3/research/` | 宗教结构与核证（10 原型、8 条已核事实、19 条 URL、学术辨析） | RELIGION_V2 的证据来源 |
| `plan-v3/research/NAMING_SEMANTICS_FACTS.md` | 姓名格式与语义系统证据（§1–§16 + D204 聚落地名后缀词补记 + D205 姓名类型学 §17 与命名要素锚点对照 §18 + D206 派生后缀/头衔↔名字/神祇名单依据 §19 + D207 格式原型/神职神格语义与 D206 依据复核 §20 + D209 神名式姓名结构与宗教上下文依据 §22 + D210 家庭上下文/派生姓名/姓前显示依据 §23 + D212 语言包与 Mod 合并 §24，带 URL 与置信度，2026-12-27；D211 非人物命名消费者无新增外部学术结论，设计见 NAMING_SEMANTICS_SYSTEM §5.11） | NAMING_SEMANTICS_SYSTEM 的证据来源 |
| `architecture/REFERENCE_GAMES_UNIFIED_PLAN.md` | 借鉴边界（Earth Simulator/civ-atlas/CK3/V3/EU4…） | 宪章 §6 引用 |

## 4. 归档（只读，**不要再引用**）

| 目录 | 内容 | 为什么归档 |
|---|---|---|
| `archive/2026-11-03_pre-unified-plan-backup/` | 上一轮全量备份（architecture/audit/design） | 历史留痕 |
| `archive/2026-11-09-superseded-plans/` | 被本轮取代的计划（law/innovation/faith 等旧稿） | 已被 plan-v3 覆盖 |
| `archive/2026-11-10_pre-planv3/` | **本轮归档**：`architecture/`（ARCHITECTURE_2_0_* 30+ 份、MASTER_COMPLETION_PLAN、UNIFIED_MASTER_PLAN 等）、`design/`（旧域设计稿）、`audit/`（旧审计） | 与 plan-v3 重复或陈旧；保留只为追溯 |

## 5. 三条维护规则

1. **不新增"计划"文件**：要写新计划 → 先加到总纲 WP 表，再在已有子计划里加章节。确实要新文件，必须在本表登记一行。
2. **删≻改**：子计划被取代时**删除**（移动进 `archive/<日期>_superseded/`），不要留"半新半旧"的副本。
3. **证据与结论分离**：audit/research 只放证据，不下结论；结论只能出现在三份权威件里。

## 6. 当前工具性入口

- 编译：Unity 批处理执行 `MyriadCreation.Editor.BatchCompileCheck.Run`，以日志中的 `COMPILE_OK` 和退出码为准。
- 测试：Unity Test Framework 分别运行 EditMode / PlayMode，XML 结果保存到 `Logs/`；不能用静态语法检查代替。
- WebGL：以 `-buildTarget WebGL` 启动 Unity 批处理并执行 `MyriadCreation.EditorTools.WebGLBuild.Build`，可用 `-myriadOutput <目录>` 指定输出；默认 `MyriadCreation/Build/WebGL`。该入口只构建 `EditorBuildSettings` 中已有的启用场景；为避免 `-executeMethod` 内切换目标触发域重载，目标不符时直接失败，不在脚本内切换。
- 项目状态：仓库根 `PROJECT.md`（每个动作后更新「当前状态」）。
