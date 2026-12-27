# v41 非人物命名消费者：AnchorGenerator 与物产命名（D211）验收

## 范围

按 `SEMANTICS_ROADMAP.md` D211，清掉聚落生成器硬编码名，把 `goods` 53 个可命名概念接上真实命名消费者：

- **AnchorGenerator 去硬编码**：删除 `GenerateName(TileData, SiteMode, SettlementForm)` 及其中的「山/海/原/润/干/丰/寨/营/城/村」字面量；新增注入委托 `NameResolver(TileData, SiteMode, SettlementForm)`，无解析器或解析失败时退回中性占位名 `settlement_<anchorId>`；生产聚落不再按中文「村」后缀拼「农场/庄园」。
- **GameWorld 生成期接线**：`GenerateSettlements` 注入 `GenerateInitialSettlementName`，用 `NameGrammar.Generate(NamingScopes.Settlement, language, ctx, rng, out errors)` 与 `DeterministicRandom.Create(randomSeed, 0, salt)`；按 `SiteMode/SettlementForm/isCoast` 选择 `fort/city/port/home` 地点后缀语义；语言取已加载语言中 `languageId` 最小者（生成期尚未分配文化）；无语言时交回占位名。
- **NameGrammar 非人物来源**：新增 `scope:<命名域>`（按 `SemanticConceptCatalog.GetByScope` 与 `nameWeight` 从语言词库加权抽取合法词形）、`goods:primary|origin`（绑定上下文 `goodsConceptId/goodsOrigin`）、`place:primary|<后缀键>`（读 `LanguageDef.placeSuffixes`）；新增 `NameGrammar.Generate(scope, language, ctx, rng, out errors)` 与 `FindFormat`；`NameSlotRoles` 新增 `item`。
- **物产命名消费者**：新增 `GoodsNaming`（`GoodsNaming.Generate`、`IsNameableGoodsConcept`、`CreateRng`），物产名 = `goods` 格式（`goods:primary` + 可选 `goods:origin`）；`DynamicGoodsRegistry.TryCreateAlloy` 增可选 `language/semanticConceptId/originName` 参数，提供语言与概念时走 `GoodsNaming`,旧默认合金名与既有调用保持兼容。
- **内容与原型**：Laethis `Lexicon.csv` 41→84 条（补齐 43 个缺失 goods 概念词形）；`NameFormats.json` 增 `laethis.settlement.generic`（`scope:settlement` + `place:primary`）与 `laethis.goods.generic`（`goods:primary` + 可选 `goods:origin`）；`NameFormatArchetypes.json` 增 `settlement.lexeme_suffix`、`goods.lexeme_origin`（14→16 条）；`NameFormatArchetypeCatalog` 在 Mod 覆盖同名原型时 `Debug.LogWarning`。
- **EditMode / 历史同步**：`NamingGrammarTests` 增 `GoodsNaming_AllGoodsConcepts_GenerateValidNames_WithOptionalOrigin`、`SettlementFormat_GeneratesViaSemanticScopeAndPlaceSuffix`；v33–v40 同步词库 84、格式 4、原型 16、非人物格式/原型跳过人物专用断言，v33 补 `PlaceNameGenerator.cs` 编译项与 `placeSuffixes` 读取。

## 必须满足

1. 旧硬编码名不再出现：`AnchorGenerator.cs` 无 `private string GenerateName(` 且无「山/海/原/润/干/丰/寨/营/城/村」字符串字面量；存在注入委托与调用文本；`GameWorld.Generation` 存在 `AnchorGenerator` 注入与 `NameGrammar.Generate(NamingScopes.Settlement, ...)`。
2. 每类 goods 概念可生成合法名字：53 个 `SemanticConceptCatalog.GetByScope(NamingScopes.Goods)` 概念逐个 `GoodsNaming.Generate` 非空且 `errors` 空；带 `origin="Karnhold"` 时等于「词形 + 空格 + 词形...」的 `name + " " + origin`；非 goods 概念被拒；`economy.metal.gold` 得 `Aur`、带产地得 `Aur X`。
3. 聚落命名走语义域：`settlement` 格式通过原型校验；`home` 后缀得 `...stead`、`city` 得 `...hold`；同 rng 确定性一致；未知后缀语义报错。
4. Mod 覆盖原型告警：原型目录源码含 `LoadFile(ContentPaths.ModsPath(..., true)` 与 `[NameFormatArchetypeCatalog] Mod 覆盖原型`。
5. 物产真实消费者：`DynamicGoodsRegistry` 源码含 `GoodsNaming.Generate(...)` 与可选语言/概念/产地参数，旧测试默认名仍保留。
6. v41 Debug/Release `NON_PERSON_NAMING_CORE_CHECK_OK assertions=8280 wiring=166`；v33–v40 Debug/Release 全过；16 个验证器工程 Debug 全过；A2 `files=15 asmdefs=19 guids=1571`；轨迹入 `verifier/runs/v41-runs.log`。

## 保留边界

- 生成期尚无文化分配，聚落名先取语言 id 最小者；文化归属命名待后续批次接通。
- `DynamicGoodsRegistry` 只有当调用方提供 `language + semanticConceptId` 时才走 `GoodsNaming`；既有合金默认中文名及旧测试期望保持不变。
- 未做 D212（其余语言包、其余 14 个头衔词形、Mod 语义合并样例、旧存档名字迁移策略）。
- 未做真实 Unity COMPILE_OK / EditMode / PlayMode、整世界存档往返、WebGL 与独立复核。
