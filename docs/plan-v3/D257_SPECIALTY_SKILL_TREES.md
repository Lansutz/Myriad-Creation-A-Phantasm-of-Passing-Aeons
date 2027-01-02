# D257 专长技能树层（19 棵子专长树）接入（2027-01-02）

> 用户指出“专长有很多，把军事拆成了几个，外交也被拆成了几个，其他的好像也是”。按既有的六专精设计记录（2026-09-13 技能树设计：技能树挂在专精之下，每棵树是该专精内的领域划分），本轮把六专精之后的第三层“技能树/子专长”正式落为数据契约、TRPG 选项、事件条件、专精节点归属与解锁扫描；不新增平行数值，不杜撰具体技能/招式节点。

## 1. 盘点：现有专长细化到哪、缺哪层

- 已有：12 项基本能力（`TabletopBasicAbility`，四组）→ 6 项专长派生值（`SpecialtyType`，0–100，含特质修正）→ `specialtyExperience[6]` 真实实践 → `unlockedPerks` 专精节点（`SpecialtyPerkDef`，解锁动作/战术）。D255–D256 已接入 TRPG 检定、门槛、事件条件与规划入口。
- 缺口：六专精之下没有“子专长/技能树”的可引用标识。用户所记的军事拆成统御/军略/后勤、社交拆成外务/人际/家庭等，此前只停留在设计记录里，JSON/事件/门槛/专精节点无法区分“同一专精下的不同领域”，`specialtySkill` 只能写父专精名。
- 既有设计记录（2026-09-13，任务记忆）：社交=外务、人际、家庭；阴谋=密谋、威吓、操纵、煽动；军事=统御、军略、后勤；管理=财政、建设、行政；学识=医学、技艺、义理、文学；勇武=战斗、生存，共 19 棵。每棵树的职责为领域定义，不细化出“剑术/枪术”等未被用户确认的招式节点。
- 代码/数据盘点：`SpecialtyPerkDef` 有 8 个节点但只挂 `specialty`；`SpecialtyPerks.json` 无树字段；事件定义 `SpecialtySkillTokens` 白名单只有 6 个父专精名；`TabletopChoicePreview` 只记录属性来源，不记录实际命中的树；`SpecialtyPerkSystem` 只能按父专精全量扫描解锁。

## 2. 设计取舍

- **三层而不是两套平行数值**：基本能力（12 项）→ 专长有效值（6 项，沿用 0–100 派生与存档）→ 技能树（19 项领域标识）。树的检定数值**沿用父专长有效值**，实践门槛沿用父专长的 `specialtyExperience`；不为 19 棵树另开 0–100 数值，避免库存膨胀、旧存档重排与“同一能力被拆成多个可叠加加值”的数值穿透。
- **树 token 可进内容**：`specialtySkill` 字段既接受 6 个父专精名（旧内容/兼容），也接受 19 个树 token（新内容）；事件定义校验、`TabletopAbilitySelectionRules.IsValidSelection` 共用同一份 token 表，非法名仍拒绝。`specialtyAttribute` 等旧字段不动。
- **保留 D256 语义**：`SpecialtyAtLeast`/`SpecialtyPracticeAtLeast`/旧 `AttributeAtLeast` 映射到带树 token 的选项时，比较父专长的有效值/实践累计；`SpecialtyPerkUnlocked` 仍按 `perkId`。`TabletopChoicePreview.actorSpecialtySkill/targetSpecialtySkill` 显式输出命中的树 token（未指定树为空），保证预览=结算、可解释。
- **专精节点归属树**：`SpecialtyPerkDef.specialtySkill` 声明节点所属树（空=只按父专精归类）。`SpecialtyPerkCatalog.ForSpecialtySkill` 按“父专精匹配 + token 匹配”筛选并按实践门槛排序；`SpecialtyPerkSystem.TryUnlockTree` 只扫描该树节点，避免“统御树扫描顺手解锁军略节点”。目录初始化时携带与父专精不匹配/未识别树 token 的条目退回“只按父专精归类”，防 mod 把节点挂错树。既有 8 个节点补树归属：`scout_detach→strategy`、`night_raid→command`、`feigned_retreat→strategy`、`shield_wall→combat`、`realm_audit→administration`、`marriage_probe→family`、`field_survey→craft`、`sow_dissent→incitement`。
- **批判性借鉴（CK3 生活方式/技能树、D&D 子技能、BG3 分支）**：CK3 专精树提供“同一生活方式下的多个方向”与节点解锁动词的清晰结构，但被诟病“节点多为平铺百分比/树与事件脱节”；本层照用“树是领域划分 + 节点解锁操作”的结构，不照搬百分比节点，树不只贴在 UI 上而是进入事件条件/选项门槛/preview。D&D 技能拆成多子技能会带来技能点通胀与边界争议，本层不复制“每棵树独立加点”，用父专长单一增长 + 树归属保持可解释。BG3 的分支选择常被读档焦虑反噬，本层只做确定性门槛判定，不引入不可见随机树分支。
- **不越界**：宣战等政权行动不进个人技能树（既有约束）；不新增具体招式/节点名称（用户明确反对杜撰“剑术/枪术/刀术”等细节），现有 8 个节点只是补树归属。

## 3. 实现

- 新增 `MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/SpecialtySkillType.cs`：`SpecialtySkillType` 19 项（按父专精分组：Social 0–2、Conspiracy 3–6、Military 7–9、Management 10–12、Scholarship 13–16、Prowess 17–18）；扩展 `All/GetSpecialty/GetToken/GetDisplayName/GetDescription/TryParse/CountForSpecialty`。显示名与一句话职责取自 2026-09-13 设计记录（外务=国家或势力之间的正式关系、人际=个人之间的非正式关系、家庭=家族或宗族内部事务、密谋=秘密策划并执行针对具体目标的敌对行动、威吓=通过制造恐惧迫使具体的人服从、操纵=利用已有关系或心理弱点隐蔽影响具体的人、煽动=鼓动群体产生行动意愿或情绪、统御=对军队的直接带领和管理、军略=对战争和战役的规划与决策、后勤=为军队提供物资和人员保障、财政=管理金钱和资源、建设=基础设施和领地的开发与建造、行政=法律和官僚体系的运作、医学=人体健康和疾病的知识与实践、技艺=物质世界的建造和制造知识、义理=权力合法性的叙事和论证、文学=书面表达和记录、战斗=正面对抗中的个人战斗能力、生存=野外环境中的生存和行动能力）。
- `TabletopAbilitySelection.cs`：`TabletopAbilitySelection` 增 `hasSpecialtyTree/specialtyTree`；新增 `TryResolveSpecialtySkill`（先父专精名、再树 token）与 `ApplySpecialtySkill`；`MapLegacy`/`Resolve`/`IsValidSelection` 改用该解析，`specialtySkill` 同时接受 25 个合法名（6 父 + 19 树）。
- `EventDefinition.cs`：`SpecialtySkillTokens` 白名单扩展为 6 父专精名 + 19 树 token；沿用 `Validate` 对选项、条件、门槛的校验（静态白名单）。
- `TabletopChoice.cs`：快照增 `GetSpecialtyTreeValue(SpecialtySkillType)`（读父专精有效值）；`TabletopChoicePreview` 增 `actorSpecialtySkill/targetSpecialtySkill`，`BuildPreview` 在 actor/target 两侧记录实际采用的树 token。
- `EventDirector.cs`：`EventActorFacts` 增 `GetSpecialtyTree(SpecialtySkillType)`（读父专长）。
- `SpecialtyPerkDef.cs`：节点定义增 `specialtySkill`；目录增 `ForSpecialtySkill`（父专精+token 过滤、按实践排序）；`Initialize` 校验树 token 与父专精匹配，不匹配退回空（只按父专精）。
- `SpecialtyPerkSystem.cs`：新增 `TryUnlockTree(CharacterData, SpecialtySkillType)`（按树扫描，门槛仍用父专精值与父专精实践）。
- `MyriadCreation/Assets/StreamingAssets/Base/Specialty/SpecialtyPerks.json`：8 个节点补 `specialtySkill` 归属（见 §2）。
- EditMode 测试：`SpecialtyPerkTests.SkillTrees_PartitionSpecialtiesAndScanOwnPerks`（19 树/分类计数/父映射/按树解锁隔离）；`KnowledgeAndEventTests.SpecialtyTreeTokens_UseParentSpecialtyValueAndGateChoices`（树 token 检定沿用父值、预览记录树、门槛按父实践、事件校验通过）。
- 顺带修复既有 EditMode 结构问题：`KnowledgeAndEventTests.cs` 自 D217 后续追加的测试（含 D255/D256 新增用例）被放在类闭合括号之后（命名空间层），违反 C# 语法且无法被 Unity 编译；本轮把类闭合括号移至文件末尾，使全部测试回到 `KnowledgeAndEventTests` 类内，再插入 D257 用例。

## 4. 测试与验证

- 新增 `verifier/v85/SpecialtyTreeCheck`（复制 v84 工程结构，加入 `SpecialtySkillType.cs` 与 `SpecialtyTreeCheck` 程序集名）：32 assertions / 4 wiring，覆盖 19 树数量/唯一 token 与显示名/六专精树计数/父映射、25 合法名解析与非法拒绝、`Resolve`/`MapLegacy` 树解析、快照按树读父值、`BuildPreview` 技能值=父专长值且修正按“基本能力+专长技能”、preview 树 token、带树门槛/实践门槛、19 树全部通过事件选项与条件校验、非法名拒绝、事件事实树条件与阈值、`SpecialtyPerks.json` 8 节点全部归属匹配父专精、事件白名单/目录树过滤/按树解锁/快照接线源码检查。Debug/Release `SPECIALTY_TREE_CHECK_OK assertions=32 wiring=4`。
- 为 35 个既有编译 `TabletopAbilitySelection.cs` 的验证器工程补齐 `SpecialtySkillType.cs` 编译项；v83–v85 冒烟通过。
- 全量 Debug/Release 回归与 A2 结果见 `verifier/runs/v85-runs.log` 与 `verifier/v85/ACCEPTANCE.md`。

## 5. 未完成 / 顺延

- 真实 Unity COMPILE_OK / EditMode / PlayMode / 整世界存档 / WebGL（D213 收口）仍无 Unity 环境执行；EditMode 断言仅静态落盘待 Unity 环境跑。
- 19 棵树未各自存储独立实践累计/存档字段（当前按父专精 6 项实践统一累计）；若后续用户确认某棵树需要独立成长，再单独设计存档迁移，当前保持“树=领域标识、数值沿父专精”。
- `SpecialtySkillType` 树层尚未接入 UI（技能树展示、角色面板）；后续 UI 批次处理。
- Events.json 现有事件选项仍写父专精名或基本能力，不强行改成树 token（保留旧内容兼容，新内容可用 19 树）；后续事件内容批次按需补树字段。
