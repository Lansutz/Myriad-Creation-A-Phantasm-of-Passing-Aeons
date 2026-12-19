using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Content.Modding;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Tests.EditMode
{
    public class NaturalSettlementChainTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _objects)
                if (go != null) Object.DestroyImmediate(go);
            _objects.Clear();
            RecipeCatalog.Reset();
        }

        private GameWorld NewWorld()
        {
            GameObject go = new GameObject("NaturalSettlementChainWorld");
            _objects.Add(go);
            GameWorld world = go.AddComponent<GameWorld>();
            world.mapWidth = 16;
            world.mapHeight = 16;
            world.InitializeWorld();
            RecipeCatalog.Initialize(Application.streamingAssetsPath);
            TileData tile = world.tiles[0];
            tile.exists = true;
            tile.isLand = true;
            tile.regionId = 0;
            tile.ownerRealmId = -1;
            world.tiles[0] = tile;
            if (!world.tradeCenters.TryGetValue(0, out TradeCenter center) || center == null)
            {
                center = new TradeCenter { regionId = 0, inventoryCapacity = 1000f };
                world.tradeCenters[0] = center;
            }
            center.inventory.Clear();
            center.inventoryCapacity = 1000f;
            return world;
        }

        private static SettlementData AddSettlement(GameWorld world, float population)
        {
            var settlement = new SettlementData
            {
                anchorId = 0,
                tileIndex = 0,
                settlementName = "自然磨坊村",
                population = population,
                siteMode = SiteMode.SedentarySettlement,
                settlementForm = SettlementForm.Village
            };
            world.settlements[0] = settlement;
            return settlement;
        }

        private static void AddRealWarehouse(SettlementData settlement)
        {
            SettlementBlock block = settlement.AddBlock(SettlementBlockKind.Warehouse,
                null, 2, buildingDefId: 102);
            FacilityData facility = SettlementStructureCapacity.AddFacility(settlement, settlement,
                FacilityType.Warehouse, block.blockId, string.Empty, null, out _);
            Assert.IsNotNull(facility, "生产测试需要真实完工仓储提供本地容量");
        }

        private static void ArrangeWaterMill(GameWorld world, int innovationRealm, bool river, bool complete)
        {
            TileData tile = world.tiles[0];
            tile.ownerRealmId = 1;
            tile.isRiver = river;
            world.tiles[0] = tile;
            if (innovationRealm >= 0)
                Assert.IsTrue(world.Innovations.GrantInnovation(innovationRealm, 106), "测试需要真实完成水力磨粉革新");
            world.Buildings.RestoreBuildings(new[]
            {
                new ActiveBuilding { buildingId = 103, tileIndex = 0, realmId = 1, isComplete = complete }
            });
        }

        private static void TickProduction(GameWorld world)
        {
            new SettlementProductionRuntime(world.settlements, world.tiles, world).DailyTick();
        }

        [Test]
        public void UnownedSettlement_MillsRealWheat_AndFormsMarketOnlyAfterDelivery()
        {
            GameWorld world = NewWorld();
            SettlementData settlement = AddSettlement(world, 60f);
            AddRealWarehouse(settlement);
            TradeCenter region = world.tradeCenters[0];
            region.inventory[0] = 10f;
            Assert.IsTrue(RecipeCatalog.TryGet(100, out GoodsRecipe mill));
            Assert.AreEqual(0, mill.requiredInnovation, "手工磨面不应被正式磨坊革新锁死");
            Assert.IsFalse(settlement.hasMarket);

            new SettlementProductionRuntime(world.settlements, world.tiles, world).DailyTick();

            Assert.AreEqual(9f, region.inventory[0], 0.001f, "只消耗真实小麦");
            Assert.AreEqual(1f, region.inventory[100], 0.001f, "面粉实际进入区域库存");
            Assert.IsTrue(settlement.hasMarket, "实际交付后才形成固定市场");
            Assert.IsNotNull(settlement.market);
            Assert.AreEqual(0f, settlement.market.GetStock(100), 0.001f, "已交付面粉不在本地重复保留");
            Assert.Greater(settlement.tradePower, 0f, "真实面粉交付形成贸易积累");
            Assert.AreEqual(0, world.realms.Count, "基础生产不要求先有政权");
        }

        [Test]
        public void WaterMillRuntime_PrioritizesStableRecipeAndRunsEachVariantOnce()
        {
            GameWorld world = NewWorld();
            SettlementData settlement = AddSettlement(world, 60f);
            AddRealWarehouse(settlement);
            ArrangeWaterMill(world, innovationRealm: 1, river: true, complete: true);
            TradeCenter region = world.tradeCenters[0];
            region.inventory[0] = 1f;

            TickProduction(world);

            Assert.AreEqual(0f, region.inventory[0], 0.001f, "高优先级水磨先消耗唯一一批小麦");
            Assert.AreEqual(2f, region.inventory[100], 0.001f, "只执行水磨，不把首条手工配方重复两次");
            Assert.AreEqual(0f, settlement.market.GetStock(100), 0.001f, "区域实际接收后本地不镜像成品");
            float firstTradePower = settlement.tradePower;
            Assert.Greater(firstTradePower, 0f, "水磨真实交付形成交换证据");

            region.inventory[0] = 2f;
            TickProduction(world);

            Assert.AreEqual(0f, region.inventory[0], 0.001f);
            Assert.AreEqual(5f, region.inventory[100], 0.001f,
                "第二批水磨产 2、手工产 1，每条稳定配方只执行一次");
            Assert.Greater(settlement.tradePower, firstTradePower, "两条配方分别只记录真实交付");
        }

        [Test]
        public void WaterMillRuntime_RequiresRealmCompletedMillAndRiver_AndConstructionChecksRiver()
        {
            GameWorld dryWorld = NewWorld();
            SettlementData drySettlement = AddSettlement(dryWorld, 60f);
            AddRealWarehouse(drySettlement);
            ArrangeWaterMill(dryWorld, innovationRealm: 1, river: false, complete: true);
            TradeCenter dryRegion = dryWorld.tradeCenters[0];
            dryRegion.inventory[0] = 2f;
            TickProduction(dryWorld);
            Assert.AreEqual(1f, dryRegion.inventory[0], 0.001f, "无河流旧档只运行手工磨面");
            Assert.AreEqual(1f, dryRegion.inventory[100], 0.001f);

            TileData tile = dryWorld.tiles[0];
            tile.isRiver = true;
            dryWorld.tiles[0] = tile;
            dryRegion.inventory[0] = 2f;
            TickProduction(dryWorld);
            Assert.AreEqual(4f, dryRegion.inventory[100], 0.001f, "恢复真实河流后水磨与手工各执行一次");

            dryWorld.Buildings.GetBuildingsAtTile(0)[0].isComplete = false;
            dryRegion.inventory[0] = 2f;
            TickProduction(dryWorld);
            Assert.AreEqual(1f, dryRegion.inventory[0], 0.001f, "未完工磨坊不能运行水磨");
            Assert.AreEqual(5f, dryRegion.inventory[100], 0.001f);

            GameWorld otherRealmWorld = NewWorld();
            SettlementData otherSettlement = AddSettlement(otherRealmWorld, 60f);
            AddRealWarehouse(otherSettlement);
            ArrangeWaterMill(otherRealmWorld, innovationRealm: 2, river: true, complete: true);
            TradeCenter otherRegion = otherRealmWorld.tradeCenters[0];
            otherRegion.inventory[0] = 2f;
            TickProduction(otherRealmWorld);
            Assert.AreEqual(1f, otherRegion.inventory[0], 0.001f, "其他政权革新不能解锁本地水磨");
            Assert.AreEqual(1f, otherRegion.inventory[100], 0.001f);

            RealmData realm = new RealmData { realmId = 1, treasury = 10000f };
            dryWorld.Buildings.Innovations = dryWorld.Innovations;
            tile = dryWorld.tiles[0];
            tile.isRiver = false;
            dryWorld.tiles[0] = tile;
            dryRegion.inventory[31] = 20f;
            Assert.IsFalse(dryWorld.Buildings.CanBuildBuilding(0, 103, 1, realm), "建造入口同样拒绝无河流磨坊");
            tile = dryWorld.tiles[0];
            tile.isRiver = true;
            dryWorld.tiles[0] = tile;
            Assert.IsTrue(dryWorld.Buildings.CanBuildBuilding(0, 103, 1, realm),
                "真实河流、当前政权革新、所有权、资金与建材满足后可在既有入口建造");
        }

        [Test]
        public void RegionalRecipe_WhenDestinationFull_KeepsProductLocalThenResumesDelivery()
        {
            GameWorld world = NewWorld();
            TradeCenter region = world.tradeCenters[0];
            region.inventory[0] = 3f;
            var local = new SettlementMarket(20f);

            Assert.IsTrue(SettlementProduction.ProcessRegionalRecipe(local, region, 100,
                out float produced, out float delivered, world.Innovations, -1, null));
            Assert.AreEqual(1f, produced, 0.001f);
            Assert.AreEqual(1f, delivered, 0.001f);
            Assert.IsTrue(local.AddStock(100, 1f), "准备一批尚未交付的真实本地面粉");
            region.inventory[0] = 0f;
            region.inventoryCapacity = region.GetTotalInventory();

            Assert.IsFalse(SettlementProduction.ProcessRegionalRecipe(local, region, 100,
                out produced, out delivered, world.Innovations, -1, null));
            Assert.AreEqual(0f, produced, 0.001f);
            Assert.AreEqual(0f, delivered, 0.001f, "区域满仓时不假装交付");
            Assert.AreEqual(1f, local.GetStock(100), 0.001f, "未交付面粉留在真实本地库存");

            region.inventoryCapacity = 1000f;
            Assert.IsTrue(SettlementProduction.ProcessRegionalRecipe(local, region, 100,
                out produced, out delivered, world.Innovations, -1, null));
            Assert.AreEqual(0f, produced, 0.001f, "没有小麦时不继续加工");
            Assert.AreEqual(1f, delivered, 0.001f, "恢复库容后续传既有面粉");
            Assert.AreEqual(2f, region.inventory[100], 0.001f, "两次实际交付不复制货物");
            Assert.AreEqual(0f, local.GetStock(100), 0.001f);
        }

        [Test]
        public void InnovationGatedRecipe_BeforeRealm_DoesNotConsumeRealInputs()
        {
            GameWorld world = NewWorld();
            TradeCenter region = world.tradeCenters[0];
            region.inventory[53] = 1f;
            region.inventory[55] = 1f;
            var local = new SettlementMarket(20f);

            Assert.IsFalse(SettlementProduction.ProcessRegionalRecipe(local, region, 56,
                out _, out _, world.Innovations, -1, null), "无政权不得绕过青铜革新门禁");
            Assert.AreEqual(1f, region.inventory[53], 0.001f);
            Assert.AreEqual(1f, region.inventory[55], 0.001f);
            Assert.AreEqual(0f, local.TotalStock(), 0.001f);
        }

        [Test]
        public void LocalSpecialization_PreservesPopulation_AndAllowsNaturalCityWithoutRealm()
        {
            GameWorld world = NewWorld();
            SettlementData settlement = AddSettlement(world, 1200f);
            settlement.development = 20f;
            settlement.constructionTier = 5;
            settlement.hasMarket = true;
            settlement.tradePower = SettlementEvolutionSystem.CityTradePowerThreshold;
            settlement.GetOrCreateMarket();
            TileData tile = world.tiles[0];
            tile.populationBlocks = new List<PopulationBlock>
            {
                new PopulationBlock { count = 1200f, raceId = 0, cultureId = -1, faithId = -1, socialClass = GameEnums.SocialClass.Peasant }
            };
            world.tiles[0] = tile;
            world.tradeCenters[0].inventory[0] = 3000f;

            SettlementLocalSpecialization.DifferentiateLocalLabor(world, settlement, 90);
            SettlementLocalSpecialization.DifferentiateLocalLabor(world, settlement, 90);
            SettlementLocalSpecialization.DifferentiateLocalLabor(world, settlement, 90);

            Assert.AreEqual(1200f, PopulationLedger.Total(world.tiles[0]), 0.001f, "分工只转移既有总人口");
            float nonFarm = 0f;
            foreach (PopulationBlock block in world.tiles[0].populationBlocks)
                if (block.socialClass != GameEnums.SocialClass.Peasant) nonFarm += block.count;
            Assert.AreEqual(144f, nonFarm, 0.001f, "达到真实城市所需的 12% 自由民");
            Assert.IsTrue(SettlementEvolutionSystem.TryUrbanize(world, settlement), "物质条件齐备后自然形成城市");
            Assert.AreEqual(SettlementForm.City, settlement.settlementForm);
            Assert.AreEqual(0, world.realms.Count, "城市形成仍先于政权，不引入循环依赖");
            Assert.AreEqual(1200f, PopulationLedger.Total(world.tiles[0]), 0.001f, "城市化本身不创造人口");
        }
    }
}
