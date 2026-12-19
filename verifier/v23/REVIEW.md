# v23 验证与复核记录

## 实际验证结果

- 灌溉渠系最终源码验证：`IRRIGATION_CANALS_CORE_CHECK_OK assertions=262 wiring=41`，Debug 与 Release 均退出码 0。继承 v22 的 231＋35，并新增 31 项行为断言和 6 项内容／接线检查。
- 直接编译执行真实 AgricultureProductionFactors、AgricultureYield、BuildingSystem、EconomyManager 及 v22 相关源码；水土拒绝、当前政权革新、完工建筑、既有建造入口和实际区域食物入库均运行真实实现。
- D195 后 21 个历史工程全部 exit 0：v22 `231+35`、v21 `164+26`、v20 `147+23`、v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1549`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。本切片没有新增 Unity 脚本或 meta，GUID 总数不变。

## 失败与修正

- v23 首次编译失败来自新增验证桩缺少真实 TileData.soilHumidityPct 字段；补齐字段后重新编译。随后既有零 NPP 资产断言因夹具新增河流而继续产粮，这是河流既有水土下限的正确行为；把该断言恢复为普通陆地，没有修改产品来迁就夹具。
- 首轮 20 项历史回归有 16 项失败：多项旧工程使用轻量 AgricultureYield 或精简 TileData 验证桩，无法编译新增水土入口；SavePolicy 另因本轮漏传既有 SAVE_SRC 参数失败。将水土判定放入各工程均编译真实源码的 AgricultureProductionFactors，同步旧桩的河流、坡度、降水与墒情字段，并恢复 SAVE_SRC 后复跑。
- 第二轮剩 v16、v18、v19、v20、v21 五项相同行为夹具失败：旧夹具假设无水源的完工灌溉渠仍提供 0.30 加成。只为这些夹具补真实河流，并在普通陆地零 NPP 断言前移除河流；v22 同步做相同兼容维护。最终 21 项全部通过，没有放宽新水土条件或旧守恒断言。
- 上述失败、修正和成功均追加到 verifier/runs/v23-runs.log；历史工程只做当前源码编译与夹具兼容维护，未用新版本覆盖旧验收文件。

## 实现复核

1. AgricultureProductionFactors.CanSupportIrrigation 只从 TileData 读取陆地、存在性、坡度、河流、降水和土壤墒情。海岸不直接算淡水，非法坡度和非陆地拒绝；所有门槛都是标记 TODO_M05 的可校准游戏参数，不宣称学术常数。
2. BuildingSystem.CanBuildBuilding 对灌溉渠 101 增加同一水土判定。直接建造与计划建造原本都经过该入口，所有权、支付、材料、容量与革新 107 门禁继续生效。
3. EconomyManager.GetAgricultureAssetMultiplier 继续读取真实 BuildingSystem.GetBuildingsAtTile，只增加水土与当前 ownerRealmId 革新 107 条件；未完工渠不计，无水旧渠不计，其他建筑与农场／庄园设施口径不变。
4. 灌溉建筑仍使用 D188 的 0.30 资产增量，不另加第二份革新倍率，不直接提高 NPP。实际食物仍经 AgricultureYield 缓存、工具／役畜与革新倍率、真实运输及 AddEdibleReturningAccepted 入库。
5. 农业建筑完工和拆除均调用既有 InvalidateCropYieldCache；没有新增存档字段、库存、生产队列或革新状态，SaveVersion 19 不变。

## 保留边界

新增及修改的 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 因账户配额不可用未启动，没有独立审查结论。本切片不包含地下水抽取、渠系网络输水、水量消耗、盐碱化或维护劳力，不关闭梯田、化肥、其他农业条目、长周期数值平衡或货币欠账。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本切片未提交、未推送、未公开发布。
