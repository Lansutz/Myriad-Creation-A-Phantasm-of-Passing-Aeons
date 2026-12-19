# v7 聚落仓储读数、拆除对账与主链接线验收

## 继承与新增范围

- 继承 v6 的真实建材开工、仓储实体完工与升级、分类容量、施工持久化、金库部分入库和税收守恒标准，不覆盖 v6 文件与运行轨迹。
- 聚落 SettlementMarket 是本地非国库实货总库存；区域 TradeCenter 是另一库存并按食物、盐、普通货物分类。两者不得直接互换容量，但必须从同一批真实建筑定义与有效宿主派生。
- World 通过 `Func<SettlementBlock,float>` 接收模拟层定义容量，不新增 World → Content／Simulation 依赖；未提供定义回调的旧式块树世界保留原兼容读数。
- 多座本地食物、盐、普通货物仓储合计容量；国库金库、失效设施、毁损设施、未完工设施和禁用宿主不计。区域临时基线不得重复计入聚落实体容量。
- 已切换到真实定义的仓储全部失效后容量为零，不得由旧公式复活；刷新或形成市场只改容量，不裁剪既有超装库存。
- 拆除建筑后重算对应 `TileData.buildingLevels`；升级前置历史记录和已移除实体不得留下虚假等级。
- `realm.treasury` 继续是抽象货币支付余额唯一真源，TreasuryVault 只存实物储备；删除会把两者强制镜像的零调用对账方法，最后金库失效后实物容量仍按既定设计归零，不回退无限容量。
- Unity 测试源码补充主 SaveSystem 施工记录往返、有钱但缺真实建材不立项、多宿主与失效容量读数；这些源码接线不等同于 Unity 已执行通过。

## 验证边界

- StorageReadModel 直接编译执行真实 SettlementEconomy、BuildingSystem、EconomyManager、TradeCenter、TreasuryVault、TaxCollectionSystem 与相关定义源码；Unity 和未施工外部世界依赖使用最小桩。
- v7 运行追加到 runs/v7-runs.log，包括失败；历史 v1–v6 轨迹保持原样。
- 本版本不冒充 Unity COMPILE_OK、EditMode／PlayMode、WebGL、浏览器或发布结果。
