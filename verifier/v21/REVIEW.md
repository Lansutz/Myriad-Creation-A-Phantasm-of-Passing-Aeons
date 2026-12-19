# v21 验证与复核记录

## 实际验证结果

- 三圃制最终源码验证：`THREE_FIELD_INNOVATION_CORE_CHECK_OK assertions=164 wiring=26`，退出码 0。继承 v20 的 147＋23，并新增 17 项行为／内容／接线断言和 3 项接线计数。
- 直接编译执行真实 AgricultureProductionFactors、EconomyManager 及 v20 相关源码；轮作前置、三圃单次增量、政权隔离、真实区域生产与库存均运行真实实现。
- D193 后 19 个历史工程全部 exit 0：v20 `147+23`、v19 `106+16`、v18 `72+12`、v17 `295+40`、v16 `35+6`、v15 气候 `105+7`、v15 缓存 `17+3`、v14 `113+26`、v13 `258+36`、v12 `157+21`、v11 `121+15`、v10 `63+18`、v9 `81+12`、v8 `1055+14`、v6 `167+9`、v7 `174+13`、营地仓储 2215、采集营地 2214、SavePolicy 655。
- 架构复跑：`A2_VERIFY_OK files=15 asmdefs=19 guids=1549`，`A2_DIRECTION_OK Core<-World<-Simulation; UI Contracts; Save.Runtime Core+Save.Contracts`。本切片没有新增 Unity 脚本或 meta，GUID 总数不变。

## 失败与修正

- v21 首轮在政权隔离断言失败：预期两块地产量为 `5.58144`，实际为 `6.2016`。核查确认继承 InnovationTree 验证桩用单一全局 `_owned`，HasInnovation 忽略 realmId，导致两个测试政权共享同一组完成标记；真实 EconomyManager 已按 tile.ownerRealmId 查询。
- 只把 v21 验证桩改为按 realmId 分组，并让孤立三圃夹具显式授予 realm 3；产品行为断言没有放宽。修正后 v21 通过 164＋26，首轮失败和修正后成功均保留在 verifier/runs/v21-runs.log。

## 实现复核

1. AgricultureProductionFactors 新增 ThreeFieldInnovationId=103 和 0.15 增量，系数标记 TODO_M05，待自然局长跑校准。
2. InnovationMultiplier 保留原四参数调用的结果，新增可选 threeField 输入；只有 `cropRotation && threeField` 才增加三圃增量。休耕与轮作是前置演进，不再各自重复包装为独立全加成，孤立三圃标记不绕过轮作。
3. EconomyManager 读取当前地块 ownerRealmId 的真实 HasInnovation(103)，把结果送入同一农业倍率。无政权、无革新树和其他政权保持中性；不新增第二革新状态或产量公式。
4. 三圃只放大既有劳动—土地—资产—工具产量，真实不毛、零天数和不可达状态仍沿用 v18／v20 的零交付与零磨损约束；同一 TradeCenter.inventory[0]、工具覆盖和运输倍率不变。
5. 内容检查确认 103 属于农业领域、直接前置为 102，并提供 `capability:three_field_system`。AgricultureYieldTests 新增前置、单次增量及组合 Unity 测试源码。

## 保留边界

新增 Unity 测试源码尚未由真实 Test Runner 执行；独立 reviewer 因账户配额不可用未启动，没有独立审查结论。本切片只关闭三圃制 103 未进入既有农业产量的问题，不关闭马轭畜力、灌溉／梯田水土条件、化肥实物投入、作物／畜牧／磨坊等其他接线、长周期数值平衡或货币欠账。独立 .NET 检查不替代 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器或发布验收。本轮未提交、未推送、未公开发布。
