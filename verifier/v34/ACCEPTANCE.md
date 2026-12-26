# v34 命名消费者接线（人物名 / 聚落名 / 确定性随机）验收

## 范围

在 D203 未验收切片（语义概念目录、语言词库、姓名格式语法，v33 通过）之上，把命名系统接入第一组真实消费者：

- `MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammar.cs`：新增 `NameGrammarResult` 与 `GenerateParts(format, ctx, rng)`（按槽位返回 roles/values/errors/display，`GetValue(role)` 取单槽）；`Generate` 改为委托 `GenerateParts`，原签名与输出不变。
- 新增 `Simulation/MyriadCreation.Simulation.Generation/PersonNaming.cs`：`FindPrimaryFormat` / `HasPersonFormat` / `TryGenerate` / `GenerateNamePart(language, type, seed, day, entityId)`；`TryGenerate` 失败时清空半成品交回调用方。
- `Simulation.Systems/CharacterManager.cs`：`GenerateName` 由 `static` 改为实例方法；新增 `NamingSeed`/`NamingDay` 属性；文化 → `data.languageId` → `ContentResolvers.Languages` → `PersonNaming.GenerateNamePart(..., _nextCharacterId)`，语言无格式/组合不合法/取不到该段时回退旧词池 `ContentQueries.GetRandomName`。
- `Simulation.WorldState/GameWorld.Core.cs`：`InitializeSubsystems` 在 `_characterManager.Realms = realms;` 之后注入 `NamingSeed = randomSeed`、`NamingDay = currentDay`。
- `Simulation.Generation/PlaceNameGenerator.cs`：新增 `FindTerrainWord`（目录已载入且概念在 `settlement` 域可具名时取 `language.lexicon` 词形，否则回退 `terrainWords`）、`FindLexiconForm`、`PickTerrainSemantic`（按 `nameWeight` 加权，要求 `CanCombine` 且有词形）、`GenerateFromLanguage`；`Generate` 改走 `FindTerrainWord`，组合规则不变。
- `Simulation.WorldState/GameWorld.Simulation.cs`：`CreateCity` 以 `GenerateFromLanguage(lang, "city", DeterministicRandom.Create(randomSeed, currentDay, num*31+1))` 优先，空则保留 `FounderCity` 纪念名，再空回退 `新市镇`；`CreateWildernessSettlement` 同构以 `"home"` 与 `num*31+2` 派生，空不覆盖 `新拓居地`。
- `StreamingAssets/Base/Language/Laethis/Language.json`：补 `placeSuffixes`（city→hold、port→port、fort→wick、region→mark、home→stead）。

不新增平行命名系统；不新增存档字段（`NamingSeed`/`NamingDay` 为运行期注入，名字本身已在既有 `CharacterData`/`SettlementData` 存档）；`AnchorGenerator` 不动；`Epithet`、`goods` 域命名、音系派生不做。

## 必须满足

1. `Language.json` 的 `placeSuffixes` 经 `ContentDefinitionIndex.LoadLanguage` 进入 `LanguageDef.placeSuffixes`（Laethis 5 条：city=hold、port=port、fort=wick、region=mark、home=stead）。
2. `NameGrammar.GenerateParts` 与 `Generate` 同 seed 同结果：`display == GetValue(given) + " " + GetValue(family)`、`Generate(...) == parts.display`；缺槽角色返回空串；非法组合（女名入男槽）仍报错；空格式报 1 个错误；null 上下文可容忍。
3. `PersonNaming`：Laethis 男/女/姓分别落 `maleNames`/`femaleNames`/`familyNames`；同 `(seed, day, entityId, type)` 必同名；40 个 entityId 至少 8 个不同男名与 8 个不同姓氏（不千人一面）；day 或 entityId 改变派生流。
4. 合成父称格式（`given + patronymic(kin:father.given) + family`）：无父名时 `GenerateNamePart` 返回空串、`TryGenerate` 返回 false 且 given/family 均为空（不硬造父称）；提供 `fatherGiven` 后成功并返回给定名/姓槽；仅有男性格式的语言无法生成女性名（返回 false 由调用方回退）。
5. `PlaceNameGenerator`（目录已载入）：`FindTerrainWord(laethis,"valley")=="Vael"`、`mountain=="Karn"`、`river=="Laemor"`；`Generate("river","city")=="Laemorhold"`；cliff+port 仍为空；`GenerateFromLanguage("city")` 以 `hold` 结尾且词干必是词库地貌词形；`"home"` 以 `stead` 结尾；`"port"` 仅由水缘（Mere/Laemor）构成；`sea`（仅 `polity` 域）永不作聚落词干；400 次抽样覆盖 ≥6 个词干且 plain(权重 6) > desert(权重 2)；未知后缀/null 语言返回空串。
6. 目录未载入时回退旧 `terrainWords`（崖城/崖港拒绝/未知地貌为空），`GenerateFromLanguage` 对旧语言仍能组成「…城」且同 seed 同结果；既有无后缀/无地貌语言返回空串。
7. 接线（文本断言）：`CharacterManager.GenerateName` 非 static、经 `PersonNaming.GenerateNamePart(language, type, NamingSeed, NamingDay, _nextCharacterId)` 并保留 `ContentQueries.GetRandomName` 回退与 `无名` 兜底，不再含 `new Random(0)`；`GameWorld.Core` 注入 `NamingSeed/NamingDay`；`GameWorld.Simulation` 两处聚落命名使用 `GenerateFromLanguage` + `DeterministicRandom.Create(randomSeed, currentDay, num*31+1/2)` 并保留 `FounderCity` 与默认名。
8. Unity EditMode 源码 `NamingGrammarTests` 追加 4 项（`GenerateParts_ExposesSlotsConsistentWithGenerate`、`PersonNaming_GeneratesByGenderAndFamily_AndIsDeterministic`、`PersonNaming_RequiresFather_WhenPrimaryFormatHasPatronymic`、`PlaceNameGenerator_UsesLexiconTerrainWords_AndComposesSettlementNames`），既有 `PlaceNameGeneratorTests` 4 项不变。
9. verifier v34 直接编译真实 `PersonNaming.cs`、`PlaceNameGenerator.cs`、`DeterministicRandom.cs` 与 v33 全部源码，Debug/Release 均实跑 `NAMING_CONSUMERS_CORE_CHECK_OK`；33 项历史工程 + v28/v31/v32/v33 + A2 全部实跑留痕于 `verifier/runs/v34-runs.log`。

## 保留边界

- 不保证既有存档里旧中文占位名（`新市镇`/`新拓居地`/旧词池名）被重命名或迁移，旧名原样保留。
- `CharacterData.fullName` 仍是 `firstName + " " + lastName`，姓前格式（汉语/日语类）无法在完整名串里表达，未改。
- `AnchorGenerator.GenerateName` 仍硬编码地貌名；`EpithetCatalog` 仍零引用；`goods` 域 53 个物产命名仍无消费者；音系/词形派生（-ович/-овна、属格、首字母）未做；其他语言无词库/格式；Mod 覆盖样例未做。
- 未做独立复核、真实 Unity COMPILE_OK／EditMode／PlayMode、整世界存档往返、自然局长跑、WebGL／浏览器／发布验收（v30 已确认当前环境无 Unity）。D202、D203、D204 仍为未验收状态。