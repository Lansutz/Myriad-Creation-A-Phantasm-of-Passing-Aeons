using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.Units;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Settlement;

internal static class Program
{
    private static int _assertions;
    private static int _wiring;

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new InvalidOperationException($"ASSERT {_assertions}: {message}");
    }

    private static void Near(float actual, float expected, string message, float epsilon = 0.001f)
        => Assert(Math.Abs(actual - expected) <= epsilon, $"{message}; expected={expected}, actual={actual}");

    private sealed class Fixture
    {
        public TileData[] tiles;
        public TradeCenter center;
        public SettlementData settlement;
        public RealmData realm;
        public GameWorld world;
        public EconomyManager economy;
        public BuildingSystem buildings;
    }

    private static Fixture CreateFixture(bool seedMaterials = false)
    {
        var tiles = new TileData[16];
        for (int i = 0; i < tiles.Length; i++)
        {
            tiles[i] = new TileData
            {
                regionId = 0, ownerRealmId = 1, exists = true, isLand = true,
                fertility = 0.5f, buildingLevels = new int[6], populationBlocks = new List<PopulationBlock>()
            };
        }
        var center = new TradeCenter { regionId = 0, centerTileIndex = 0, useFacilityStorage = true };
        var centers = new Dictionary<int, TradeCenter> { [0] = center };
        var settlement = new SettlementData { tileIndex = 0 };
        var settlements = new Dictionary<int, SettlementData> { [0] = settlement };
        var realm = new RealmData { realmId = 1, treasury = 5000f };
        var realms = new Dictionary<int, RealmData> { [1] = realm };
        var goods = GoodsDefinitions();
        var world = new GameWorld { tradeCenters = centers, settlements = settlements };
        var economy = new EconomyManager(tiles, centers, goods, new CurrencySystem(), new TaxSystem(),
            realms, 4, settlements);
        world.SetEconomyManager(economy);
        var buildings = new BuildingSystem(tiles, null, world);
        economy.BuildingDefs = buildings.GetAllBuildingDefs();
        economy.UpdateStorageCapacities();
        var fixture = new Fixture
        { tiles = tiles, center = center, settlement = settlement, realm = realm, world = world, economy = economy, buildings = buildings };
        if (seedMaterials)
        {
            Near(center.AddGoodsReturningAccepted(30, 1000f), 1000f, "wood fixture fits temporary goods storage");
            Near(center.AddGoodsReturningAccepted(40, 1000f), 1000f, "stone fixture fits temporary goods storage");
        }
        return fixture;
    }

    private static Dictionary<int, GoodsDef> GoodsDefinitions() => new Dictionary<int, GoodsDef>
    {
        [0] = new GoodsDef { goodsId = 0, edible = true, category = MyriadCreation.Core.Enums.GameEnums.GoodsCategory.Crop, baseValue = 1f, weight = 1f },
        [1] = new GoodsDef { goodsId = 1, edible = true, category = MyriadCreation.Core.Enums.GameEnums.GoodsCategory.Livestock, baseValue = 2f, weight = 1f },
        [3] = new GoodsDef { goodsId = 3, category = MyriadCreation.Core.Enums.GameEnums.GoodsCategory.Food, baseValue = 2f, weight = 1f },
        [30] = new GoodsDef { goodsId = 30, category = MyriadCreation.Core.Enums.GameEnums.GoodsCategory.Other, baseValue = 1f, weight = 1f },
        [40] = new GoodsDef { goodsId = 40, category = MyriadCreation.Core.Enums.GameEnums.GoodsCategory.Stone, baseValue = 2f, weight = 1f }
    };

    private static void AdvanceDays(BuildingSystem buildings, int days)
    {
        for (int i = 0; i < days; i++) buildings.DailyTick();
    }

    private static void BuildingLifecycle()
    {
        Fixture f = CreateFixture(true);
        Assert(f.buildings.CanBuildBuilding(0, 102, 1, f.realm), "new granary passes treasury, material and entity gates");
        Assert(f.buildings.BuildBuilding(0, 102, 1, f.realm), "new granary starts");
        Near(f.realm.treasury, 4700f, "treasury is charged once");
        Near(f.center.inventory[30], 990f, "wood is really consumed");
        Near(f.center.inventory[40], 980f, "stone is really consumed");
        Assert(f.buildings.CaptureBuildings().Count == 1, "one active construction record exists");
        f.world.WorldRules.settlementBuildingLimit = 1;
        float wood = f.center.inventory[30];
        float money = f.realm.treasury;
        Assert(!f.buildings.BuildBuilding(0, 102, 1, f.realm), "pending new storage reserves structure capacity");
        Near(f.center.inventory[30], wood, "capacity rejection does not consume materials");
        Near(f.realm.treasury, money, "capacity rejection does not consume treasury");

        AdvanceDays(f.buildings, 20);
        ActiveBuilding completed = f.buildings.CaptureBuildings()[0];
        SettlementBlock block = f.settlement.FindBlock(completed.completedBlockId);
        Assert(completed.isComplete && block != null && block.kind == SettlementBlockKind.Warehouse
            && block.buildingDefId == 102 && block.level == 2, "completion creates a real tier-2 warehouse block");
        Assert(f.settlement.facilities.Count == 1
            && f.settlement.facilities[0].facilityType == FacilityType.Warehouse
            && f.settlement.facilities[0].constructionState == ConstructionState.Complete
            && f.settlement.facilities[0].hostBlockId == block.blockId,
            "completion creates one real warehouse facility hosted by that block");
        Near(f.center.foodStorageCapacity, 6000f, "tier-2 granary adds 5000 food capacity to the 1000 baseline");
        Near(f.tiles[0].fertility, 0.5f, "storage does not apply generic fertility effects");
        string blockId = block.blockId;
        string facilityId = f.settlement.facilities[0].facilityId;

        Assert(f.buildings.BuildBuilding(0, 104, 1, f.realm), "upgrade can target the existing granary despite the new-building cap");
        Assert(f.settlement.facilities.Count == 1 && ReferenceEquals(block, f.settlement.FindBlock(blockId))
            && block.buildingDefId == 102, "upgrade construction preserves the old block and facility");
        Near(f.center.foodStorageCapacity, 6000f, "old capacity remains throughout upgrading");
        Assert(!f.buildings.CanBuildBuilding(0, 104, 1, f.realm), "the same node cannot receive duplicate upgrades");
        AdvanceDays(f.buildings, 30);
        Assert(ReferenceEquals(block, f.settlement.FindBlock(blockId)) && block.buildingDefId == 104
            && block.level == 3 && f.settlement.facilities.Count == 1
            && f.settlement.facilities[0].facilityId == facilityId,
            "upgrade replaces the same node rather than adding parallel entities");
        Near(f.center.foodStorageCapacity, 8500f, "tier-3 large granary provides 7500 plus baseline");
        Assert(!f.buildings.DemolishBuilding(0, 102), "stale pre-upgrade record cannot demolish the upgraded entity");
        Assert(f.settlement.FindBlock(blockId) != null && f.settlement.facilities.Count == 1,
            "failed stale demolition leaves the upgraded carrier intact");

        var restored = new BuildingSystem(f.tiles, null, f.world);
        restored.RestoreBuildings(f.buildings.CaptureBuildings());
        Assert(restored.CaptureBuildings().Count == 2, "completed construction history round-trips through capture/restore");
        Assert(restored.DemolishBuilding(0, 104), "restored upgraded record can demolish its real carrier");
        Assert(f.tiles[0].buildingLevels[(int)BuildingCategory.Agriculture] == 0,
            "demolition cannot retain a phantom tier from the removed entity or stale prerequisite");
        Assert(f.settlement.FindBlock(blockId) == null && f.settlement.facilities.Count == 0,
            "demolition removes both the block and hosted facility");
        Near(f.center.foodStorageCapacity, 1000f, "last granary removal returns to temporary food baseline");
        Near(f.buildings.AdvancePlannedConstruction(999, 1f), -1f, "orphan construction plan explicitly fails");
    }

    private static void FailureAndPlannedPersistence()
    {
        Fixture noMaterials = CreateFixture();
        float money = noMaterials.realm.treasury;
        Assert(!noMaterials.buildings.BuildBuilding(0, 102, 1, noMaterials.realm), "missing real materials blocks construction");
        Near(noMaterials.realm.treasury, money, "material rejection leaves treasury unchanged");
        Assert(noMaterials.buildings.CaptureBuildings().Count == 0, "material rejection creates no active record");

        Fixture noMoney = CreateFixture(true);
        noMoney.realm.treasury = 0f;
        float wood = noMoney.center.inventory[30];
        Assert(!noMoney.buildings.BuildBuilding(0, 102, 1, noMoney.realm), "missing treasury blocks construction");
        Near(noMoney.center.inventory[30], wood, "treasury rejection leaves all materials untouched");
        Assert(noMoney.buildings.CaptureBuildings().Count == 0, "treasury rejection creates no active record");

        Fixture rollback = CreateFixture(true);
        Assert(rollback.buildings.BuildBuilding(0, 102, 1, rollback.realm), "rollback fixture starts while facility capacity is available");
        rollback.world.WorldRules.settlementFacilityLimit = 0;
        AdvanceDays(rollback.buildings, 20);
        Assert(rollback.settlement.blocks.Count == 0 && rollback.settlement.facilities.Count == 0,
            "facility creation failure rolls back the newly created block");
        Assert(rollback.buildings.CaptureBuildings().Count == 0 && rollback.tiles[0].buildingLevels[0] == 0,
            "failed entity completion neither leaves an active record nor applies building effects");

        Fixture planned = CreateFixture(true);
        Assert(planned.buildings.StartPlannedBuilding(0, 102, 1, planned.realm, 77), "planned construction starts");
        Near(planned.buildings.AdvancePlannedConstruction(77, 5f), 0.25f, "planned progress uses real construction duration");
        ActiveBuilding saved = planned.buildings.CaptureBuildings()[0];
        Assert(saved.remainingDays == 15 && saved.constructionPlanId == 77, "in-progress plan state is captured");
        var restored = new BuildingSystem(planned.tiles, null, planned.world);
        restored.RestoreBuildings(planned.buildings.CaptureBuildings());
        Near(restored.AdvancePlannedConstruction(77, 15f), 1f, "restored planned construction completes normally");
        Assert(planned.settlement.facilities.Count == 1 && planned.settlement.blocks.Count == 1,
            "restored planned completion creates exactly one carrier chain");
    }

    private static void ClassifiedStorageAndDto()
    {
        var center = new TradeCenter
        {
            useFacilityStorage = true, foodStorageCapacity = 100f,
            saltStorageCapacity = 50f, goodsStorageCapacity = 100f, inventoryCapacity = 250f
        };
        center.ConfigureEdibleGoods(new[] { 0, 1 });
        Near(center.AddGoodsReturningAccepted(0, 80f), 80f, "first edible goods accepted");
        Near(center.AddGoodsReturningAccepted(1, 30f), 20f, "edible goods share only food capacity");
        Near(center.AddGoodsReturningAccepted(3, 60f), 50f, "salt uses its own capacity");
        Near(center.AddGoodsReturningAccepted(30, 120f), 100f, "general goods do not consume food or salt capacity");
        Near(center.AddGoodsReturningAccepted(0, 1f), 0f, "full food category rejects later additions");
        Near(center.inventory[0] + center.inventory[1], 100f, "partial edible acceptance is exact");
        center.foodStorageCapacity = 10f;
        Near(center.GetEdibleStock(), 100f, "lowering capacity never deletes overstock");
        Near(center.GetCapacityLeftForGoods(0), 0f, "overstock only prevents new edible intake");

        var cargo = new Dictionary<int, float> { [0] = 10f, [3] = 10f };
        Near(EconomyManager.DeliverCargo(center, cargo), 0f, "full classified destination accepts no cargo");
        Near(cargo[0] + cargo[3], 20f, "rejected caravan cargo remains in transit");

        var legacy = new TradeCenterDTO { regionId = 9, inventoryCapacity = 100f }.ToTradeCenter();
        Assert(!legacy.useFacilityStorage, "legacy DTO defaults to old aggregate-capacity behavior");
        Near(legacy.AddGoodsReturningAccepted(30, 120f), 100f, "legacy center still uses aggregate capacity");
        var modern = new TradeCenter
        {
            regionId = 4, useFacilityStorage = true, foodStorageCapacity = 111f,
            saltStorageCapacity = 222f, goodsStorageCapacity = 333f, inventoryCapacity = 666f
        };
        modern.inventory[0] = 12f;
        TradeCenter roundTrip = TradeCenterDTO.FromTradeCenter(modern).ToTradeCenter();
        Assert(roundTrip.useFacilityStorage && roundTrip.regionId == 4, "classified DTO preserves model identity");
        Near(roundTrip.foodStorageCapacity + roundTrip.saltStorageCapacity + roundTrip.goodsStorageCapacity,
            666f, "classified capacities round-trip exactly");
        Near(roundTrip.inventory[0], 12f, "DTO inventory round-trips");

        var vault = new TreasuryVault { useFacilityStorage = true, storageCapacity = 5f };
        Near(vault.AddReturningAccepted(40, 10f), 5f, "national vault partially accepts up to real capacity");
        Near(vault.AddReturningAccepted(40, 1f), 0f, "full national vault rejects later intake");
        vault.storageCapacity = 2f;
        Near(vault.Get(40), 5f, "lowering vault capacity preserves overstock");
        var legacyVault = new TreasuryVault();
        Near(legacyVault.AddReturningAccepted(40, 10f), 10f, "legacy vault remains unlimited");
    }

    private static FacilityData AddWarehouse(SettlementData settlement, int buildingId, int level,
        FacilityDamageState damage = FacilityDamageState.Intact)
    {
        SettlementBlock block = settlement.AddBlock(SettlementBlockKind.Warehouse, null, level,
            buildingDefId: buildingId);
        FacilityData facility = SettlementStructureCapacity.AddFacility(settlement, settlement,
            FacilityType.Warehouse, block.blockId, string.Empty, null, out _);
        facility.damageState = damage;
        return facility;
    }

    private static void DerivedCapacity()
    {
        Fixture f = CreateFixture();
        AddWarehouse(f.settlement, 102, 2);
        AddWarehouse(f.settlement, 104, 3);
        AddWarehouse(f.settlement, 105, 1);
        AddWarehouse(f.settlement, 505, 1);
        AddWarehouse(f.settlement, 106, 2, FacilityDamageState.Disabled);
        FacilityData treasury = AddWarehouse(f.settlement, 606, 1);
        SettlementMarket market = f.settlement.GetOrCreateMarket();
        f.economy.UpdateStorageCapacities();
        Near(f.center.foodStorageCapacity, 13500f, "food capacity is host level times content capacity plus baseline");
        Near(f.center.saltStorageCapacity, 1000f, "disabled salt storage is excluded");
        Near(f.center.goodsStorageCapacity, 4000f, "goods storage includes the non-deadlocked temporary baseline");
        Near(f.center.inventoryCapacity, 18500f, "aggregate display capacity equals classified capacity sum");
        Near(market.capacity, 15500f, "settlement market sums real food salt and goods hosts without regional baselines or treasury");
        TreasuryVault vault = TreasuryLedger.NationalVault(f.realm);
        Assert(vault.useFacilityStorage, "first real treasury facility activates classified national storage");
        Near(vault.storageCapacity, 5000f, "tier-1 treasury capacity derives from its real host");

        vault.Add(40, 100f);
        f.center.inventory[0] = 20000f;
        treasury.damageState = FacilityDamageState.Destroyed;
        foreach (FacilityData facility in f.settlement.facilities)
            if (facility.facilityType == FacilityType.Warehouse) facility.damageState = FacilityDamageState.Destroyed;
        f.economy.UpdateStorageCapacities();
        Near(vault.storageCapacity, 0f, "last treasury facility loss leaves zero rather than infinite capacity");
        Near(vault.Get(40), 100f, "treasury overstock is not deleted when capacity disappears");
        Near(f.center.foodStorageCapacity, 1000f, "destroyed regional facilities return to baseline only");
        Near(f.center.saltStorageCapacity, 0f, "salt has no temporary baseline");
        Near(f.center.goodsStorageCapacity, 2000f, "general goods retain their temporary baseline");
        Near(f.center.inventory[0], 20000f, "regional overstock survives capacity loss");
        Near(market.capacity, 0f, "settlement capacity does not revive through the legacy formula after all real hosts fail");
    }

    private static void TaxConservation()
    {
        Fixture f = CreateFixture();
        f.realm.taxSystem.reserveDays = 0;
        f.realm.taxSystem.transportLossPerTile = 0.1f;
        f.realm.taxSystem.miningTax = 0.1f;
        f.realm.coreTiles.Add(1);
        f.realm.adminDivisions.Add(new AdminDivision { holderCharacterId = 7, level = 2, tiles = new List<int> { 0 } });
        var characters = new CharacterManager();
        characters.Add(7, new CharacterData { isAlive = true, currentTile = 0 });
        f.center.inventory[40] = 100f;
        TreasuryVault vault = TreasuryLedger.NationalVault(f.realm);
        vault.useFacilityStorage = true;
        vault.storageCapacity = 5f;
        TaxReceiptLedger.Reset();

        TaxCollectionResult result = TaxCollectionSystem.Collect(f.realm, characters, f.tiles,
            f.world.tradeCenters, GoodsDefinitions(), 100, 1f, 4);
        Near(result.goodsCollected, 5f, "tax result records only actual national intake");
        Assert(result.receipts == 1 && result.regions == 1, "only one actual taxable delivery is recorded");
        Near(vault.Get(40), 5f, "national vault receives its accepted amount");
        float local = f.center.inventory[40];
        float shipped = 100f - local;
        float loss = shipped - vault.Get(40);
        Near(shipped, 5f / 0.9f, "local stock is reduced only by the amount actually shipped");
        Near(loss, 5f / 0.9f - 5f, "shipped minus delivered is the transport loss");
        Near(local + vault.Get(40) + loss, 100f, "local plus national plus loss conserves the original stock");
        Assert(TaxReceiptLedger.Records.Count == 1, "one real receipt is written");
        Near(TaxReceiptLedger.Records[0].amount, 5f, "receipt uses delivered rather than requested amount");

        TaxCollectionResult rejected = TaxCollectionSystem.Collect(f.realm, characters, f.tiles,
            f.world.tradeCenters, GoodsDefinitions(), 101, 1f, 4);
        Near(rejected.goodsCollected, 0f, "full vault produces no fictitious tax");
        Near(f.center.inventory[40], local, "vault rejection leaves the next taxable amount in local storage");
        Assert(TaxReceiptLedger.Records.Count == 1, "vault rejection writes no additional receipt");
    }

    [Serializable]
    private sealed class BuildingWrapper { public List<BuildingContentDef> buildings { get; set; } }

    private static void ContentAndWiring()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string jsonPath = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets/Base/Building/Buildings.json");
        BuildingWrapper wrapper = JsonSerializer.Deserialize<BuildingWrapper>(File.ReadAllText(jsonPath),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true, IncludeFields = true });
        Assert(wrapper?.buildings != null && wrapper.buildings.Count == 37, "shipped content contains 37 building definitions");
        var ids = new HashSet<int>();
        foreach (BuildingContentDef def in wrapper.buildings)
        {
            Assert(def.buildingId > 0 && ids.Add(def.buildingId), "building id is positive and unique: " + def.buildingId);
            if (def.storageKind != 0) Assert(def.capacityPerTier > 0f, "storage content has positive capacity: " + def.buildingId);
            if (def.upgradeFrom > 0) Assert(def.upgradeDays > 0 && def.upgradeMaterials != null,
                "upgrade content has duration and material list: " + def.buildingId);
        }
        BuildingCatalog.ResetContent();
        BuildingCatalog.LoadFromContent(wrapper.buildings);
        Assert(BuildingCatalog.IsLoaded && BuildingCatalog.All.Count == 37, "real catalog loads every shipped row");
        BuildingDef granary = BuildingCatalog.All[102];
        Assert(granary.storageKind == StorageKind.Food, "granary content becomes food storage");
        Near(granary.capacityPerTier, 2500f, "granary per-tier capacity survives content conversion");
        BuildingDef large = BuildingCatalog.All[104];
        Assert(large.upgradeFrom == 102 && large.upgradeDays == 30, "large granary upgrade identity and duration survive conversion");
        Near(large.upgradeMaterials[30], 20f, "upgrade material dictionary survives content conversion");
        Assert(BuildingCatalog.All[105].storageKind == StorageKind.Salt
            && BuildingCatalog.All[505].storageKind == StorageKind.Goods
            && BuildingCatalog.All[606].storageKind == StorageKind.Treasury,
            "salt, goods and treasury categories load without enum remapping");
        BuildingCatalog.ResetContent();

        string saveSystem = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveSystem.cs");
        Assert(saveSystem.Contains("data.activeBuildings = world.Buildings?.CaptureBuildings()")
            && saveSystem.Contains("world.Buildings?.RestoreBuildings(data.activeBuildings)"),
            "main SaveSystem captures and restores construction records"); _wiring++;
        string saveData = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveData.cs");
        Assert(saveData.Contains("public List<ActiveBuilding> activeBuildings"), "save DTO contains optional construction records"); _wiring++;
        string plan = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/ConstructionPlanSystem.cs");
        Assert(plan.Contains("if (num < 0f)") && plan.Contains("construction_entity_failed"),
            "plan executor propagates real entity completion failure"); _wiring++;
        string world = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(world.Contains("_economyManager.BuildingDefs = _buildingSystem.GetAllBuildingDefs()")
            && world.Contains("useFacilityStorage = true"), "real world injects building definitions and classified storage"); _wiring++;
        string persistence = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Persistence.cs");
        Assert(persistence.Contains("_economyManager?.UpdateStorageCapacities()"),
            "loaded worlds recompute entity-derived storage"); _wiring++;
        string contentTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/BuildingContentTests.cs");
        Assert(contentTests.Contains("Assert.AreEqual(37, wrapper.buildings.Count)")
            && contentTests.Contains("def.upgradeMaterials[40]"), "Unity content tests cover 37 rows and upgrade conversion"); _wiring++;
        string aiTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/ConstructionPlanAITests.cs");
        Assert(aiTests.Contains("center.AddGoodsReturningAccepted(30, 100f)"),
            "Unity rich-realm AI test prepares real regional construction materials"); _wiring++;
        string storageTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/StorageVerticalSliceTests.cs");
        Assert(storageTests.Contains("PlannedGranary_UpgradeRestoreAndDemolish_UseSameRealCarrier")
            && storageTests.Contains("EconomyManager_DerivesCapacityOnlyFromValidRealHosts"),
            "Unity behavior tests cover planned restoration, upgrade identity and derived capacity"); _wiring++;
        string taxTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/TaxSingleSourceTests.cs");
        Assert(taxTests.Contains("FacilityVault_PartialIntake_ConservesLocalShippedAndTransportLoss"),
            "Unity tax tests cover partial national intake and transport-loss conservation"); _wiring++;
        Assert(aiTests.Contains("RichRealmWithoutConstructionMaterials_DoesNotIssueConstructionPlan"),
            "Unity AI tests cover treasury-rich but material-starved rejection"); _wiring++;
        string roundTripTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/SaveSystemRoundTripTests.cs");
        Assert(roundTripTests.Contains("constructionPlanId = 977")
            && roundTripTests.Contains("loaded.Buildings.CaptureBuildings()"),
            "Unity main-save round trip covers active construction identity and remaining duration"); _wiring++;
        string settlementEconomyTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/SettlementEconomyTests.cs");
        Assert(settlementEconomyTests.Contains("DefinedWarehouseCapacity_SumsValidHostsAndDoesNotReviveDisabledStorage"),
            "Unity world tests cover multiple defined hosts and disabled-capacity exclusion"); _wiring++;
        string treasuryLedger = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/TreasuryLedger.cs");
        Assert(!treasuryLedger.Contains("ReconcileNationalCurrency"),
            "dead currency reconciliation cannot create a second abstract-money balance"); _wiring++;
    }

    public static int Main()
    {
        BuildingCatalog.ResetContent();
        BuildingLifecycle();
        FailureAndPlannedPersistence();
        ClassifiedStorageAndDto();
        DerivedCapacity();
        TaxConservation();
        ContentAndWiring();
        Console.WriteLine($"STORAGE_READ_MODEL_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
        return 0;
    }

    private static string Read(string root, string relative)
    {
        string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert(File.Exists(path), "required source exists: " + relative);
        return File.ReadAllText(path);
    }
}
