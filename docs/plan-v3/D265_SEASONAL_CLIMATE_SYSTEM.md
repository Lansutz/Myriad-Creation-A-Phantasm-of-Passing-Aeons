# D265 季节气候系统第一步：月度气候画像、生长季、干旱指数与 Köppen 分类（2027-01-02）

> 用户要求：气候、季节“提上日程”，并按全流程推进（先查资料写证据笔记→设计文档逐条对应大宪章→实现→verifier/测试/全量回归/A2→提交推送 2.0 分支）。本文记录 D265 的实现与验证；更大的垂直层/高度层/参数基线规划见 `D264_VERTICAL_LAYERS_HEIGHT_PARAMETER_PLAN.md`。参考重心与边界同 D263/D264：项目定位不窄化为“历史模拟+RPG”；本模块属世界模拟/上帝模拟底层，并服务大战略（季节/封冻/补给）、模拟经营（农业/物候）与 RPG（环境处境）。

## 1. 结论摘要

- 新增纯核心规则 `SeasonalClimateRules`（无 Unity 依赖、无随机、无分配）：按 **12 个月** 给出温度与降水画像，计算 **≥5℃ 生长季天数**、**UNEP 干旱指数 AI（5 级）**、**Beck et al. (2018) 更新 Köppen-Geiger 分类（31 类含第三字母）**。
- `TileData` 新增 6 个季节气候字段：`seasonalPrecipMm`、`seasonalAridityIndex`、`aridityIndex`、`growingSeasonDays`、`koppenClimate`、`seasonalClimateInitialized`。
- `GameEnums` 新增 `KoppenClimate`（31 项）与 `AridityZone`（5 项）；既有 `BiomeType`/Holdridge `biome`、`climateZone`、`frostFreeDays`、`accumulatedTemp` **不改写**，保持旧验证器与旧存档语义。
- `PlanetClimateSimulator` 接入：年度重算后构建季节画像；换季时写入当季降水 `seasonalPrecipMm` 与当季干旱指数 `seasonalAridityIndex`，并对旧档（`seasonalClimateInitialized=false`）惰性补齐；月度计算复用 2 个长度为 12 的缓冲，不按地块分配数组。
- 新验证器 `verifier/v92`：**2623 断言**（Debug/Release 均 `SEASONAL_CLIMATE_CHECK_OK assertions=2623`），覆盖枚举/字段/常量、温度/降水守恒与半球/下垫面差异、生长季边界、干旱阈值、31 类 Köppen 全类与边界、南半球镜像、TileData 默认值、源码接线；并同步给 19 个旧验证器 `Stubs.cs` 补齐 `TileData` 新字段以保全量回归。
- 明确限制：D265 是**月度气候画像 + 季节状态**，不是完整二维能量平衡/水汽输送 GCM；月度降水是气候型分配近似；当季环流仍沿用既有 4 季相位；未改 Holdridge 群系/肥力/NPP；未接入农业/UI；未跑 Unity EditMode/PlayMode（本环境无 Unity）。

## 2. 研究证据与设计取舍

### 2.1 温度年循环：热容量与相位滞后

- North, Mengel & Short (1983) 的季节能量平衡把海洋混合层与陆地热容分开：季节尺度海洋混合层常取约 50m（热容约 2.1×10⁸ J/m²/K，atlas-forge 采用 `4.2e6 * 50`），陆地热容约为海洋的 1/60，湖泊约 0.3 倍；因此同纬度海洋年较差远小于内陆，且峰值滞后于太阳辐射（季节相位滞后）。[参考：North & Coakley 1979 能量平衡式](http://faculty.washington.edu/battisti/589paleo2005/Papers/NorthCoakley.pdf)、[ESD 2020 有效热容讨论](https://esd.copernicus.org/articles/11/1195/2020/)、[atlas-forge](https://github.com/UnknownGlyph/atlas-forge) `climate/model.rs`。
- civ-atlas 的季节温度用 `SEASON_TEMP_LAND=0.22`、`SEASON_TEMP_SEA=0.08`（按纬度线性振幅）与风带位移 `SEASON_WIND=6°`。[civ-atlas](https://github.com/guaner-334/civ-atlas) `src/gen/climate.ts`。
- D265 取舍：不把 2D 能量平衡的复杂度塞进首步；用可解释的**单正弦年循环 + 纬度振幅 + 下垫面振幅缩放 + 相位滞后**生成 12 月温度。参数：
  - 振幅 `A = (1.5 + 18 × |lat|/90) × scale`，`scale` 内陆 1.15、海岸 0.68、海洋 0.51；
  - 相位峰值：北半球夏至日序 `0.4712`（约 6 月 21 日）+ 滞后日数/年长；滞后内陆 25 天、海岸 35 天、海洋 55 天；南半球加半年；
  - 12 个月取样年均严格守恒（验证器逐样本核对）。

### 2.2 干旱指数：Holdridge PET 与 UNEP 分级

- UNEP (1992) 干旱指数 `AI = P / PET`，分级：极旱 `<0.05`、干旱 `0.05–0.20`、半干旱 `0.20–0.50`、半湿润干旱 `0.50–0.65`、湿润 `≥0.65`（IPCC AR6 WG2 CCP3 图注与文献同值）。[参考：IPCC AR6 WG2 CCP3 Figure 1](https://www.ipcc.ch/report/ar6/wg2/figures/chapter-ccp3/figure-ccp3-001/)、[Science 2017 补充材料](https://www.science.org/doi/suppl/10.1126/science.aam6527/suppl_file/aam6527-bastin-sm.pdf)。
- 现有项目已有 Holdridge 口径的潜在蒸散近似（`clamp(T,0,30)×50 mm`）；D265 直接沿用同一 PET 口径求 AI，避免引入第二套水热指标冲突。AI 同时支持**年尺度**（`aridityIndex`）与**当季尺度**（`seasonalAridityIndex = P_season / PET(currentTemp)`）；负温/Cold 时 PET=0，定义有降水则 AI=10 上限、无降水则 0（确定性边界，验证器覆盖）。

### 2.3 Köppen-Geiger：采用 Beck et al. (2018) 更新判据

- Beck et al. (2018, Scientific Data 5:180214) 提供 1km 全球更新分类，C/D 最冷月界线采用 **0℃**（旧 Kottek et al. 2006 用 −3℃）；规则：E 极地（最热月≤10℃，ET 最热>0℃ / EF≤0℃）→ B 干旱（`Pann < 10×Pth`，`Pth = 2×MAT + (冬季≥70% ? 0 : 夏季≥70% ? 28 : 14)`，`W` 若 `Pann < 5×Pth`；`h` MAT≥18 / `k` 否）→ A 热带（最冷月≥18℃；`f` 最干月≥60mm，`m` 最干月≥100−MAP/25，`w/s` 按冬夏干湿）→ C/D 温带/寒带（C：最冷月>0℃；第二字母 `s/w/f` 判据 `Pwdry < Pswet×0.1`、`Psdry < 40mm 且 < Pwwet/3`；第三字母 `a` 最热月≥22℃、`b` 非 a 且≥10℃ 月数≥4、`c` 非 a/b 且最冷月>−38℃（D）、`d` 非 a/b 且最冷月≤−38℃）。[Beck et al. 2018](https://www.nature.com/articles/sdata2018214)、[Kottek et al. 2006](https://koeppen-geiger.vu-wien.ac.at/pdf/kottek_et_al_2006_A4.pdf)。
- 取舍：新增 `KoppenClimate` 作为**并行气候标签**，不改写既有 92 群系 `BiomeType`/Holdridge 分类——旧群系同时承载植被/生态含义，且大量旧测试依赖；Köppen 用于 UI、气候带展示、未来群系校准与 Mod 条件。Köppen 的 31 类枚举值固定顺序便于存档与本地化映射。
- 实测：验证器构造覆盖全部 31 类的 12 月温度/降水序列，包括南半球季节翻转与 C/D=0℃、B 热寒 MAT=18℃、E 最热月 0℃、Af 最干月 60mm 等边界。

### 2.4 月度降水分配

- 现有 `AtmosphericCirculation` 提供当季降水，但只有 4 季场；D265 的 12 月降水分配仅用于**年度气候画像**（Köppen/生长季需要 12 月序列），不替代环流当季降水。规则按气候型分配并保证 12 月总和=年降水：
  - `|lat|<12°`：振幅 0.35 夏峰；
  - `12–25°` 陆地：振幅 0.65×0.85（热带季风夏雨）；
  - `25–42°` 海岸或海洋：振幅 0.55 冬峰（地中海式海岸冬雨）；
  - `42–65°` 内陆：振幅 0.30 夏峰（内陆对流）；
  - 其余：振幅 0.12 夏峰（近均匀，海洋/高纬）。
- 权重下限 `MinPrecipWeight=0.05` 防止负权重；12 月取样总权重归一后精确守恒（验证器对 5 年降水 ×10 纬度 ×3 下垫面组合共 150 组核对）。

### 2.5 生长季

- ≥5℃（喜凉作物/一般植被）与 ≥10℃（喜温作物）为农业/物候常用阈值；D265 提供 `GrowingSeasonDays(monthlyTemps, daysPerYear, threshold=5)`：按日历天数等分 12 个月，达到阈值的月份天数求和（365 天时前 5 个月各 31 天、其余 30 天，验证器核对 365/360/下界 12）。
- `WarmMonthCount` 统计 **>10℃** 月份数（Köppen 第三字母 `Tmon10` 同口径；严格大于，10.0 不计）。

### 2.6 与参考仓库的关系

- 没有复制 civ-atlas（AGPL-3.0）或 atlas-forge（MIT）代码；只参考了其公开的气候/季节参数与分层思想（记录于研究笔记 §28）。D265 全部实现为既有 Myriad 架构内的原创 C# 纯规则。

## 3. 实现

### 3.1 新增/修改文件

- 新增：`Assets/Scripts/Core/MyriadCreation.Core.Data/SeasonalClimateRules.cs`（+ `.meta`，guid `d265a1b2c3d44e5f8a9b0c1d2e3f4a01`）。
- 修改：`GameEnums.cs`（`KoppenClimate` 31、`AridityZone` 5）、`TileData.cs`（6 字段）、`PlanetClimateSimulator.cs`（接入年度/换季/旧档懒初始化）、`verifier/v23..v43` 19 个 `Stubs.cs`（补 TileData 新字段）。
- 不修改：`BiomeType`/`Biomes.json`、`HoldridgeBiomeClassifier`、`AnnualClimateModel` 旧温度公式、`CryosphereRules` 季节温度公式、`EcologyModel`。

### 3.2 `SeasonalClimateRules` API

| 方法 | 输入/输出 | 说明 |
|---|---|---|
| `FillMonthlyTemperatures(annualTempC, latitudeDeg, isLand, isCoast, daysPerYear, dest)` | 写 12 月均温 | `dest` 不足 12 抛 `ArgumentException`；`MonthlyTemperatures` 为返回新数组的便捷版 |
| `FillMonthlyPrecipitation(annualPrecipMm, latitudeDeg, isLand, isCoast, dest)` | 写 12 月降水 mm | 年降水 ≤0 全 0；总和守恒；`MonthlyPrecipitation` 便捷版 |
| `GrowingSeasonDays(monthlyTemps, daysPerYear, threshold=5)` | float 天数 | 月份天数整数分配；`daysPerYear` 下限 12 |
| `WarmMonthCount(monthlyTemps)` | int 月数 | 严格 >10℃ |
| `AridityIndex(precipMm, tempC)` | float AI | PET=clamp(T,0,30)×50；PET≈0 边界返回 10 或 0 |
| `ClassifyAridity(ai)` | `AridityZone` | 0.05/0.20/0.50/0.65 为左闭右开边界 |
| `ClassifyKoppen(monthlyTempC, monthlyPrecipMm, latitudeDeg)` | `KoppenClimate` | 31 类；null/短数组回退 EF；负降水按 0 |

### 3.3 `TileData` 新字段（D265）

| 字段 | 类型 | 写入时机 | 用途 |
|---|---|---|---|
| `seasonalPrecipMm` | float | 换季（`ApplySeasonalClimate`） | 当季降水（来自环流）；年度基准仍 `annualPrecipMm` |
| `seasonalAridityIndex` | float | 换季 | 当季 AI = 当季降水/PET(currentTemp) |
| `aridityIndex` | float | 年度画像/懒初始化 | 年尺度 AI |
| `growingSeasonDays` | float | 年度画像/懒初始化 | ≥5℃ 生长季天数 |
| `koppenClimate` | `GameEnums.KoppenClimate` | 年度画像/懒初始化 | Köppen 分类 |
| `seasonalClimateInitialized` | bool | 年度画像置位 | 旧档缺省 false → 换季时懒初始化（只写派生，不覆写 annual 基准） |

### 3.4 `PlanetClimateSimulator` 接入流程

1. `_monthlyTempBuffer`/`_monthlyPrecipBuffer` 为模拟器实例字段（各 12 float），年度/换季顺序执行复用；
2. `ApplyAnnualClimate(index, temp)`：原流程后调用 `BuildSeasonalClimatology(ref tile, index, ResolveDaysPerYear())`；旧档 `seasonalStateInitialized` 仍按 D263 初始化，不破坏冰雪公式；`ResolveDaysPerYear()` 取 `Calendar.daysPerYear` 或默认 365；
3. `UpdateForSeason(season)`：每格先 `ApplySeasonalHumidity`、`ApplySeasonalCryosphere`，再 `ApplySeasonalClimate`；若 `!seasonalClimateInitialized` 先补建年度画像，再写当季 `seasonalPrecipMm` 与 `seasonalAridityIndex`；
4. 全部新逻辑只读 `tile.annualTemp/annualPrecipMm/isLand/isCoast`，不改 `annualPrecipMm`、`biome`、`fertility`、`npp`；无新增 per-tile 分配。

### 3.5 旧档/兼容

- 旧档 `TileData` 反序列化后新字段为默认值（`seasonalClimateInitialized=false`、`koppenClimate=Af(0)` 等）；下一次年度重算或换季时惰性补齐。`koppenClimate` 默认值靠 `seasonalClimateInitialized` 区分，不可仅看枚举 0。
- `TileData` 4 个新 float + enum + bool 会增加结构体体积；4096×2048 图幅约增数十 MB 级，D264 已把 AoS/分块优化列为性能整改项。

## 4. 验证与回归

- 新增 `verifier/v92/SeasonalClimateCheck.csproj`、`Program.cs`：**2623 断言**，Debug/Release 均通过（`SEASONAL_CLIMATE_CHECK_OK assertions=2623`）。
  - 枚举/字段/常量：31 类顺序与值、5 级干旱、6 个 TileData 字段、11 个常量关系；
  - 温度：17 组样本年均守恒、南北半球最暖/最冷月索引、内陆/海岸/海洋年较差排序与量级、45° 半球翻转、360 日历、`dest` 参数异常；
  - 降水：150 组年降水总量守恒/非负、赤道与季风/地中海/内陆/高纬分配、负输入；
  - 生长季：5℃/10℃ 阈值边界、365/360 天分配、下界 12、null/短数组；
  - 干旱：9 组 AI 计算（含负温/0℃/上限裁剪/负降水）、11 个分级边界与单调样本；
  - Köppen：31 个类逐个断言、10 组边界（C/D 0℃、B MAT18℃、E 0℃、Af 60mm、南半球 Aw/As、镜像 Csa、null/短/零/负降水）；
  - 源码接线：缓冲复用 2 次、两处画像调用、年度/换季/懒初始化、字段写入、`.meta` guid。
- 旧验证器适配：`verifier/v23..v43` 19 个 `Stubs.cs` 补 6 个 `TileData` 字段（v8/v15 等嵌套旧验证器不属于现行 flat 回归集，且 D263 后已与当前 `PlanetClimateSimulator` 脱节，后续在 P1 高度口径阶段统一处理）。
- 全量回归与 A2：见 `verifier/runs/v92-runs.log`（68 个 flat 验证器 v23–v92 × Debug/Release = 136 项 exit=0；A2 `files=15 asmdefs=19 guids=1606`）。
- 无 Unity 环境：未执行 Unity 编译、EditMode/PlayMode 或整世界存档测试；以上仅 .NET 8 verifier 与源码接线断言。

## 5. 未完成与风险

1. **不是完整能量平衡**：D265 月温是纬度振幅+热容缩放+相位滞后解析式，不含海陆热输送、云/反照率反馈、CO₂/温室变化响应；后续按月能量平衡接入（D264 §6）。
2. **月度降水是气候型近似**：非 GCM 水汽收支；未与 `AtmosphericCirculation` 的当季降水统一成同一月度场；极端地形雨/雨影需要后续 ORO 项。
3. **季节相位口径**：`UpdateForSeason` 既有 `Season = Repeat(season,4)/4` 假设 4 季，而 `GameCalendar.seasons` 可为 1–12；D265 的长月循环按 `daysPerYear` 独立，两者并存尚需 P6 统一。
4. **消费端未接**：农业（生长季/霜冻）、物候、UI 气候带展示、RPG 环境描述尚未读取新字段；当前只写数据与规则，不改既有玩法数值。
5. **当季降水的当季性**：`seasonalPrecipMm` 取换季时环流 Precipitation，换季调用顺序/缓存下可能滞后，需在 P1/P6 核对 `RunCirculation` 的季节映射与脏块重算时序。
6. **维度/性能**：新字段增大 `TileData`；月度场不落盘（只存派生值）；后续若要月度农业需进一步分块/压缩，避免 8.39M 格全量数组再膨胀。
7. **旧验证器 v8/v15**：仍链接 `PlanetClimateSimulator` 但没有 D263/D265 所需 stub（CryosphereRules/TileData 字段/SeasonalClimateRules），不在当前 flat 回归集；已在 D264 计划 P1 统一迁移或归档。

## 6. 对照大宪章原则

- **定位不窄化**：季节气候服务世界模拟（气候带/物候）、上帝模拟（气候参数/世界编辑反馈）、大战略（季节/封冻/补给）、模拟经营（生长季/农业）、RPG（环境处境与事件条件）；不把系统写成“历史模拟+RPG”专属。
- **批判性借鉴**：参考 atlas-forge/civ-atlas 的参数与分层思路但不复制代码（AGPL 仅概念参考）；不把 CK3 事件刷屏/BG3 red check/D&D bounded accuracy 的争议简单否定，而是让气候规则无随机、可解释、可预告，事件若要使用气候条件需上层显式设计。
- **真实性与可玩性平衡**：采用可引用的物理量（热容、相位滞后、UNEP AI、Beck Köppen 0℃ 界线），同时用月循环替代完整 GCM 以保性能与可读性；标注初版近似，不宣称物理完备。
- **因果耦合与代码解耦**：`SeasonalClimateRules` 纯核心无 Unity；`PlanetClimateSimulator` 只做数据管道；不改 Holdridge/肥力/NPP 避免级联破坏；缓冲复用避免 GC。
- **确定性与可解释性**：无 Random、无浮点不确定分支；所有阈值/公式公开为常量；验证器覆盖边界。
- **反抽象数值驱动**：每项输出对应真实气候量（月温、月降水、AI、生长季天数、Köppen 类型），不是“气候加成点数”；D265 不新增任何抽象战斗/经济乘区。

## 7. 文件清单

- 新增：`SeasonalClimateRules.cs`（+ `.meta`）、`verifier/v92/SeasonalClimateCheck.csproj`、`verifier/v92/Program.cs`、`verifier/v92/ACCEPTANCE.md`、`verifier/runs/v92-runs.log`、本文档、研究笔记 §28。
- 修改：`GameEnums.cs`、`TileData.cs`、`PlanetClimateSimulator.cs`、`verifier/v23..v43/Stubs.cs`（19 个）、`DECISIONS.md`、`PROJECT.md`、`docs/README.md`、`docs/plan-v3/SYSTEM_MASTER_PLAN.md`、`docs/plan-v3/P12_LANGUAGE_UNIT_TRPG_ROADMAP.md`、`docs/plan-v3/P7_TIME_SCALE_WORLD_DETAIL_PLAN.md`、`verifier/README.md`。
