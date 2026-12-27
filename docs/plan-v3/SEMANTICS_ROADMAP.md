# 语义—命名后续路线图（D214 后，2026-12-27）

> 依据 `DESIGN_CHARTER.md`：原则 5 反抽象数值、原则 6 数据驱动；每批必须「读码 → 测试 → 实现 → 全绿 → DECISIONS/PROJECT → 提交推送」，不达全绿不开下一批。本文件是计划，不是已完成事实；每完成一批在 `DECISIONS.md` 记 D 编号后回填状态。

## 已完成基线（截至 D214）

- 语义目录 293 概念 / 86 可命名（29.4% < 60%）：神格 `society.belief.nature.*` 48 叶、神职 `society.belief.office.*` 60 叶、主保对象 `society.belief.patronage.*` 25 叶；`Deity{officeConceptId, natureConceptId, patronageConceptId, importance}`。
- 姓名格式原型 16 条（14 条 person + `settlement.lexeme_suffix` + `goods.lexeme_origin`），类型学样本 36 个，`archetypeId` + `NameFormatArchetypeCatalog.Matches` + `ValidateFormat` 校验；Laethis 词库 84 条、格式 4 条（2 person + settlement + goods）。
- 验证器 v33–v43 通过；D214 语言引擎 v43 `LANGUAGE_ENGINE_CORE_CHECK_OK assertions=69 wiring=18`；A2 1573 GUID（新增 `LanguageEngine`/`LanguageMergeUtility` 及 meta）；
- D214 已完成：`LanguageMergeUtility.MergeInto` 按稳定 id 合并 Mod 语言目录（词库/格式/头衔/后缀覆盖，词池去重追加，空标量不覆盖）；`LanguageEngine` 加载期编译语言画像并统一默认语言、文化语言回退与人物/聚落/物产/头衔入口；`ContentRegistry` 自动初始化；`CharacterManager`/`RealmTitleEvolution`/`GameWorld.Generation` 接入回退；详见 `P12_LANGUAGE_UNIT_TRPG_ROADMAP.md`。
- 验证器 v42 通过；v39 `RELIGION_NAMING_CORE_CHECK_OK assertions=8038 wiring=157`；v40 `FAMILY_DERIVATION_CORE_CHECK_OK assertions=8137 wiring=165`；v41 `NON_PERSON_NAMING_CORE_CHECK_OK assertions=8280 wiring=166`；v42 `TITLE_MOD_SAVE_CORE_CHECK_OK assertions=8722 wiring=168`。
- D212 已完成（含用户反馈修订）：`Laethis` 15 个头衔 `titleForms` 全部补齐（保留 `Rik`，补 `Duk`/`Ardrik` 等；`{title}`/`{base}` 模式不变）；`CharacterSaveData` 持久化 `nameFamilyFirst/nameDisplaySeparator` 且旧档默认不重命名；`MOD_SEMANTICS_MERGE.md`、`NAME_SAVE_MIGRATION.md` 与语义合并示例。**不内置虚构语言包**：初次提交的 `Palimar`/`Solenne` 已删除，基础只保留核心设定语言 `Laethis`；若后续加入内置语，必须是现实语言并带较完整数据。A2 1571。
- D211 已完成：`AnchorGenerator` 去硬编码并以注入解析器接 `NameGrammar.Generate(scope)`；`NameGrammar` 增 `scope:`/`goods:`/`place:` 来源与 `item` 角色；新增 `GoodsNaming` 及 `goods`/`settlement` 格式原型，`DynamicGoodsRegistry` 可选接入；Laethis 补 43 个 goods 词形（41→84）；原型目录 Mod 覆盖告警；A2 1571。
- D210 已完成：家庭上下文（父母名姓、同辈已用名、姓继承/父称姓生成）、派生方式 `none/suffix/root/truncate` + `LexemeDef.alternateForms`（`Lexicon.csv` 第 4 列后向兼容）、姓前式显示（`GetDisplayStyle` + `CharacterData.fullName`）、样本 32→36（冰岛属格基形 Jónsson、俄语家庭父称、汉语姓前、俄语昵称 Саша）。
- D209 已完成：宗教上下文（`NameGrammarContext` 四字段、`PersonNaming.ApplyFaithContext`、`CharacterManager.FaithResolver/BuildNameContext`、`GameWorld` 注入）、`office:`/`nature:` 神名语素（仅 compound、叶子、须匹配主神神职/神格、Laethis 词库 41 行、命名空间仍 86）、原型兼容、样本 30→32、EditMode 增测试。

## D209 神职/神格进入姓名语法（宗教上下文 → theophoric 名称）

- **目标**：让祈愿式神名可引用真实宗教语义，而不是只用一个泛化的 `society.belief.divine`。
- **设计**：`NameGrammarContext` 增加 `religionId` / `primaryOfficeConceptId` / `primaryNatureConceptId` / `patronageConceptId`；`NameGrammar` 新增 `office:<conceptId>` 与 `nature:<conceptId>` 两种来源（只接受 `society.belief.office.*` / `society.belief.nature.*` 叶子，且只允许出现在 `given` 槽的 compound 段内，不扩张全局命名空间比例）；语言词库允许为神职/神格概念提供词形（`Lexeme.csv` 增行，但 `SemanticConceptCatalog.IsNameable` 仍只认 86 个锚定词）；`NameFormatArchetypeCatalog` 为 `person.theophoric` 增加 `requiredConcepts` 允许 `office:`/`nature:` 的形式；`PersonNaming` 从 `CharacterData`/`FaithSystem` 传入宗教上下文；EditMode 与 v39 新增：某宗教主神职+神格组合可生成合法神名、未持有该宗教时拒绝、非神职概念被拒、命名空间比例不变。
- **验收**：v39 通过，v33–v38 同步，30 个样本改用至少 2 个真实神职/神格神名式样本；docs/research 补 §22（语言词形依据：来自宗教史的神名构词类型，如希腊 Theo-、希伯来 Yeho-、阿卡德 Nabû-、埃及 Amen-/Ptah-）。

## D210 家庭上下文、派生姓名与姓前显示【已完成】

- **目标**：让父称/母称格式真正有亲属值可用，补齐 D206 遗留的「截短/改写型派生」「变格基形」「性别化姓氏词尾」，以及 `CharacterData.fullName` 的姓前式显示。
- **设计**：`PersonNaming`/`AutoProcreate` 给 `NameGrammarContext` 填 `fatherGiven/motherGiven/fatherFamily/motherFamily` 与避讳字、同辈字；新增 `NameSlotDef.derivation` 枚举（none/suffix/truncate/apocope/root，先做 `suffix` 已有 + `root` 去词尾变格 + `truncate` 昵称型）；`CharacterData.fullName` 增加 `displayOrder` 或按语言格式 `compose` 输出显示名（不改存储字段）；新增样本：冰岛属格基形、俄语父称前置、汉语姓前显示、俄语昵称（Саша 型，不硬编码，用 lexicon 的 `nicknameForms`）；v39/v40 对应断言，更新 Laethis `NameFormats` 若有新槽位。
- **边界**：不把昵称词表写死在代码；`Lexicon.csv` 增 `alternateForms` 列必须向后兼容旧三列（缺列回退空）。

## D211 非人物命名消费者：AnchorGenerator 与物产命名【已完成】

> 完成记录（2026-12-27）：v41 通过 8280＋166；v33–v40 Debug/Release 同步全过；A2 1571；详见 `DECISIONS.md` D211 与 `verifier/v41/ACCEPTANCE.md`。

- **目标**：清掉 `AnchorGenerator.GenerateName` 的硬编码名，把 `goods` 53 个可命名概念接上真实消费者（库存货品专名/产地名），王朝/政体/氏族命名走同一套 `NameGrammar`。
- **设计**：先读 `AnchorGenerator` 与 v2/v3/v4 旧测试的期望，改为 `NameGrammar.Generate(scope, rng, ctx)` + `SemanticConceptCatalog.GetByScope`；物产名 = 词库词形 + 可选产地/品质后缀（`NameFormats.json` 增 `goods` scope 格式与 archetype `goods.*`——若需要新增原型，先做消费者再补原型，避免无消费者的抽象）；v41 验证器覆盖「旧硬编码名不再出现」「每类 goods 概念可生成合法名字」「Mod 覆盖原型文件后告警」。
- **风险**：旧测试可能依赖硬编码名字，需按测试语义更新期望而非放宽断言。

## D212 头衔词形补全、Mod/存档与内置语言政策【已完成，含修订】

> 完成记录（2026-12-27；用户反馈后同日修订）：v42 Debug/Release `8722` assertions / `168` wiring；v33–v41 Debug/Release 全过；A2 1571；详见 `DECISIONS.md` D212 与 `verifier/v42/ACCEPTANCE.md`。

- **目标**：补全 15 个头衔的 `titleForms`；Mod 对 `SemanticConcepts.json` 的覆盖合并样例；旧存档名字迁移策略文档（旧中文占位名与旧池名原样保留，不重命名）。
- **内置语言政策（用户指示）**：不内置虚构语言包；内置语若要有，必须是现实语言且数据基本要全（词库/姓名池/格式/地名后缀/头衔词形等）。本轮初次尝试的虚构 `Palimar`/`Solenne` 已整体撤回，`Base/Language` 只保留核心设定语言 `Laethis`；未来现实语言包另批建设并须绑定文化/内容。
- **验收**：v42 验证器；`Laethis` 15 个头衔词形一一对应 `Titles.json`、无重复词形，`TitleNaming` 拼装与缺词形回退通过；Mod 合并 schema 文档进 `docs/`；旧档显示字段持久化；EditMode 增 `AllTitleForms_CompleteForBaseLanguage`、`ModSemanticOverlay_MergesByConceptId`。

## D214 语言学系统自动化/可模组化内部引擎【已完成，核心验证通过／未验收】

> 完成记录（2026-12-27）：v43 Debug/Release `LANGUAGE_ENGINE_CORE_CHECK_OK assertions=69 wiring=18`；v33–v42 Debug 全过（v42 Release 同步）；A2 1573；详见 `DECISIONS.md` D214、`verifier/v43/ACCEPTANCE.md` 与 `P12_LANGUAGE_UNIT_TRPG_ROADMAP.md`。

- **目标**：按用户 2026-12-27 手写三项要求之一，把语言选择/加载/校验/回退收束为自动化、可模组化的内部引擎，同时不改既有命名语法与确定性种子链。
- **验收**：Mod 语言目录同 `languageId` 时按稳定 id 覆盖/追加而不整包替换；`LanguageEngine.Initialize` 自动编译画像并报告问题；默认语言稳定；文化语言缺失/损坏语言自动回退；真实 Laethis 生成与 Mod 合并生成均通过；EditMode 增语言引擎与合并用例；v33–v42 全绿。

## D213 真实 Unity / 发布验收与独立复核

- **目标**：COMPILE_OK、EditMode、PlayMode、整世界存档往返、WebGL 构建冒烟、独立复核；把 D202–D212 的「未验收」逐条关闭或明确延期。
- **前置**：D209–D212 全部 core verifier 全绿，工作区干净并已推送（已满足）。
- **待收口**：Mod 合并无删除语法；未来现实语言包（若做）需另批建设完整数据集并绑定文化；真实 Unity COMPILE_OK/EditMode/PlayMode、整世界存档往返、WebGL 与独立复核。

## 执行顺序与理由

1. D209 先做：用户当前主题（神格/神职细化）刚把语义底座准备好，立刻接上姓名语法消费者，避免语义库成为「只有数据没有消费者」。
2. D210 次之：家庭上下文是父称/母称格式能被真实角色生成器使用的前提，直接影响 D209 的 theophoric 人口名生成。
3. D211 再做：物产与地名消费者面大、旧测试牵涉多，放在命名语法稳定后。
4. D212/D213 最后：头衔词形、Mod 兼容与存档迁移依赖语法与数据结构稳定；Unity/发布验收必须作为收口批次单独跑。内置现实语言包不在本轮范围，若立项须另批按现实语言学资料建设。
