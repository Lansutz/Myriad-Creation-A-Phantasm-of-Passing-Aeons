using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Actors;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>
    /// P6：营地补给来自本地劳动/狩猎/捕鱼；人口迁移从过载地块来，不再随机造人。
    /// </summary>
    public class SettlementLifecycleTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _objects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _objects.Clear();
        }

        private GameWorld NewFlatWorld(int size = 64)
        {
            var go = new GameObject("LifecycleWorld");
            _objects.Add(go);
            var world = go.AddComponent<GameWorld>();
            world.mapWidth = 8;
            world.mapHeight = size / 8;
            world.tiles = new TileData[size];
            world.settlements = new Dictionary<int, SettlementData>();
            world.tradeCenters = new Dictionary<int, TradeCenter>();
            for (int i = 0; i < size; i++) world.tiles[i] = Land(i, 1f, 1f);
            return world;
        }

        private static TileData Land(int tileIndex, float fertility, float npp, float wildlife = 1f, bool coast = false)
        {
            return new TileData
            {
                exists = true,
                isLand = true,
                tileIndex = tileIndex,
                regionId = 0,
                biome = GameEnums.BiomeType.TemperateGrassland,
                elevation01 = 0.2f,
                fertility = fertility,
                npp = npp,
                vegetation = 1f,
                wildlife = wildlife,
                fishStock = coast ? 1f : 0f,
                isCoast = coast
            };
        }

        [Test]
        public void Camp_WithLocalFood_SurvivesAndCanEvolve()
        {
            var world = NewFlatWorld();
            var camp = new CampData
            {
                tileIndex = 0,
                population = 50f,
                supplies = 50f,
                morale = 80f,
                type = CampType.Refugee
            };

            for (int day = 0; day < 2200; day++) camp.Tick(world, 1f);

            Assert.IsFalse(camp.isAbandoned, "有本地农业产出的营地不应饿死");
            Assert.GreaterOrEqual(camp.permanence, 100f, "营地应能积累到可演化永久度");
            Assert.IsTrue(camp.CanEvolveToSettlement, "永久度与人口达标后应可演化为聚落");
        }

        [Test]
        public void Camp_WithoutLocalFood_IsAbandoned()
        {
            var world = NewFlatWorld();
            world.tiles[0] = Land(0, 0f, 0f, 0f, coast: false);
            var camp = new CampData
            {
                tileIndex = 0,
                population = 50f,
                supplies = 0f,
                morale = 80f,
                type = CampType.Refugee
            };

            for (int day = 0; day < 80 && !camp.isAbandoned; day++) camp.Tick(world, 1f);

            Assert.IsTrue(camp.isAbandoned, "无农业/野生/鱼群的营地应因补给耗尽废弃");
        }

        [Test]
        public void Camp_FullStorage_StopsHarvestAndPreservesLegacyOverstock()
        {
            var world = NewFlatWorld();
            world.tiles[0] = Land(0, 0f, 1f, wildlife: 1f, coast: true);
            var camp = new CampData
            {
                tileIndex = 0,
                population = 50f,
                type = CampType.Refugee
            };
            camp.supplies = camp.StorageCapacity + 25f; // 兼容容量规则前已经超装的旧档。
            float before = camp.supplies;

            camp.Tick(world, 1f);

            Assert.AreEqual(before - 50f * CampData.FoodPerPersonPerDay, camp.supplies, 0.001f,
                "旧档超装库存应保留并正常消费，不能在读档后的首 tick 被抹掉");
            Assert.AreEqual(1f, world.tiles[0].wildlife, 0.0001f, "没有库容时不应继续猎杀野生动物");
            Assert.AreEqual(1f, world.tiles[0].fishStock, 0.0001f, "没有库容时不应继续捕捞鱼群");
        }

        [Test]
        public void Camp_PartialStorage_HarvestsOnlyAcceptedAmount()
        {
            var world = NewFlatWorld();
            world.tiles[0] = Land(0, 0f, 1f, wildlife: 1f, coast: true);
            var camp = new CampData
            {
                tileIndex = 0,
                population = 50f,
                type = CampType.Refugee
            };
            const float freeSpace = 0.02f;
            camp.supplies = camp.StorageCapacity - freeSpace;

            camp.Tick(world, 1f);

            Assert.AreEqual(camp.StorageCapacity - 50f * CampData.FoodPerPersonPerDay, camp.supplies, 0.001f,
                "产出只能填到容量上限，随后仍扣除当天口粮");
            Assert.AreEqual(1f - freeSpace / EcosystemSystem.WildlifeFoodCapacityPerUnit,
                world.tiles[0].wildlife, 0.0001f, "只有实际入库的肉才能扣减野生动物");
            Assert.AreEqual(1f, world.tiles[0].fishStock, 0.0001f, "库容已被肉占满时鱼群必须留在原地块");
        }

        [Test]
        public void Harvest_StorageLimit_AppliesToFishWithoutDestroyingStock()
        {
            TileData tile = Land(0, 0f, 1f, wildlife: 1f, coast: true);
            const float accepted = 0.02f;

            float fish = EcosystemSystem.HarvestFishForPeople(ref tile, 50f, 1f, accepted);

            Assert.AreEqual(accepted, fish, 0.0001f);
            Assert.AreEqual(1f - accepted / EcosystemSystem.FishFoodCapacityPerUnit,
                tile.fishStock, 0.0001f, "鱼群扣减量必须与实际接收入库量一致");
        }

        [Test]
        public void ForagerCamp_UsesRenewablePlantsAndEvolvesThroughExistingChain()
        {
            var world = NewFlatWorld();
            world.InitializeWorld();
            for (int i = 0; i < world.tiles.Length; i++) world.tiles[i] = Land(i, 0f, 1f);
            CampData camp = world.Camps.EstablishCamp(CampType.Forager, 0, 50, name: "河东采集营地");
            string siteId = camp.siteId;
            int anchorId = camp.anchorId;

            for (int day = 0; day < 2200; day++)
            {
                camp.Tick(world, 1f);
                if ((day + 1) % 30 == 0) EcosystemSystem.Tick(world.tiles, 30f);
            }

            Assert.IsFalse(camp.isAbandoned, "采集与月度植被恢复应能支撑营地长期存续");
            Assert.Greater(world.tiles[0].vegetation, 0f, "可持续采集不能把地块植被永久清空");
            Assert.IsTrue(camp.CanEvolveToSettlement, "采集营地沿用永久度与人口门槛，不新增平行演化规则");
            SettlementEvolutionSystem.DailyTick(world);

            Assert.AreEqual(0, world.Camps.Count, "演化后原营地由既有转移流程移除");
            Assert.IsTrue(world.settlements.TryGetValue(anchorId, out SettlementData settlement));
            Assert.AreEqual(siteId, settlement.siteId, "营地到聚落保留同一栖居点身份");
            Assert.AreEqual(SiteMode.SedentarySettlement, settlement.siteMode);
            Assert.AreEqual(50f, PopulationLedger.Total(world.tiles[0]), 0.001f,
                "人口只在演化时迁入地块人口块一次");
        }

        [Test]
        public void Migration_MovesPeopleFromOverloadedTile()
        {
            var world = NewFlatWorld();
            var source = Land(0, 1f, 1f);
            source.populationBlocks = new List<PopulationBlock>
            {
                // 无开发（dev=0）的温带草地承载力约 1350；1800 人明确过载，迁移才有意义。
                new PopulationBlock { count = 1800f, raceId = 0, cultureId = 0, faithId = 0, socialClass = GameEnums.SocialClass.Peasant, satisfaction = 60f }
            };
            world.tiles[0] = source;
            var spawn = new SandboxSpawnSystem(world, 7);

            float before = PopulationLedger.Total(world.tiles[0]);
            bool moved = spawn.TrySeedPopulation();
            float sourceAfter = PopulationLedger.Total(world.tiles[0]);
            float targetAfter = 0f;
            for (int i = 1; i < world.tiles.Length; i++) targetAfter += PopulationLedger.Total(world.tiles[i]);

            Assert.IsTrue(moved, "过载地块应发生迁移");
            Assert.Less(sourceAfter, before, "源地块人口应下降");
            Assert.Greater(targetAfter, 0f, "目标地块人口应上升");
            Assert.AreEqual(before, sourceAfter + targetAfter, 0.01f, "迁移前后总人口必须守恒");
        }

        [Test]
        public void Migration_NoOverload_DoesNotCreatePeople()
        {
            var world = NewFlatWorld();
            for (int i = 0; i < world.tiles.Length; i++)
            {
                TileData tile = Land(i, 1f, 1f);
                tile.populationBlocks = new List<PopulationBlock>
                {
                    new PopulationBlock { count = 50f, raceId = 0, cultureId = 0, faithId = 0, socialClass = GameEnums.SocialClass.Peasant, satisfaction = 60f }
                };
                world.tiles[i] = tile;
            }
            float before = 0f;
            foreach (TileData tile in world.tiles) before += PopulationLedger.Total(tile);
            var spawn = new SandboxSpawnSystem(world, 7);

            bool moved = spawn.TrySeedPopulation();
            float after = 0f;
            foreach (TileData tile in world.tiles) after += PopulationLedger.Total(tile);

            Assert.IsFalse(moved, "没有过载源时不应迁移");
            Assert.AreEqual(before, after, 0.01f, "没有过载源时不得凭空新增人口");
        }

        [Test]
        public void MarketDelivery_AddsSettlementWealthFromDeliveredGoods()
        {
            var settlement = new SettlementData
            {
                anchorId = 0,
                anchor = new MyriadCreation.World.Anchor.AnchorData { anchorId = 0, tileIndex = 16 },
                wealth = 0f
            };
            var settlements = new Dictionary<int, SettlementData> { [0] = settlement };
            var origin = new TradeCenter { regionId = 0, centerTileIndex = 0 };
            var destination = new TradeCenter { regionId = 1, centerTileIndex = 16 };
            origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1, nodeTileIndices = new List<int> { 0, 16 } });
            var centers = new Dictionary<int, TradeCenter> { [0] = origin, [1] = destination };
            var goods = new Dictionary<int, GoodsDef>
            {
                [0] = new GoodsDef { goodsId = 0, baseValue = 1f, weight = 1f }
            };
            var economy = new EconomyManager(
                new TileData[32], centers, goods, new CurrencySystem(), new TaxSystem(),
                realms: null, mapWidth: 8, settlements: settlements);
            var caravan = new Caravan
            {
                caravanId = 1,
                fromRegionId = 0,
                toRegionId = 1,
                isMoving = false,
                cargo = new Dictionary<int, float> { [0] = 100f }
            };
            economy.RegisterCaravan(caravan);

            economy.MoveCaravans();

            Assert.Greater(settlement.wealth, 0f, "商队实际入库的货物价值应留成到目的地聚落财富");
            Assert.AreEqual(100f, destination.inventory[0], 0.01f, "货物仍应真实入库");
        }

        [Test]
        public void CaravanDestination_PersistsRouteEndpointSettlement()
        {
            var wrongFirst = new SettlementData
            {
                anchorId = 40,
                anchor = new MyriadCreation.World.Anchor.AnchorData { anchorId = 40, tileIndex = 20 },
                derivedPopulation = 50f
            };
            var endpoint = new SettlementData
            {
                anchorId = 7,
                anchor = new MyriadCreation.World.Anchor.AnchorData { anchorId = 7, tileIndex = 30 },
                derivedPopulation = 50f
            };
            var settlements = new Dictionary<int, SettlementData> { [40] = wrongFirst, [7] = endpoint };
            var origin = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
            origin.inventory[53] = 1000f;
            origin.localSupply[53] = 1f;
            origin.tradeRoutes.Add(new TradeRoute
            {
                fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f,
                nodeTileIndices = new List<int> { 0, 30 }
            });
            var destination = new TradeCenter { regionId = 1, centerTileIndex = 30, inventoryCapacity = 10000f };
            var centers = new Dictionary<int, TradeCenter> { [0] = origin, [1] = destination };
            var goods = new Dictionary<int, GoodsDef>
            {
                [53] = new GoodsDef { goodsId = 53, baseValue = 5f, weight = 1f }
            };
            var source = new EconomyManager(
                new TileData[0], centers, goods, new CurrencySystem(), new TaxSystem(),
                realms: null, mapWidth: 8, settlements: settlements);

            source.InitiateTrades();

            Caravan dispatched = source.GetActiveCaravans()[0];
            Assert.AreEqual(7, dispatched.toSettlementId, "路线最后节点上的真实聚落是目的聚落，不是字典首项");
            CaravanSaveData saved = source.CaptureCaravans()[0];
            Assert.AreEqual(7, saved.toSettlementId, "目的聚落必须进入既有商队存档投影");
            string json = JsonUtility.ToJson(saved);
            var restored = new EconomyManager(
                new TileData[0], centers, goods, new CurrencySystem(), new TaxSystem(),
                realms: null, mapWidth: 8, settlements: settlements);
            restored.RestoreCaravans(new List<CaravanSaveData>
            {
                JsonUtility.FromJson<CaravanSaveData>(json)
            }, source.NextCaravanId);
            restored.MoveCaravans();
            restored.MoveCaravans();

            Assert.AreEqual(100f, destination.inventory[53], 0.01f, "区域库存仍按既有规则真实入库");
            Assert.Greater(endpoint.wealth, 0f, "实际交付价值只进入绑定目的聚落");
            Assert.AreEqual(0f, wrongFirst.wealth, 0f, "字典首项不得窃取同区另一聚落的成交财富");
            Assert.IsTrue(endpoint.hasMarket, "有人口和真实交付的目的聚落形成市场");
            Assert.IsFalse(wrongFirst.hasMarket, "同区其他聚落不得凭空形成市场");
        }

        [Test]
        public void CaravanDestination_LegacyBindsDeterministically_AndRuinedTargetDoesNotFallBack()
        {
            var other = new SettlementData
            {
                anchorId = 40,
                anchor = new MyriadCreation.World.Anchor.AnchorData { anchorId = 40, tileIndex = 20 },
                derivedPopulation = 50f
            };
            var target = new SettlementData
            {
                anchorId = 7,
                anchor = new MyriadCreation.World.Anchor.AnchorData { anchorId = 7, tileIndex = 30 },
                derivedPopulation = 50f,
                IsRuined = true
            };
            var settlements = new Dictionary<int, SettlementData> { [40] = other, [7] = target };
            var origin = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
            origin.tradeRoutes.Add(new TradeRoute
            {
                fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f,
                nodeTileIndices = new List<int> { 0, 30 }
            });
            var destination = new TradeCenter { regionId = 1, centerTileIndex = 30, inventoryCapacity = 10000f };
            var centers = new Dictionary<int, TradeCenter> { [0] = origin, [1] = destination };
            var goods = new Dictionary<int, GoodsDef>
            {
                [53] = new GoodsDef { goodsId = 53, baseValue = 5f, weight = 1f }
            };
            var economy = new EconomyManager(
                new TileData[0], centers, goods, new CurrencySystem(), new TaxSystem(),
                realms: null, mapWidth: 8, settlements: settlements);
            economy.RegisterCaravan(new Caravan
            {
                caravanId = 8, fromRegionId = 0, toRegionId = 1, toSettlementId = 7,
                isMoving = false, cargo = new Dictionary<int, float> { [53] = 10f }
            });
            economy.MoveCaravans();

            Assert.AreEqual(10f, destination.inventory[53], 0.01f, "目标聚落废墟不改变区域货物交付");
            Assert.AreEqual(0f, other.wealth, 0f, "绑定目标失效时不得回退到字典首项");
            Assert.IsFalse(other.hasMarket, "失效目标不得给同区其他聚落制造市场");

            target.IsRuined = false;
            var legacy = JsonUtility.FromJson<CaravanSaveData>(
                "{\"caravanId\":9,\"fromRegionId\":0,\"toRegionId\":1,\"isMoving\":false}");
            Assert.AreEqual(-1, legacy.toSettlementId, "旧 JSON 缺失目的聚落字段时缺省为未绑定");
            legacy.cargo.Add(new CaravanCargoSaveData { goodsId = 53, amount = 10f });
            economy.RestoreCaravans(new List<CaravanSaveData> { legacy }, 10);
            CaravanSaveData rebound = economy.CaptureCaravans()[0];
            Assert.AreEqual(7, rebound.toSettlementId, "旧商队按真实路线终点确定性地补绑定");
            economy.MoveCaravans();
            Assert.Greater(target.wealth, 0f, "补绑定后的旧商队仍把成交记到真实目的聚落");
            Assert.AreEqual(0f, other.wealth, 0f, "旧商队补绑定同样不受字典顺序影响");
        }

        private static TradeCenter DeliverGoods(SettlementData settlement, float amount)
        {
            var settlements = new Dictionary<int, SettlementData> { [0] = settlement };
            var origin = new TradeCenter { regionId = 0, centerTileIndex = 0 };
            var destination = new TradeCenter { regionId = 1, centerTileIndex = 16 };
            origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1, nodeTileIndices = new List<int> { 0, 16 } });
            var centers = new Dictionary<int, TradeCenter> { [0] = origin, [1] = destination };
            var goods = new Dictionary<int, GoodsDef>
            {
                [0] = new GoodsDef { goodsId = 0, baseValue = 1f, weight = 1f }
            };
            var economy = new EconomyManager(
                new TileData[32], centers, goods, new CurrencySystem(), new TaxSystem(),
                realms: null, mapWidth: 8, settlements: settlements);
            economy.RegisterCaravan(new Caravan
            {
                caravanId = 1,
                fromRegionId = 0,
                toRegionId = 1,
                isMoving = false,
                cargo = new Dictionary<int, float> { [0] = amount }
            });
            economy.MoveCaravans();
            return destination;
        }

        private static SettlementData ExchangeSettlement(float population)
        {
            return new SettlementData
            {
                anchorId = 0,
                anchor = new MyriadCreation.World.Anchor.AnchorData { anchorId = 0, tileIndex = 16 },
                derivedPopulation = population,
                hasMarket = false,
                wealth = 0f
            };
        }

        [Test]
        public void MarketDelivery_WithPopulationAndRealExchange_EmergesMarket()
        {
            SettlementData settlement = ExchangeSettlement(SettlementMarketEmergence.FormationPopulation);

            DeliverGoods(settlement, 100f);

            Assert.IsTrue(settlement.hasMarket, "定居人口与实际入库货物同时存在时应形成市场");
            Assert.IsNotNull(settlement.market, "形成市场时必须建立既有库存/容量对象，不能只翻布尔值");
            Assert.Greater(settlement.wealth, 0f, "同一笔真实成交仍应产生财富留成");
        }

        [Test]
        public void MarketDelivery_ExistingMarket_PreservesInventoryObject()
        {
            SettlementData settlement = ExchangeSettlement(100f);
            settlement.hasMarket = true;
            settlement.market = new SettlementMarket(100f);
            Assert.IsTrue(settlement.market.AddStock(0, 5f));
            SettlementMarket existing = settlement.market;

            DeliverGoods(settlement, 100f);

            Assert.AreSame(existing, settlement.market, "后续成交不得替换既有市场并清空库存");
            Assert.AreEqual(5f, settlement.market.GetStock(0), 0.001f);
        }

        [Test]
        public void MarketDelivery_BelowSettlementPopulation_DoesNotEmergeMarket()
        {
            SettlementData settlement = ExchangeSettlement(SettlementMarketEmergence.FormationPopulation - 1f);

            DeliverGoods(settlement, 100f);

            Assert.IsFalse(settlement.hasMarket, "不足最小定居人口时，过路货不自动形成固定市场");
            Assert.IsNull(settlement.market);
            Assert.Greater(settlement.wealth, 0f, "真实卸货服务留成与市场形成条件分开结算");
        }

        [Test]
        public void MarketDelivery_WithoutAcceptedCargo_DoesNotEmergeMarket()
        {
            SettlementData settlement = ExchangeSettlement(100f);

            DeliverGoods(settlement, 0f);

            Assert.IsFalse(settlement.hasMarket, "没有真实成交量时不能只凭人口生成市场");
            Assert.IsNull(settlement.market);
            Assert.AreEqual(0f, settlement.wealth, 0.001f);
        }

        private static SettlementData ReadyForLevelTwo(float wealth)
        {
            return new SettlementData
            {
                derivedPopulation = 1000f,
                settlementLevel = SettlementLevel.LevelI,
                settlementForm = SettlementForm.City,
                upgradePath = UpgradePath.NaturalGrowth,
                constructionProgress = 100f,
                constructionTier = 5,
                wealth = wealth
            };
        }

        [Test]
        public void LevelUp_WithoutConstructionWealth_StaysReadyButDoesNotUpgrade()
        {
            SettlementData settlement = ReadyForLevelTwo(0f);

            Assert.IsFalse(SettlementTypologySystem.CanLevelUp(settlement, out string reason));
            StringAssert.Contains("营建财富不足", reason);
            SettlementTypologySystem.PerformLevelUp(settlement);

            Assert.AreEqual(SettlementLevel.LevelI, settlement.settlementLevel, "绕过前置检查也不能免费升级");
            Assert.AreEqual(100f, settlement.constructionProgress, 0.001f, "财富不足时保留已完成建设，等待后续收入");
            Assert.AreEqual(0f, settlement.wealth, 0.001f);
        }

        [Test]
        public void LevelUp_WithConstructionWealth_ConsumesCostOnce()
        {
            SettlementData settlement = ReadyForLevelTwo(125f);
            float cost = SettlementTypologySystem.GetLevelUpWealthCost(settlement);

            Assert.Greater(cost, 0f);
            Assert.IsTrue(SettlementTypologySystem.CanLevelUp(settlement, out _));
            SettlementTypologySystem.PerformLevelUp(settlement);

            Assert.AreEqual(SettlementLevel.LevelII, settlement.settlementLevel);
            Assert.AreEqual(125f - cost, settlement.wealth, 0.001f, "升级只扣除本次营建支出");
            Assert.AreEqual(0f, settlement.constructionProgress, 0.001f);
            Assert.AreEqual(1, settlement.constructionTier);
        }
    }
}
