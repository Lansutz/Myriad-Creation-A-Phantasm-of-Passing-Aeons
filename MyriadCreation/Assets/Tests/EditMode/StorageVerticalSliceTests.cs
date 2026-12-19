using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.Units;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World;
using MyriadCreation.World.Anchor;
using MyriadCreation.World.Generation;
using MyriadCreation.World.Settlement;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>实体仓储建造、升级、分类容量与施工恢复回归；独立 verifier 不替代本组 Unity 测试。</summary>
    public sealed class StorageVerticalSliceTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _objects)
                if (go != null) Object.DestroyImmediate(go);
            _objects.Clear();
        }

        private GameWorld NewWorld()
        {
            var go = new GameObject("StorageVerticalSliceWorld");
            _objects.Add(go);
            var world = go.AddComponent<GameWorld>();
            world.mapWidth = 48;
            world.mapHeight = 24;
            world.SetupOptions = WorldSetupOptions.CreateStandard();
            world.InitializeWorld();
            world.GenerateTerrain(83);
            return world;
        }

        private static bool TryFindOwnedSettlement(GameWorld world, out SettlementData settlement,
            out RealmData realm, out TradeCenter center)
        {
            foreach (SettlementData candidate in world.settlements.Values)
            {
                if (candidate == null || candidate.IsRuined) continue;
                int tileIndex = candidate.tileIndex;
                if (tileIndex < 0 || tileIndex >= world.tiles.Length) continue;
                int realmId = world.tiles[tileIndex].ownerRealmId;
                if (!world.realms.TryGetValue(realmId, out realm) || realm == null) continue;
                int regionId = world.tiles[tileIndex].regionId;
                if (!world.tradeCenters.TryGetValue(regionId, out center) || center == null) continue;
                settlement = candidate;
                return true;
            }
            settlement = null;
            realm = null;
            center = null;
            return false;
        }

        [Test]
        public void PlannedGranary_UpgradeRestoreAndDemolish_UseSameRealCarrier()
        {
            GameWorld world = NewWorld();
            Assert.IsTrue(TryFindOwnedSettlement(world, out SettlementData settlement,
                out RealmData realm, out TradeCenter center), "前置：存在有政权与区域库的真实聚落");
            int tileIndex = settlement.tileIndex;
            realm.treasury = 10000f;
            world.Buildings.Innovations = null; // 本测试只验实施工链，不依赖开局革新解锁状态。
            center.inventory.Clear();
            center.useFacilityStorage = true;
            Assert.AreEqual(100f, center.AddGoodsReturningAccepted(30, 100f), 0.001f);
            Assert.AreEqual(100f, center.AddGoodsReturningAccepted(40, 100f), 0.001f);

            Assert.IsTrue(world.Buildings.StartPlannedBuilding(tileIndex, 102, realm.realmId, realm, 91));
            Assert.AreEqual(0.25f, world.Buildings.AdvancePlannedConstruction(91, 5f), 0.001f);
            var buildings = new BuildingSystem(world.tiles, null, world);
            buildings.RestoreBuildings(world.Buildings.CaptureBuildings());
            Assert.AreEqual(1f, buildings.AdvancePlannedConstruction(91, 15f), 0.001f,
                "读档恢复后的计划必须按剩余真实工期完工");

            ActiveBuilding completed = buildings.CaptureBuildings().Find(b => b.buildingId == 102);
            Assert.IsNotNull(completed);
            SettlementBlock block = settlement.FindBlock(completed.completedBlockId);
            Assert.IsNotNull(block);
            Assert.AreEqual(SettlementBlockKind.Warehouse, block.kind);
            Assert.AreEqual(102, block.buildingDefId);
            Assert.AreEqual(2, block.level);
            FacilityData facility = settlement.facilities.Find(f => f.hostBlockId == block.blockId
                && f.facilityType == FacilityType.Warehouse);
            Assert.IsNotNull(facility);
            Assert.AreEqual(ConstructionState.Complete, facility.constructionState);
            string blockId = block.blockId;
            string facilityId = facility.facilityId;
            Assert.AreEqual(6000f, center.foodStorageCapacity, 0.001f);

            Assert.IsTrue(buildings.BuildBuilding(tileIndex, 104, realm.realmId, realm));
            Assert.AreEqual(102, block.buildingDefId, "升级完工前保留旧建筑");
            Assert.AreEqual(6000f, center.foodStorageCapacity, 0.001f, "升级完工前保留旧容量");
            Assert.IsFalse(buildings.CanBuildBuilding(tileIndex, 104, realm.realmId, realm),
                "同一节点不得重复升级");
            for (int i = 0; i < 30; i++) buildings.DailyTick();

            Assert.AreSame(block, settlement.FindBlock(blockId));
            Assert.AreEqual(104, block.buildingDefId);
            Assert.AreEqual(3, block.level);
            Assert.AreEqual(facilityId, settlement.facilities.Find(f => f.hostBlockId == blockId).facilityId);
            Assert.AreEqual(8500f, center.foodStorageCapacity, 0.001f);
            Assert.IsFalse(buildings.DemolishBuilding(tileIndex, 102),
                "旧前置记录不得凭相同 blockId 误拆升级后建筑");
            Assert.IsNotNull(settlement.FindBlock(blockId));

            var restored = new BuildingSystem(world.tiles, null, world);
            restored.RestoreBuildings(buildings.CaptureBuildings());
            Assert.IsTrue(restored.DemolishBuilding(tileIndex, 104));
            Assert.AreEqual(0, world.tiles[tileIndex].buildingLevels[(int)BuildingCategory.Agriculture],
                "拆除后不得由已移除实体或旧前置记录保留虚假建筑等级");
            Assert.IsNull(settlement.FindBlock(blockId));
            Assert.IsFalse(settlement.facilities.Exists(f => f.facilityId == facilityId));
            Assert.AreEqual(1000f, center.foodStorageCapacity, 0.001f);
            Assert.AreEqual(-1f, restored.AdvancePlannedConstruction(999, 1f), 0.001f,
                "孤儿施工计划必须明确失败");
        }

        [Test]
        public void TradeCenter_ClassifiedCapacityAndDto_PreserveLegacyAndOverstock()
        {
            var center = new TradeCenter
            {
                useFacilityStorage = true, foodStorageCapacity = 100f,
                saltStorageCapacity = 50f, goodsStorageCapacity = 100f, inventoryCapacity = 250f
            };
            center.ConfigureEdibleGoods(new[] { 0, 1 });
            Assert.AreEqual(80f, center.AddGoodsReturningAccepted(0, 80f), 0.001f);
            Assert.AreEqual(20f, center.AddGoodsReturningAccepted(1, 30f), 0.001f);
            Assert.AreEqual(50f, center.AddGoodsReturningAccepted(3, 60f), 0.001f);
            Assert.AreEqual(100f, center.AddGoodsReturningAccepted(30, 120f), 0.001f);
            Assert.AreEqual(0f, center.AddGoodsReturningAccepted(0, 1f), 0.001f);
            center.foodStorageCapacity = 10f;
            Assert.AreEqual(100f, center.GetEdibleStock(), 0.001f, "降容量不得删除超装库存");

            TradeCenter restored = TradeCenterDTO.FromTradeCenter(center).ToTradeCenter();
            Assert.IsTrue(restored.useFacilityStorage);
            Assert.AreEqual(50f, restored.saltStorageCapacity, 0.001f);
            Assert.AreEqual(100f, restored.GetEdibleStock(), 0.001f);
            TradeCenter legacy = new TradeCenterDTO { inventoryCapacity = 100f }.ToTradeCenter();
            Assert.IsFalse(legacy.useFacilityStorage);
            Assert.AreEqual(100f, legacy.AddGoodsReturningAccepted(30, 120f), 0.001f,
                "旧 DTO 缺省仍走旧总容量");
        }

        [Test]
        public void EconomyManager_DerivesCapacityOnlyFromValidRealHosts()
        {
            var tiles = new TileData[16];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = new TileData { tileIndex = i, regionId = 0, ownerRealmId = 1,
                    exists = true, isLand = true, buildingLevels = new int[6] };
            var settlement = new SettlementData { anchor = new AnchorData { tileIndex = 0 } };
            AddWarehouse(settlement, 102, 2);
            AddWarehouse(settlement, 104, 3);
            AddWarehouse(settlement, 105, 1);
            AddWarehouse(settlement, 505, 1);
            AddWarehouse(settlement, 106, 2, FacilityDamageState.Disabled);
            FacilityData treasury = AddWarehouse(settlement, 606, 1);
            var center = new TradeCenter { regionId = 0, useFacilityStorage = true };
            var realm = new RealmData { realmId = 1 };
            var economy = new EconomyManager(tiles, new Dictionary<int, TradeCenter> { [0] = center },
                new Dictionary<int, GoodsDef>(), new CurrencySystem(), new TaxSystem(),
                new Dictionary<int, RealmData> { [1] = realm }, 4,
                new Dictionary<int, SettlementData> { [0] = settlement });
            economy.BuildingDefs = new BuildingSystem(tiles).GetAllBuildingDefs();
            SettlementMarket market = settlement.GetOrCreateMarket();

            economy.UpdateStorageCapacities();

            Assert.AreEqual(13500f, center.foodStorageCapacity, 0.001f);
            Assert.AreEqual(1000f, center.saltStorageCapacity, 0.001f);
            Assert.AreEqual(4000f, center.goodsStorageCapacity, 0.001f);
            Assert.AreEqual(15500f, market.capacity, 0.001f,
                "聚落本地总库存汇总同一批食物、盐和普通货物宿主，但不计国库金库");
            TreasuryVault vault = TreasuryLedger.NationalVault(realm);
            Assert.IsTrue(vault.useFacilityStorage);
            Assert.AreEqual(5000f, vault.storageCapacity, 0.001f);
            vault.Add(40, 100f);
            treasury.damageState = FacilityDamageState.Destroyed;
            economy.UpdateStorageCapacities();
            Assert.AreEqual(15500f, market.capacity, 0.001f, "国库金库失效应不影响聚落实货容量");
            foreach (FacilityData facility in settlement.facilities)
                facility.damageState = FacilityDamageState.Destroyed;
            economy.UpdateStorageCapacities();
            Assert.AreEqual(0f, market.capacity, 0.001f, "所有本地仓储失效后不得回退旧公式复活容量");
            Assert.AreEqual(0f, vault.storageCapacity, 0.001f, "最后金库失效后不得回退无限容量");
            Assert.AreEqual(100f, vault.Get(40), 0.001f, "失效降容量不得删除国库库存");
        }

        private static FacilityData AddWarehouse(SettlementData settlement, int buildingId, int level,
            FacilityDamageState damage = FacilityDamageState.Intact)
        {
            SettlementBlock block = settlement.AddBlock(SettlementBlockKind.Warehouse,
                null, level, buildingDefId: buildingId);
            FacilityData facility = SettlementStructureCapacity.AddFacility(settlement, settlement,
                FacilityType.Warehouse, block.blockId, string.Empty, null, out _);
            facility.damageState = damage;
            return facility;
        }
    }
}
