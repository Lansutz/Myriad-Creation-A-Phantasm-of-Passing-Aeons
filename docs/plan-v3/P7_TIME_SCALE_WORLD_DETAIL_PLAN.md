# P7 时间尺度、革新细化与世界细节计划

> 用户口径（2026-11-14）：100 年就出现政权太快；要更接近真实历史的周期；倍速要能到 30x；革新要更细致、覆盖所有系统；法令与对应革新要补；Azgaar 的城镇预览（含河流）要学；河流算法要找更好的；美术/地形材质要提上日程；板块漂移与河流洪水/改道要做，但必须有好优化与数据依据。
>
> 本计划是总计划；施工按阶段拆目标，不一次性吞完。

---

## 0. 现状事实

| 项 | 现状 | 位置 |
|---|---|---|
| 时间 | `tickInterval=1s`，`daysPerTick=1`；1x ≈ 1 游戏日/秒；`Time.timeScale` 驱动 | `GameWorld.Core.cs:73/1393`、`GameManager.cs:118` |
| 倍速 | `SetGameSpeed` 钳 0–5；UI 只有 1x/2x/3x | `GameManager.cs:323`、`UIManager.cs:453` |
| 自然建国 | 聚落 ≥8 年、人口 ≥200、开发 ≥6、90 天口粮剩余 | `StateFormationSystem.cs` |
| 革新 | 186 条 JSON；`unlockRefs/unlocks` 多数无消费者；玩家零入口 | `Base/Innovation/Innovations.json`、`InnovationUnlockTests` |
| 法律 | 49 条；部分 `upkeepPerYear` 不扣钱；司法链空转 | `Base/Laws/Laws.json`、`PLAN_INDEX §5` |
| 河流 | `HydrologySystem` D8 汇流 + 流量阈值提河；无蜿蜒、无洪水/改道 | `World.Hydrology/HydrologySystem.cs` |
| 城镇预览 | 我们有 `CityLayoutPlan` + `CityLayoutRenderer` + `CityViewPanel`；布局无河流/海岸/农田/城墙语义 | `World.Settlement`、`Rendering`、`CityViewPanel` |
| 地形材质 | 只有 `CyowariHistoricalMap.shader` 等少量 shader；无贴图/法线/粗糙度管线 | `Assets/Art` |
| 地质 | 有水力侵蚀/断块/破碎化；无板块漂移运行时 | `PlanetTerrainGenerator`、`GEOLOGICAL_CLIMATE_DYNAMICS_PLAN`（归档） |

参考实现（用户提供）：Watabou 中世纪城市生成器 <https://watabou.itch.io/medieval-fantasy-city-generator>；
参数语义（river/coast/farms/walls/temple/plaza/size/population/seed）与 Azgaar 的城镇预览同源。

Azgaar 的“城镇预览”实测是 `watabou.github.io/city-generator` 的 iframe/URL，参数含 `river/coast/farms/walls/temple/plaza/size/population/seed`；河流生成是降水汇流 + 流量阈值 + 蜿蜒，不是本地城镇布局器。我们可以学它的**参数语义**，但布局要在 Unity 里自己生成。

---

## 1. 阶段

### P7.0 时间尺度与倍速（先做，影响所有系统）

- 倍速：1x/2x/5x/10x/30x；`GameManager` 钳 0–30；UI 用“速度”循环按钮/菜单暴露五档（不改场景文件，运行时创建）。
- 自然建国周期：`MinSettlementAgeYears` 8 → **200**；人口 200 → **800**；开发 6 → **15**；口粮剩余 90 → **180 天**。这是“世界尺度默认”，不是历史定律，后续可外提为内容。
- 验收：
  - 100 年默认自然世界**不出现政权**（防回退到“开局即国家”）；
  - 220 年自然长跑出现政权/官职/实物税流水；
  - 五档倍速都能设置且 UI 标签同步；`Time.timeScale` 不超过 30。
- 风险：30x 下 UI/动画/事件队列压力；用 `unscaledDeltaTime` 的 UI 不受影响，事件队列按 tick 处理。

### P7.1 革新细化 + 法令补齐（研究驱动，工作量大）

> 用户追加（2026-11-14）：目前革新数量太少；城市出现周期偏短与革新/研究速度有关，需要一并调整革新研究（速度、前置、传播）。
> P7.0 的 200 年建国门槛是硬门禁；P7.1 要把“为什么这个社会还没到能建国的技术/制度阶段”也做成革新与法令条件，而不是只看人口。

- 先做**覆盖矩阵**：按系统（农业/畜牧/渔业/采矿/冶金/工艺/建筑/运输/军事/行政/法律/财政/文字/宗教/医学/天文/生态）列出已有革新、缺失环节、对应法令/建筑/配方/阶层。
- 历史依据：新石器—青铜—铁器—古典—中世纪的技术/制度时间线，参考考古与制度史（农业起源、灌溉、轮子、冶铁、文字、法典、官僚制、常备军、行会、银行等）。只取“机制含义”，不照搬某文明。
- 每条新革新必须有：物质前提（资源/工具/建筑/人口）、传播条件、可观察效果（解锁配方/建筑/法律/兵种/行政容量）、可失败/可回退。
- 法令：每个法域补“对应革新门槛 + 执行机构 + 成本/维护 + 违宪/阻力”，不再只加 `taxMultiplier` 数值。
- 验收：覆盖矩阵无“只有枚举没有消费者”的革新；新增条目走 Base JSON + Mods 覆盖；法律与革新有交叉引用测试。

### P7.2 河流算法、洪水与改道（研究 + 优化）

- 先对比：现有 D8；Azgaar 的 priority-flood + 降水汇流 + 流量阈值 + 蜿蜒；可选方案：Barnes priority-flood、D-infinity、RichDEM/Landlab 类方法。
- 目标：
  - 河宽/流量/等级由汇水面积与降水推导，不是阈值二值；
  - 蜿蜒/曲流（几何，不改拓扑）；
  - 湖泊/三角洲/入海口；
  - 洪水：按气候（暴雨/融雪）+ 地形（谷地/洪泛平原）+ 河道容量判定，不是全河随机；
  - 改道：只在泛滥平原/低坡度/高含沙河段，按确定性概率与历史洪水累积触发；不是所有河流都改道。
- 数据：收集河流洪水/改道频率、河道容量、泥沙、气候因子的经验范围，写进内容表（可 Mod 覆盖）。
- 性能：河流/洪水只跑 dirty 河段/洪泛区；年/季 tick，不每日全图。

### P7.3 城镇预览（Azgaar/Watabou 参数语义 → 本地布局）

- 扩展 `CityLayoutPlan`：河流折线（来自 HydrologySystem）、海岸线、农田、城墙、市场、神庙、广场、贫民区、桥梁。
- `CityLayoutRenderer`：把河流/海岸画进俯视图；布局按 `river/coast/farms/walls/temple/plaza/size/population/seed` 参数确定性生成。
- `CityViewPanel`：显示“城镇预览”，可缩放/平移；无河流/无城墙是合法状态。
- 数据来源：聚落 `isCoast/isPort`、地块 `isRiver`、`hasMarket/hasTemple`、`walls`、人口、地形。
- 验收：同一聚落同 seed 同图；河流/海岸改变布局；无河聚落不画河；纹理缓存 LRU 不回归。

### P7.4 地形材质与美术管线

- 地形材质分层：基岩/土壤/植被/雪线/湿地/沙漠/河流/海岸，法线/粗糙度/颜色随气候与群系变化；不再是单色/粗糙拼贴。
- 地图风格与 `CyowariHistoricalMap.shader` 对齐；先做可替换的材质参数表（JSON/ScriptableObject），再做贴图。
- 验收：同一地图在不同群系/气候下颜色/粗糙度可区分；材质参数可 Mod 覆盖；性能不超预算。

### P7.5 板块漂移与长期地质/气候（最后做）

- **D263 已落地第一步（2027-01-02，见 `D263_TERRAIN_CATEGORY_BIOME_MAPPING_CRYO_GEOLOGY.md`）**：100 年 `EpochYears` 的陆地高程标量演化（板块边界抬升 0.0015/百年、坡度×降水侵蚀 0.0007、低地河流沉积 0.0004，钳 [0.02,1]）+ `TileData.plateId/plateBoundary` 写入 + `geology.epoch.century` LongTerm 调度 + 脏块交气候重算；河湖海季节封冻/积雪（`CryosphereRules`）与内陆湖识别已接入气候/通行。**剩余**：海平面变化、板块速度/漂移方向、造山带侧向迁移、长期气候带迁移、冰川/河流耦合长期演化、封冻解冻风险事件。
- **D264/D265/D266 更新（2027-01-02）**：D264 为纯规划（高度真值 `surfaceElevationMeters`、垂直层各最多 3 层、stream power m=0.5/n 0.8–2.6、欧拉极、海平面 AR6 情景区间、性能预算），不写生产代码；用户拍板补充：地下=通道+大型空洞，天空=浮空岛为主+飞行物高级选项，垂直尺度由世界参数推导（`VerticalScaleProfile`），地质演化默认低频 `Epoch`、开局可选 `Static/Dynamic`（不把实时板块漂移放进每 tick）；D265 落地季节气候第一步（12 月温度/降水画像、生长季、UNEP AI、Köppen 31 类、`TileData` 6 字段、`PlanetClimateSimulator` 接入），未改变 P7.5 百年地质标量本身；D266 落地控制台纯核心框架（v93 310 断言），后续接 App/UI/世界命令；上述 D264 规划项仍待实施。
- 生成期：板块边界、造山/裂谷/热点；运行时：极慢 tick（10/100/1000 年压缩），只更新构造应力/海平面/侵蚀/沉积/河流改道。
- 数据：板块速度、造山速率、海平面变化、侵蚀速率；全部内容表 + 可关闭。
- 性能：长期 tick 只跑区域聚合与 dirty 河段；默认关闭/低频，避免每帧。

---

## 2. 顺序与并行

1. **P7.0**（时间/倍速/建国周期）——先做，所有后续按新时间尺度验收。
2. **P7.1 革新矩阵**与 **P7.2 河流调研**可并行（读资料，不改同一文件）。
3. P7.3 城镇预览依赖 P7.2 的河流数据；P7.4 材质独立；P7.5 最后。

## 3. 非目标

- 不在 P7.0 重做整个革新树；只把时间尺度与建国周期校准。
- 不在 P7.2 做完整流体力学；只做汇流/河宽/蜿蜒/洪泛/改道的机制近似。
- 不在 P7.3 复刻 Watabou 的美术；只做可读的俯视布局与河流叠加。
- 不在 P7.5 做实时板块运动；只做长期压缩 tick。

---

## 4. P7.0 施工记录（2026-11-14）

### 4.1 时间尺度与倍速

- 新增 `GameSpeedScale`（`MyriadCreation.App.Contracts`）：五档 `{1,2,5,10,30}`、暂停 0、上限 30，`Clamp/IndexOf/Next` 单源。
- `GameManager.SetGameSpeed` 走 `GameSpeedScale.Clamp`；`UIManager` 的 TopBar 循环按钮同样从该表单源取档位，标签按真实速度显示（非五档值显示实际值，下一次点击从 1x 起循环）。
- 场景旧 1x/2x/3x 按钮保留引用但运行时隐藏，不改场景文件。
- 测试：`GameSpeedScaleTests`（档位升序且末档=上限、超 30 钳制、负值按暂停、循环回绕、旧 3x/暂停从 1x 起）。

### 4.2 自然建国周期

- `StateFormationSystem`：聚落年龄 ≥200 年、人口 ≥800、开发 ≥15、地区仓储 ≥180 天口粮；每月最多一个，`MaxRealms=8`。

### 4.3 长跑暴露的四个底层机制缺陷（逐个修复）

1. **世界气温公式把陆地海拔重复罚了一次**：`ComputeBaseAnnualTemperature` 用全表归一化高程 × 65℃，陆地平均高程约 0.5，等于每块地再罚 30℃；48×24 默认世界均温 -28.7℃、164/329 块陆地是冰盖、肥力中位数 0.03。
   - 改为“相对海平面的陆地高程 × 45℃”，并新增 `LandElevationAboveSea`；破碎化补算统一传当前（已相对化）的 `elevation01`。
   - 修复后均温 -0.2℃，冰盖 76 块，肥力 p50=0.08 / p90=0.50 / max=0.87。
2. **承载力与农业产出口径不一致**：承载力只看地形/NPP/开发，贫瘠沙地也能算出几百人；现在加入与产出相同的肥力乘子 `(0.2+0.8×肥力)`，基准 1500、开发乘子 `0.45+0.55×开发`。
3. **人口过载只会把增长率压到 0**：改为超出承载后的马尔萨斯净减少（饥荒/疫病/迁出），避免人口卡在承载线上反复过冲再饿死。
4. **肥力只减不增**：`EcosystemSystem.Tick` 每月把肥力向气候/地形潜在值拉近 1%（约 5–6 年恢复一半），只向上靠拢；灾害日损下调到可被恢复配平（旱 -0.0002、蝗 -0.001、歉收 -0.0005）；`SwarmAI` 改为“到达新地块才结算一次”，不再按日原地扣（原 -2.0 在 0–1 尺度下等于一次清零）。
5. **聚落选址不看地力**：省治聚落改为省域内“肥力×NPP×水”得分最高地块，额外村落从地力前 1/3 抽取，初始人口按选址得分给（300+900×score），不再把两千人塞进干旱海岸。
6. **营地演化成聚落的空引用**：`SettlementEvolutionSystem.TryEvolveCampToSettlement` 直接写 `settlementData.fortifiedOutpostData.purpose`，而新建 `SettlementData` 的模式数据按默认 SiteMode 初始化、据点数据为 null；长跑中首次演化即 NRE。已加空值守卫。

### 4.4 农业校准

- `AgricultureYield.OutputPerFarmerPerDay` 0.03 → 0.045：旧值只能“农夫自养”，社会一旦分化出商人/贵族就全城净缺粮；新值在中等土地上 1 农夫供养约 1.5 人。
- `SocialClass.Slave` 计入农业劳动力（前现代奴隶普遍下地），不再只数 Peasant。
- 测试：`SoilRecoveryTests`（退化土恢复/不超潜在值/火山增肥不被抹掉/恢复后产出提高）、`SwarmDamageTests`（每地块只结算一次、单次过境不清零）。

### 4.5 长跑继续暴露的消费/人口链缺陷（第二批）

7. **人口增长被自己覆盖**：`PopulationTick` 先 `PopulationLedger.Scale` 改列表，随后又把 tick 开始时复制的旧 `PopulationBlock` 写回，增长每次都被抹掉。改为“先写满意度、再缩放”。
8. **可食货清单为空**：内容表加载顺序使 `_edibleGoods` 为 0，消费链静默失效；同时 `ProcessConsumption` 仍对每块地扣“饥荒稳定度”，把全图稳定度/满意度永久压到 0。修法：惰性重建可食货列表、兜底商品表显式 `MarkEdible`、无任何可食货定义时跳过消费而不是判定全图饥荒。
9. **饥荒口径与消费不一致**：饥荒只统计写死的 `{0,1,2,10}`，粟/黍等 edible 货不算，出现“粮仓满但判饥荒”。改为统一使用经济系统的 `EdibleGoods` 清单并按营养折算，空表时回退旧常量。
10. **稳定度只减不增**：一次饥荒的 −10 永久生效，满意度随之归零、增长率腰斩。`EcosystemSystem` 每月把稳定/秩序向 50 恢复（约 4 年）。
11. **文化渗透 0 被当作极低值**：新人口块 `culturePenetration=0` 每日扣 −0.25 满意度；改为 ≤0 视为未初始化、按中性 50 处理。
12. **粮食存不住**：小麦 180 天、稻/粟/黍 365 天的储存期意味着每天 0.3%–0.6% 损耗，盈余永远存不下来；把主粮储存期改为 1800 天（约 5 年）。
13. **贸易把本地口粮抽干**：出口只保留 30 天口粮，产粮城被自家商队抽到饥荒线；出口储备改为 180 天（含种子与青黄不接），与建国余粮门槛同口径。
14. **承载力与单产不同口径**：改为 `2400 × 土地质量`（地形 × NPP × 开发 × 肥力），中等土地约 800–900、贫瘠地 200–300；农业单产 `0.05/农夫/日`。
15. **迁移一次搬走 10% 全城**：改为只迁出“超出承载 1.1 倍的部分”，每次最多 2%，避免过载城市几个月被搬空。
16. **人口自然增长 73%/年**：`0.002/日` 改为 `0.00003/日`（约 1%/年），前现代量级；避免人口一年冲满承载力后靠饥荒回落。


### P7.6 仓储设施与设施升级（用户 2026-11-14 追加）

- **仓储容量由设施决定，不再由常数 10000 决定**：粮仓（谷物）、盐仓/冷窖（易腐）、金库（货币/贵重）、普通货栈（矿料/木材/工艺）分别提供容量；没有对应设施就没有对应仓储。
- 设施是可升级建筑：每级提供容量/保鲜/损耗减免；升级消耗材料与工时，材料走现有 `RecipeCatalog` 合成链（木材/石料/工具/铁件），并受革新解锁。
- 贸易/征税/饥荒判定都读“该地区实际仓储容量”，而不是 `TradeCenter.inventoryCapacity` 的硬编码。
- 验收：新地区默认只有小型货栈；建粮仓后粮食容量上升；升级消耗真实材料且可失败/可回退；无粮仓地区不能无限囤粮。



### 4.6 P7.0 验收结果（2026-11-14）

| 项 | 结果 |
|---|---|
| 五档倍速 | `GameSpeedScale` 单源；`GameSpeedScaleTests` 4 例通过；上限 30 |
| 100 年无政权 | `NaturalHundredYears_NoRealmBeforeStateCycle` 通过，101.4s |
| 220 年自然长跑 | `NaturalLongRun_FormsRealmOfficesAndTaxReceipts` 通过，202.6s；过程中出现政权/官职/实物税流水 |
| 200 年人口 | 诊断中 150 年出现 1064 人城、200 年最大 802 人，已越过 800 门禁 |
| 全量 EditMode | `EXIT=0`、1021 例、1013 通过、0 失败、零 `error CS`（8 个 Explicit 跳过） |
| 文档 | D143、PROJECT 条目、本文件 §4 |

---

## 5. 后续（2026-11-14 用户重规划）

用户要求不要把“200 年建国”硬编码；城市出现应以人类基准的 5000–7000 年量级为可调默认值。P7.1（革新/法令）、P7.5（长期气候）、P7.6（仓储设施）并入 **P8** 统一规划：

见 [`P8_TIME_INNOVATION_DNA_PLAN.md`](P8_TIME_INNOVATION_DNA_PLAN.md)。

P7.0 的 200 年门槛作为历史阶段保留，但 P8.1 会把它替换为“世界年龄 + 城市/政权门槛”，并由历法与革新共同决定。

---

## 6. D175 事件队列压力收口（2026-12-06）

- GameWorld 使用唯一 `GameEventQueue` 固定每批处理调用开始时的积压量，回调期间新事件下一批处理，避免重入生产让单 tick 无界追赶；监听器列表按批快照，允许回调注册/注销。
- 新增 3 例 EditMode 测试源码：30×1000 事件压力、重入延后、回调注销。压力断言队列排空、编年史 500 条 FIFO 与事件 ID 唯一。
- 独立真实源码与接线检查：`EVENT_QUEUE_CORE_CHECK_OK assertions=30104 burst=30000 chain_batches=30 wiring=1`。这不是 Unity Test Runner 结果；真实引擎与 WebGL 验收仍保留。

---

## 7. D183 在途商队保质期收口（2026-12-06）

- `EconomyManager.ProcessCaravanShelfLife` 复用区域库存的损耗口径：`shelfLifeDays>0` 时日损耗为 `1/shelfLifeDays`，否则读取 `spoilagePerDay`；多日按 `deltaDays` 指数计算，低于 0.01 的剩余货物移除并计为全部损失。
- 日步顺序为 `MoveCaravans → ProcessCaravanShelfLife(span) → ProcessShelfLife(span)`。刚卸货货物已离开商队，只走区域库存衰减；仍在途或因目的地满仓而滞留的货物只走商队衰减，不在同一 tick 双重腐烂。
- 只有实际入库的货物价值形成聚落财富、tradePower 与市场证据；腐烂货物不交付、不退回来源库、不产生交换。空载商队在移动阶段移除。
- 不修改 `CaravanSaveData`／`CaravanCargoSaveData`，SaveVersion 19 和旧商队存档结构保持；Capture／Restore 后按当前货物定义继续衰减，不按新装货容量截断旧实体。
- verifier v11 实跑 `CARAVAN_SHELF_LIFE_CORE_CHECK_OK assertions=121 wiring=15`，v9 `81+12`、v6 `167+9`、v7 `174+13` 和 A2 复跑通过。新增两例 Unity EditMode 测试源码尚未由 Test Runner 执行；独立 reviewer 因配额耗尽未启动。
- 本项不关闭税收／国库流水持久化、纸币、贬值政策入口、完整生产要素或自然局长周期校准；真实 Unity、WebGL、浏览器与发布验收仍单列。

---

## 8. D184 税收与国库流水持久化（2026-12-06）

- `TreasuryTransactionSaveData` 保存政权、绝对日、正负金额和机制原因；`TaxReceiptSaveData` 保存政权、绝对日、来源地区、货物与实际入库量。二者都是只读证据的显式投影，不是第二份余额或库存。
- `TreasuryLedger.CaptureHistory`／`RestoreHistory` 和 `TaxReceiptLedger.CaptureHistory`／`RestoreHistory` 按 realmId 稳定捕获，同政权保持发生顺序；恢复先清空静态表并复用 Record 的每政权 2000／4000 上限，不再次结算。
- 主 SaveData v19 新增可选 `treasuryTransactions` 和 `taxReceipts`，SaveSystem 保存并在世界及商队恢复后回填；旧档 null 恢复空表，版本号不变。
- 新世界现在同时调用 `TreasuryLedger.ClearHistory` 和 `TaxReceiptLedger.Clear`，避免上一局的货币或实物税证据串入下一局。
- verifier v12 实跑 `LEDGER_PERSISTENCE_CORE_CHECK_OK assertions=157 wiring=21`；v11、v9、v6、v7、四平台存档 `656/656/655/655` 和 A2 复跑通过。新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 因配额不可用未启动。
- 本项只关闭流水持久化与跨局隔离；纸币发行、金银准备金生产链、贬值政策入口和其他经济欠账仍保留，真实 Unity／WebGL／发布边界不变。


---

## 9. D185 真实纸币准备金与减色法令（2026-12-10）

- 纸币革新 703 经既有完成事件解锁；经济日步按国库实际缺口先尝试纸币、后尝试其他金属铸币。发行面值进入唯一 treasury，paper_issue 流水只记录真实结算。
- 金 60、银 61 从国家可用金库移入锁定准备金，按实际 GoodsDef.baseValue 估值并最多支持三倍纸币面值。锁定金属不再能被后续铸币或军需重复消费，paperMoneyInCirculation 不是第二支付余额。
- 新增 paperReserveValue/paperReserveValued 随 RealmDTO 原路进入 v19 主存档；旧档金银字段只估值一次。通胀仅按实际超发比例的增加量计算，同一准备率下分批发行不重复叠加。
- 金矿 62、银矿 63 通过既有 ResourceGenerator 稀有生成，refine_gold／smelt_silver 通过既有 RecipeCatalog 和 SettlementProduction 生产，分别由革新 2086／201 解锁；没有为纸币直接赠送精炼金银。
- decree_debase_coinage 通过既有 ILawCommand 和法令面板颁布，革新 701 前置。先预检可贬损纯度，再完成通用成本／冷却事务，最后一次性降低纯度；后续铸币和既有货币稳定度消费者读取真实结果。
- verifier v13 实跑 `PAPER_CURRENCY_CORE_CHECK_OK assertions=258 wiring=36`；v12、v11、v9、v10、v7、v6、v5、SavePolicy 655 与 A2 复跑通过。新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 因配额不可用未启动。
- 本项不关闭纸币赎回、挤兑、跨区域汇率、完整物价货币模型或其他主计划欠账；真实 Unity／WebGL／浏览器／发布边界不变。


---

## 10. D186 配方生产同步事务（2026-12-10）

- 重复原料条目先合计再校验和扣料，合计不足时不再消耗前几项；实际扣料顺序按首次出现位置固定。直接合成与区域配方链使用同一口径。
- 区域转料、聚落合成和交付失败时恢复涉及库存键的原数量，不通过可能受容量影响的反向 Add 回滚。成功交付仍只有区域实际 accepted 一份，本地滞货与续传口径不变。
- 聚落和区域既有库存 Mutator 拒绝 NaN、Infinity、负数量及非法计算结果；本项不掩盖公开字典直接写入造成的既有污染，也不宣称整个经济系统已完成非法值治理。
- verifier v14 实跑 `PRODUCTION_TRANSACTION_CORE_CHECK_OK assertions=113 wiring=26`；v10、v13、v11、v6、v7 和 A2 复跑通过。新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动。
- 本项只保证单线程调度内同步失败恢复，不宣称线程安全；同区域多聚落商队目的地、农业初级产出及其他主计划欠账保留，真实 Unity／WebGL／浏览器／发布边界不变。


---

## 11. D187 农业 NPP 旧档语义与气候缓存（2026-12-10）

- `TileData.nppInitialized` 沿既有主存档 tiles 数组保存，版本仍为 19。缺字段的旧 JSON 为 false：旧档零 NPP 保留 0.5 回退，已有正值不变；真实气候计算得到的普通陆地零 NPP 为有效不毛状态，不产粮。
- PlanetTerrainGenerator 和 PlanetClimateSimulator 的所有 NPP 写入都设置初始化标志。换季与未标脏重算不改该状态；河流／海岸既有水土下限保留，但不能救活 NaN／Infinity／负 NPP。
- AgricultureYield 拒绝非法劳动、肥力、NPP、开发度和非有限结果。已有区域食物库存、口粮消费和饥荒链不另造平行体系。
- GameWorld 年度气候入口和 WorldMapSimulationSystem 全量／实际增量气候完成回调统一调用 EconomyManager.InvalidateCropYieldCache；无气候脏块不通知，下次生产完整重算，不再沿用旧肥力／NPP 单产。
- verifier v15 实跑气候 `105+7`、缓存 `17+3`；v8 `1055+14`、v9 `81+12`、v13 `258+36`、v14 `113+26`、v10 `63+18`、营地 2215／2214、SavePolicy 655 与 A2 复跑通过。新增 Unity 测试源码未由 Test Runner 执行，独立 reviewer 未启动。
- 农场／庄园设施、独立农场／庄园、农田／灌溉建筑和完整生产要素进入产量公式仍是后续欠账；真实 Unity、自然局长跑、WebGL、浏览器与发布验收边界不变。



---

## 12. D188 农场／庄园双形态与真实农业建筑（2026-12-10）

- 聚落内和独立农场／庄园统一按目标地块真实 FacilityData 计数；设施完工、未禁用／摧毁，宿主块存在、启用且类型匹配才计入，废墟聚落不计。独立聚落没有额外身份加成。
- EconomyManager 读取注入的真实 BuildingSystem.GetBuildingsAtTile，只把完工农田 100 和灌溉渠 101 计入；未完工建筑、粮仓／磨坊及 buildingLevels[0] 不参与具体建筑判断。
- 农场设施、庄园设施、农田和灌溉渠分别加成 0.25、0.20、0.40、0.30，总倍率上限 2.5。倍率只增强既有劳动—肥力—NPP—开发度产量，不能凭空创造生产条件或食物。
- 首次、滚动和失效后的农业缓存都读取同一资产倍率并进入真实区域入库。独立农场／庄园仅在真实实体注册成功后使缓存失效；既有实体工厂和 SaveVersion 19 不变。
- verifier v16 实跑 `35+6`；v15 两项、v14、v13、v10、v9、v8、v6、v7、v11、v12、营地、SavePolicy 与 A2 全部复跑通过。首次夹具预期错误和历史验证桩接口失败均保留，修正后原行为断言不变。
- 新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动。完整农具、全部革新、运输可达性和长周期数值平衡仍是后续欠账；真实 Unity、自然局长跑、WebGL、浏览器与发布验收边界不变。



---

## 13. D189 同区域多聚落商队目的地确定归属（2026-12-10）

- Caravan 和 CaravanSaveData 以可选 `toSettlementId=-1` 保存真实目的聚落 anchorId；新发货绑定，Capture／Restore 保留，主 SaveSystem 继续使用既有商队段，版本仍为 19。
- 目的聚落按路线最后节点及空间距离选择，距离相同以 anchorId 决胜，不依赖 Dictionary 插入顺序。旧 JSON 缺字段恢复为未绑定，再按真实路线补绑定。
- 成交财富、tradePower 和市场只进入绑定且存在、非废墟、属于目的地区域的聚落。目标失效不向同区其他聚落回退；区域库存交付不受聚落失效影响，零实际接受量不产生交换证据。
- verifier v17 实跑 `295+40`，其中新增 `37+4`；v16、v15 两项、v14、v13、v12、v11、v10、v9、v8、v6、v7、营地、SavePolicy 与 A2 全部复跑通过。首次验证桩命名空间编译失败和成功轨迹均保留。
- 新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动。完整路线寻路、农业运输可达性、农具、全部革新与长周期平衡仍留后续；真实 Unity、自然局长跑、WebGL、浏览器和发布验收边界不变。



---

## 14. D190 实物农具与农业革新生产要素（2026-12-12）

- 新增设备类铁农具 72，Goods.json 与 GameWorld 缺省目录同口径。`forge_farm_tools` 通过既有区域—聚落配方链消耗铁 52 与加工木材 31，要求犁耕 921 和真实完工铁匠铺 200；不新增工具点数、第二库存或第二生产队列。
- AgricultureProductionFactors 以区域实际农业劳动计算共享工具需求，每 50 名农民需要一套，工具倍率上限 1.5。一个区域的多块地共用同一库存覆盖率，不逐地块复制满额工具效果。
- 实际使用工具按每组每年 0.20 从 TradeCenter.inventory[72] 磨损；零天数、无劳动、真实零 NPP 和非法输入不产出或磨损。旧档无新字段、无工具时保持 v16 行为，SaveVersion 19 不变。
- 轮作 102、犁耕 921 分别提供 0.10、0.15 加成；重犁 104 的 0.20 加成乘真实工具覆盖率，零工具时不凭革新标记生效。无政权地块不读取政权革新，但仍可使用真实区域农具。
- verifier v18 实跑 `72+12`；v16、v15 两项、v14、v13、v12、v11、v10、v9、v8、v6、v7、营地、SavePolicy 与 A2（1548 GUID）全部复跑通过。七个历史农业桩首次缺少 AgriculturalLabor 查询而编译失败，补同口径零劳动桩后全部通过，失败和成功轨迹均保留。
- 新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动。本项不关闭其余农业革新、运输可达性、完整路线寻路或长周期数值平衡；真实 Unity、自然局长跑、WebGL、浏览器和发布验收边界不变。


## 15. D191 真实商路寻路与旧路线修复（2026-12-12）

- 新商路通过既有 TradeRoute.nodeTileIndices 保存连续真实节点。陆路使用八方向 A*，读取 BarrierSystem 地形、坡度、海拔、通行和道路成本；对角移动要求两个正交侧格均可通行，启发式为乘最小地形成本 0.3 的 octile 距离。
- 水路保持水运优先，以四方向 BFS 连接起讫真实陆地中心，中间节点必须通过 RiverNavigability.IsBoatPassable；路径包含全部连续水体，按实际经过河道／海域确定 River 或 Sea。最近候选不可达时继续尝试后续候选。
- EnsureTradeRoutes 日步修复旧二节点、端点错误、断裂和失效路线，复用原路线身份。在途商队按路径进度比例映射 currentNodeIndex，caravanId、cargo、toSettlementId 与 moveProgress 不重置；找不到路径时写空节点和零效率，Caravan.MoveTick 禁止误到达，后续日步可重试。
- TradeCenterDTO 继续持久化同一路径，SaveVersion 19 不变，不新增第二路线表、商队队列或库存。verifier v19 实跑 `106+16`，继承 v18 的 `72+12`并新增 `34+4`；17 个历史工程与 A2（1548 GUID）全部复跑通过，v19 三轮失败和十个历史验证桩数学依赖失败均留痕。
- 新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动。本项只关闭真实商路节点与旧路线修复，不关闭农业运输可达性、其余革新、长周期平衡或货币欠账；真实 Unity、自然局长跑、WebGL、浏览器和发布验收边界不变。


## 16. D192 农业真实路径成本与运输可达性（2026-12-13）

- TradeRoutePathfinding.TryCalculatePathCost 对真实连续路径逐段累计成本：陆路复用八方向、对角成本、斜角约束和 BarrierSystem 地形／道路成本，水路按连续水体和上下船实际步数；非法、断裂或不可通行路径不形成运输倍率。
- AgricultureTransportAccessibility 以区域中心成本 0、倍率 1 为基准，一次本地短途成本 1 已含在原单产中；额外成本按 `1/(1+max(0,cost-1)/12)` 衰减，结果限制在 0–1，不额外创造生产要素或食物。尺度 12 保留 TODO_M05，待自然局长跑校准。
- EconomyManager 的全量、滚动及失效后农业缓存同时刷新单产与运输倍率。不可达地块不进入 TradeCenter.inventory[0]，也不计入区域共享农具需求或磨损；路径恢复并失效缓存后可重新交付。营地本地生产不支付区域运输倍率，既有库存与生产主链不复制。
- 年度气候、世界地图全量／实际增量重算及 SaveSystem 完成旧档恢复后均重算真实 passability 并失效农业缓存；不在读档回填前提前计算。SaveVersion 19 不变。
- verifier v20 实跑 `147+23`，继承 v19 的 `106+16`并新增 `41+7`；18 个历史工程与 A2（1549 GUID）全部复跑通过。首轮 12 项和第二轮 3 项历史验证桩编译失败及修正均留痕，原行为断言未放宽。新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动；其余革新、长周期平衡、货币与真实 Unity／WebGL／浏览器／发布验收边界不变。


## 17. D193 三圃制土地管理增量（2026-12-13）

- 三圃制 103 保持农业领域、轮作 102 直接前置和 three_field_system 能力。AgricultureProductionFactors 只在轮作与三圃均完成时增加一次 0.15 增量，孤立三圃不生效，休耕与轮作前置不重复结算；系数保留 TODO_M05，待自然局长跑校准。
- InnovationMultiplier 以可选参数接入三圃，原四参数调用及轮作／犁耕／重犁结果不变。EconomyManager 按当前地块 ownerRealmId 读取真实完成状态，其他政权与无政权地块保持中性，不新增第二革新状态或产量公式。
- 三圃只放大既有劳动—土地—资产—工具产量，零天数、真实不毛和不可达地块仍不交付；区域共享农具、真实运输和 TradeCenter.inventory[0] 不变，SaveVersion 19 不变。
- verifier v21 实跑 `164+26`，继承 v20 的 `147+23`并新增 `17+3`；19 个历史工程与 A2（1549 GUID）全部复跑通过。首轮验证桩忽略 realmId 导致政权隔离失败，改为按政权保存完成标记后通过，失败与成功均留痕。
- 新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动。本项不关闭马轭畜力、灌溉／梯田水土条件、化肥实物投入、其他农业条目、长周期平衡或货币欠账；真实 Unity／WebGL／浏览器／发布验收边界不变。


---

## 18. D194 实货役畜、马轭与传令马匹守恒（2026-12-13）

- 役畜只读取 TradeCenter.inventory 的马 20、牛 21、驴 24、骡 25、牦牛 26，非法数量不形成覆盖；同一区域按实际可交付农业劳动共享，不新增畜力点数或第二库存。农业使用不直接消耗耐用役畜，后续支出须从同一库存实际扣减。
- 马轭 105 只在重犁 104 与马轭均完成时，按农具与役畜覆盖的较低者增加一次 0.25 增量，系数保留 TODO_M05；孤立马轭、无工具、无役畜、其他政权和无政权均不生效。既有轮作／三圃／犁耕／重犁结果、真实运输和 TradeCenter.inventory[0] 口径不变。
- 骑马传令支付从真实国库或区域库扣除马 20。国库先核验全部钱粮马再支出，区域库同样避免部分扣款；UnitFunding 记录实际马匹货物和数量，Equip 不再按请求数量凭空生成。
- 骑马支付失败后以 `ForCourier(..., mounted: false)` 重新完整结算，步行只计一人口粮；步行支付也失败才令订单失败。既有货币单源和 SaveVersion 19 不变。
- verifier v22 实跑 `231+35`，继承 v21 的 `164+26`并新增 `67+9`；20 个历史工程与 A2（1549 GUID）全部复跑通过。首轮语法、孤立马轭夹具预期及 v21／v20 两项旧签名接线失败与修正均留痕。
- 新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动。本项不关闭牲畜繁育、其他运输装备、其余农业革新、长周期平衡或货币欠账；真实 Unity／WebGL／浏览器／发布验收边界不变，本切片未提交、未推送。



## 19. D195 灌溉渠系真实水土与完工建筑约束（2026-12-13）

- AgricultureProductionFactors.CanSupportIrrigation 统一读取真实 TileData：存在且为陆地，坡度为有限的 0–15 度，并具有河流、年降水至少 250 mm 或土壤墒情至少 35% 之一。海岸不直接算淡水，非法坡度与非陆地拒绝；参数保留 TODO_M05，待自然局长跑校准。
- BuildingSystem 既有 CanBuildBuilding 对灌溉渠 101 使用同一判定，直接和计划建造不另开入口。EconomyManager 只把当前政权已解锁革新 107、水土适宜的完工渠计入 D188 资产倍率；未完工建筑和无水旧渠均不提供 0.30 加成。
- 灌溉不直接提高 NPP，不增加第二份革新倍率、库存或生产队列，实际产出继续经过农业缓存、工具／役畜、真实运输与 TradeCenter.inventory[0]。农业建筑完工和拆除均使既有缓存失效，SaveVersion 19 不变。
- verifier v23 实跑 `262+41`，继承 v22 的 `231+35`并新增 `31+6`；21 个历史工程与 A2（1549 GUID）全部复跑通过。首轮验证桩缺字段、河流零 NPP 夹具、16 项历史编译／参数失败、第二轮五项无条件灌溉旧夹具失败及兼容修正均留痕，未放宽产品断言。
- 新增 Unity 测试源码尚未由 Test Runner 执行，独立 reviewer 未启动。本项不包含地下水抽取、渠系网络输水、水量消耗、盐碱化或维护劳力，不关闭梯田、化肥、其他农业条目、长周期平衡或货币欠账；真实 Unity／WebGL／浏览器／发布验收边界不变，本切片未提交、未推送。


## 20. D196 梯田真实坡地、水源与完工农田约束（2026-12-16）

- AgricultureProductionFactors.CanSupportTerracing 统一读取真实 TileData：存在且为陆地，坡度有限并处于 2–25 度，同时具备河流、年降水至少 250 mm 或土壤墒情至少 35% 之一。平地、过陡、非法坡度、非陆地、不存在地块和仅凭海岸身份均拒绝；水源与 D195 渠系共用，参数保留 TODO_M05。
- 梯田 2213 不新增建筑类型，只改造既有完工农田 100 的资产计数。当前 ownerRealmId 完成革新且地形、水源成立时，每座农田在原 0.40 增量上只增加一次 0.20；未完工农田、无革新服务、无政权、其他政权和无水旧档均不获得梯田增量。
- AgricultureYield.AssetMultiplier 以可选第五参数接收梯田计数，旧四参数结果不变，总倍率仍封顶 2.5。梯田不直接改写 NPP，实际产出继续经过农业缓存、工具／役畜、真实运输与 TradeCenter.inventory[0]；缓存失效后只移除失效的梯田增量，SaveVersion 19 不变。
- verifier v24 实跑 `295+46`，继承 v23 的 `262+41`并新增 `33+5`；Debug／Release、22 个历史工程与 A2（1549 GUID）全部复跑通过。首轮 v17、v13、v12、v11、v9、v6、v7 七项轻量农业桩缺可选第五参数的编译失败及修正均留痕，未放宽产品条件或历史断言。
- 新增 Unity 测试源码尚未由真实 Test Runner 执行，独立 reviewer 未启动。本项不包含梯田建材、施工劳力、维护、坍塌、水量消耗或盐碱化，不关闭化肥、其他农业条目、牲畜全生命周期、长周期平衡或货币欠账；真实 Unity／WebGL／浏览器／发布验收边界不变，本切片未提交、未推送。


## 21. D197 化学肥料实货生产、区域共享与实际交付消耗（2026-12-16）

- 化肥 144 与磷矿 145 进入随包及 GameWorld 回退货物目录；磷矿为要求革新 2006 的不可再生 Mineral，发现／开发后由既有 TileResource.EffectiveOutput 进入区域库存，枯竭后停止。革新 2006 保留轮作 102 前置，并新增 Recipe／144／process_chemical_fertilizer 的具体 unlockRefs。
- 配方消耗磷矿 1.0 与石灰 0.25，要求革新 2006 和既有窑炉 203，process=Masonry、craftDays=1，产出化肥 1.0。真实 RecipeCatalog 从 JSON 加载，SettlementProduction 执行门禁、原料、容量、扣料与产出；两处值类型 RecipeIngredient 的无效 null 判断已修复。
- 区域按当前政权完成 2006 且可交付的农业劳动共享化肥，每农民每日满剂量 0.0005，满覆盖增加 0.50；无库存、无革新、无政权和其他政权不生效。每地块消耗按 accepted／attemptedCropYield 缩放，零天数、不可达、真实不毛和满仓零接收不扣肥，合计不超过初始库存。
- verifier v25 实跑 `352+58`，继承 v24 的 `295+46`并新增 `57+12`；Debug／Release、23 个历史工程与 A2（1549 GUID）全部通过。首次值类型编译失败、第二轮等价接线文本失败及修正均留痕，未放宽产品条件或历史断言。SaveVersion 19 不变。
- 新增 Unity 测试源码尚未由真实 Test Runner 执行，独立 reviewer 未启动。本项不包含具体氮磷钾、硫酸／合成氨、有机肥、土壤养分池、施肥 AI、环境污染或盐碱化，不关闭其他农业条目、牲畜全生命周期、长周期平衡或货币欠账；真实 Unity／WebGL／浏览器／发布验收边界不变，本切片未提交、未推送。


## 22. D198 水力磨粉稳定配方、真实河流与库存守恒（2026-12-16）

- SettlementProduction 新增稳定 recipeId 的带门禁合成与区域物流入口，选中的 GoodsRecipe 对象直接贯穿整个事务，修复同产物多配方重复执行首条的问题；旧 outputGoodsId 重载及旧三参无门禁调用保持原行为。配方有稳定 key 时按 Recipe／key 查询革新引用，避免同货号替代配方互相锁死。
- GoodsRecipe 新增缺省 priority=0、requiresRiver=false。SettlementProductionRuntime 使用稳定插入排序，高优先级先执行，同优先级保持 RecipeCatalog 目录顺序；每条配方每日最多一次，实际 delivered 仍按对应产物 baseValue 形成交换证据。
- mill_wheat／mill_rice 保留无革新、无建筑、无河流的基础手工生产。新增 watermill_wheat／watermill_rice 各消耗谷物 1.0、产出对应加工品 2.0，priority=10，要求革新 106、完工磨坊 103 和真实河流；革新 106 保持轮轴 807 前置并添加两条精确 unlockRefs。每批产出系数是待长跑校准的游戏抽象，不进入 AgricultureYield 或 NPP。
- BuildingSystem 建造与生产运行共同要求存在、陆地且 isRiver=true 的真实地块；海岸、降水和墒情不冒充水磨河流。缺当前政权革新、未完工磨坊或无河流均不新增水磨投入／产出，旧档河流消失只停止水磨，不删除建筑或手工生产。无内容目录回退磨坊保留革新 106，SaveVersion 19 不变。
- verifier v26 实跑 `415+67`，继承 v25 的 `352+58`并新增 `63+9`；Debug／Release、24 个历史工程与 A2（1549 GUID）全部通过。验证桩命名空间、专项 out 变量赋值、v14 旧核心调用文本失败及修正均留痕，未放宽产品条件或历史库存断言。
- 新增 Unity 测试源码尚未由真实 Test Runner 执行，独立 reviewer 未启动。本项不包含水轮流量、落差、季节径流、磨坊维护、劳力分配、传动零件或实测出粉率，不关闭其他作物／畜牧消费者、牲畜全生命周期、长周期平衡或货币欠账；真实 Unity／WebGL／浏览器／发布验收边界不变，本切片未提交、未推送。



## 23. D199 牛羊牧场真实饲料、生命周期、屠宰与装运（2026-12-18）

- 新增真实农业建筑牧场 107，随包与回退定义统一为 tier 1、成本 120、原木 20、工期 15 天和革新 2215；2215 保留牲畜驯养 919 前置并以 Building／107 引用解锁。既有 BuildingSystem 建造、完工和持久化路径直接承载，非陆地拒绝，不新增平行设施或畜群库存。
- 首切片仅牛羊进入繁育：当前地块政权须完成 2215 及对应 971／970，未完工、其他政权、无政权和非陆地不提供容量。每座合格牧场每种支持牲畜提供 100 头管理容量；超容量旧库存保留但不参与本次管理死亡或繁育。
- 人口消费之后，牧场从同一 TradeCenter.inventory 消费剩余小麦。牛羊按实际管理量与 days 共享饲料覆盖，缺料不繁育并增加死亡；至少两头才繁育，新生同时受牧场余量和区域实际入库容量约束。零／非法天数与无合格牧场不消耗饲料或形成新生。
- 屠宰核对真实 GoodsDef 标记，实际扣牛羊并向同区入库肉类；每头产肉 1.0 是 TODO_M05 游戏抽象，容量失败原子恢复。公共经济入口要求调用政权与合格牧场当前政权一致。TransportUnit 可将 PackAnimalGoods 已映射的区域实货直接装为 animals，旧单位 cargo 转换入口不变。
- verifier v27 实跑 `508+79`，继承 v26 的 `415+67`并新增 `93+12`；Debug／Release、32 个历史工程与 A2（1551 GUID）全部通过。首轮桩默认授权、18 项接口编译失败、2 项环境漏参及三项旧内容／接线文本修正均留痕，未放宽产品条件或历史断言。SaveVersion 19 不变。
- 新增 Unity 测试源码尚未由真实 Test Runner 执行，独立 reviewer 未启动。本项不包含年龄／性别、妊娠、奶毛、生皮、草地 NPP 啃食、疫病、冬季干草、屠宰场、其他物种繁育、单位卸载、运输 AI 或自动屠宰；所有新增系数待自然局长跑校准，真实 Unity／WebGL／浏览器／发布验收边界不变，本切片未提交、未推送。

## 24. D200 驮畜双向装卸、容量与原子守恒（2026-12-18）

- PackAnimalGoods 新增与正向表互逆的稳定货号映射，覆盖马 20、牛 21、骆驼 23、驴 24、骡 25、牦牛 26、驯鹿 27、羊驼 28；Exotic、非法枚举和羊 22等未映射值一律拒绝，既有单位 cargo 转换入口不变。
- TransportUnit 新增按物种与数量卸载到 TradeCenter 的入口。单位实际持有量、目标库存和容量先校验，成功后同区对应实货净增 count、单位同种动物净减 count；不写单位 cargo，不改变其他物种或其相对顺序，部分卸载与再装载保持总量守恒。
- 旧总容量和设施分类容量都使用既有 GetCapacityLeftForGoods／AddGoodsReturningAccepted。容量不足、非法容量、非法目标库存或无效列表不改变任一侧；若实际接收不是整批，恢复货物原值和键存在状态，单位动物只在整批入库成功后移除。区域装载补 animals 空列表保护。
- 马匹国库／区域库支付和 Equip 继续按实际支付数量运行，未添加未闭环的通用驮畜支付字段；TransportUnitSaveData 仍以整数数组保存 animals，SaveVersion 19 不变。
- verifier v28 实跑 `609+84`，继承 v27 的 `508+79`并新增 `101+5`；Debug／Release、当前实际 33 个历史工程与 A2（1551 GUID）全部通过。首轮 300 秒超时、两项具体文件路径参数错误、五项补跑、33 项全过但旧计数门禁失败及修正均留痕。旧 v27 最终日志的项目段数与汇总计数不一致，本轮保留旧记录并按实际 33 项验收。
- 新增 Unity 测试源码尚未由真实 Test Runner 执行，独立 reviewer 未启动。本项不包含通用驮畜支付、多物种补给清单、车辆／船只实货支付、装卸 UI、运输 AI 或其他畜牧生命周期；真实 Unity／WebGL／浏览器／发布验收边界不变，本切片未提交、未推送。

## 25. D201 单物种通用驮畜支付、来源回退与装备守恒（2026-12-19）

- UnitProvisioningCost 新增 packAnimalGoodsId／packAnimals，UnitFunding 新增对应实际支付字段；一次请求只接受旧 horses 或一个通用物种批次。PackAnimalGoods 已映射的八种驮畜可支付，羊、Exotic、非法货号、负数及双正批次拒绝，ForCourier 保持旧马行为，零动物请求不产生支付事实。
- 国库先同时核验 realm.treasury、真实粮食和真实驮畜，再从同一 TreasuryVault 支出；缺驮畜不部分扣钱粮。区域库先全量核验再扣 TradeCenter.inventory，NaN／Infinity 动物库存不授权付款。National、City、Province、Personal／Household 的既有来源选择与双向回退保持，实际付款方写回 funding.source。
- 国库成功、区域直付与个人／家族回退区域三个成功分支都记录 packAnimalsPaid。通用请求只写通用字段，旧请求只写旧马字段；通用马 20 不形成两份支付事实。Equip 只按 funding 的实际货号和数量经 PackAnimalGoods 装备，不按 cost 请求量生成，也不接受非法实际货号。
- 新字段沿用既有 TransportUnitSaveData 引用，不新增平行 DTO、单位 cargo 牲畜副本或大厅式补给体系；旧 JSON 缺省为 0／InvalidGoodsId，SaveVersion 19 不变。独立 .NET 字段序列化检查不冒充 Unity JsonUtility 整世界存档往返。
- verifier v31 实跑 `679+91`，继承 v28 的 `609+84`并新增 `70+7`；Debug／Release、当前实际 33 个历史工程与 A2（1551 GUID）全部通过。首次根目录环境变量漏参、首轮 14 个旧验证工程缺真实 PackAnimalGoods／PackAnimalKind 引用及修正均留痕，未放宽产品门禁或历史断言。
- 六项新增 Unity 测试源码尚未由真实 Test Runner 执行，独立 reviewer 未启动。本项不包含多物种补给清单、车辆／船只实货支付、采购 AI、装卸 UI 或自动补给决策；真实 Unity／WebGL／浏览器／发布验收边界不变，本切片未提交、未推送。
