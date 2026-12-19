using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>
    /// 市场/仓储守恒与城市缺粮后果回归：对应审计 C 的 P1-2（部分入账丢货、商队货物蒸发）与 P1-3（缺粮无后果）。
    /// </summary>
    public class EconomyConservationTests
    {
        private static Dictionary<int, GoodsDef> DefaultGoods()
        {
            return new Dictionary<int, GoodsDef>
            {
                {
                    0, new GoodsDef
                    {
                        goodsId = 0,
                        goodsName = "粮食",
                        category = GameEnums.GoodsCategory.Food,
                        baseValue = 1f,
                        weight = 0.1f,
                        edible = true
                    }
                },
                {
                    3, new GoodsDef
                    {
                        goodsId = 3,
                        goodsName = "盐",
                        category = GameEnums.GoodsCategory.Food,
                        baseValue = 3f,
                        weight = 0.05f
                    }
                },
                {
                    1, new GoodsDef
                    {
                        goodsId = 1,
                        goodsName = "肉类",
                        category = GameEnums.GoodsCategory.Food,
                        baseValue = 2f,
                        weight = 0.2f,
                        edible = true
                    }
                }
            };
        }

        private static EconomyManager NewEconomy(TileData[] tiles, Dictionary<int, TradeCenter> centers)
        {
            return new EconomyManager(tiles, centers, DefaultGoods(), new CurrencySystem(), new TaxSystem());
        }

        // ---------- 1. TradeCenter.AddGoods 部分入账语义 ----------

        [Test]
        public void TradeCenter_PartialStorage_ReturnsActuallyAcceptedAmount()
        {
            var center = new TradeCenter { inventoryCapacity = 100f };

            float accepted = center.AddGoodsReturningAccepted(0, 150f);

            Assert.AreEqual(100f, accepted, 0.001f, "容量 100 时 150 只能实际入库 100");
            Assert.AreEqual(100f, center.GetTotalInventory(), 0.001f, "总库存应等于容量上限，不得超容");
            Assert.AreEqual(100f, center.inventory.GetValueOrDefault(0), 0.001f, "0 号粮食是合法 id，入账应记在 0 号上");
        }

        [Test]
        public void TradeCenter_BoolAddGoods_KeepsWholeOrderContract()
        {
            var center = new TradeCenter { inventoryCapacity = 100f };

            Assert.IsTrue(center.AddGoods(0, 60f), "整单入库应返回 true");
            Assert.IsFalse(center.AddGoods(0, 60f), "部分入库保持旧契约：返回 false（但已收下的部分仍在库里）");
            Assert.AreEqual(100f, center.GetTotalInventory(), 0.001f, "返回 false 时也只收下剩余容量，不得超容");
        }

        [Test]
        public void TradeCenter_MutationsRejectInvalidAmounts_WithoutCreatingOrRemovingStock()
        {
            var center = new TradeCenter { inventoryCapacity = 100f };
            center.inventory[0] = 10f;
            Assert.AreEqual(0f, center.AddGoodsReturningAccepted(0, float.NaN));
            Assert.AreEqual(0f, center.AddGoodsReturningAccepted(0, float.PositiveInfinity));
            Assert.AreEqual(0f, center.AddGoodsReturningAccepted(0, -2f));
            Assert.IsFalse(center.RemoveGoods(0, float.NaN));
            Assert.IsFalse(center.RemoveGoods(0, -2f), "负扣减不得变成入库");
            Assert.AreEqual(10f, center.inventory[0]);

            center.inventory[1] = float.NaN;
            Assert.AreEqual(0f, center.AddGoodsReturningAccepted(1, 1f));
            Assert.IsFalse(center.RemoveGoods(1, 1f));
            Assert.IsTrue(float.IsNaN(center.inventory[1]));
        }

        [Test]
        public void ShelfLife_UsesShelfLifeDays_PerDay()
        {
            var goods = DefaultGoods();
            goods[1] = new GoodsDef
            {
                goodsId = 1,
                goodsName = "肉类",
                category = GameEnums.GoodsCategory.Food,
                baseValue = 2f,
                weight = 0.15f,
                hasShelfLife = true,
                shelfLifeDays = 10f
            };
            var tiles = new TileData[16];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = new TileData { tileIndex = i, exists = true, isLand = true, regionId = 0, buildingLevels = new int[6] };
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 1000f };
            center.inventory[1] = 100f;
            var centers = new Dictionary<int, TradeCenter> { { 0, center } };
            var economy = new EconomyManager(tiles, centers, goods, new CurrencySystem(), new TaxSystem());

            economy.DailyTick();

            Assert.AreEqual(90f, center.inventory[1], 0.01f, "shelfLifeDays=10 时每日应损耗 10%");
        }

        [Test]
        public void CaravanShelfLife_LegacyRestoreConservesLossAndUsesActualDays()
        {
            var goods = DefaultGoods();
            goods[1].hasShelfLife = true;
            goods[1].shelfLifeDays = 10f;
            var source = new EconomyManager(new TileData[0], new Dictionary<int, TradeCenter>(),
                goods, new CurrencySystem(), new TaxSystem());
            var caravan = new Caravan { caravanId = 71, fromRegionId = 0, toRegionId = 1 };
            caravan.cargo[1] = 100f;
            caravan.cargo[0] = 5f;
            source.RegisterCaravan(caravan);
            var restored = new EconomyManager(new TileData[0], new Dictionary<int, TradeCenter>(),
                goods, new CurrencySystem(), new TaxSystem());
            restored.RestoreCaravans(source.CaptureCaravans(), source.NextCaravanId);

            float lost = restored.ProcessCaravanShelfLife(2f);

            Caravan loaded = restored.GetActiveCaravans()[0];
            Assert.AreEqual(81f, loaded.cargo[1], 0.001f, "旧商队 DTO 恢复后按实际两天连续衰减");
            Assert.AreEqual(5f, loaded.cargo[0], 0.001f, "无保质期货物不衰减");
            Assert.AreEqual(19f, lost, 0.001f, "报告损失必须等于原量减剩余量");
            Assert.AreEqual(105f, loaded.cargo[1] + loaded.cargo[0] + lost, 0.001f, "商队货物与损失守恒");
        }

        [Test]
        public void CaravanShelfLife_DailyTickDoesNotDecayDeliveredCargoTwice()
        {
            var tiles = new TileData[64];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = new TileData { tileIndex = i, regionId = i / 16, buildingLevels = new int[6] };
            var goods = DefaultGoods();
            goods[1].hasShelfLife = true;
            goods[1].shelfLifeDays = 10f;
            var origin = new TradeCenter { regionId = 0, inventoryCapacity = 1000f };
            var destination = new TradeCenter { regionId = 1, inventoryCapacity = 1000f };
            origin.tradeRoutes.Add(new TradeRoute
            {
                fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f,
                nodeTileIndices = new List<int> { 0, 1 }
            });
            var economy = new EconomyManager(tiles,
                new Dictionary<int, TradeCenter> { { 0, origin }, { 1, destination } },
                goods, new CurrencySystem(), new TaxSystem());
            var caravan = new Caravan
            {
                caravanId = 72, fromRegionId = 0, toRegionId = 1,
                currentNodeIndex = 1, isMoving = false
            };
            caravan.cargo[1] = 100f;
            economy.RegisterCaravan(caravan);

            economy.DailyTick(2, 100);

            Assert.AreEqual(0, economy.GetActiveCaravans().Count, "到货商队已经卸货退役");
            Assert.AreEqual(81f, destination.inventory.GetValueOrDefault(1), 0.001f,
                "到货只走区域两天衰减；若在途和区域重复计算会错误变成 72.9");
            Assert.AreEqual(0f, origin.inventory.GetValueOrDefault(1), 0.001f, "来源区域不得复制货物");
        }

        [Test]
        public void EnsureTradeRoutes_CreatesRouteFromSurplusToDeficit()
        {
            var tiles = new TileData[32];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = new TileData { tileIndex = i, exists = true, isLand = true, passable = true, regionId = i / 16, buildingLevels = new int[6] };
            var origin = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 1000f };
            var target = new TradeCenter { regionId = 1, centerTileIndex = 16, inventoryCapacity = 1000f };
            origin.localSupply[0] = 100f;
            origin.localDemand[0] = 0f;
            target.localSupply[0] = 0f;
            target.localDemand[0] = 100f;
            var centers = new Dictionary<int, TradeCenter> { { 0, origin }, { 1, target } };
            var economy = new EconomyManager(tiles, centers, DefaultGoods(), new CurrencySystem(), new TaxSystem());

            Assert.Greater(economy.EnsureTradeRoutes(), 0, "供需差应创建路线");
            Assert.AreEqual(1, origin.tradeRoutes.Count, "出向路线数");
            Assert.AreEqual(1, origin.tradeRoutes[0].toRegionId, "路线方向");
            Assert.Greater(origin.tradeRoutes[0].nodeTileIndices.Count, 2, "新商路必须包含真实中间节点");
            Assert.IsTrue(TradeRoutePathfinding.IsUsablePath(tiles, 128,
                origin.tradeRoutes[0], 0, 16), "首尾与每个中间节点都必须真实可通行");
        }

        [Test]
        public void TradeRoutePathfinding_DetoursAroundImpassableAndRejectsIsolatedTarget()
        {
            var tiles = new TileData[25];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = new TileData { tileIndex = i, exists = true, isLand = true, passable = true };
            tiles[1].passable = false;
            tiles[6].passable = false;

            Assert.IsTrue(TradeRoutePathfinding.TryFindPath(tiles, 5, 0, 4,
                out var path, out var mode), "存在绕行时必须找到路线");
            Assert.AreEqual(MyriadCreation.World.Hydrology.TransportMode.Land, mode);
            CollectionAssert.DoesNotContain(1, path);
            CollectionAssert.DoesNotContain(6, path);
            Assert.IsTrue(path.Count > 5, "不能穿过障碍走原直线");

            tiles[3].passable = false;
            tiles[8].passable = false;
            tiles[9].passable = false;
            Assert.IsFalse(TradeRoutePathfinding.TryFindPath(tiles, 5, 0, 4,
                out _, out _), "目标全部入口不可通行时不得瞬移到终点");
        }

        [Test]
        public void TradeRoutePathfinding_WaterPathHasRealNodes()
        {
            var tiles = new TileData[5];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = new TileData { tileIndex = i, exists = true, isLand = true, passable = true };
            for (int i = 1; i <= 3; i++)
                tiles[i] = new TileData { tileIndex = i, exists = true, isLand = false,
                    oceanTier = GameEnums.OceanTier.DeepSea };

            Assert.IsTrue(TradeRoutePathfinding.TryFindPath(tiles, 5, 0, 4,
                out var path, out var mode));
            Assert.AreEqual(MyriadCreation.World.Hydrology.TransportMode.Sea, mode);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, path);
            Assert.IsTrue(TradeRoutePathfinding.IsUsablePath(tiles, 5,
                new TradeRoute { transportMode = mode, nodeTileIndices = path }, 0, 4));
        }

        [Test]
        public void EnsureTradeRoutes_RepairsLegacyPathWithoutResettingCaravan()
        {
            var tiles = new TileData[32];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = new TileData { tileIndex = i, exists = true, isLand = true, passable = true,
                    regionId = i / 16, buildingLevels = new int[6] };
            var origin = new TradeCenter { regionId = 0, centerTileIndex = 0 };
            var target = new TradeCenter { regionId = 1, centerTileIndex = 7 };
            origin.tradeRoutes.Add(new TradeRoute
            {
                fromRegionId = 0, toRegionId = 1, nodeTileIndices = new List<int> { 0, 7 }
            });
            var economy = new EconomyManager(tiles,
                new Dictionary<int, TradeCenter> { [0] = origin, [1] = target },
                DefaultGoods(), new CurrencySystem(), new TaxSystem(), mapWidth: 8);
            var caravan = new Caravan
            {
                caravanId = 88, fromRegionId = 0, toRegionId = 1, toSettlementId = 42,
                currentNodeIndex = 1, moveProgress = 0.4f
            };
            caravan.cargo[0] = 25f;
            economy.RegisterCaravan(caravan);

            economy.EnsureTradeRoutes();

            Assert.Greater(origin.tradeRoutes[0].nodeTileIndices.Count, 2);
            Assert.AreEqual(88, caravan.caravanId);
            Assert.AreEqual(42, caravan.toSettlementId);
            Assert.AreEqual(25f, caravan.cargo[0]);
            Assert.AreEqual(0.4f, caravan.moveProgress, 0.0001f);
            Assert.AreEqual(origin.tradeRoutes[0].nodeTileIndices.Count - 1,
                caravan.currentNodeIndex, "旧二节点的末段进度映射到新路径末段，不重置回起点");
        }

        // ---------- 2. 商队结算守恒 ----------

        [Test]
        public void CaravanArrival_ConservesGoods_WhenDestinationStorageIsFull()
        {
            var source = new TradeCenter { regionId = 0, inventoryCapacity = 1000f };
            source.inventory[0] = 150f;
            var cargo = new Dictionary<int, float>();
            Assert.IsTrue(source.RemoveGoods(0, 150f), "发车时来源库应全额扣减");
            cargo[0] = 150f;

            var destination = new TradeCenter { regionId = 1, inventoryCapacity = 100f };
            float accepted = EconomyManager.DeliverCargo(destination, cargo);

            Assert.AreEqual(100f, accepted, 0.001f, "目的地只装得下 100");
            Assert.AreEqual(100f, destination.GetTotalInventory(), 0.001f);
            Assert.IsTrue(cargo.ContainsKey(0), "装不下的部分必须留在商队 cargo");
            Assert.AreEqual(50f, cargo[0], 0.001f, "剩余 50 不得蒸发");
            Assert.AreEqual(150f, destination.GetTotalInventory() + cargo[0], 0.001f,
                "守恒：来源扣减 150 = 入库 100 + 商队剩余 50");

            destination.inventoryCapacity = 200f;
            float acceptedAgain = EconomyManager.DeliverCargo(destination, cargo);
            Assert.AreEqual(50f, acceptedAgain, 0.001f, "容量腾出后剩余货物应可继续入库");
            Assert.AreEqual(150f, destination.GetTotalInventory(), 0.001f);
            Assert.AreEqual(0, cargo.Count, "全部入库后 cargo 应清空");
        }

        [Test]
        public void CaravanLoss_ReturnsCargoToOrigin_AndReportsUnstorableAsLoss()
        {
            var origin = new TradeCenter { regionId = 0, inventoryCapacity = 100f };
            origin.inventory[0] = 90f; // 只剩 10 的容量
            var economy = NewEconomy(
                new TileData[0],
                new Dictionary<int, TradeCenter> { { 0, origin } });
            var caravan = new Caravan { caravanId = 7, fromRegionId = 0, toRegionId = 1 };
            caravan.cargo[0] = 50f;

            float lost = economy.ReturnCaravanCargo(caravan, "贸易路线不存在");

            Assert.AreEqual(100f, origin.inventory.GetValueOrDefault(0), 0.001f, "能装下的 10 应退回起点区域库");
            Assert.AreEqual(40f, lost, 0.001f, "装不下的 40 必须明确记为损失，不得静默消失");
            Assert.AreEqual(0, caravan.cargo.Count, "商队被移除后 cargo 应清空（已退回或已记损失）");
        }

        [Test]
        public void CaravanLoss_FallsBackToNearestCenter_WhenOriginMissing()
        {
            var nearest = new TradeCenter { regionId = 1, inventoryCapacity = 1000f };
            var economy = NewEconomy(
                new TileData[0],
                new Dictionary<int, TradeCenter> { { 1, nearest } });
            var caravan = new Caravan { caravanId = 9, fromRegionId = 0, toRegionId = 2 };
            caravan.cargo[0] = 30f;

            float lost = economy.ReturnCaravanCargo(caravan, "起点区域库不存在");

            Assert.AreEqual(0f, lost, 0.001f, "起点缺失时应退回最近可用区域库，不应记损失");
            Assert.AreEqual(30f, nearest.inventory.GetValueOrDefault(0), 0.001f, "在途货物应落到最近区域库");
        }

        [Test]
        public void CaravanStuck_RetiresAfterGraceDays_AndLossIsReported()
        {
            // 目的地仓库被塞满（无入库空间），商队到货后应进入滞留计时，宽限期满退役且货物可追踪（退回区域库）
            var origin = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            var destination = new TradeCenter { regionId = 1, inventoryCapacity = 10000f };
            destination.inventory[99] = 10000f;
            origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1 });
            var economy = NewEconomy(
                new TileData[0],
                new Dictionary<int, TradeCenter> { { 0, origin }, { 1, destination } });
            var caravan = new Caravan { caravanId = 7, fromRegionId = 0, toRegionId = 1, isMoving = false };
            caravan.cargo[0] = 50f;
            economy.RegisterCaravan(caravan);

            for (int day = 0; day < 4; day++)
            {
                economy.DailyTick();
            }

            Assert.AreEqual(1, economy.GetActiveCaravans().Count, "退役宽限期内商队应仍在等待入库");
            Assert.AreEqual(50f, caravan.cargo[0], 0.001f, "等待入库期间货物不得蒸发");
            Assert.AreEqual(0f, origin.inventory.GetValueOrDefault(0), 0.001f, "退役前货物不应提前退回");

            economy.DailyTick(); // 第 5 天：连续无法入库 → 退役

            Assert.AreEqual(0, economy.GetActiveCaravans().Count, "连续 5 天无法入库必须退役商队，避免永久占位阻塞发车");
            Assert.AreEqual(0, caravan.cargo.Count, "退役后 cargo 应清空（退回区域库或明确记损失）");
            Assert.AreEqual(50f, origin.inventory.GetValueOrDefault(0), 0.001f, "在途货物应退回起点区域库，不得蒸发");
            Assert.AreEqual(10050f, origin.GetTotalInventory() + destination.GetTotalInventory(), 0.001f,
                "退役后总量守恒：区域库 50 + 目的地 10000 = 出发前 10000 + 在途 50");
        }

        [Test]
        public void CaravanPersistence_PreservesCargoRouteProgressAndStuckDays()
        {
            var origin = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            var destination = new TradeCenter { regionId = 1, inventoryCapacity = 10000f };
            destination.inventory[99] = 10000f;
            origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1 });
            var source = NewEconomy(new TileData[0], new Dictionary<int, TradeCenter> { { 0, origin }, { 1, destination } });
            var caravan = new Caravan
            {
                caravanId = 7,
                fromRegionId = 0,
                toRegionId = 1,
                currentNodeIndex = 2,
                capacity = 333f,
                speed = 1.75f,
                isMoving = false,
                transportMode = MyriadCreation.World.Hydrology.TransportMode.Sea,
                moveProgress = 0.375f
            };
            caravan.cargo[0] = 50f;
            source.RegisterCaravan(caravan);
            source.MoveCaravans(); // 第一次无法入库，stuckDays=1

            var saved = source.CaptureCaravans();
            var restored = NewEconomy(new TileData[0], new Dictionary<int, TradeCenter> { { 0, origin }, { 1, destination } });
            restored.RestoreCaravans(saved, source.NextCaravanId);

            CaravanSaveData loaded = restored.CaptureCaravans()[0];
            Assert.AreEqual(7, loaded.caravanId);
            Assert.AreEqual(2, loaded.currentNodeIndex);
            Assert.AreEqual(333f, loaded.capacity, 0.001f);
            Assert.AreEqual(1.75f, loaded.speed, 0.001f);
            Assert.AreEqual(MyriadCreation.World.Hydrology.TransportMode.Sea, loaded.transportMode);
            Assert.AreEqual(0.375f, loaded.moveProgress, 0.001f);
            Assert.AreEqual(1, loaded.stuckDays, "到货滞留天数必须入档，不能重置宽限期");
            Assert.AreEqual(50f, loaded.cargo[0].amount, 0.001f, "在途货物必须守恒");
            Assert.AreEqual(8, restored.NextCaravanId, "下一商队 ID 不得回退");

            for (int day = 2; day <= 4; day++) restored.MoveCaravans();
            Assert.AreEqual(1, restored.GetActiveCaravans().Count, "恢复后的第 2–4 个滞留日仍应在宽限期内");
            restored.MoveCaravans();
            Assert.AreEqual(0, restored.GetActiveCaravans().Count, "累计第 5 个滞留日应按原规则退役");
            Assert.AreEqual(50f, origin.inventory.GetValueOrDefault(0), 0.001f, "恢复后的退役仍须退回真实货物");
        }

        [Test]
        public void InitiateTrades_RespectsCaravanCap()
        {
            // 场景 1：已有 19 支商队 → 只能再发 1 支；两条路线共 2 次发车机会，循环内复查必须拦住第 21 支
            var origin = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            origin.inventory[0] = 1000f;
            origin.localSupply[0] = 1f; // 有可供货物，且产地库存 > 发车门槛
            var destination = new TradeCenter { regionId = 1, inventoryCapacity = 10000f };
            origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f });
            origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f });
            var economy = NewEconomy(
                new TileData[0],
                new Dictionary<int, TradeCenter> { { 0, origin }, { 1, destination } });
            for (int i = 0; i < 19; i++)
            {
                economy.RegisterCaravan(new Caravan { caravanId = -1 - i });
            }

            economy.InitiateTrades();

            Assert.AreEqual(20, economy.GetActiveCaravans().Count, "上限内只能再发 1 车，循环内复查必须拦住第 21 车");
            Assert.AreEqual(900f, origin.inventory.GetValueOrDefault(0), 0.001f, "只应扣 1 车货（100），第二车不得发出");

            // 场景 2：已达上限 → 一支也不发
            var origin2 = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            origin2.inventory[0] = 1000f;
            origin2.localSupply[0] = 1f;
            var destination2 = new TradeCenter { regionId = 1, inventoryCapacity = 10000f };
            origin2.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f });
            var economy2 = NewEconomy(
                new TileData[0],
                new Dictionary<int, TradeCenter> { { 0, origin2 }, { 1, destination2 } });
            for (int i = 0; i < 20; i++)
            {
                economy2.RegisterCaravan(new Caravan { caravanId = -100 - i });
            }

            economy2.InitiateTrades();

            Assert.AreEqual(20, economy2.GetActiveCaravans().Count, "已达上限时不得再发车");
            Assert.AreEqual(1000f, origin2.inventory.GetValueOrDefault(0), 0.001f, "已达上限时不得扣货发车");
        }

        [Test]
        public void InitiateTrades_SkipsDispatchWhenDestinationIsFull()
        {
            // 目的地满仓：发车前容量预检应跳过该路线——不发车、不占商队名额、不扣货源
            var origin = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            origin.inventory[0] = 1000f;
            origin.localSupply[0] = 1f;
            var destination = new TradeCenter { regionId = 1, inventoryCapacity = 100f };
            destination.inventory[99] = 100f; // 目的地已满仓（可用容量 0）
            origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f });
            var economy = NewEconomy(
                new TileData[0],
                new Dictionary<int, TradeCenter> { { 0, origin }, { 1, destination } });
            economy.RegisterCaravan(new Caravan { caravanId = -1 });
            economy.RegisterCaravan(new Caravan { caravanId = -2 });

            economy.InitiateTrades();

            Assert.AreEqual(2, economy.GetActiveCaravans().Count, "目的地满仓时不得发车，active 数不变（不占商队名额）");
            Assert.AreEqual(1000f, origin.inventory.GetValueOrDefault(0), 0.001f, "容量预检失败时不得扣发货源");

            destination.inventory[99] = 0f; // 腾出容量
            economy.InitiateTrades();

            Assert.AreEqual(3, economy.GetActiveCaravans().Count, "目的地有余量后应恢复发车");
            Assert.AreEqual(900f, origin.inventory.GetValueOrDefault(0), 0.001f, "恢复发车应只扣 1 车货（100）");
        }

        // ---------- 3. 城市缺粮后果 ----------

        /// <summary>
        /// 贫瘠地块上的城市：fertility=0 表示本地无法耕作，粮食只能靠库存/贸易输入。
        /// 若给肥力，P3.0 农业产出会自给，这组“缺粮后果”用例就失去前提。
        /// </summary>
        private static TileData[] NewSingleCityWorld()
        {
            return new[]
            {
                new TileData
                {
                    exists = true,
                    isLand = true,
                    regionId = 0,
                    tileIndex = 0,
                    stability = 60f,
                    order = 40f,
                    fertility = 0f,
                    development = 1f,
                    buildingLevels = new int[2],
                    populationBlocks = new List<PopulationBlock>
                    {
                        new PopulationBlock { count = 100f, socialClass = GameEnums.SocialClass.Peasant }
                    }
                }
            };
        }

        [Test]
        public void CityWithoutFood_GetsFamineConsequences_OnDailyTick()
        {
            TileData[] tiles = NewSingleCityWorld();
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            var economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            economy.DailyTick();

            Assert.Less(tiles[0].stability, 60f, "缺粮必须让稳定度下降");
            Assert.Less(tiles[0].order, 40f, "缺粮必须让秩序下降");
            Assert.AreEqual(100f, tiles[0].populationBlocks[0].count, 0.001f,
                "口径 a：人口惩罚归 GameWorld Famine 事件，本系统轻罚不得再扣人口");
            Assert.AreEqual(0f, center.GetTotalInventory(), 0.001f, "缺粮时不得凭空产生库存");
        }

        [Test]
        public void CityWithFood_DoesNotGetFamineConsequences_OnDailyTick()
        {
            TileData[] tiles = NewSingleCityWorld();
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            center.inventory[0] = 100f;
            var economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            economy.DailyTick();

            Assert.AreEqual(60f, tiles[0].stability, 0.001f, "有粮时不应扣稳定度");
            Assert.AreEqual(40f, tiles[0].order, 0.001f, "有粮时不应扣秩序");
            Assert.AreEqual(100f, tiles[0].populationBlocks[0].count, 0.001f, "有粮时人口不应减少");
            Assert.AreEqual(99f, center.inventory.GetValueOrDefault(0), 0.001f, "有粮时应正常扣掉当日口粮（100 人 * 0.01）");
        }

        [Test]
        public void CityWithHalfDayFood_ConsumesRemainingBeforeFaminePenalty()
        {
            // 库存为日需的 40%：必须先吃光剩余库存再罚，否则库存会永远卡在 0<stock<need
            TileData[] tiles = NewSingleCityWorld();
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            center.inventory[0] = 0.4f; // 日需 = 100 * 0.01 = 1.0
            var economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            economy.DailyTick();

            Assert.AreEqual(0f, center.inventory.GetValueOrDefault(0), 0.001f, "库存不足日需时应先吃光剩余库存（避免死循环）");
            Assert.AreEqual(59.8f, tiles[0].stability, 0.001f, "半日饥荒应触发轻量稳定度惩罚（−0.2）");
            Assert.AreEqual(39.9f, tiles[0].order, 0.001f, "半日饥荒应触发轻量秩序惩罚（−0.1）");
            Assert.AreEqual(100f, tiles[0].populationBlocks[0].count, 0.001f, "口径 a：缺粮轻罚只动稳定度/秩序，人口归 GameWorld Famine 事件");

            economy.DailyTick();

            Assert.AreEqual(0f, center.inventory.GetValueOrDefault(0), 0.001f, "次日仍无粮，库存不得卡在部分值");
            Assert.Less(tiles[0].stability, 59.8f, "持续缺粮应继续轻量惩罚");
        }

        [Test]
        public void CityWithOnlyMeat_DoesNotStarve()
        {
            TileData[] tiles = NewSingleCityWorld();
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            center.inventory[1] = 100f;
            var economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            economy.DailyTick();

            Assert.AreEqual(60f, tiles[0].stability, 0.001f, "肉也是口粮：只有肉库存不应触发饥荒");
            Assert.AreEqual(99f, center.inventory.GetValueOrDefault(1), 0.001f, "应按营养当量吃掉 1 单位肉");
        }

        [Test]
        public void Salt_IsNotEdible()
        {
            TileData[] tiles = NewSingleCityWorld();
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            center.inventory[3] = 100f;
            var economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            economy.DailyTick();

            Assert.Less(tiles[0].stability, 60f, "盐不能充饥：满仓盐也必须进入饥荒分支");
            Assert.AreEqual(99.8f, center.inventory.GetValueOrDefault(3), 0.001f, "盐只按日耗被取用（100 人 × 0.002），不作为口粮抵扣");
        }

        [Test]
        public void WildlifeHarvest_ProducesMeatAndReducesHerd()
        {
            var tile = new TileData
            {
                exists = true,
                isLand = true,
                regionId = 0,
                tileIndex = 0,
                stability = 60f,
                order = 40f,
                fertility = 0f,
                npp = 0.6f,
                vegetation = 0.6f,
                wildlife = 0.5f,
                buildingLevels = new int[2],
                populationBlocks = new List<PopulationBlock>
                {
                    new PopulationBlock { count = 100f, socialClass = GameEnums.SocialClass.Peasant }
                }
            };
            var tiles = new[] { tile };
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            var economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            economy.ProduceResources(1f);

            Assert.Greater(center.inventory.GetValueOrDefault(1), 0f, "有兽有人时应猎到肉");
            Assert.Less(tiles[0].wildlife, 0.5f, "狩猎必须扣减野生群落，不能只产不扣");
        }

        [Test]
        public void FaminePenalty_DoesNotTouchPopulation()
        {
            // 口径 (a)：人口后果归 GameWorld Famine 事件，本系统缺粮只做 stability/order 轻罚
            TileData[] tiles = NewSingleCityWorld();
            var center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            var economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, center } });

            economy.DailyTick();

            Assert.AreEqual(100f, tiles[0].populationBlocks[0].count, 0.001f, "口径 a：本系统不得再扣人口（避免与 Famine 事件双罚）");
            Assert.AreEqual(59.8f, tiles[0].stability, 0.001f, "只保留轻量稳定度惩罚（−0.2）");
            Assert.AreEqual(39.9f, tiles[0].order, 0.001f, "只保留轻量秩序惩罚（−0.1）");
        }

        [Test]
        public void InitiateTrades_KeepsLocalFoodReserve()
        {
            // 产粮区本地有 1000 人（180 天口粮 = 1800），库存只剩 200 时不得出口：
            // 否则商队会把本地口粮抽干，城市被自家贸易路线饿死（P7 250 年诊断）。
            TileData[] tiles =
            {
                new TileData
                {
                    exists = true,
                    isLand = true,
                    regionId = 0,
                    populationBlocks = new List<PopulationBlock>
                    {
                        new PopulationBlock { count = 1000f, socialClass = GameEnums.SocialClass.Peasant, satisfaction = 60f }
                    }
                }
            };
            var origin = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            origin.inventory[0] = 200f;
            origin.localSupply[0] = 1f;
            var destination = new TradeCenter { regionId = 1, inventoryCapacity = 10000f };
            destination.localDemand[0] = 500f;
            origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f });
            var economy = NewEconomy(tiles, new Dictionary<int, TradeCenter> { { 0, origin }, { 1, destination } });

            economy.InitiateTrades();

            Assert.AreEqual(0, economy.GetActiveCaravans().Count, "库存低于本地 180 天口粮时不得发车");
            Assert.AreEqual(200f, origin.inventory.GetValueOrDefault(0), 0.001f, "不得从口粮底线以下扣货");

            // 库存 2100、底线 1800 → 可出口 300；单车上限 100，出口后剩 2000。
            origin.inventory[0] = 2100f;
            economy.InitiateTrades();

            Assert.AreEqual(2000f, origin.inventory.GetValueOrDefault(0), 0.001f, "出口量必须封顶在本地口粮之上");
        }
    }
}
