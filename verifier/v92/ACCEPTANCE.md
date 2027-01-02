# v92 验收记录（D265 季节气候系统第一步，2027-01-02）

## 结果

- 验证器：`verifier/v92/SeasonalClimateCheck.csproj`（`AssemblyName=SeasonalClimateCheck`，纯核心，不链接 Unity）
- Debug：`SEASONAL_CLIMATE_CHECK_OK assertions=2623`，exit=0
- Release：`SEASONAL_CLIMATE_CHECK_OK assertions=2623`，exit=0
- 全量回归：68 个 flat 验证器（v23–v92）× Debug/Release = 136 项全部 exit=0（日志 `verifier/runs/v92-runs.log`）
- A2：`A2_VERIFY_OK files=15 asmdefs=19 guids=1606`；`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`，exit=0
- EditMode：新增 `MyriadCreation/Assets/Tests/EditMode/SeasonalClimateRulesTests.cs`（5 用例，+ `.meta` guid `d265b2c3d4e54f608b0c1d2e3f4a5b02`）；无 Unity 环境，未执行 Test Runner。

## 覆盖内容（2623 断言）

1. **枚举/字段/常量**：`KoppenClimate` 31 项顺序与枚举值（Af..EF）；`AridityZone` 5 级；`TileData` 6 个字段与类型反射；`Months=12`、夏至 0.4712、5/10℃ 阈值、C/D 0℃ 界线、UNEP 0.05/0.20/0.50/0.65、振幅 1.5+18 与热容量缩放/滞后排序、最小降水权重；TileData 默认值中性。
2. **月温**：17 组样本（纬度 0/15/30/45/60/90 与南北半球/内陆/海岸/海洋）12 月有限、年均守恒；北纬 30° 内陆最暖月 7 月/最冷月 1 月，海洋最暖 8 月/最冷 2 月；南纬 30° 翻转；年较差内陆>海岸>海洋且量级符合公式；45° 半球异常；360 日历；便捷 API 与 Fill 一致；dest 空/短抛 `ArgumentException`。
3. **月降水**：5 年降水 ×10 纬度 ×3 下垫面 =150 组总和守恒且非负；0/负年降水为 0；北/南纬 18° 热带季风翻转；北/南纬 30° 海岸地中海冬雨；北纬 50° 内陆夏雨；北纬 80° 近均匀；便捷 API 一致；短 dest 异常。
4. **生长季与暖月**：20℃→365、5℃→365（含等号）、4.99℃→0、360 日→360、自定义 10℃；365 天余数前 5 月 31 天（月 0+月 6=61；前 5 月=155；末月=30）；`daysPerYear<12` 下限；null/短数组；`WarmMonthCount` 严格 >10℃（10.01→12、10.0→0）与 null/短数组。
5. **干旱指数**：9 组 AI 计算（负温/0℃ 无/有降水、10℃ 500mm=1、30℃ 750mm=0.5、>30℃ 上限、负降水归 0、20℃ 250mm=0.25）；11 个阈值边界（0/0.0499/0.05/0.1999/0.20/0.4999/0.50/0.6499/0.65/2.5）与 5 级样本单调。
6. **Köppen 31 类与边界**：Af/Am/Aw/As、BWh/BWk/BSh/BSk、Csa/Csb/Csc/Cwa/Cwb/Cwc/Cfa/Cfb/Cfc、Dsa/Dsb/Dsc/Dsd/Dwa/Dwb/Dwc/Dwd/Dfa/Dfb/Dfc/Dfd、ET/EF 逐类断言；10 组边界：最冷月 0℃ 归 D / 0.1℃ 归 C、MAT 18℃ 分 BSh/BSk、最热月 0℃ 归 EF / 0.1℃ 归 ET、最干月 60mm 归 Af / 59mm 归 Am、南半球 Aw/As、南北镜像 Csa、null/短数组回退 EF、零/负降水归 BWh。
7. **TileData 默认值与源码接线**：`SeasonalClimateRules.cs`/`.meta` guid；`PlanetClimateSimulator` 含 2 个 `new float[SeasonalClimateRules.Months]`（无每地块分配）、`ApplySeasonalClimate(i)`、两处 `BuildSeasonalClimatology` 调用、年度/换季/懒初始化、当季降水/AI 写入、`annualPrecipMm` 不被季节规则改写；`GameEnums` 两枚举声明；TileData 6 字段声明。

## 未验收 / 顺延

- 真实 Unity 编译、EditMode/PlayMode/整世界存档未执行；EditMode 测试仅新增未跑。
- 月度气候画像是解析近似，不是 2D 能量平衡/水汽收支 GCM；月度降水为气候型分配，未与季节环流统一为同一月度场。
- `UpdateForSeason` 既有 `Repeat(season,4)` 与可配置 `Calendar.seasons` 未统一；当季降水/AI 在环流缓存/换季顺序上的时序需在 P1/P6 复核。
- 农业/物候/UI/RPG 尚未读取新字段；`biome/fertility/npp/frostFreeDays/accumulatedTemp` 保持旧口径。
- `TileData` 新增字段约 20–24 字节/格，大图 AoS 体积/存档增长已记入 D264 性能整改项。
- 旧嵌套验证器 v8/v15 不在 flat 全量回归集且 D263 后已与 `PlanetClimateSimulator` 脱节，P1 高度口径迁移统一处理。
