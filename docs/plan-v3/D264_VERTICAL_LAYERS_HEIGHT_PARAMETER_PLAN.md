# D264 垂直层世界、地表高度层修正与生成/地质/气候参数基线（规划，2027-01-02）

> 用户要求：参考 [civ-atlas](https://github.com/guaner-334/civ-atlas) 与 [atlas-forge](https://github.com/UnknownGlyph/atlas-forge) 两个项目，但**参数要取当前国际上最好的**；计划加入**地下层与天空层（各最多 3 层）**，并先处理原有**地表地形高度层**问题；地形/群系/地形生成/板块迁移/地形变化参数都要尽可能好且保证优化；气候季节提上日程；“总之先计划规划然后再说”，同时继续此前未完成项。本文是**规划文档**，不写生产代码；季节气候的可验证第一步已由 D265 落地（见 `D265_SEASONAL_CLIMATE_SYSTEM.md`）。
>
> **2027-01-02 用户补充拍板**：地下层主要围绕**通道与大型空洞**；天空层主要服务**浮空岛**，也可服务**天上飞行物**但列为**高级选项**；垂直高度分布要**与整个世界的参数相关联**；地质/地形是否随局内改变由我们从“最好且服务优化”判断（已定为默认低频 `Epoch` + 开局设置）；可做**开局设置**；另新增**控制台**需求（已独立立项 D266，控制台核心已落地，见 `D266_CONSOLE_SYSTEM.md`）。
>
> 本文遵守大宪章 §0.5–0.7：先盘点自身五类属性与现有代码，再按模块决定查什么；批判性借鉴，不照搬，不窄化定位。

## 1. 结论摘要

1. **定位不窄化**：《Myriad Creation》是大战略策略 + 世界模拟 + 上帝模拟 + 模拟经营 + RPG 的复合体。地形/气候/地质首先是世界模拟与上帝模拟的底层，同时服务大战略通行与战役、模拟经营产出与交通、RPG 探索/遭遇/角色处境；因此垂直层不是“给地图加立体贴图”，而是**统一空间数据契约 + 按玩法可选启用**。
2. **先修高度口径，再加层**：当前 `elevation01` 在不同阶段语义不一致——`PlanetTerrainGenerator.QuantileNormalize` 把陆地分位阈值定在 `0.5`（生成期 Phase B 用 `LandElevationAboveSea` 折成 0=海岸、1=最高点给温度），但 `SeaLandGenerator.RecalculateSingleTile` 后续又把 `elevation01` 改成**相对阈值的有符号值**（陆地 0..约 0.5，海洋 −1..0），而 `PlanetClimateSimulator.BuildTerrainArrays` 直接把 `Clamp01(elevation01)` 传给温度公式（`AnnualClimateModel` 按 ×45℃ 惩罚），`WorldConfig.lapseRate=6.5℃/km` 并未被该公式使用；`RaiseSelectionCommand` 又允许 −1..1。D264 规划把**物理高程（米）+ 明确基准面**设为唯一真值，`elevation01` 降级为渲染/存档归一化坐标并给出迁移方案。
3. **垂直层上限 3+3，稀疏可选**：`undergroundLayerCount ∈ [0,3]`、`skyLayerCount ∈ [0,3]`，旧存档/旧剧本默认均为 0（纯地表，不改变现有行为）。地下语义是**通道网络 + 大型空洞**；天空语义以**浮空岛**为主，**天上飞行物/航线为高级选项（默认关闭）**。层数据用**稀疏分块**存储（只保存有内容/被改动的层格），不复用完整 `TileData` 数组；默认预算与性能红线见 §7。
4. **参数“国际先进”按模块给证据基线**：不存在脱离玩法的唯一“最好参数”。D264 为生成/侵蚀/板块/气候/海平面/垂直分层逐个给出**可解释的初版基线 + 来源 + 校准指标**；所有值均为初版平衡值，须在后续阶段用属性测试与性能基准回归后才能宣称为“定版”。
5. **参考与许可**：civ-atlas 为 **AGPL-3.0**（2026-12-07 提交 `cc91447`），只借鉴公开思想、参数区间与基准数据，**不复制其代码/文本/资源**；atlas-forge 为 **MIT**（2026-12-12 提交 `ab7ee75`），可在许可证合规前提下参考算法与参数。两者都**没有**地下层/天空层实现，垂直层由 Myriad 自行设计并借鉴分层大气/多层高度场研究（Vimont et al. 2020 等）。
6. **气候季节已启动**：D265 已落地 12 个月温度/降水画像、生长季、UNEP 干旱指数、31 类 Köppen；本规划把“月度能量平衡 + 水汽收支 + 季节风带 + 气候长期变化”列为后续阶段，不把 D265 的简化模型说成完整 GCM。
7. **垂直高度分布由世界参数推导**：地下层底界由世界最大陆地高程、海洋深度与地温梯度等参数推导（默认 `maxLandElevationMeters=2000` → 地壳尺度深度 10000m，U1/U2/U3 = 0–2% / 2–20% / 20–100%）；天空层由大气标高推导（`atmosphereScaleHeightMeters` 默认 8000m → 顶界约 48km，S1/S2/S3 按 6.25% / 25% / 100% 切分）。所有派生值可随开局参数变化并可被剧本覆盖，见 §4.5。
8. **地质演化默认不改写实时海陆**：默认 `Epoch` 模式只在百年/千年地质 tick 做低频演化（最省性能、最稳定）；开局可切 `Static` 或实验性 `Dynamic`，不把实时板块漂移放进每 tick 热路径。开局设置清单见 §5.5。
9. **控制台单独立项**：控制台不是“脚本执行器”，而是带权限、补全、历史、可验证命令注册表的开发/玩家控制台；核心框架已由 D266 落地，世界/层编辑命令与 UI 接入在其后续阶段，详见 `D266_CONSOLE_SYSTEM.md`。

## 2. 自身盘点：已有模块、口径冲突与缺口

### 2.1 五类属性对应现有模块（简表）

| 项目属性 | 现有相关模块/数据 | 本轮缺口（垂直层/高度/气候视角） |
|---|---|---|
| 大战略策略 | `TerrainCategoryRules`（9 类）、`ArmyModifiers`（27 条）、`BarrierSystem`、`TransportUnit`、`CryosphereRules`、`GeologicalDynamics` | 通行/战斗只认地表；地下通道、浮空/空域路线、垂直关隘缺失 |
| 世界模拟 | `PlanetTerrainGenerator`、`SphericalVoronoi`、`HydraulicErosion`、`PlanetClimateSimulator`、`AtmosphericCirculation`、`EcologyModel`、`Hydrology`、`GeologicalChangeRules` | 高度口径不统一；板块仅静态分区，无欧拉极运动；侵蚀是粒子式；无月度气候画像（D265 补第一步） |
| 上帝模拟 | `RaiseSelectionCommand`、`FeatureManager`、`MapGenerationConfig`、`WorldTemplate`、种子/参数面板 | 抬升/下沉以 `elevation01` 钳 −1..1；垂直层编辑无契约；层间联动未定义 |
| 模拟经营 | `PopulationBlock`、建筑/资源/农业/商队/仓储等系统、`TileResource` | 层间资源（地下水、矿脉、洞穴生物、高空/浮空产出）没有稀疏挂载点 |
| RPG | 属性/专长/技能树、`EventSystem`/`Situation`、TRPG 拼点、关系/知识层 | 地下/天空探索缺少空间层身份、遭遇/视野/光照/温度压力上下文 |

### 2.2 现有世界生成流水线（读源码盘点）

- 入口尺寸：1024×512 ≈ 52.4 万格、2048×1024 ≈ 209.7 万格、4096×2048 ≈ 838.9 万格（网格像素）；`TileData` 是 AoS 结构体且 `SaveData.tiles = TileData[]` 整数组序列化，新增字段会线性增加所有图幅内存/存档体积。
- `PlanetTerrainGenerator`：球面坐标 → 域扭曲 FBM + Ridged FBM → `QuantileNormalize`（海平面分位阈值 0.5，目标陆地比例 `TargetLandFraction≈0.3`）→ `SphericalVoronoi` 12 板块分区与板块边界 → 边界抬升 `PlateBoundaryMountainBoost=0.25` → 写入 `plateId/plateBoundary` → 坡度/基础气候（Phase A/B，温度用 `LandElevationAboveSea` 0..1）→ `HydraulicErosion` 粒子侵蚀 → 气候/水文/生态/ Holdridge 群系；之后 `SeaLandGenerator` 破碎化会把 `elevation01` 改成相对海面的有符号坐标。
- 气候：`AnnualClimateModel.ComputeBaseTemperature` 以 `Clamp01(elevationForTemperature)*45℃` 作高程降温；`WorldConfig.lapseRate=6.5` 未接入该式。`PlanetClimateSimulator` 年度重算写 `annualTemp/annualPrecipMm/climateZone/biome/fertility/npp`，换季此前只更新湿度与 D263 冰雪；D265 追加当季降水/干旱度与年度季节画像。
- 地质：`GeologicalChangeRules` 以 100 年步进做板块边界抬升 0.0015、坡度×降水侵蚀 ≤0.0007、低地沉积 0.0004（归一化高程/百年）；尚未使用板块运动向量、岩性/岩体强度、海平面基准、真实侵蚀定律、或任何地下/空中层。
- 群系：`Biomes.json` 92 条（`BiomeType`），D263 映射到 9 个 `TerrainCategory`；D265 新增 Köppen 31 类与 UNEP 5 级干旱指数作为并行气候标签，不改写既有 Holdridge `biome`。

### 2.3 必须先修的口径问题（D264 的核心动机之一）

1. **`elevation01` 双口径**：生成早期是“分位归一化 0..1，0.5=海平面”，破碎化之后是“相对阈值的有符号值，0=海平面，陆地约 0..0.5，海洋 −1..0”；`PlanetClimateSimulator` 换季/年度重算用 `Clamp01(elevation01)` 直接当“相对海平面 0..1 陆地高程”，与生成期 `LandElevationAboveSea` 口径不同；高处被重复折半，海岸/高原因地图参数而变，跨地图不一致。
2. **降温模型不一致**：归一化 0..1 × 45℃（相当于 0..45℃ 任意量程）与 `WorldConfig.lapseRate=6.5℃/km`、大宪章约定的“高度图 0–2000 米灰度严格线性映射”三者不一致；无法解释“某格比另一格高多少米、低多少度”。
3. **可逆性缺失**：`RaiseSelectionCommand` 允许 `elevation01` 到 −1..1，但 `isLand/isCoast/oceanDepth01` 等派生字段与 `ClimateDirty` 依赖多个系统各自解释；没有单一 `SurfaceHeightModel` 把“归一化坐标 ↔ 物理米 ↔ 派生气候/坡度/水文”统一起来。
4. **垂直层无基座**：没有明确地表基准面、海水面、地下深度基准、天空高度基准，就无法把 3 层地下与 3 层天空挂到同一坐标体系上；D264 必须先定基准再谈层。

## 3. 参考路线与知识产权（按模块路由）

| 任务模块 | 参考来源 | 借鉴内容 | 明确不做什么 |
|---|---|---|---|
| 世界生成/侵蚀/网格 | civ-atlas（AGPL-3.0，概念/数据参考）、Braun & Willett (2013)、Harel et al. (2016) | 球面不规则网格与大规模地块、隐式 O(N) stream power、m/n 凹度参照、Priority-Flood 填洼、确定性舍入、生成性能预算 | 不复制 AGPL 代码/资源/文案；不把 3.6 万网格强加给现有栅格架构（列为可选宏观层/基准参照） |
| 气候/季节/大气 | atlas-forge（MIT）、North et al. (1983)、Vimont et al. (2020)、Köppen-Geiger 资料 | 月度能量平衡常量、海洋 50m 混合层热容、陆/湖热容比、水汽收支、水平分层大气模型（层分辨率可独立调节） | 不把 atlas-forge 语言/世界内容搬入；不把 D265 简化月循环冒充完整能量平衡 |
| 垂直分层/渲染 | Vimont et al. (2020) 分层天空、Vangers 多层高度场论文、NASA/UCAR 大气分层资料、Kola SG-3 深钻温压资料 | 水平 2D 层叠加 + 层间热湿/物质交换、层数/分辨率独立、稀疏存储、层深与温度压力物理范围 | 不搞无限层/体素化全 3D；首版严格上限 3 地下 + 3 天空 |
| 地质/板块/海平面 | 板块欧拉极与 cm/yr 速度、IPCC AR6 Ch9、D263 既有规则 | 欧拉极旋转、板块速度量级、海平面长期变化情景区间、地质年代步进 | 不声称已实现全球板块动力学；不把 AR6 2100/2300 数值直接当游戏必发生事件 |
| RPG 体验 | CK3 / D&D 5e / Baldur's Gate 3 机制讨论 | 垂直空间作为探索/遭遇/情境层；信息可读、可预告、非读档惩罚；与角色属性/专长/事件耦合 | 不照搬 CK3 事件刷屏或 BG3 red check 读档焦虑；不在底层地形规则里掷骰 |
| 大战略/经营 | EU5/EU4/Stellaris/Victoria 3/Civ7（补充）、D263 既有军务/封冻/地质接入 | 层间通行与补给、资源产出、季节与封冻、文明对地形改造的可见后果 | 不把“地下/天空”变成抽象数值加成；每层必须有可解释空间语义 |

**许可结论**：civ-atlas 仅作思想/参数证据引用并记录来源；atlas-forge MIT 若后续复用算法片段须保留版权与许可声明；研究笔记 §28 记录仓库提交号与关键常量。所有新增文档/参数表为 Myriad 原创表述。

## 4. 国际参数基线（初版，需后续校准）

> 说明：标“基线”为拟定默认值；“校准”为实施后的验收指标。所有常量均集中在规则/配置类中，可被剧本/Mod 覆盖，避免散落硬编码。

### 4.1 地形生成与侵蚀

| 参数 | Myriad 现状 | 参考/证据 | D264 拟定基线 | 校准指标 |
|---|---|---|---|---|
| 逻辑网格 | 规则栅格 52万/210万/839万 | civ-atlas 默认 36,000 球面不规则网格（可调），生成 <2s；atlas-forge 半度网格 | 保留栅格为渲染/权威格；可选宏观 Voronoi 层（建议 36k–200k）承载板块/气候宏观场 | 大图峰值内存、生成时间、板块边界与造山带连续性 |
| 板块数 | `PlateCount=12` | civ-atlas 默认 `plates=30`（默认陆地 0.33）；atlas-forge 大陆 3、陆地 0.32 | 默认 24（8–32 可调）；带大陆数约束（参考 `continentCap` 思想） | 陆地比例 0.29–0.33；大陆/岛弧数量与可导航性 |
| 噪声 | FBM 6 oct、freq 1.8、warp 0.7、ridge 4 oct、山高 0.35 | atlas-forge roughness 0.5、erosion 0.75；civ-atlas rugged/hardness 1.0 | 保留现有噪声族；默认 roughness 0.5、山高 0.35（初版）；新增硬度/破碎度参数映射 | 高度分布（hypsometry）接近大陆地壳、坡度谱可读 |
| 边界造山 | 边界抬升 +0.25（归一化）；百年抬升 0.0015 | 板块构造弧/碰撞带造山；D263 标量规则 | 生成期边界抬升保留 0.25；长期造山由板块汇聚速度×岩性控制（见 4.3） | 山脉位于汇聚边界；山系连续、非均匀撒点 |
| 河流侵蚀 | 粒子 `HydraulicErosion` | stream power `dh/dt=U−K·A^m·S`，常用 m/n≈0.5、n=1；Braun & Willett 2013 隐式 O(N)；Harel et al. 2016 全球 1457 个 10Be 样点提示 n 常>1、参考凹度 0.5；civ-atlas `dt=0.9,K=1,m=0.5,steps=STEPS/2`；atlas-forge `m=0.45,iterations=10,strength=0.75` | **基线**：m=0.5，n=1（可调 0.8–2.6 区间以反映 Harel 的离散度），隐式 Braun-Willett 求解 + Priority-Flood 填洼；初版步长/侵蚀系数在实施阶段以 36k/52万/210万三档基准校准（先取 civ-atlas 量级 dt=0.9、K=1 归一化） | 河网分形维数、流量—坡度关系凹度≈0.5–0.6、无原地高频噪声；主图侵蚀阶段不产生 GC |
| 确定性 | `System.Random` 种子驱动部分流程 | civ-atlas 24-bit 舍入确定性 | 所有生成/侵蚀/板块浮点累积采用固定舍入/排序确定性；并行结果与串行一致 | 同种子跨平台（x64/ARM）哈希一致 |

### 4.2 气候与海洋/大气参数

| 参数 | Myriad 现状 | 参考/证据 | D264 拟定基线 | 校准指标 |
|---|---|---|---|---|
| 太阳常数/轴倾角 | `stellarIrradiance=1361`，`AxialTilt=0.409 rad≈23.43°` | 地球 1361 W/m²、23.44°；atlas-forge Flux 1361、Tilt 23.44 | 保持 1361 W/m²、23.44°（23.44°→0.4091 rad） | 年均温—纬度曲线、季节振幅 |
| 反照率/温室 | albedo 0.3、greenhouseFactor 33 | 地球 ~0.30、~33℃ | 保持 0.30 / 33℃；云/雪反馈后续接入 | 全球均温 ~15℃（配置可调） |
| 气温直减率 | `WorldConfig.lapseRate=6.5` 未接入旧公式 | 标准大气 6.5℃/km | 统一使用 **6.5℃/km**；需要降水绝热项时另加湿绝热近似，不改写基础直减率 | 山地与平原同纬度温差随米制高程线性可解释 |
| 地表/海洋热容 | 无月度能量平衡 | North et al. 1983：季节尺度海洋混合层约 50m；atlas-forge `OCEAN_HEAT=4.2e6*50≈2.1e8 J/m²/K`、`LAND_HEAT=OCEAN_HEAT/60`、`LAKE_HEAT=OCEAN_HEAT*0.3`；`RESTORE=3.8 W/m²/K`；`MIXING=6`；`EVAPORATION=2.6 mm/day`；`RAIN_RATE=0.45`；`BELT_FOLLOWS=0.5`、`BELT_WIDTH=0.23`、`STORMS=0.45`、`STORMS_AT=1.73`、`RECYCLING=0.17`、`EDDY=3.4e5`、`THERMAL_WIND=1.05`、`HARMONICS=5`；civ-atlas 季节陆地/海洋温度振幅 0.22/0.08、风带位移 6°、地形雨 ORO=0.00018、再循环 RECYCLE=0.7（与 atlas-forge RECYCLING=0.17 口径不同，需按实现校准） | D265 用月循环+相位滞后（内陆 25 日/海岸 35 日/海洋 55 日）；后续月度能量平衡以 atlas-forge 常量为起点做小图校准，不盲目照搬 | 月均温相位滞后、年较差内陆>海岸>海洋、年降水再循环比例 |
| 干旱指数 PET | 无 | Holdridge PET=clamp(T,0,30)×50mm；UNEP AI=P/PET，阈值 0.05/0.20/0.50/0.65 | D265 采用上述口径；后续可切换 Penman-Monteith/Thornthwaite 作为 Mod 选项 | 全球干湿区面积占比与 Holdridge 群系不矛盾 |
| Köppen 分类 | 无 | Beck et al. 2018 更新（C/D 以最冷月 0℃ 分界，31 类）；Kottek et al. 2006 旧版（−3℃ 界） | D265 采用 Beck 2018 规则（31 类）；旧档不强行改写既有 Holdridge `biome` | 31 类测试覆盖、极地/热/寒/干旱边界 |
| 海平面变化 | 仅静态 `seaLevel` | IPCC AR6 Ch9：2100 GMSL 0.38–0.77m（SSP1-1.9 至 SSP5-8.5），2300 SSP5-8.5 1.7–6.8m（无 MICI）、MICI 低置信上限 16m；4℃/5℃ 峰值 2000 年承诺 12–16m/19–22m | 长期阶段设置慢变量 `seaLevelOffsetMeters`，以百年 mm–cm 级（对应 AR6 2100 情景比例）开始；另设剧本级极端情景 | 海岸线/河湖封冻/EU5 式冰面通行随海平面迁移，所有地块阈值变更进 dirty + 存档 |
| 大气垂直分层 | 无 | NASA/UCAR：对流层约 8–14.5/8–16km（赤道高、极地低），平流层至约 50km，中间层至约 85km | 天空 3 层采用 0–3km（边界层/云下）、3–12km（对流层上）、12–50km（平流层）；以游戏高度图上限 2000m 为地表基准另算 | 层间气压/温度连续，无越界 |

### 4.3 板块迁移与长期地质

| 参数 | 现状/参考 | D264 基线 |
|---|---|---|
| 板块运动表示 | D263 只有 `plateId/plateBoundary`；civ-atlas 用绕欧拉轴运动 | 每板块 `EulerPole (lat,lon)` + 角速度 `ω`；以厘米/年与仿真年尺度换算；初版参考地球板块 2–10 cm/yr（边界可到更高），在 100 年步进中换算为米并折算为归一化高程变化 |
| 板块边界类型 | 仅 `plateBoundary bool` | 扩展为 `convergent/divergent/transform/passive`（按相对速度在边界法向/切向分解）；汇聚造山、离散洋脊/裂谷、转换断层错位；与 `BiomeType`/`TerrainCategory` 联动 |
| 侵蚀/抬升耦合 | D263 百年标量 `uplift=0.0015`、侵蚀≤0.0007、沉积 0.0004 | 用 stream power 显式与板块抬升项 `U(t,x)` 耦合；百年步长与年度气候降水耦合（先离线/低频）；保留标量规则为性能降级模式 |
| 海平面/冰川长期 | 无 | 长期阶段接入 `seaLevelOffsetMeters` 与冰盖/冰川体积（先设简单阈值情景，不伪造完整冰盖动力学） |
| 岩石/岩性 | 无 | 至少 3–5 类岩性（软沉积/硬沉积/火山/变质/侵入）影响侵蚀系数 K 与造山高度；与地下水/矿层稀疏层联动 |

### 4.4 生物群系与垂直层参数

| 参数 | 现状/证据 | D264 基线 |
|---|---|---|
| 地表群系 | 92 条 `Biomes.json`（Holdridge）+ D263 9 类 `TerrainCategory`；D265 Köppen/UNEP 并行标签 | 保持 92 群系与 9 类映射；Köppen/UNEP 只做气候层标签，不改写群系；后续可用 Köppen 约束 Holdridge 分类合理性（不做机械替换） |
| 地下 3 层语义 | 无；Kola SG-3 深 12,262m，10km 约 180℃，12km 约 205–212℃（热流非均匀；平均大陆地温梯度约 25℃/km 量级） | 地下不是整张“地下地图”，而是**通道网络（Tunnel）与大型空洞（Cavern）**：默认只在有通道/空洞的稀疏格与实体上分配；U1 浅层 0–2% `subsurfaceDepthMeters`（默认 0–200m：土/浅岩/地下水/浅洞）；U2 深层 2–20%（默认 200–2000m：洞窟/矿井/深层含水层）；U3 深地 20–100%（默认 2000–10000m：高地温/深矿/岩浆相关；按地温梯度 25℃/km、Kola 实钻约 18℃/km 给可配置模型） |
| 天空 3 层语义 | 无；NASA/UCAR 对流层/平流层/中间层高度；Vimont 2020 分层大气 | 天空层主要服务**浮空岛**（独立岛体：顶面地表高度层 + 底面/浮力属性 + 所在高度带），可位于 S1/S2/S3；**天上飞行物/航线为高级选项**（`skyFlyingObjectsEnabled` 默认 false，关闭时不对动态飞行物做逐 tick 模拟）。S1 0–6.25% `skyTopMeters`（默认 0–3km）；S2 6.25–25%（默认 3–12km）；S3 25–100%（默认 12–48km），边界由大气标高推导见 §4.5 |
| 层启用上限 | 无 | `undergroundLayerCount`/`skyLayerCount` 各 0..3；默认 0；旧档缺省 0；每层可单独禁用；开局预设可选“纯地表（默认）/洞窟与浮岛/完整垂直（3+3）” |
| 层间连接 | 无 | 显式 `LayerConnector`（竖井/洞口/矿道/浮空桥/风道/传送门仅剧本定义）；地下通道是图结构（`CavernNode` 节点 + `TunnelEdge` 边），浮空岛与地表之间只能通过飞行/航线/桥/传送等显式连接；没有连接器不可跨层移动；禁止隐式穿层 |

### 4.5 垂直高度分布如何关联整个世界参数（用户 2027-01-02 要求）

**原则**：垂直层不使用写死的“200m / 2000m / 10000m、3km / 12km / 50km”，而是由开局世界参数推导出一份 `VerticalScaleProfile`，所有层界、温度/压力环境、洞穴生成权重与浮空岛高度带都引用它；默认值等价于旧规划，但会随世界参数缩放。

| 输入参数（来源） | 默认 | 用途 |
|---|---|---|
| `maxLandElevationMeters`（开局/WorldSetupOptions，初版 2000） | 2000m | 地表高度与地下尺度基准；也约束高度图 0–2000m 线性映射 |
| `maxOceanDepthMeters`（开局/WorldSetupOptions，初版 4000） | 4000m | 海洋深度与地表编辑下限；不影响地下分带比例但进入地表高度模型 |
| `mountainStrength` / `landAmount` / `continentScale`（WorldConfig） | 0.6 / 0.29 / 1.0 | 影响洞穴/断裂密度、浮空岛数量与高度带分布权重，不直接改变层界比例 |
| `crustThicknessMeters`（由 `maxLandElevationMeters` 推导，允许剧本覆盖） | `clamp(5 × maxLandElevationMeters, 4000, 20000)` = 10000m | 地下总可玩深度 `subsurfaceDepthMeters` |
| `geothermalGradientCPerKm`（开局/WorldConfig 扩展，默认 25） | 25℃/km | 地下各层背景温度 `T_surface + gradient × depthKm` |
| `planetRadiusKm`、`gravityScale`、年均温（由 WorldConfig 辐照/反照率/温室推导） | 6371km / 1.0 / 由气候求 | 推导大气标高 `H = 8000 × (T_meanK / 288.15) / gravityScale`（简化等温大气；可被 `atmosphereScaleHeightMeters` 覆盖，默认 8000m） |
| `atmosphereScaleHeightMeters`（推导/可覆盖） | 8000m | 天空顶界 `skyTopMeters = clamp(6 × H, 12000, 60000)` = 48000m |

**分带公式（默认值 → 旧规划值）**：

- 地下一级 `U1`：`0 – 0.02 × subsurfaceDepthMeters`（2000m 世界：0–200m）
- 地下二级 `U2`：`0.02 – 0.20 × subsurfaceDepthMeters`（200–2000m）
- 地下三级 `U3`：`0.20 – 1.00 × subsurfaceDepthMeters`（2000–10000m）
- 天空一级 `S1`：`0 – 0.0625 × skyTopMeters`（48km 顶界：0–3km）
- 天空二级 `S2`：`0.0625 – 0.25 × skyTopMeters`（3–12km）
- 天空三级 `S3`：`0.25 – 1.00 × skyTopMeters`（12–48km）

**联动规则**：① 开局把 `maxLandElevationMeters` 调到 4000m 时，`subsurfaceDepthMeters` 自动变 20000m，U1/U2/U3 = 400m/4000m/20000m，气温直减率与地温仍用米制真值；② 世界平均温度更低时 `H` 变小，天空三层同步压缩，浮空岛默认高度带按 `S1/S2` 分布（S3 稀有，需剧本/高 `mountainStrength` 才出现）；③ 洞穴/通道生成由 `mountainStrength`、`landAmount` 与岩性/降水（喀斯特）加权，不在所有格铺满；④ 开局可切“自动推导”或“自定义专家参数”，自定义值必须校验 `0 < maxLandElevationMeters ≤ maxOceanDepthMeters` 等不变量；⑤ 该 `VerticalScaleProfile` 随世界保存，旧档缺省按默认 2000m 世界生成，不改变旧档既有高度。

## 5. 垂直层设计（规划，不写生产代码）

### 5.1 数据契约（建议）

- **层身份**：`VerticalLayerKind { Surface, Underground, Sky }` + 层序 `LayerIndex`（地表 0；地下 1–3；天空 1–3）。所有层最终映射到同一 `(layerKind, layerIndex, tileIndex)` 三元组，作为事件/军队/资源/存档的稳定引用键；UI 与脚本不得依赖数组偏移。
- **地下层语义（用户拍板：通道 + 大型空洞）**：地下由两类实体组成——**`CavernNode`（大型空洞实体）**记录中心地块、不规则占位 footprint/chunk 列表、底面高程、顶棚高度、环境（温度/湿度/气体/光照）、生成来源（喀斯特/构造裂隙/火山/热液）与玩法标签；**`TunnelEdge`（通道边）**记录起点/终点（CavernNode 或地表入口 `SurfaceEntrance`）、路径格集合、截面宽度、可通行性（步行/矿车/水路）、坡度/水深/塌方风险与是否人工开凿。层格 `LayerCellData.cellKind` 取 `Solid`（默认不分配）/`Tunnel`/`Cavern`/`FloatingIsland`；稀疏 chunk 仅覆盖通道与空洞 footprint，不生成整层实心格。图结构保证连通性可查询（BFS/Dijkstra），也便于大战略寻路、经营运输与 RPG 探索共用。
- **天空层语义（用户拍板：浮空岛为主，飞行物高级选项）**：`FloatingIsland` 实体记录岛体 ID、footprint/chunk、顶面地表高度层（`surfaceElevationMeters`，独立于下方海平面）、岛基高度带（所在 S1/S2/S3 与 `altitudeAboveSeaMeters`）、底面/浮力与质量属性（供上帝编辑与剧本规则使用）、生态/资源标签、与地表/其他岛的显式连接器（桥、航线、传送门）；浮空岛默认固定或仅缓慢漂移（由开局/剧本决定），不做每 tick 全岛物理积分。天空飞行物/航线为**高级选项**：`skyFlyingObjectsEnabled` 默认 false；启用后才创建 `SkyObject`（飞行单位/云团/航线节点）并按低频 tick 更新；关闭时天空层只保留静态浮空岛及环境查询，不分配动态对象。
- **不复制 `TileData`**：新增 `LayerCellData`（精简 struct/记录）只存层有意义的字段：`exists, cellKind, occupancy/hazard, material, terrainCategory, elevationOrDepthMeters, temperatureC, pressureKPa, light01, resourceSeed/hint, connectorFlags` 等。每层采用 **sparse chunk**（例如 16×16 或 32×32 地块为一块）或 `Dictionary<int, LayerCellData>` + 已激活块 bitset，只在实际生成/编辑/访问时分配。`CavernNode/TunnelEdge/FloatingIsland` 等实体以独立稀疏表存储，chunk 只存索引/占位掩码，避免大对象进热路径。
- **基准面**：
  - 地表：`surfaceElevationMeters`（真实物理米，海平面=0，海面下为负）；
  - 地下：`depthBelowSurfaceMeters`（相对本地表面，非相对海平面；跨层温度 = 地表气候温度 + 深度地温增量，具体公式后续校准）；地下 U1/U2/U3 的层底界由 `VerticalScaleProfile` 推导（默认 200m/2000m/10000m，见 §4.5）；
  - 天空：`altitudeAboveSeaMeters`（绝对海拔；天空 S1/S2/S3 由 `skyTopMeters` 推导，默认约为 0–3/3–12/12–48km；浮空陆地拥有独立的顶面 `surfaceElevationMeters`，与下层大气/天气按高度衔接）；
  - 压力/温度：等温/绝热近似与简化；天空层使用气压随高度指数衰减（标高 `H` 来自 §4.5；默认 8km 量级，5.5km 约减半）与温度直减率，地下使用地温梯度配置。**所有派生值可重算、可解释，不依赖随机**。
- **视口与选择**：`CurrentLayer` 作为上帝模拟选中层；点击命中当前层；跨层操作必须显式切换层或通过连接器；层间遮挡/半透明在渲染层处理，不改写数据层。
- **存档**：层数据以 `layerId -> sparse blocks` 存储；无内容层不写盘；旧档读入得到 0 层。存档迁移需保留现有 `elevation01` 兼容键（见 5.2）。
- **网络/Mod/脚本**：Mod 通过层定义 JSON（层类型、深度/高度范围、产出/危险/环境修正、连接器）扩展内容，不在 C# 里硬编码“地下城/天界”等具体设定；D264 只定契约与上限。

### 5.2 地表高度层修正方案（D264 规划重点）

目标：一个真值、两套显式投影、全部消费者同源。

1. **真值字段**：`TileData.surfaceElevationMeters`（float，米，海平面 0）。地图生成参数 `MaxLandElevationMeters=2000`、`MaxOceanDepthMeters`（初版建议 4000 或按图幅比例）与既有“高度图 0–2000m 灰度严格线性映射”对齐。
2. **投影字段**：
   - `elevation01`：保留为**渲染/旧存档归一化坐标**（陆地 0..1 对应 0..MaxLandElevationMeters；海洋 0..−1 对应 0..−MaxOceanDepthMeters），迁移时由米反算并保持原存档可读；不再承担气候计算输入语义。
   - `heightAboveSea01`：`Clamp01(surfaceElevationMeters / MaxLandElevationMeters)`，仅用于需要 0..1 的旧算法/渲染过渡。
3. **统一 `SurfaceHeightModel`**（拟新增纯核心类）：提供 `MetersFromElevation01 / Elevation01FromMeters / TemperatureElevation / SlopeFromMeters / IsLandFromMeters / ClampForEdit` 等纯函数；任何系统（地形生成、气候、水文、侵蚀、移动、建筑放置、上帝编辑、存档）都只能通过它换算，不再各自理解 `elevation01`。
4. **温度公式迁移**：`AnnualClimateModel` 从 `45℃ × 归一化高程` 改为 `lapseRate(6.5℃/km) × surfaceElevationMeters/1000`（可保留 `WorldConfig.lapseRate` 覆盖）；D265 暂未改该公式以保旧验证器兼容，后续阶段需更新 v8/v15 等旧验证器或标注其不参与新口径。
5. **生成流水线修正顺序**：`PlanetTerrainGenerator` 产出米制高度 → `SeaLandGenerator` 破碎化只改米制高度与派生水陆 → 统一写 `elevation01/heightAboveSea01` 投影 → 气候/群系/坡度按米制重算；`HydraulicErosion` 改 stream power（4.1）后也写米制；`RaiseSelectionCommand` 以米为输入并钳制在 `[-MaxOceanDepthMeters, MaxLandElevationMeters]`（或剧本允许的更高上限），同步标 dirty。
6. **验收指标**：同一世界生成/重算/存档/读档后，`surfaceElevationMeters` 误差 ≤1e-3m；气候温度只由米制高度与纬度决定；v92 季节规则不改写；新增高度模型验证器覆盖往返换算、负高程、边界钳制、旧档迁移。

### 5.3 垂直层与五类玩法的耦合方式（规划）

- **大战略策略**：地下通道/大型空洞可作奇袭通路、关隘、矿井运输线或躲藏所；天空层承载浮空岛聚落/要塞与（高级选项开启后的）空中航线；层间通行受显式连接器、补给与封冻/天气影响。军队/修正使用 `LayerContext`（层类型、深度/高度、温度、压力、光照、洞穴/浮岛身份）作为与地形正交的语境，沿用 D263“地形 vs 情境”原则，不把“地下/天空”塞进 `TerrainCategory`。
- **世界模拟**：地下含水层/地热/矿脉与构造/岩性耦合，空洞按喀斯特/构造/火山/热液成因生成并仅占稀疏格；浮空岛高度带与大气标高/气候参数联动，岛体可有独立微气候；飞行物/航线只在高级选项启用后参与低频更新。层间质量/热交换先低频（旬/月/百年）避免每 tick 全图三维模拟。
- **上帝模拟**：抬升/下沉/开洞/填埋只改真实层数据与脏块集合；层间编辑通过连接器，避免“地下凭空压到地表”的数值穿透。
- **模拟经营**：资源/建筑按层寻址；地下温度/含水/压力影响作物/仓储/采矿；天空层若启用则独立产出/风险规则（不做无源加成）。
- **RPG**：角色/队伍进入层时由 `LayerContext` 派生环境修正（光照/呼吸/温度/导航），事件与遭遇可用层身份/深度/高度条件；保留可预告信息，避免隐藏掷骰惩罚。

### 5.4 渲染与数据优化（必须满足）

- **只渲染可见层**：当前层 + 相邻可见层/覆盖层；未启用层零分配；层数据稀疏块按需生成/加载。
- **数据布局**：新增层用 sparse chunk，不进入 `TileData` 热路径；`TileData` 新增气候/派生字段的教训（D265 每格增加约 4 float + enum + bool，约 20–24 字节，4096×2048 图幅≈170–200MB）必须由后续 SoA/分块/打包缓解，D264 将其列为性能整改项而非继续堆字段。
- **增量更新**：沿用并扩展 `isTerrainDirty/isClimateDirty/isEconomyDirty` + 分块脏列表；季节/月度/百年步进只处理 dirty 或低频谱层；生成/侵蚀并行时保证确定性排序。
- **预算（初版目标，实施后实测）**：1024×512 世界生成 ≤3s、2048×1024 ≤12s（开发机，含侵蚀+气候+水文）；季度全图换季（52万格）≤50ms；年度全图重算≤150ms；无每格 GC 分配（D265 已用 12 元素复用缓冲）。不满足则先 Profile 再改参数。

### 5.5 开局设置（已拍板可做，接入现有 NewGame 链路）

现有链路：`MainMenuUI.GenerateWorldFromPanel()` → `NewGameRequestDto` → `NewGameRequestMapper.ToWorldSetup()` → `WorldSetupOptions` → `WorldFactory`/`PlanetTerrainGenerator`。垂直层与地质演化不另起入口，直接扩展这条链路，旧字段与旧档保持缺省兼容：

| 新开局字段（拟加在 `NewGameRequestDto` 与 `WorldSetupOptions`） | 类型/范围 | 默认 | 说明 |
|---|---|---|---|
| `verticalPreset` | `SurfaceOnly / CavesAndIslands / FullVertical / Custom` | `SurfaceOnly` | 预设一键填充下列字段；`SurfaceOnly` 为 0+0，保持旧行为与零额外分配 |
| `undergroundLayerCount` | int 0..3 | 0 | 地下层数；>0 才生成通道/空洞稀疏数据，语义见 §5.1 |
| `skyLayerCount` | int 0..3 | 0 | 天空层数；>0 才允许浮空岛/飞行物 |
| `floatingIslandsEnabled` | bool | false | 天空层的**主玩法**；`skyLayerCount=0` 时 Normalize 强制 false；预设 `CavesAndIslands`/`FullVertical` 默认 true |
| `skyFlyingObjectsEnabled` | bool | false | **高级选项**（飞行物/航线）；`skyLayerCount=0` 时强制 false；默认关闭，不影响纯浮空岛开销 |
| `geologyEvolutionMode` | `Static / Epoch / Dynamic` | `Epoch` | `Static` 冻结地形；`Epoch` 默认沿用/升级现有百年地质步进（最省、最稳）；`Dynamic` 为实验性小图选项，UI 给出性能警告 |
| `verticalScaleMode` | `Auto / Custom` | `Auto` | `Auto` 按 §4.5 从世界参数推导；`Custom` 才开放下列专家输入 |
| `maxLandElevationMeters` | float 500..6000 | 2000 | 地表高度上限；联动 `subsurfaceDepthMeters` 与温度直减率基准 |
| `maxOceanDepthMeters` | float 500..8000 | 4000 | 海深下限；编辑钳制与地表高度模型使用 |
| `atmosphereScaleHeightMeters` | float 4000..16000 | 8000（Auto 时由世界参数推导） | 天空顶界与分层边界来源 |
| `geothermalGradientCPerKm` | float 10..50 | 25 | 地下温度随深度增量 |

- **Normalize 不变量**：preset 展开后钳制计数；`skyLayerCount==0` ⇒ 关闭浮空岛与飞行物；`floatingIslandsEnabled==false` 不强制关闭飞行物（航线也可服务地表空中单位，但需 sky>0）；`maxOceanDepthMeters` 与 `maxLandElevationMeters` 必须正且有限；`Dynamic` 在大图（>1024×512）时降级为 `Epoch` 并在 UI 明示；所有字段缺失时取默认（0 层/`Epoch`/Auto 2000m），旧存档/旧请求零迁移。
- **UI**：`MainMenuUI` 新增“垂直世界（垂直层）”折叠区：预设下拉、地下/天空层数、浮空岛、飞行物（标注“高级，默认关闭”）、地质演化（标注性能影响）、高级尺度参数折叠区；`NewGameRequestMapper` 双向映射；`WorldSettingsPanel` 只显示当前世界只读摘要（层数/尺度/演化模式），不允许局内重算地形（避免中途开层造成大规模重建）。
- **性能取向**：`SurfaceOnly` 下所有垂直层数据结构零分配；`Epoch` 为默认以保证大图性能；`Dynamic` 仅小图可选；开局设置只影响新世界生成，不与 `PlayerPrefs` 应用偏好混放（遵守 `WorldRuleSettings` 同一原则）。

## 6. 气候季节路线（与 D265 的分工）

- **D265 已完成（第一步）**：12 个月温度循环（振幅按纬度/下垫面热容量，相位滞后内陆 25/海岸 35/海洋 55 日）、12 个月降水分配（热带季风/地中海冬雨/内陆对流/均匀）、≥5℃ 生长季天数、UNEP 干旱指数（5 级）、Beck 2018 Köppen（31 类）、当季降水/当季 AI 写入 `TileData`，年度与季节接线、旧档懒初始化、复用缓冲零每格分配。
- **后续阶段（D266+ 规划，不冒充已完成）**：
  1. 月度能量平衡（restore/热容/扩散/混合/蒸发/降水/风带季节位移，参考 North 1983 与 atlas-forge 常量，先小图校准）；
  2. 风带与季风按月/季位移、地形雨/雨影与大陆度（civ-atlas ORO/RECYCLE 作为对照）；
  3. 地表径流/土壤湿度/植被物候与农业（生长季、霜冻、季节性河湖封冻联动 D263）；
  4. 长期气候带迁移与海平面变化（与 4.3 地质时间步进）；
  5. 天空/地下层气候（高层大气/地温梯度）在垂直层落地后接入。
- 风险：现 `UpdateForSeason` 假设 4 季（`Repeat(season,4)/4`），而 `GameCalendar.seasons` 可为 1..12；D265 月画像与 `Calendar.daysPerYear` 对齐，但 `RunCirculation` 的季度相位仍需后续统一到季节数/月份，避免 12 季日历错位。

## 7. 分阶段路线与验收门槛

| 阶段 | 内容 | 验收 |
|---|---|---|
| P0（本轮已完成） | D264 规划文档 + 研究笔记 §28；D265 季节气候规则/字段/模拟器接线/v92 验证 | v92 通过、全量回归+A2；D264 文档与索引 |
| P1 高度真值 | `SurfaceHeightModel`、`surfaceElevationMeters`、米制生成/破碎/编辑/存档迁移、温度改 6.5℃/km、旧验证器更新 | 新增高度验证器：换算往返/边界/迁移/温度口径；生成图高程分布回归；旧档兼容 |
| P2 生成与侵蚀 | 隐式 stream power、Priority-Flood、确定性舍入、参数配置化、宏观格/球面网格评估 | 性能预算达标；河网/坡度/高度分布指标；同种子串并行一致 |
| P3 板块与长期地质 | 欧拉极、边界类型、岩性、抬升-侵蚀耦合、低频气候降水耦合、海平面慢变量 | 汇聚/离散/转换边界行为测试；百年/万年演化稳定不发散；脏块/Dirty 传播测试 |
| P4 垂直层数据与工具 | `VerticalScaleProfile`、层定义 JSON、稀疏层数据（`CavernNode/TunnelEdge/FloatingIsland`）、连接器、`LayerContext`、编辑/存档/读档、开局设置字段与 UI/Mapper、无头验算 | 层上限 3+3、默认 0 层零回归、稀疏内存预算、旧档迁移、层间路由/权限测试、开局参数联动与 Normalize 测试 |
| P5 层玩法接入 | 大战略通行/关隘、经营资源、RPG 环境/事件条件、上帝编辑；飞行物高级选项在启用后才实例化 | 各系统按层身份集成测试；无抽象数值驱动；可解释 UI 描述；开关关闭时零动态对象 |
| P6 气候深化 | 月度能量平衡/水汽/季节风带/长期气候-海平面/天空层气候（含浮空岛微气候） | 与 D265 基线对照、月份相位/年较差/干湿区面积指标、性能预算 |
| 控制台（独立 D266） | 控制台核心框架（已落地）、App `IConsoleService` 适配、UI 面板、世界/层编辑/调试命令 | v93 核心验证通过；后续阶段命令权限/参数/补全/接入世界 API 的验证见 D266 |

## 8. 已决事项与剩余未决问题

**已由用户 2027-01-02 拍板**：

1. 地下层语义 = **通道 + 大型空洞**（不是铺满整层的实心地下地图）；天空层语义 = **浮空岛**为主，**飞行物/航线**为高级选项（默认关闭）。
2. 垂直高度分布 = **由整个世界参数推导**（`VerticalScaleProfile`，见 §4.5），并在开局设置中允许预设/自动推导/专家自定义。
3. 地质演化改变方式 = 由助手按“最好且服务优化”决定：默认 `Epoch` 低频百年/千年步进，`Static` 与 `Dynamic` 作为开局选项；不把板块实时漂移放进每 tick。
4. 开局设置 = 做，接入现有 `NewGameRequestDto`/`WorldSetupOptions`/`MainMenuUI`（字段见 §5.5）。
5. 控制台 = 要搞，独立立项 D266；核心框架已落地，后续接 App 服务、UI 与具体世界/层命令。

**仍待后续阶段细化（不阻塞 P1）**：

- 地表最大高程是否允许超过 2000m：当前按“默认 2000m、开局可调到 6000m、高度图 0–2000m 线性映射保持默认”处理；若用户要求绝对锁定 2000m 可在 P1 收回。
- 地下/天空层是否每层都跑完整气候模拟：推荐并计划先做稀疏低频环境场（地下地温/含水/气体，天空标高温度/气压/风带），不做全 3D GCM。
- 参考仓库代码许可接受度：civ-atlas 只作思想/参数证据，atlas-forge MIT 是否允许在合规声明下选择性参考实现细节。
- 浮空岛是否允许局内漂移/移动：默认静态或极低频漂移，待 P5 玩法验证决定。

## 9. 对照大宪章原则

- **定位不窄化**：方案同时覆盖大战略策略（层间通行/关隘）、世界模拟（板块/侵蚀/气候/层间物理场）、上帝模拟（米制编辑/层数据/连接器）、模拟经营（分层资源/环境）、RPG（层语境/探索/事件条件）；参考重心遵循 CK3/DND/BG3，EU/EU5/Stellaris/Victoria 3/通用与地理模拟作模块补充。
- **批判性借鉴**：不因 CK3 事件刷屏而否定其角色驱动；不因 BG3 red check 而把地形/环境随机化；不因 D&D bounded accuracy 而堆无源数值；参考仓库只取可验证部分，不照搬缺陷或全部内容。
- **真实性与可玩性平衡**：参数取自可引用证据/参考项目默认量级，并标“初版、需校准”；层数上限 3+3 是可玩性约束而非物理唯一解；垂直层默认关闭避免旧内容被强制改写。
- **因果耦合与代码解耦**：高度模型/层数据/气候规则为纯核心；世界生成/气候/地质只通过脏块与规则类耦合；层通过显式连接器与上下文接入，不把层污染进 `TerrainCategory` 或 `ArmyModifierContext`。
- **确定性与可解释性**：所有规则无随机、同输入同输出；浮点确定性与性能预算进入验收；LLM 仅离线辅助文档/证据整理，不进入运行时。
- **反抽象数值驱动**：每个参数对应物理/地理量或明确玩法语义（深度、温度、压力、降水、侵蚀、速度），不出现“地下+10%”式无来源叠乘；所有数值可由 UI/tooltip 解释。

## 10. 文件与后续产物

- 新增：`docs/plan-v3/D264_VERTICAL_LAYERS_HEIGHT_PARAMETER_PLAN.md`（本文）
- 控制台独立文档：`docs/plan-v3/D266_CONSOLE_SYSTEM.md`（核心已落地，见 v93）。
- 后续实现阶段拟新增（尚未写）：`SurfaceHeightModel`、`VerticalScaleProfile`、垂直层定义/稀疏存储（`CavernNode/TunnelEdge/FloatingIsland`）、板块运动规则、隐式 stream power 侵蚀、开局设置字段与 UI、对应验证器与性能基准；D265 已新增内容见 `D265_SEASONAL_CLIMATE_SYSTEM.md`。
- 研究证据：`docs/plan-v3/RESEARCH_NOTES_SYSTEM_DESIGN.md` §28（垂直层/参数基线）与 §29（D266 控制台设计证据）。
