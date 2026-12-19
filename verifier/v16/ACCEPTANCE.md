# v16 农场／庄园与真实农业建筑生产资产验收

日期：2026-12-10。本版本不覆盖 v15 的农业气候、旧档 NPP 与缓存验收。

## 范围

把既有农场／庄园设施、独立农场／庄园及真实农田／灌溉建筑接入同一个 AgricultureYield → EconomyManager 农业产量链。不新增第二库存、人口或生产体系，不用抽象繁荣度代替实体。

## 行为验收

1. 农业资产倍率只作用于既有“劳动 × 肥力 × NPP × 开发度”结果；无农民、低肥力、真实零 NPP、非陆地时，任何资产倍率都不能凭空产粮。
2. 农场设施与庄园设施分别提供有界加成；宿主 SettlementBlock 必须存在、启用且类型匹配，设施必须 Complete，Disabled／Destroyed 设施和废墟聚落不计。
3. 聚落内农场／庄园与独立农场／庄园都通过 SettlementData.anchor 对应真实地块，使用同一 FacilityData 计数口径；独立形态没有第二份“身份奖励”，同一设施只计一次。
4. 农田 100、灌溉渠 101 只从 BuildingSystem.GetBuildingsAtTile 的真实 isComplete 记录计数；未完工记录、其他农业类别建筑、粮仓／磨坊不得冒充生产资产。禁止用 buildingLevels[0] 的最高 tier 推断具体建筑。
5. 各资产加成和总倍率均为有限、非负并有明确上限；非法数量不得产生 NaN／Infinity。
6. EconomyManager 的首次、滚动及失效后农业缓存重算都读取同一真实资产倍率。新独立农场／庄园创建成功使缓存失效；创建失败不改变世界或缓存。
7. GameWorld 注入真实 BuildingSystem；农场／庄园既有实体工厂和存档结构不变，不升 SaveVersion。

## 验证与回归

- v16 直接编译执行真实 AgricultureYield、EconomyManager、BuildingSystem、FacilityData 和相关实体源码，覆盖有效／无效设施、两种聚落承载形态、具体完工建筑、倍率上限和实际入库。
- 新增 Unity EditMode 测试源码覆盖同一行为；真实 Test Runner 未执行前不得标记 Unity 通过。
- 复跑 v15 两项、v14、v13、v10、v9、v8、营地、SavePolicy 和 A2；全部运行追加 `verifier/runs/v16-runs.log` 及受影响历史 runs。

## 明确不宣称

- 不宣称完整农具、全部革新、运输可达性或精细土壤模型已经完成。
- 不宣称资产加成已完成长周期数值平衡；仍需自然局长跑观察口粮与城市形成。
- 独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器或发布验收。
- 无独立 reviewer 时不得写独立审查通过。
