# v28 验证与复核记录

## 实际验证结果

- 驮畜双向装卸最终源码验证：`PACK_ANIMAL_TRANSFER_CORE_CHECK_OK assertions=609 wiring=84`，Debug 与 Release 均退出码 0。继承 v27 的 508＋79，并新增 101 项行为断言和 5 项内容／接线检查。
- 验证工程直接编译执行真实 PackAnimalGoods、TransportUnit、TradeCenter、UnitProvisioning、TreasuryLedger 及 v27 继承源码；没有使用替代 TransportUnit 或区域库存实现。
- 行为验证覆盖八种映射逐项互逆、Exotic／非法枚举／羊拒绝、装载与部分卸载往返、混种相对顺序、单位 cargo 不复制、实际持有量、空列表、总容量、设施分类容量、NaN／Infinity 容量及非法目标库存原子失败。
- 当前磁盘实际 33 个历史工程最终全部 exit 0，包括 v27 `508+79`、v26 `415+67`、v25 `352+58`、v24 `295+46`、v23 `262+41`、v22 `231+35`、v21 `164+26`、v20 `147+23`、v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `168+9`、v7 `175+13`，以及其余 v1–v5 工程。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1551`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。本轮只修改既有源码和测试，没有新增 Unity 产品类或 meta，GUID 总数不变。

## 失败、超时与修正

- 首轮 v28 Debug 真实编译和运行直接通过，结果 609＋84；Release 随后以相同结果通过。
- 首轮全量历史回归在 300 秒工具时限处中断，没有返回整体退出码。落盘证据含 31 个项目段和 30 个逐项退出码：28 项通过，EventQueue／MarketEmergence 因命令把目录传给要求具体文件路径的旧检查而失败，StorageReadModel 中断，AnnualClimate／CoinageCaravan 尚未启动。该运行未被记为通过。
- 使用真实 GameWorld.Core.cs 与 EconomyManager.cs 文件路径补跑上述五项，全部通过。没有修改产品断言或旧工程行为断言。
- 第一次完整 `--no-build` 复跑实际执行 33 项且全部通过，但汇总门禁仍要求旧计数 32，因此整体 exit 1。审计确认当前历史工程总数为 33；旧 v27 最终日志只有 31 个项目段却写 `count=32`，并缺 CampStorage 与 v27 自身项目段。旧日志和文档保持原样，本轮以实际 33 项重新执行并取得 `D200_HISTORICAL_REGRESSIONS count=33 failures=0`、exit 0。
- v27 原目录和运行日志未覆盖；v28 使用独立 Program、Stubs、PackAnimalTransferCoreCheck.csproj、ACCEPTANCE、REVIEW 和运行日志。所有失败、超时、补跑、计数修正与成功均追加到 verifier/runs/v28-runs.log。

## 实现复核

1. PackAnimalGoods 的反向表只接受八种既有具体驮畜，与正向表逐项互逆；Exotic 和非法枚举返回 false 且货号为 -1，羊没有被提升为驮畜。
2. TryUnloadAnimalToRegion 先核对区域、单位列表、正整数数量、实际持有量、目标既有库存和实际容量。入库使用同一 TradeCenter.inventory；其他货物、单位 cargo 和其他动物物种不参与写入。
3. AddGoodsReturningAccepted 可能部分接收，因此卸载入口对实际接收量再做整批复核。失败恢复目标货物原值和键存在状态，单位动物尚未移除；成功后 Remove 只移除等量同种动物并保持其余动物顺序。
4. 区域装载新增 animals 空列表前置校验，仍先扣真实区域库存再加入单位动物；既有 TryConvertCargoToAnimal 未改语义。总容量和设施分类容量均由 TradeCenter 既有方法决定，没有平行容量公式。
5. TreasuryLedger、UnitProvisioningCost、UnitFunding 和 UnitProvisioning 未修改。既有马匹支付与装备测试随继承套件通过；本轮没有添加通用驮畜支付字段。TransportUnitSaveData 继续序列化既有 animals 整数数组，SaveVersion 19 不变。

## 保留边界

新增及修改的 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 未启动，没有独立审查结论。本轮不包含通用驮畜采购／支付、多物种补给清单、车辆／船只实货支付、装卸 UI、运输 AI 或其他畜牧生命周期，也不关闭长周期平衡、货币和其余架构欠账。独立 .NET 检查不替代真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本切片未提交、未推送、未公开发布。
