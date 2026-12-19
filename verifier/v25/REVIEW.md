# v25 验证与复核记录

## 实际验证结果

- 化学肥料最终源码验证：`CHEMICAL_FERTILIZER_CORE_CHECK_OK assertions=352 wiring=58`，Debug 与 Release 均退出码 0。继承 v24 的 295＋46，并新增 57 项行为断言和 12 项内容／接线检查。
- 验证工程直接编译执行真实 RecipeCatalog、SettlementProduction、AgricultureProductionFactors、AgricultureYield、EconomyManager 及 v24 相关源码。真实 RecipeCatalog 从随包 Recipes.json 加载化学肥料配方，随后运行革新／窑炉门禁、真实扣料、产出和缺料拒绝。
- 农业验证覆盖区域共享覆盖、当前政权革新隔离、零天数、实际入库、库存耗尽、部分接收按比例消耗、满仓零接收不消耗、不可达不交付不消耗，以及已发现／已开发磷矿入库和枯竭后停止产出。
- D197 后 23 个历史工程全部 exit 0：v24 `295+46`、v23 `262+41`、v22 `231+35`、v21 `164+26`、v20 `147+23`、v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1549`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。本切片没有新增 Unity 脚本或 meta，GUID 总数不变。

## 失败与修正

- v25 首次编译失败：真实 SettlementProduction 对值类型 RecipeIngredient 使用 `input == null`，C# 无法编译。检查真实 RecipeCatalog 后发现一处同类问题；两处均删除无效空判断，保留货物 id、数量、自引用和非法输入检查。
- 随后把 v25 升级为直接编译运行真实 RecipeCatalog，并用其加载随包配方，而不是以注册桩替代目录行为。Unity JsonUtility 仅由验证桩提供最小反序列化适配，配方目录、规范化和生产事务均运行真实产品源码。
- 第二轮曾触发继承接线文本断言：区域劳动汇总由正条件改为提前 continue 后，旧检查仍寻找原正条件文本。产品恢复等价正条件结构以保留历史接线兼容，没有放宽任何农业或化肥行为条件。全部失败与成功均追加到 verifier/runs/v25-runs.log。
- v24 原工程和验收文件未改写；v25 使用独立 Program、Stubs、ChemicalFertilizerCoreCheck.csproj、ACCEPTANCE、REVIEW 和运行日志。

## 实现复核

1. Goods.json 新增化肥 144 与磷矿 145；磷矿是不可再生 Mineral 资源，要求革新 2006。GameWorld 回退目录注册同一货物，并以相同丰度、革新和地表／矿井深度份额标记真实自然资源。
2. Recipes.json 的 process_chemical_fertilizer 消耗磷矿 1.0 与石灰 0.25，产出化肥 1.0，要求 2006 与既有窑炉 203，process=Masonry、craftDays=1。革新 2006 的 unlockRefs 指向 Recipe／144／同一稳定 key，轮作 102 前置不变。
3. AgricultureProductionFactors 以区域合格农民、当日天数和实货库存计算 0–1 化肥覆盖。每农民每日满剂量 0.0005，满覆盖只增加 0.50；非法输入和零天数保持中性，参数保留 TODO_M05。
4. EconomyManager 分开累计工具／役畜劳动与当前政权完成 2006 的化肥合格劳动，避免无革新地块摊薄库存。每地块使用同一区域覆盖率，消耗按 accepted／attemptedCropYield 缩放，并以初始库存封顶后从同一 TradeCenter.inventory 扣货。
5. 化肥不直接改写 NPP，不创造第二库存或农业队列。区域库存既有主存档直接承载新货物，SaveVersion 19 不变。

## 保留边界

新增及修改的 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 因账户配额不可用未启动，没有独立审查结论。本切片仅采用磷矿＋石灰的矿物肥料游戏抽象，不包含具体氮磷钾比例、硫酸／合成氨、有机肥、土壤养分池、施肥 AI、环境污染或盐碱化，不关闭其他农业条目、牲畜全生命周期、长周期平衡或货币欠账。独立 .NET 检查不替代真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本切片未提交、未推送、未公开发布。
