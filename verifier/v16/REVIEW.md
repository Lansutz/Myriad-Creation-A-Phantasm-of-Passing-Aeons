# v16 验证与复核记录

## 实际验证结果

- 农业资产最终真实源码验证：`AGRICULTURE_ASSETS_CORE_CHECK_OK assertions=35 wiring=6`，退出码 0。直接编译并执行真实 AgricultureYield、EconomyManager、BuildingSystem、FacilityData 与相关实体源码，覆盖聚落内农场、独立庄园、具体完工建筑、失效资产、倍率上限和真实区域食物入库。
- 继承回归均退出码 0：v15 气候 `105+7`、v15 缓存 `17+3`、v14 生产事务 `113+26`、v13 纸币 `258+36`、v10 自然主链 `63+18`、v9 铸币商队 `81+12`、v8 年度气候 `1055+14`、v6 仓储 `167+9`、v7 仓储读模型 `174+13`、v11 商队保质期 `121+15`、v12 流水持久化 `157+21`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 最终架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1547`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。
- 全部首次失败、修正和最终成功命令及退出码保存在 `verifier/runs/v16-runs.log`；受影响历史版本也追加到各自 runs，没有覆盖旧失败记录。

## 失败与夹具修正

1. v16 首次运行在 ASSERT 11 失败：测试恢复独立庄园为有效状态后，仍把预期写成只含建筑的 1.7，实际合法庄园加成 0.2 应保留，真实结果为约 1.9。只修正测试预期和失败说明，没有放宽有效宿主、设施状态或倍率断言。
2. v13／v9 历史回归最初因 AgricultureYield 验证桩缺少新常量、AssetMultiplier 和可选倍率参数而编译失败；v1 CampStorage 及其共享桩的 v3 ForagerCamp 因缺少 Mathf.Clamp 而编译失败。补齐接口后原行为断言不变并全部通过。
3. v6、v7、v11、v12 的 AgricultureYield 验证桩同步新接口后分别复跑通过。上述改动只维持验证夹具与真实产品 API 的编译兼容，没有改写历史 ACCEPTANCE 或行为断言。

## 实现复核

1. 农场／庄园设施与独立农场／庄园都按同地块 SettlementData 中的真实 FacilityData 计数。设施必须完工、未禁用或摧毁，宿主块必须存在、启用且 Farm／Manor 类型匹配；废墟聚落不计。
2. 独立聚落没有第二份身份奖励。农田 100、灌溉渠 101 只从 BuildingSystem.GetBuildingsAtTile 的真实完工记录计数；未完工农田、粮仓 102、磨坊 103 和 buildingLevels[0] 均不冒充具体生产建筑。
3. 农场设施、庄园设施、农田、灌溉渠的单项加成分别为 0.25、0.20、0.40、0.30，总倍率限制为 1–2.5；负计数归零，非法倍率回退为 1。倍率只乘既有劳动—肥力—NPP—开发度结果，真实零 NPP、无农业劳动和低肥力仍不产粮。
4. EconomyManager 首次全量、滚动游标及显式失效后的缓存重算都读取同一 GetAgricultureAssetMultiplier。GameWorld 注入真实 BuildingSystem；独立农场／庄园只有在实体登记成功后才使缓存失效，失败提前返回。
5. 本切片沿用既有 AgricultureYield → TradeCenter.inventory → ProcessConsumption 链，不增加人口、库存、设施副本或第二套生产体系，SaveVersion 保持 19。

## Unity 测试源码与保留边界

AgricultureYieldTests 已新增真实设施、独立形态、完工农田／灌溉、失效资产、倍率上限及零 NPP／无劳动不产粮的 Unity EditMode 测试源码，并由 v16 接线检查确认存在；真实 Unity Test Runner 尚未执行，不能记为 EditMode 通过。

独立 reviewer 因账户配额不可用，本轮未启动；没有独立审查报告或“无阻断”结论。本记录仅陈述主执行方实际验证。完整农具、全部革新、运输可达性、精细土壤模型和长周期数值平衡仍未完成，需要自然局长跑观察口粮与城市形成。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、WebGL、浏览器或发布验收；未提交、未推送、未公开发布。
