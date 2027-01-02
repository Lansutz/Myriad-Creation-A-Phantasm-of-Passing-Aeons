# D259 兵种数据与文化传统/族群气质/革新联动（2027-01-02）

> 用户要求：承接 D258 兵种重设计，“完成一下兵种这边的几个数据和文化传统等等其他数据的一个联动”。本批按大宪章 §0.6–0.7 全流程：先盘点兵种相邻数据与审计结论，再补证据（研究笔记 §23），写设计约束，实现纯核心规则与接线，跑 v87/全量回归/A2，更新索引并提交推送。

## 1. 盘点（D258 之后仍断开的链）

- `Traditions.json` 13 条传统：`effects` 27 条此前**无任何消费者**；`exclusiveToCultureIds` 的读取方 `TraditionDef.CanCultureHold` 从未在固化路径调用；`upgradesFrom` 未生效；`trad_war_bands.requiredInnovations=[300]` 指向不存在的革新；传统固化 `HasTradition(..., null)` 仅查文化自身列表，忽略族群 `traditionIds`。
- `Ethos.json` 8 条族群气质：`EthosDef.effects` **无消费者**；`CultureData.json` 无 `ethosId`，但 `EthnicGroups.json` 提供了 `ethosId=ethos_scholarly` 与 4 条 `traditionIds`（`ContentLookupAdapter.TryGetEthnicGroupTraditionIds` 已有读取能力）。
- `Innovations.json`：14 个兵种中仅 4 个（100/200/201/202）有 `unlockRefs(kind=2)`；其余 10 个仅靠 `UnitDef.requiredInnovations` 在 `RecruitmentSystem` 里硬检查，革新区看不到“我解锁哪个兵种”。
- `UnitDef` 15 字段（D258 新增 roles/counters/armor/terrain/cargo）与 `CultureData`/`EthnicGroupDef`/`EthosDef`/`InnovationDef` 之间没有直接引用；`CombatManager`/`Army` 只拿 `UnitDef` 和 `TileData`，拿不到政权文化。
- 审计 `docs/plan-v3/audit/E-culture-faith.md` 已记录上述 `effects` 27 条 / Ethos 8 条 / `CanCultureHold` 零调用，是 D259 的直接证据。

## 2. 设计目标与宪章原则对应

| 大宪章原则 | D259 的落实 |
|---|---|
| §0.5 五类复合体，按模块取参考 | 兵种—文化链同时服务大战略（兵种差异）、世界模拟（文化/族群/气质作为长期结构）、RPG（角色所属文化的军队风格），只借 CK3 的制度关系，不把游戏收窄为单一类型 |
| §0.6 真实性与可玩性平衡 | 传统/气质对兵种有可感知但有限的乘区（战力≤+35%、伤亡0.5–1.5、速度≤+25%）；不锁死基础兵种，避免“文化不对就无法战争” |
| §0.6 因果耦合与代码解耦 | `UnitCultureProfile` 是纯规则类（不依赖 Unity）；`GameWorld` 只负责从文化/族群/气质数据汇总效果；`UnitCombatRules` 只接受 profile 可选参数；`CombatManager`/`ArmySchedule` 通过可选委托注入，旧调用与旧测试不破 |
| §0.6 确定性与可解释 | 汇总与乘区完全确定（字典累加、固定钳制、无随机）；乘区来源可逐条追到 tradition/ethos 的 effects 键 |
| §0.6 反抽象数值驱动 / 反辉格 | 不新增“文化战力值”；不按 tier 或时代给兵种成长；映射依据是兵种**战术角色**与 effect 键的语义，不是抽象点数 |
| §0.7 批判性借鉴 | 借 CK3 传统→MAA/革新→MAA 的制度显式连边；拒绝传统独占 MAA 的硬锁与“建筑/传统无限叠 MAA 数量”（CK3 2026 平衡改动）；保留 Myriad 以革新为兵种门槛的既有路径 |

## 3. 规则设计（`UnitCultureProfile`）

### 3.1 数据来源（`GameWorld.ResolveUnitCultureProfile(realmId)`）

1. 取 `realm.primaryCultureId` 对应 `CultureData`；找不到返回 `UnitCultureProfile.Identity`。
2. 传统集合 = `culture.traditionIds` ∪ `ContentResolvers.EthnicGroups.All` 中 `group.cultureId == culture.cultureId` 的 `group.traditionIds`（去重，大小写无关）。
3. 气质 = `culture.ethosId`，为空时取同文化族群的 `group.ethosId`。
4. 把每个 `TraditionDef.effects` 与 `EthosDef.effects` 的 `(key, value)` 按 key 大小写无关累加，构成 `Dictionary<string,float>`，交给 `new UnitCultureProfile(effects)`。

### 3.2 效果键 → 兵种乘区（只消费已有键）

| effect key | 作用范围（`UnitTacticalRole`） | 乘区 | 说明 |
|---|---|---|---|
| `warfare` | 全部 9 角色 | 战力 `+value` | 好战气质“尚武”对全军有效 |
| `levy` | `LineInfantry(0)`、`HeavyInfantry(1)` | 战力 `+value` | 征召/民兵传统；精锐步兵不算征召 |
| `cavalry` | `LightCavalry(4)`、`ShockCavalry(5)` | 战力 `+value` | 游牧骑乘传统；战车不算骑兵 |
| `navy` | `Warship(7)`、`Transport(8)` | 战力 `+value` | 海洋贸易传统；运输船也算舟楫 |
| `defense` | 陆战角色 `0..6` | 伤亡 `-value` | 河谷精英等守土传统降低陆战损失；不影响海军 |
| `combat_loss` | 全部 9 角色 | 伤亡 `+value` | 坚韧气质 `-0.10` 使损失降低 10% |
| `mobility` | 全部 9 角色 | 行军速度 `+value` | 游牧/迁徙习俗；作用于陆军行军进度 |

未映射键（`trade/fertility/unity/loyalty/aggression/piety/...`）明确留给经济、农业、社会、宗教系统，不在此硬塞。

### 3.3 封顶与计算

- `GetPowerMultiplier(def) = 1 + clamp(适用加成之和, 0, 0.35)`；负值不会削弱到 1 以下；`PowerBonusCap=0.35`。
- `GetCasualtyMultiplier(def) = clamp(1 - (陆战?defense:0) + combat_loss, 0.5, 1.5)`。
- `GetSpeedMultiplier(def) = 1 + clamp(mobility, 0, 0.25)`。
- `GetArmyCasualtyMultiplier(roster, defs)`：按现存单位数加权的伤亡乘区，供 `ApplyWeightedLosses` 缩放全军总损失（陆海混编也成立）。
- `FromEffects` 同名键累加、忽略空键/NaN/Infinity；`Identity` 为全 1 单例。

### 3.4 战斗与行军接入（全部可选参数，旧调用不破）

- `UnitCombatRules.EvaluatePower(..., terrain, UnitCultureProfile culture = null)`：每个兵种项乘 `culture.GetPowerMultiplier(def)`。
- `UnitCombatRules.ApplyWeightedLosses(..., lossRate, culture = null)`：`intended = totalUnits × lossRate × culture.GetArmyCasualtyMultiplier(...)`，仍按 `count × vulnerability` 归一化分配；若 `intended >= totalUnits` 清空名单。
- `Army.CalculateCombatPowerAgainst(..., culture = null)` / `CalculateCombatPower(..., culture = null)`：透传 profile。
- `Army.DailyTick(..., culture = null)` / `MoveTick(..., culture = null)`：行军速度取各兵种 `speed × culture.GetSpeedMultiplier(def)` 的最小值。
- `CombatManager` 构造新增可选 `Func<int, UnitCultureProfile> cultureProfileResolver = null`；`ResolveBattle` 用 `attacker.ownerRealmId`/`defender.ownerRealmId` 各取一个 profile，传入双方战力与全部 `ApplyLosses`（含追击）调用。无 resolver 时等价 `Identity`。
- `ArmySchedule.Register` 新增可选 `Func<int, UnitCultureProfile> cultureProfileResolver = null`；每日 tick 按 `army.ownerRealmId` 注入；`GameWorld` 的 `CombatManager` 构造与 `ArmySchedule.Register` 都传 `ResolveUnitCultureProfile`。

### 3.5 传统固化数据约束修复（`TraditionConversionSystem`）

- `TrySpawnTraditions` / `TryConvert` 改用 `ContentLookupAdapter.Default` 查询传统（含族群 `traditionIds`）。
- 固化前检查 `def.CanCultureHold(culture.cultureId)`（专属传统不刷给非指定文化）与 `def.upgradesFrom`（升级链：`trad_valley_elite` 与 `trad_conqueror_legacy` 需先有 `trad_war_bands`）。
- `HasIncompatible` 改用含族群传统的 `HasTradition(incompat, lookup)`，避免族群已有互斥传统仍被加入。

## 4. 数据修复

- `Traditions.json`：`trad_war_bands.requiredInnovations` 由不存在的 `300` 改为 `995`（军队编制，与两条升级传统同一军事制度门槛）；不改其他传统效果数值。
- `Innovations.json`：为 10 个缺 `unlockRefs(kind=2)` 的兵种补引用到其 `requiredInnovations` 对应革新，不新增或删除革新，不改变 `RecruitmentSystem` 既有判定结果（原先未被引用即视为可用，补引用后完成同一 `requiredInnovations` 即满足解锁）：
  - 202→101（重装步兵）、203→102（精锐步兵）、907→110（弓箭手）、304→111（弩手）、1006→203（超重装骑兵）、1013→210（战车兵）、402→300（桨帆船）、405→301（帆船战舰）、1007→302（撞角战船）、1008→303（远洋贸易船）。
  - 补后 14/14 兵种均至少被一个革新 `unlockRefs` 引用；100 仍由 995 引用且 `requiredInnovations=[906]` 保持不变（既有双重门槛不改动）。

## 5. 实现文件

- 新增：`MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitCultureProfile.cs`（及 `.meta`）；`MyriadCreation/Assets/Tests/EditMode/UnitCultureLinkageTests.cs`（及 `.meta`）；`verifier/v87/CultureUnitLinkageCheck.csproj`、`verifier/v87/Program.cs`。
- 修改：`UnitCombatRules.cs`（EvaluatePower/ApplyWeightedLosses 可选 culture）；`Army.cs`（战力/日结/移动可选 culture）；`CombatManager.cs`（resolver 字段/构造、双方 profile、全部 ApplyLosses 传参）；`ArmySchedule.cs`（可选 resolver 注入）；`GameWorld.Core.cs`（构造 CombatManager 传 `ResolveUnitCultureProfile`，新增解析方法 `ResolveUnitCultureProfile` + `AddCultureEffects`）；`GameWorld.Simulation.cs`（ArmySchedule 注册传 `ResolveUnitCultureProfile`）；`TraditionConversionSystem.cs`（专属/升级/族群查询/互斥修复）；`Traditions.json`（war_bands 革新引用修复）；`Innovations.json`（10 条 unlockRefs 补齐）；`verifier/v86/UnitCombatCheck.csproj`（补编译新纯规则文件）。

## 6. 验证

- `verifier/v87`（纯核心）：直接读取真实 `Units.json/Traditions.json/Ethos.json/Innovations.json/EthnicGroups.json`，断言 Laethis/游牧+好战/海洋贸易/坚韧/多传统叠加五种真实组合、封顶与钳制边界、`FromEffects` 累加、整军加权伤亡、`EvaluatePower`/`ApplyWeightedLosses` 接入 profile；断言 14 兵种全部被革新 `unlockRefs(kind=2)` 引用、兵种/传统 `requiredInnovations` 全部存在、`trad_war_bands` 指向 995、族群传统与气质引用存在、7 个映射键在真实数据出现、`trad_valley_elite` 专属与升级来源；源码接线（CombatManager/Army/ArmySchedule/GameWorld/TraditionConversionSystem）；Debug/Release `CULTURE_UNIT_LINKAGE_CHECK_OK assertions=290`。
- `verifier/v86` 在补编译 `UnitCultureProfile.cs` 后回归通过：Debug/Release `UNIT_COMBAT_CHECK_OK assertions=193 data=14`。
- EditMode 新增 `UnitCultureLinkageTests` 3 个用例（角色映射、封顶/钳制、战力与损失缩放）。
- 全量 v23–v87 与 A2 结果见 `verifier/runs/v87-runs.log`、`verifier/v87/ACCEPTANCE.md`。

## 7. 未完成 / 顺延

- 传统 `factors`（SettlementDegree/SeparationTendency/FusionTendency/ResourcePreference）仍为空，属于文化相似度/传播/AI 的文化域，未在本批处理；`linkedInnovationIds`、`loyalty/trade` 等 effect 键仍无消费者。
- 未加入建筑（如 Stables/Smiths/造船厂）对兵种的加成、未做文化传统解锁专属兵种（按设计取舍拒绝硬锁）、未做文化 `innovationAffinities` 对革新研究速率的兵种/军事联动。
- 真实 Unity `COMPILE_OK`/EditMode/PlayMode 未执行；`Army.cs`、`CombatManager.cs`、`ArmySchedule.cs`、`GameWorld.*.cs`、`TraditionConversionSystem.cs` 的改动只经静态源码接线断言与人工复查，未经 Unity 编译。
- 未做 UI 展示（兵种面板显示来自哪条传统/气质加成）与 AI 招募偏好对文化乘区的利用；海战专用规则、多阶段/宽度仍按 D258 顺延。
