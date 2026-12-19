# v22 验证与复核记录

## 实际验证结果

- 实货畜力最终源码验证：`DRAFT_ANIMAL_ECONOMY_CORE_CHECK_OK assertions=231 wiring=35`，退出码 0。继承 v21 的 164＋26，并新增 67 项行为断言和 9 项内容／接线检查。
- 直接编译执行真实 AgricultureProductionFactors、EconomyManager、TreasuryLedger、UnitProvisioning 及 v21 相关源码；区域共享役畜、政权隔离、国库／区域库马匹扣除、缺马零部分支出、实际支付数量装备与步行成本均运行真实实现。
- D194 后 20 个历史工程全部 exit 0：v21 `164+26`、v20 `147+23`、v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1549`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。本切片没有新增 Unity 脚本或 meta，GUID 总数不变。

## 失败与修正

- v22 首次编译失败来自新增验证程序两个 RealmData 对象初始化器误用冒号；改为字段赋值后重新编译。该失败已追加到 verifier/runs/v22-runs.log。
- 随后的孤立马轭断言预期为 1.35，实际为 1.25。核查确认夹具同时关闭了 heavyPlow，因此正确结果应连重犁覆盖加成也不生效；修正验证程序与 Unity 测试源码的预期，产品仍要求 `heavyPlow && horseCollar`，没有放宽前置或修改产品结果。
- 首轮 20 项历史回归中 v21、v20 各有一项源码接线检查失败，原因是旧断言仍锁定 `GetAgricultureInnovationMultiplier(tile, toolCoverage)` 两参数文本。只做当前签名的兼容维护，继续检查不可达不交付、不磨损及既有 toolCoverage／transport 链；20 项随后全部通过，首轮失败与成功均保留在 runs。

## 实现复核

1. AgricultureProductionFactors 从既有 TradeCenter.inventory 汇总马 20、牛 21、驴 24、骡 25、牦牛 26；非法役畜数量不形成覆盖。区域按实际可交付农业劳动共享役畜队，不能逐地块复制满额效果。
2. 马轭 105 保持农业领域、重犁 104 直接前置与 `capability:horse_collar` 定义。只有重犁和马轭均完成时，才按农具与役畜覆盖的较低者增加 0.25 有界增量；系数标记 TODO_M05，孤立马轭、无工具、无役畜、其他政权与无政权均不获得该增量。
3. EconomyManager 把同一区域工具覆盖、役畜覆盖和当前地块政权革新送入既有产量倍率。役畜本切片作为耐用实货不被农业消耗，既有工具仍只按实际使用磨损；零天数、真实不毛和不可达状态不交付。
4. TreasuryLedger 对骑马成本增加真实马 20 核验与支付。国库先核验货币、粮食和马匹再支出，避免缺马时先扣钱粮；区域库只在全部支付条件满足后扣减同一库存。UnitFunding 记录 horseGoodsId／horsesPaid，UnitProvisioning.Equip 只按实际支付数量装备，不再遍历请求数量凭空生成。
5. 骑马传令支付失败后，GameWorld 使用 `ForCourier(..., mounted: false)` 重新完整结算；步行成本无马且只计一人口粮，步行支付仍失败才令订单失败。该回退不伪造马匹，也不因缺马切断法令传播。
6. 既有四／五参数 InnovationMultiplier 调用结果不变，货币仍由 realm.treasury 与既有库存口径结算；没有新增第二畜力账本、第二库存或第二革新状态，SaveVersion 19 不变。

## 保留边界

新增及修改的 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 因账户配额不可用未启动，没有独立审查结论。本切片不新增牲畜繁育或牧场生产链，不统一处理车辆、船只和军事单位装备，不关闭灌溉／梯田水土条件、化肥实物投入、作物／畜牧／磨坊等其他接线、长周期数值平衡或货币欠账。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本切片未提交、未推送、未公开发布。
