# v43 语言学自动化/可模组化内部引擎验收（D214）

## 范围

按用户 2026-12-27 手写第①项：把语言学系统进一步优化，改为自动化、可模组化的内部引擎。另两项（兵种系统改进、文化/规划/事件 TRPG 掷点与人物属性/技能区间概率）只写入 `docs/plan-v3/P12_LANGUAGE_UNIT_TRPG_ROADMAP.md`，本批不实施。

- **Mod 语言目录增量合并**：`LanguageMergeUtility.MergeInto`（+`.meta`）：同 `languageId` 的后加载目录按 `conceptId`/`formatId`/`titleId`/`semantic` 覆盖或追加词库、格式、头衔词形、聚落/地貌后缀；名称词池与样例词去重追加；空标量不覆盖，`titlePattern` 仅非空覆盖。`ContentDefinitionIndex.LoadLanguage` 对同 id 调用合并，新语言才 `Set`。
- **语言引擎**：`LanguageEngine`（+`.meta`）与 `LanguageProfile`：`Initialize` 自动编译全部语言（有效格式、支持命名域、格式/词库/头衔校验问题），稳定选择默认语言；`Compile` 可脱离 Unity 场景单独调用；提供 `ResolveLanguageOrFallback`、`ResolveLanguageForCulture`、`Generate`、`TryGeneratePerson`、`GenerateSettlement`、`GenerateGoods`、`ComposeTitle`、`GetProfile`、`IsUsable`。
- **接线**：`ContentRegistry` 加载后自动 `LanguageEngine.Initialize(Languages.Values)` 并告警问题，`Reset` 清空引擎；`CharacterManager` 普通/家庭命名、`RealmTitleEvolution`、`GameWorld.Generation` 默认聚落命名在语言缺失时统一回退；旧精确查找、旧生成调用与旧兜底保留。
- **未做**：不新增内置语言包；无删除语法；`ConvertCandidatesToForagerCamps` 旧中文营地拼接与 `DynamicGoodsRegistry` 统一入口留后续；D215、D216 未开始；D213 真实 Unity/PlayMode/整世界存档/WebGL/独立复核未关闭。

## 必须满足

1. `LanguageEngine.cs` 不含具体语言/头衔/文化类型硬编码；文化→语言查询由调用方注入。
2. 真实 Laethis 加载：84 词位、4 格式、15 头衔词形、5 聚落后缀；`LanguageEngine.Initialize` 返回 0 问题，默认语言为 `laethis_lang`，画像可用并覆盖 person/settlement/goods。
3. 文化 id 命中语言直接返回且 `usedFallback=false`；文化缺失/语言 id 缺失或损坏时返回默认语言且 `usedFallback=true`；引擎未初始化时旧路径仍可工作。
4. 同 seed 下聚落/人物/物产命名确定；`city` 后缀 `hold`、`home` 后缀 `stead`、`gold=Aur`、`title_king=Rik X`、`title_duke=Duk X`。
5. 损坏语言（空格式、重复词库 conceptId、重复头衔 titleId）画像不可用并报告对应问题；对损坏语言的聚落/人物/物产/头衔调用均自动走默认语言成功生成。
6. Mod 合并：词库/格式/头衔/后缀按 id 覆盖（原位）或追加，词池去重追加，空标量不覆盖、非空标量覆盖；合并后词库 85、格式 4、头衔 16、后缀 6；`title_king=RikMod`、`city=tun` 进入实际生成，未涉及的 `title_duke`/`port` 保留。
7. EditMode `NamingGrammarTests` 含 `LanguageEngine_CompilesProfilesAndResolvesFallbacks`、`LanguageMerge_ModOverlayKeepsBaseAndUpsertsById` 并在 TearDown `LanguageEngine.Reset()`。
8. v43 Debug/Release `LANGUAGE_ENGINE_CORE_CHECK_OK assertions=69 wiring=18`；v33–v42 Debug/Release 全过；A2 `files=15 asmdefs=19 guids=1573`；运行轨迹入 `verifier/runs/v43-runs.log`。
