# v27 验证与复核记录

## 实际验证结果

- 牛羊牧场最终源码验证：`LIVESTOCK_PRODUCTION_CORE_CHECK_OK assertions=508 wiring=79`，Debug 与 Release 均退出码 0。继承 v26 的 415＋67，并新增 93 项行为断言和 12 项内容／接线检查。
- 验证工程直接编译执行真实 LivestockProduction、BuildingSystem、EconomyManager、TradeCenter、TransportUnit、PackAnimalGoods 及继承源码；v27 csproj 未引用供旧工程使用的畜牧签名桩。随包 Buildings.json 与 Innovations.json 另经解析检查建筑、材料、工期、前置和 unlockRef。
- 行为验证覆盖陆地与真实完工建造、当前政权和物种革新隔离、未完工拒绝、管理容量、共享饲料、人口优先、自然与缺料死亡、单头不繁育、零／非法天数、超容量旧库存保护、仓库实际接收、屠宰原子回滚、GoodsDef 标记及区域装运不复制。
- D199 后全部 32 个历史工程 exit 0，包括 v26 `415+67`、v25 `352+58`、v24 `295+46`、v23 `262+41`、v22 `231+35`、v21 `164+26`、v20 `147+23`、v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `168+9`、v7 `175+13`，以及其余 v1–v5 工程。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1551`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。新增产品类与 Unity 测试各有独立 meta，GUID 总数较 v26 增加 2。

## 失败与修正

- 首次专项真实编译成功，但 ASSERT 353 暴露 v27 验证桩把所有整数 unlockRef 默认视为已授权，导致无革新牧场仍可建造的假阳性。桩改为不默认授权后，以 507＋79 通过；产品门禁未放宽。
- 第一轮全量历史复跑实际覆盖 32 个工程，出现 20 项失败：18 项是旧工程缺少新 LivestockProduction 类型，2 项是首轮通用命令未提供 EventQueue／MarketEmergence 各自要求的 GAMEWORLD_SRC／ECONOMY_SRC。其余 12 项通过。
- 18 项旧工程只增加不参与其历史行为断言的畜牧签名桩；v27 继续编译真实产品源码。第二轮使用各工程所需环境变量后，29 项通过，剩余 v6／v7 写死的 36 座建筑计数和 v1 的旧零交付守卫文本失败。
- v6／v7 的随包建筑预期同步为 37，包括 Unity 内容测试文本；v1 继续断言零交付不得形成财富或市场，只把守卫原文同步为既有 `caravan == null` 加强条件。第三轮 32 项全部通过。
- v26 原工程和验收文件未覆盖；v27 使用独立 Program、Stubs、LivestockProductionCoreCheck.csproj、ACCEPTANCE、REVIEW 和运行日志。所有失败、修正与成功均追加到 verifier/runs/v27-runs.log。

## 实现复核

1. 牧场是 BuildingSystem 的真实农业建筑，不是 FacilityType、 SettlementBlockKind 或单例管理器中的抽象标记。内容表与代码回退的革新、材料和工期一致；既有 ActiveBuilding 捕获／恢复无需新增字段，SaveVersion 19 不变。
2. LivestockProduction 只持有物种常量和无状态计算，不持有第二份牲畜或饲料。管理容量从真实 TileData、当前 ownerRealmId、InnovationTree 与完工 ActiveBuilding 派生；未完工、非陆地、无政权和其他政权不提供容量。
3. ProcessRegion 对牛羊管理存栏计算同一饲料覆盖，只消费区域小麦。人口消费在经济日步中先于牧场；死亡直接扣畜，新生按实际接受量入库。超容量旧存栏不删除也不参与管理，仓库满时不会形成超出接收量的新生。
4. TrySlaughter 核对物种档案与真实 GoodsDef 标记，扣畜后整批入库肉类；失败直接恢复两侧原数量及键存在状态。EconomyManager 额外以 requiredRealmId 限定当前政权，不允许同区其他政权借用牧场。
5. TransportUnit 区域装运只接受既有 PackAnimalGoods 映射，先扣区域实货再加入 animals；旧 TryConvertCargoToAnimal 不改语义。畜牧没有接入 AgricultureYield、NPP、化肥或 ProcessShelfLife。

## 保留边界

新增及修改的 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 未启动，没有独立审查结论。容量、饲料、出生、死亡和屠宰系数均为 TODO_M05 游戏抽象，不是历史或学术实测常数。本切片不包含年龄／性别、妊娠、奶毛、生皮、草地 NPP 啃食、疫病、冬季干草、屠宰场、其他物种繁育、单位卸载、运输 AI 或自动屠宰决策，不关闭长周期平衡或货币欠账。独立 .NET 检查不替代真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本切片未提交、未推送、未公开发布。
