# v37 姓名格式原型库与神职/神格语义 验收

## 范围

在 v36（D206 头衔↔名字双向桥、派生后缀与神祇名单）之上，按用户 D206 后的要求一次处理两件事：

- **样本 → 抽象格式原型**：新增 `Content.Modding/NameFormatArchetypeDef.cs`（+meta）与静态 `NameFormatArchetypeCatalog.cs`（+meta，`Initialize/Reset/Count/All/TryGet/Contains/Matches(def,format)/Matches(id,format)/FindMatching`）；新增内容 `StreamingAssets/Base/Language/NameFormatArchetypes.json`（+meta，14 条 person 原型：mononym、dithematic、theophoric、given_patronymic、patronymic_given、given_patronymic_family、nasab_nisba、given_family、family_given、family_compound_given、family_generation_compound、given_family_epithet、given_nickname、given_family_two）；`NameFormatDef.archetypeId`；`NameGrammar.ValidateFormat` 在目录已加载且 `archetypeId` 非空时校验「存在 + Matches」；`ContentRegistry.Initialize/Reset` 接线并新增 `WarnNameFormatArchetypes()` 加载期告警；Laethis `NameFormats.json` 两个主格式标 `"archetypeId": "person.given_family"`。
- **神职/神格语义替代神名**：`SemanticConcepts.json` 增分类 `society.belief.office` + 18 个非具名神格概念（creator/sovereign/lawgiver/judge/savior/wisdom/light/time/fate/storm/sun/sea/war/fertility/death/healing/craft/fire），`society.belief.divine` gloss 更新；总数 148→167，可命名仍 86。`Deity` 改为仅 `{officeConceptId, importance}`；`ReligionDef` 删 `chiefDeity`，增 `faithType`/`chiefDeityOffice`/`deities`；`FaithType` 末尾增 `Dualistic`；`FaithSystem.chiefDeity` → `chiefDeityOffice`；`GameWorld.Core` faith 初始化复制 `type`/`chiefDeityOffice`/`deities`。`Religions.json` 30 条 nodeType 0/1 条目改写为 `faithType` + `chiefDeityOffice` + `deities`（24 条有主神格、6 条空）；nodeType 2/3/4 清除旧字段。
- **验证**：v37 `NamingArchetypeOfficeCoreCheck` 继承 v36 全部检查并新增 `ArchetypeAndOfficeChecks()`；v37 每个类型学样本强制声明并匹配原型、断言 14 原型全被样本命中、新增西班牙双家姓样本（29 个）；v33–v36 同步语义计数 167 与原型两源码编译项，v36 另加 `FaithType.cs` 并把宗教段替换为神格版；EditMode `NamingGrammarTests` 20→21 项；文档见 research §20、`NAMING_SEMANTICS_SYSTEM.md` §5.7、`SYSTEM_MASTER_PLAN.md` P3.6、`DECISIONS.md` D207、`PROJECT.md`。

不新增平行系统、不改 SaveVersion、不改 Laethis 的词库与词池、不改 Laethis 主格式的槽位结构。

## 必须满足

1. 语义目录：167 概念 / 86 可命名（86×10 < 167×6）/ person 34 / polity 8 / dynasty 13 / goods 53 / settlement 20；锚点 goods 62、terrain 10、epithet 21、trait 1、religion 1；`society.belief.office` 为分类且不具名，18 个 `society.belief.office.*` 全部存在、不具名、无锚点、权重 0；目录中无 `anchorKind = "title"` 且无 `society.roles.emperor/khagan`。
2. 原型目录：14 条原型 id 齐全、scope=person、每原型槽位结构合法（至少 1 个必填槽、复合段 2–4、合并来源形状正确）；`NameFormatArchetypeCatalog.Count == 14`；Laethis 两个主格式都符合 `person.given_family`；负例——槽位顺序倒置不匹配、未知 archetypeId 在 `ValidateFormat` 报错、无神名语素的格式标 `person.theophoric` 不匹配、双词干式声明后缀不允许、单名式允许后缀（`FormatArchetypes_MatchLaethisFormatsAndRejectMismatches`）。
3. 类型学样本：29 个样本全部声明 `archetypeId` 且 `Matches` 通过；14 条原型每条至少被 1 个样本命中；西班牙双家姓 `Juan García López`（given + kin:father.family + kin:mother.family）过校验并可由生成器复现。
4. 神格：`Deity` 只有 `officeConceptId` 与 `importance` 两字段（无 name/domain/symbol/festivals）；`ReligionDef` 无 `chiefDeity`、有 `faithType`/`chiefDeityOffice`/`deities`；`FaithType` 含 `Dualistic`；`GameWorld.Core` 含 `faithSystem.type = value.faithType`、`faithSystem.chiefDeityOffice = value.chiefDeityOffice`、`faithSystem.deities.AddRange(value.deities)`；`Religions.json` nodeType 0/1 共 30 条全部含 `faithType`/`chiefDeityOffice`/`deities`，24 条 `deities` 非空且 `deities[0].officeConceptId == chiefDeityOffice`、6 条为空且 `chiefDeityOffice == ""`；逐条断言 104/105/102/103/120/122 = Monotheistic creator+savior；201/202/203/204 = Monotheistic creator+sovereign+lawgiver；301/302/303/304 = Atheistic 空；400/401 = Henotheistic sovereign；403 = Polytheistic creator+savior；500/501 = Dualistic wisdom+light(+creator)；503 = Dualistic time+fate；504 = Dualistic wisdom+light；505 = Dualistic light+sovereign；600 = Animistic 空；601 = Polytheistic 空；旧字段 `chiefDeity`/`name`/`domain`/`symbol`/`festivals` 不得出现在实体字段（仅历史文本如宗教名/学派名里的「昊天上帝」「祖尔万」允许存在，只做字段级断言）。
5. 历史同步：v33 Debug/Release 2498＋107、v34 3997＋120、v35 4234＋125、v36 4886＋140；v37 Debug/Release 5344＋147；41 个工程（33 项历史 + v28/v31–v37）Debug 全过；A2 `files=15 asmdefs=19 guids=1570`；轨迹入 `verifier/runs/v37-runs.log`。

## 保留边界

- `SaintDef.domain` 仍为自由字符串；`FaithSystem` 运行态对 `chiefDeityOffice`/`deities` 无消费者（仅接线存储）；未补圣徒列表、节日、神祇群；神格/神名未进入姓名语法。
- 模型未覆盖全部文明（历法日名、南亚/美洲其余样本未单列原型）；原型只约束结构，不约束语义搭配（如 light 与 fire 同时出现是否合理）。
- Laethis 主格式与词库未改；其他语言仍只有 Laethis；其余 14 个头衔无词形。
- `AnchorGenerator` 仍硬编码；`goods` 域物产命名、`CharacterData.fullName` 姓前格式、王朝/政体/氏族命名、亲属上下文注入、Kosename 截短、变格基形未做。
- 无独立复核、无真实 Unity COMPILE_OK／EditMode／PlayMode、无整世界存档往返、无自然局长跑、无 WebGL/浏览器/发布验收。
