# 语言—命名—语义系统（D203）

> 挂靠：`SYSTEM_MASTER_PLAN.md` §9.4 P3.6（内容/本地化/尾巴）＋ S11 文化；证据见 `docs/plan-v3/research/NAMING_SEMANTICS_FACTS.md`；决策见 `DECISIONS.md` D203。
> 状态：**核心验证器通过（verifier v33），尚未经过真实 Unity COMPILE_OK／EditMode／PlayMode**。本文件只写本切片实际存在的东西。

## 0. 问题

切片前，语言只有 `LanguageDef` 的 4 个名字词池（male/female/family/city）与 `PlaceNameGenerator` 硬编码地貌后缀；`CharacterManager.GenerateName` 与 `AnchorGenerator.GenerateName` 直接拼字符串。没有：

- 跨语言共享的**语义概念层**（什么词存在、哪个词能拿来起名）；
- 语言自己的**词形表**（概念 → 该语言的词）；
- 可配置的**姓名格式模板**与**合法组合校验**（顺序、必填、性别、亲属来源、避讳）。

这三层就是本切片补的东西。**不做**：第二套命名/语义系统；不替代 `Goods.json`、`PlaceNameGenerator`、`Epithet`、`CharacterManager` 的既有数据结构。

## 1. 四层结构与真源

| 层 | 真源文件（Base） | 代码 | 职责 |
|---|---|---|---|
| 语义概念目录 | `Language/SemanticConcepts.json` | `SemanticConceptCatalog`（静态，`Initialize/Reset` 由 `ContentRegistry` 调用；Mods 同名文件按 `conceptId` 覆盖） | 概念 id、语义场层级（`parentId`）、模拟锚点、命名空间白名单、权重 |
| 语言词库 | `Language/<语言>/Lexicon.csv` | `LexiconDef`（`LanguageDef.lexicon`，由 `ContentDefinitionIndex.PackLexicon` 载入） | 概念 → 该语言的词形（`conceptId,form,wordClass`） |
| 姓名格式 | `Language/<语言>/NameFormats.json` | `NameFormatDef`/`NameSlotDef`（`LanguageDef.nameFormats`，由 `ContentDefinitionIndex.LoadNameFormats` 载入） | 槽位序列、取词来源、分隔符、性别、必填、重复上限 |
| 姓名语法 | — | `NameGrammar`（`Simulation.Generation`，纯函数） | `StructureMatches`/`Compose`/`ValidateFormat`/`ValidateSource`/`ValidatePersonName`/`Generate` |

依存方向：`Content.Modding`（概念/词位/格式定义 + 目录）← `Simulation.Generation`（`NameGrammar`）← 内容；`NameGrammar` 不依赖 Unity 状态，`Random` 同 seed 同结果（同 D203 验证器与 EditMode 测试）。

## 2. 语义概念目录与命名空间白名单

`SemanticConceptDef` 字段：

| 字段 | 含义 |
|---|---|
| `conceptId` | 点分概念 id，如 `economy.metal.gold`、`nature.landform.valley`、`economy.labor.slave` |
| `parentId` | 上位概念（空 = 顶层语义场） |
| `semanticField` | 顶层语义场：`nature` / `kin` / `society` / `economy` / `polity` / `quality` / `action` |
| `gloss` | 中文释义（仅供编辑与校验阅读） |
| `anchorKind` / `anchorId` | **模拟锚点**：`goods` → `Goods.json` 的 `goodsId`；`terrain` → `PlaceNameGenerator` 的 10 个地貌语义键；空 = 纯概念 |
| `nameScopes` | 可进入的命名域（白名单 `NamingScopes`：`person` / `dynasty` / `settlement` / `polity` / `goods`）；空 = 不具名 |
| `nameWeight` | 1..10 命名权重；0 = 不具名（留给未来命名取词加权，当前无消费者） |

**硬规则**（v33 全量断言）：

1. 每个概念有 `semanticField` 与 `gloss`；`parentId` 必须可解析；层级无环；顶层根恰好是 7 个语义场。
2. **进入命名空间 ⇔ 有模拟锚点 + 声明 `nameScopes` + 权重 1..10**；不具名概念权重必须为 0。
3. 锚点必须对得上真实游戏内容：`goods` 锚点必须是 `Goods.json` 现存 `goodsId`；`terrain` 锚点必须是 `PlaceNameGenerator` 现存地貌键。
4. **命名空间不过于繁荣**：131 个概念里只有 63 个进入命名空间（< 60%），五个域分别：`goods` 53、`settlement` 20、`person` 11、`polity` 7、`dynasty` 3（一个概念可属多域，故域计数之和 > 63）。
5. 反面清单（有锚点但**刻意不具名**）：`economy.labor.slave`（奴隶是贸易品）、`economy.material.fertilizer`（化学肥料）、7 个矿石（`economy.ore.*`）。以及大量纯概念（`action.*`、`quality.*`、`kin.term.*`、`society.roles.*`）——语义系统有词汇，但没有命名空间。

当前 62 条物产**全部**各有 1 个 `goods` 锚点概念（53 条可具名 + 9 条只作锚点不具名）；10 个地貌键全部有 `terrain` 锚点概念且全部可具名（聚落/政体命名）。

## 3. 语言词库

`Lexicon.csv`（`conceptId,form,wordClass`）把概念绑到该语言的词形。Laethis 现有 35 条：10 地貌（`nature.landform.valley→Vael`、`mountain→Karn`…）、4 水系、3 家畜、3 金属（`economy.metal.gold→Aur`、`iron→Irc`、`silver→Silv`）、2 纺织/食物/材料、5 质量词、2 社会角色、4 亲属词。

- 每个词位必须绑定已存在的概念；同一概念在同一语言只有 1 个词位（v33 断言）。
- 词库**可以**收录非具名概念（`quality.great→Mor`、`kin.term.father→Faed` 等普通词汇）；但**只有进入命名空间的概念词形才允许被姓名格式当作取词来源**（见 §4）。

## 4. 姓名格式与合法组合

`NameFormatDef`：`formatId`、`languageId`、`scope`（命名域）、`gender`（`any/male/female`）、`primary`、`separator`、`slots[]`。
`NameSlotDef`：`role`、`source`、`required`、`separator`、`gender`、`maxCount`（1..8）。

**角色词表** `NameSlotRoles`：`given` / `family` / `patronymic` / `matronymic` / `generation` / `clan` / `nisba` / `epithet` / `dynasty`。

**取词来源** `source`：

| source | 含义 |
|---|---|
| `pool:given` | 语言词池：按上下文性别取 `maleNames`/`femaleNames` |
| `pool:family` / `pool:city` | 语言 `familyNames` / `cityNames` |
| `lexicon:<conceptId>` | 语义概念 → 该语言词形；**概念必须在命名空间内**（有锚点 + `nameScopes`），否则拒绝 |
| `kin:father.given` / `kin:mother.given` / `kin:father.family` / `kin:mother.family` / `kin:self.family` / `kin:parent.clan` | 亲属继承：取值必须**等于**上下文里的真实亲属值 |

**校验规则**（`ValidateFormat` 与 `ValidatePersonName`）：

- 格式：`formatId` 非空、`scope` 与 `gender` 在白名单、`slots` 非空、每槽 `role`/`gender`/`maxCount` 合法、`source` 可用、至少 1 个必填槽；`person` 域的格式**恰好 1 个 `given` 槽**（其他域不限）。
- 结构：`roles` 序列必须与槽位模板吻合（允许可选槽缺席、`maxCount>1` 的有界重复，如 nasab 父名链）；**顺序是语法的一部分**（`family, given` ≠ `given, family`）。
- 值：必填非空；`slot.gender` 与 `isMale` 一致；`pool:` 值必须真实在对应词池；`lexicon:` 值必须等于该概念词形；`kin:` 值必须等于真实亲属值。
- 人名附加约束：`given` 不得含 `tabooCharacters` 中任一字（避讳）；`given` 不得在 `siblingGivenNames` 中（同辈重名）；`given != family`。
- `Generate(format, ctx, rng, out errors)`：按 `source` 取词 → 组值 → 用同一套校验复核 → 返回 `Compose` 结果。

**Laethis 现行格式**（`NameFormats.json`，2 个）：`laethis.person.male` / `laethis.person.female`，槽位 `given (pool:given)` + `family (pool:family, sep " ")`，`given` 分隔符为空、`family` 前加空格 →「Vaelic Velsor」。

**各文明姓名格式怎么表达**（同一套槽位角色 + source；以下均为 v33 与 EditMode 测试里的**合成格式**，不是已 ship 内容）：

| 文明 | 槽位序列（role/source） | 关键约束 |
|---|---|---|
| 罗马 tria nomina | `given(pool:given)` + `family(pool:family)` + `epithet(lexicon:<锚定概念>, 可选)` | 别号必须来自命名空间内概念的词形（测试用 `economy.metal.gold`→Aur） |
| 阿拉伯 nasab 链 | `given(pool:given)` + `patronymic(kin:father.given, maxCount=2)` | 重复上限 2；每级父名必须等于真实父名 |
| 俄语 | `given` + `patronymic(kin:father.given)` + `family(pool:family)` | 父称槽缺父名上下文即非法 |
| 冰岛/埃塞俄比亚式链 | `given(pool:given)` + `patronymic(kin:father.given)`（可多级 `maxCount`） | 无 `family` 槽 |
| 西班牙双姓 | `given` + `family(kin:father.family)` + `family(kin:mother.family)` | 双姓各绑真实父母姓，母姓写错即拒绝 |
| 汉语/韩语/日语 | `family(pool:family)` + `given(pool:given)`，`separator=""` | 姓在前；避讳字、同辈重名、名=姓 |
| 氏族/王朝 | `clan(kin:parent.clan)`（`scope=dynasty`） | 继承自父系氏族名，canon 不符即拒绝 |

## 5. 接线现状（只做了一半，如实记录）

- **已接线**：`ContentRegistry.Initialize` 在 `GoodsPropertyCatalog.Initialize` 后调用 `SemanticConceptCatalog.Initialize(streamingAssetsPath)`，`ContentRegistry.Reset` 同步 `Reset()`；`ContentDefinitionIndex.LoadLanguage` 读入 `Lexicon.csv` 与 `NameFormats.json`。
- **未接线**：`CharacterManager.GenerateName` 与 `AnchorGenerator.GenerateName` 仍走旧路径（词池直取 + 硬编码后缀）；`PlaceNameGenerator`、`EpithetCatalog` 未改；没有 UI 显示；`nameWeight` 无消费者。**本切片不改变任何既有命名输出**。
- **验证**：`verifier/v33/NamingGrammarCoreCheck`（Debug/Release）`NAMING_GRAMMAR_AND_SEMANTICS_CORE_CHECK_OK assertions=2153 wiring=107`；33 项历史核心工程 + v28 + v31 + v32 全过；A2 GUID 1564（+13 个新资产 meta）。Unity 侧 `MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs` 11 个 `[Test]`，未由真实 Test Runner 执行。

## 6. 边界与后续

本切片关闭：语义概念目录（含锚点与命名空间白名单）、语言词库、姓名格式模板、合法组合校验与生成、与内容加载/SemanticConceptCatalog 的接线。

**不做 / 留给后续**（须另开切片，按宪章原则 5 不预造无消费者的抽象）：

1. 把 `CharacterManager` / `AnchorGenerator` 的实际命名切到 `NameGrammar`（需要先定：既有存档里的名字是否要兼容、随机种子如何从 `GameWorld` 传入、`CharacterManager` 现有 rng 入口）。
2. 物产命名（`goods` 域）：命名空间已放行 53 个物产概念，但没有"给库存货品起专名/产地名"的消费者，暂不生成展示名。
3. 音系/词形派生（如俄语 -ович/-овна 性别词尾、蒙古属格 -ын、泰米尔首字母缩写）：当前 `kin:` 槽只能**精确等于**父名/姓，没有形态派生函数；要加需先有消费者与形态学规则表。
4. `nameWeight` 抽词加权、`nameScopes` 按域取概念生成名字（目前 `GetByScope` 只有验证器/测试在读）。
5. 其他语言（目前只有 Laethis 有 `Lexicon.csv`/`NameFormats.json`）；Mod 对 `SemanticConcepts.json` 的覆盖合并（`ModsPath` 已接线但无真实 Mod 样例）。
6. 真实 Unity COMPILE_OK、EditMode/PlayMode、整世界存档、WebGL 验收与独立复核。