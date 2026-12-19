# v24 验证与复核记录

## 实际验证结果

- 梯田最终源码验证：`TERRACING_CORE_CHECK_OK assertions=295 wiring=46`，Debug 与 Release 均退出码 0。继承 v23 的 262＋41，并新增 33 项行为断言和 5 项内容／接线检查。
- 验证工程直接编译执行真实 AgricultureProductionFactors、AgricultureYield、BuildingSystem、EconomyManager 及 v23 相关源码；坡带、水源、当前政权革新、完工农田、缓存失效和实际区域食物入库均运行真实实现。
- D196 后 22 个历史工程全部 exit 0：v23 `262+41`、v22 `231+35`、v21 `164+26`、v20 `147+23`、v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1549`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。本切片没有新增 Unity 脚本或 meta，GUID 总数不变。

## 失败与修正

- 首轮 22 项历史回归有 7 项编译失败：v17、v13、v12、v11、v9、v6、v7 的轻量 AgricultureYield 验证桩只有四参数 AssetMultiplier，无法编译 EconomyManager 的可选第五参数调用。
- 只为上述旧桩补充 `terracedFarmBuildings = 0` 可选参数并保持原返回值 1，随后 22 项全部通过。没有修改产品门槛、历史行为断言或原验收计数；首轮失败与复跑成功均保留在 verifier/runs/v24-runs.log。
- v23 原工程和验收文件未改写；v24 使用独立 Program、Stubs、TerracingCoreCheck.csproj、ACCEPTANCE、REVIEW 和运行日志。

## 实现复核

1. AgricultureProductionFactors.CanSupportTerracing 与 CanSupportIrrigation 共用 HasAgriculturalWater，只读取真实 TileData。梯田另要求 2–25 度的有限坡带；平地、过陡、非法输入和非陆地拒绝，海岸不直接算淡水。
2. EconomyManager.GetAgricultureAssetMultiplier 只给真实完工农田 100 计梯田。terracingUnlocked 必须存在 Innovations、ownerRealmId 有效且当前政权完成 2213；无革新服务、无政权或其他政权均不生效。
3. AgricultureYield.AssetMultiplier 的可选第五参数保持旧调用兼容。每座合格农田只增加一次 0.20，普通农田 0.40、灌溉 0.30、设施与 2.5 总上限口径不变，不增加第二份革新倍率。
4. 梯田仍只放大既有劳动—肥力—NPP—开发度—资产产量，不直接补 NPP。实际食物经原缓存、工具／役畜、革新、真实运输和 AddEdibleReturningAccepted 入库；没有新增存档字段、库存、建筑类型或生产队列，SaveVersion 19 不变。
5. 内容核验确认革新 2213 仍为农业、era 1、researchCost 180、刀耕火种 100 直接前置与 capability:terracing；空间载体仍是随包农田建筑 100。

## 保留边界

新增及修改的 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 因账户配额不可用未启动，没有独立审查结论。本切片不包含梯田建材、施工劳力、维护、坍塌、水量消耗或盐碱化，不关闭化肥、其他农业条目、牲畜全生命周期、长周期数值平衡或货币欠账。独立 .NET 检查不替代真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本切片未提交、未推送、未公开发布。
