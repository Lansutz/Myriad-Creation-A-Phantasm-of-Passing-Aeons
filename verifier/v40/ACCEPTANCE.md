# v40 家庭上下文、派生姓名与姓前显示（D210）验收

## 范围

按 `SEMANTICS_ROADMAP.md` D210，把父称/母称格式接上真实家庭上下文，补充数据驱动的派生方式与姓前式显示：

- **家庭上下文**：`PersonNaming.ApplyFamilyContext` 写 `fatherGiven/motherGiven/fatherFamily/motherFamily/selfFamily/siblingGivenNames`；`CharacterManager` 新 `GenerateName(...fatherId,motherId,selfFamily,fallbackName)` 与 `BuildNameContext(faithId,fatherId,motherId,selfFamily)`，`Procreate` 出生名与姓都带真实父母、同辈已用名；姓氏走格式且失败回退父亲姓；旧三参签名保留。
- **派生方式**：`NameSlotDef.derivation`（`none`/`suffix`/`root`/`truncate`，字符串枚举 `NameDerivations`）；`root` 去词尾变格（词位 `alternateForms` 屈折形→词库基形）；`truncate` 取 `alternateForms` 替代/昵称形；无替代形失败；`compound:` 整体不接受 root/truncate；旧 `suffix` 行为兼容。
- **词位替代形**：`LexemeDef.alternateForms`；`Lexicon.csv` 第 4 列 `alternateForms`（`|` 分隔）；旧三列 CSV/旧三参构造兼容；Laethis 仅补表头，41 条不变。
- **姓前显示**：`PersonNaming.GetDisplayStyle` 按主格式槽位顺序返回 `familyFirst` + `separator`；`CharacterManager.CreateCharacter` 写入 `CharacterData.nameFamilyFirst/nameDisplaySeparator`；`CharacterData.fullName` 拼「姓+分隔+名」，不改存储字段。
- **样本与重试**：类型学样本 32→36（冰岛属格基形 Jónsson、俄语家庭父称、汉语姓前、俄语昵称 Саша）；`GenerateNamePart` 最多 8 次重试避免同辈重名/避讳/宗教条件失败。
- **EditMode**：新增 `DerivedNameSlots_SupportRootAndTruncate_FromLexiconAlternateForms`、`FamilyContext_FeedsPatronymic_AndSiblingNamesAreAvoided`、`DisplayStyle_AndFullName_RespectSurnameFirstLanguages`。

## 必须满足

1. 词位替代形与派生：`NameGrammar.ValidateFormat` 拒绝未知 derivation、suffix 缺后缀、compound 整体 root/truncate；`truncate` 生成只取 alternateForms，多个形确定性择一，基形被拒，无替代形失败；`root` 把 Jóns 还原 Jón，拒绝未还原形；旧 `suffix` 样本全部保持通过。
2. 家庭上下文：`ApplyFamilyContext` 去重跳空；父称格式生成了 `Ivan Antonovich Petrov`；同辈已有名时 8 次重试耗尽返回空，无重名时可正常取名。
3. 显示：汉语式 family→given + 空分隔判为姓前式；`CharacterData.fullName` 输出「毛泽东」而 `firstName=泽东`、`lastName=毛` 不变；默认旧式仍「John Smith」。
4. 类型学样本 ≥36，新增 4 样本格式校验、原型匹配、生成与篡改拒绝全过；14 条原型不变。
5. 真实接线：`CharacterManager` 出生调用传父母/同辈与姓氏回退；`CreateCharacter` 调 `ApplyDisplayNameStyle`；`ContentDefinitionIndex` 解析第 4 列兼容三列。
6. v40 Debug/Release `FAMILY_DERIVATION_CORE_CHECK_OK assertions=8002 wiring=165`；v33–v39 Debug/Release 全过；16 个验证器工程 Debug 全过；A2 `files=15 asmdefs=19 guids=1570`；轨迹入 `verifier/runs/v40-runs.log`。

## 保留边界

- 命名避讳字仍无真实内容来源（只能由调用方显式提供 `tabooCharacters`）。
- 非规则昵称必须登记在 `alternateForms`，不做无数据的规则型硬切；俄语 -ович 前辅音交替、性别化姓氏词尾自动派生未做。
- 未改 `AnchorGenerator`、`goods` 物产命名、其余语言与其余 14 个头衔词形。
- 未做真实 Unity COMPILE_OK / EditMode / PlayMode、存档往返、WebGL 与独立复核。
