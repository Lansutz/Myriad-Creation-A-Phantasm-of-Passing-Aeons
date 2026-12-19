# v27 牛羊牧场、真实饲料、屠宰与区域装运验收

## 范围

本版本在 v26 水力磨粉之后处理 D199 的首个畜牧闭环：以真实农业建筑“牧场”承载区域牛羊饲养与繁育，使用同一 TradeCenter.inventory 中的小麦作为饲料；屠宰实际扣畜并向同一区域入库肉类；驮畜装运直接扣减区域实货。沿用 BuildingSystem、ActiveBuilding、InnovationTree、EconomyManager、TradeCenter、GoodsDef、TransportUnit 与 PackAnimalGoods，不新增牲畜镜像账本、设施平行体系或抽象牧场标记。SaveVersion 保持 19。

## 必须满足

1. 新增牧场建筑 107，内容表与无内容目录回退一致：Agriculture、tier 1、真实建材／工期、requiredInnovation=2215。革新 2215 保留牲畜驯养 919 前置，并以 Building／107 unlockRef 指向牧场。既有建造、施工、完工、捕获／恢复和拆除路径继续承载该建筑；非陆地不得建造或提供产能。
2. 首切片只有牛 21 与羊 22进入牧场繁育结算，分别要求当前地块政权已完成牛驯化 971／羊驯化 970以及牧场管理 2215。无政权、其他政权、缺任一革新、未完工或非陆地牧场不提供产能。马、骡、骆驼等其他活畜不被默认视为可繁育，既有马匹、役畜和驮畜映射不变。
3. 每座合格完工牧场提供 100 头区域管理容量。每物种实际管理量不超过其实货库存和容量；超出容量的既有牲畜保留但不参与本次饲养、死亡或繁育，不得因调低容量被删除。
4. 饲料只来自区域小麦 0：牛、羊分别按管理存栏和实际 days 计算需求，共享同一批可用饲料与同一覆盖率，合计消耗不超过初始可用库存。人口消费先于牧场饲料；零天数、无管理存栏、无合格牧场不得消耗饲料。
5. 管理存栏按实际 days 结算自然死亡；饲料不足按缺口增加死亡。只有至少两头管理存栏且饲料覆盖大于零才产生新生，新增不得超过牧场剩余容量或区域仓库实际接收量。所有出生、死亡和饲料消耗均直接改变同一区域库存；非法天数、NaN／Infinity、负库存不得形成产出。
6. 屠宰只支持本切片有物种档案的牛、羊，并同时核对 GoodsDef.isLiving、canBeSlaughtered 与 slaughterGoodsId。每头产肉 1.0 是 TODO_M05 游戏抽象，不冒充实测历史屠宰率。整批扣除真实牲畜，产物按 slaughterGoodsId 入库；区域容量不足或任一校验失败时两侧恢复原数量，不能部分扣畜或凭空产肉。EconomyManager 公共屠宰入口另要求该区域存在当前政权的合格牧场和对应驯化革新。
7. TransportUnit 新增区域实货装运入口：仅 PackAnimalGoods 已映射的货物可转为单位 animals，成功后区域库存减少 count、单位只增加 count 只对应动物；库存不足、非驮畜、非法 count 或非法区域均原子失败。既有 TryConvertCargoToAnimal 仍只处理单位 cargo。
8. 牲畜生命周期不得接入 AgricultureYield、作物单产、NPP、化肥覆盖或水磨配方。区域 ProcessShelfLife 继续只处理 hasShelfLife 货物；本切片只给合格牧场管理存栏增加明确死亡，不借 spoilagePerDay 伪装全区域生命周期。
9. Unity 测试源码覆盖建筑内容／回退／建造、政权与革新隔离、完工门禁、饲料与繁育、死亡、容量、非法输入、屠宰原子性、日步顺序及区域装运守恒；源码存在不等于 Test Runner 已执行。
10. verifier v27 直接编译真实 LivestockProduction、BuildingSystem、EconomyManager、TradeCenter、TransportUnit、PackAnimalGoods 及 v26 相关源码，从随包 JSON 核对真实建筑与革新；继承 v26 的 415＋67 并新增内容、行为和接线检查。复跑全部历史工程与 A2，所有失败、兼容修正和成功均追加到 verifier/runs，不覆盖 v26。

## 待校准与不在本切片内

 pasture 容量、饲料需求、出生率、自然／缺料死亡率与屠宰产肉系数均标为 TODO_M05 游戏抽象，待自然局长跑校准，不伪装为学术或历史实测常数。本切片不模拟年龄／性别结构、妊娠、奶毛、生皮副产品、草地 NPP 啃食、疫病、冬季干草、屠宰场、其他物种繁育、单位卸载、完整运输 AI 或自动屠宰决策，也不关闭其余畜牧、货币和长周期欠账。独立 reviewer、真实 Unity COMPILE_OK、EditMode／PlayMode、整世界 Unity 存档往返、自然局长跑、WebGL、浏览器和发布验收仍需分别实际完成。
