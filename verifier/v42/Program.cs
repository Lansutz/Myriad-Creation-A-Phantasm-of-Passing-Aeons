using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Content.Modding;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Generation;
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

    private static void Near(float expected, float actual, string message, float tolerance = 0.0001f)
    {
        Assert(Math.Abs(expected - actual) <= tolerance,
            $"{message}; expected={expected}, actual={actual}");
    }

    public static int Main()
    {
        try
        {
            RollingCacheAndClimateInvalidation();
            AgricultureAssetCountingAndDelivery();
            ToolFactorsAndRegionalConservation();
            InnovationFactorsReachRealProduction();
            RoutePathfindingBehavior();
            RouteRepairAndMovementConservation();
            TransportAccessibilityAndConservation();
            ThreeFieldInnovationProgression();
            DraftAnimalAndMountedCourierConservation();
            IrrigationCanalsRequireRealWaterAndBuildings();
            TerracingRequiresCompletedFarmsSlopeWaterAndRealmInnovation();
            ChemicalFertilizerRecipeAndRegionalConsumption();
            WaterMillingStableRecipePriorityAndRiverConservation();
            LivestockPastureLifecycleSlaughterAndLoading();
            PackAnimalBidirectionalTransferConservation();
            GenericPackAnimalProvisioningConservation();
            MultiSpeciesPackAnimalManifestConservation();
            ContentDefinitionsAndUnityTestCoverage();
            NamingGrammarAndSemanticConceptChecks();
            NamingConsumersChecks();
            NamingTypologyChecks();
            TitleAffixDeityChecks();
            ArchetypeAndOfficeChecks();
            SemanticOfficeRefinementChecks();
            ReligionContextNamingChecks();
            FamilyDerivationChecks();
            NonPersonNamingChecks();
            MultiLanguageModSaveChecks();
            RunWiringChecks();
            Console.WriteLine($"MULTI_LANGUAGE_MOD_SAVE_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("MULTI_LANGUAGE_MOD_SAVE_CORE_CHECK_FAILED " + ex);
            return 1;
        }
    }

    private static void RollingCacheAndClimateInvalidation()
    {
        TileData[] tiles = { YieldTile(), YieldTile() };
        TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        EconomyManager economy = new EconomyManager(
            tiles,
            new Dictionary<int, TradeCenter> { [0] = center },
            new Dictionary<int, GoodsDef>
            {
                [0] = new GoodsDef
                {
                    goodsId = 0, goodsName = "粮食", category = GameEnums.GoodsCategory.Food,
                    baseValue = 1f, weight = 0.1f, edible = true
                }
            },
            new CurrencySystem(), new TaxSystem());
        float yieldPerTile = AgricultureYield.Compute(tiles[0]);
        Assert(yieldPerTile > 0f, "fixture starts with productive computed NPP");

        economy.ProduceResources(0f);
        Near(0f, Stock(center), "zero-day cache priming does not create food", 0f);
        tiles[1].npp = 0f;
        economy.ProduceResources();
        Near(yieldPerTile * 2f, Stock(center),
            "two-tile rolling cache updates only the cursor tile before invalidation");
        Assert(tiles[1].nppInitialized && tiles[1].npp == 0f,
            "second tile is now genuinely computed barren land");

        float beforeInvalidation = Stock(center);
        economy.InvalidateCropYieldCache();
        economy.ProduceResources();
        Near(beforeInvalidation + yieldPerTile, Stock(center),
            "invalidation fully recomputes cache and stops stale barren-land production");
        float afterInvalidation = Stock(center);
        economy.ProduceResources();
        Near(afterInvalidation + yieldPerTile, Stock(center),
            "subsequent rolling refresh preserves the recomputed zero-NPP state");
    }

    private static void AgricultureAssetCountingAndDelivery()
    {
        TileData[] tiles = { YieldTile() };
        tiles[0].isRiver = true;
        TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        SettlementData embedded = new SettlementData { tileIndex = 0 };
        SettlementBlock farmHost = embedded.AddBlock(SettlementBlockKind.Farm);
        FacilityData farm = new FacilityData
        {
            facilityType = FacilityType.Farm, constructionState = ConstructionState.Complete,
            damageState = FacilityDamageState.Intact, hostBlockId = farmHost.blockId
        };
        embedded.facilities.Add(farm);
        embedded.facilities.Add(new FacilityData
        {
            facilityType = FacilityType.Farm, constructionState = ConstructionState.Complete,
            damageState = FacilityDamageState.Intact, hostBlockId = "missing-host"
        });

        SettlementData independent = new SettlementData { tileIndex = 0 };
        SettlementBlock manorHost = independent.AddBlock(SettlementBlockKind.Manor);
        independent.facilities.Add(new FacilityData
        {
            facilityType = FacilityType.Manor, constructionState = ConstructionState.Complete,
            damageState = FacilityDamageState.Intact, hostBlockId = manorHost.blockId
        });
        independent.facilities.Add(new FacilityData
        {
            facilityType = FacilityType.Farm, constructionState = ConstructionState.Complete,
            damageState = FacilityDamageState.Intact, hostBlockId = manorHost.blockId
        });

        BuildingSystem buildings = new BuildingSystem(tiles);
        buildings.RestoreBuildings(new[]
        {
            new ActiveBuilding { buildingId = 100, tileIndex = 0, isComplete = true },
            new ActiveBuilding { buildingId = 101, tileIndex = 0, isComplete = true },
            new ActiveBuilding { buildingId = 100, tileIndex = 0, isComplete = false },
            new ActiveBuilding { buildingId = 102, tileIndex = 0, isComplete = true },
            new ActiveBuilding { buildingId = 103, tileIndex = 0, isComplete = true }
        });
        EconomyManager economy = new EconomyManager(
            tiles, new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(),
            settlements: new Dictionary<int, SettlementData> { [0] = embedded, [7] = independent });
        economy.Buildings = buildings;

        float expected = AgricultureYield.AssetMultiplier(1, 1, 1, 1);
        Near(expected, economy.GetAgricultureAssetMultiplier(0),
            "embedded farm and independent manor each count once; invalid hosts and non-production buildings do not count");
        float baseYield = AgricultureYield.Compute(tiles[0]);
        economy.ProduceResources();
        Near(baseYield * expected, Stock(center), "real asset multiplier reaches actual regional food delivery");

        farm.damageState = FacilityDamageState.Disabled;
        float withoutFarm = AgricultureYield.AssetMultiplier(0, 1, 1, 1);
        economy.InvalidateCropYieldCache();
        economy.ProduceResources();
        Near(baseYield * (expected + withoutFarm), Stock(center),
            "disabled farm loses its bonus on the next invalidated production pass");

        independent.IsRuined = true;
        float buildingsOnly = AgricultureYield.AssetMultiplier(0, 0, 1, 1);
        economy.InvalidateCropYieldCache();
        economy.ProduceResources();
        Near(baseYield * (expected + withoutFarm + buildingsOnly), Stock(center),
            "ruined independent estate contributes no facility bonus and no independent identity bonus");

        farmHost.enabled = false;
        embedded.IsRuined = false;
        independent.IsRuined = false;
        Near(withoutFarm, economy.GetAgricultureAssetMultiplier(0),
            "disabled farm host and mismatched farm-at-manor do not count, while the valid manor bonus remains");
        Near(AgricultureYield.MaxAssetMultiplier, AgricultureYield.AssetMultiplier(100, 100, 100, 100),
            "asset multiplier is capped", 0f);
        Near(1f, AgricultureYield.AssetMultiplier(-10, -10, -10, -10),
            "negative asset counts cannot reduce or corrupt production", 0f);

        tiles[0].isRiver = false;
        tiles[0].npp = 0f;
        economy.InvalidateCropYieldCache();
        float beforeBarren = Stock(center);
        economy.ProduceResources();
        Near(beforeBarren, Stock(center), "assets cannot produce food on computed zero-NPP land", 0f);
        tiles[0].npp = 0.6f;
        tiles[0].populationBlocks[0].count = 0f;
        economy.InvalidateCropYieldCache();
        economy.ProduceResources();
        Near(beforeBarren, Stock(center), "assets cannot produce food without agricultural labor", 0f);
    }

    private static void ToolFactorsAndRegionalConservation()
    {
        Near(0.25f, AgricultureProductionFactors.ToolCoverage(200f, 1f),
            "one tool set is shared across 200 farmers rather than duplicated per tile");
        Near(1.125f, AgricultureProductionFactors.ToolMultiplier(0.25f),
            "partial tool coverage has a bounded fractional effect");
        Near(1.5f, AgricultureProductionFactors.ToolMultiplier(2f),
            "tool multiplier is capped at full coverage");
        Near(0f, AgricultureProductionFactors.ToolCoverage(0f, 10f), "no labor means no tool coverage", 0f);
        Near(0f, AgricultureProductionFactors.ToolCoverage(100f, float.NaN), "NaN stock cannot create coverage", 0f);
        Near(0f, AgricultureProductionFactors.ToolCoverage(100f, float.PositiveInfinity),
            "infinite stock is rejected rather than creating an infinite factor", 0f);
        Near(0f, AgricultureProductionFactors.ToolWear(100f, 1f, 0f), "zero-day priming causes no wear", 0f);
        Near(0f, AgricultureProductionFactors.ToolWear(0f, 1f, 360f), "no labor causes no wear", 0f);
        Near(0.2f, AgricultureProductionFactors.ToolWear(50f, 1f, 360f),
            "one actively used set wears at the configured annual rate");
        Near(1f, AgricultureProductionFactors.ToolWear(50f, 1f, 36000f),
            "wear can never remove more than actual stock");

        TileData[] tiles = { YieldTile(), YieldTile() };
        TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        center.inventory[AgricultureProductionFactors.FarmToolsGoodsId] = 1f;
        EconomyManager economy = new EconomyManager(
            tiles, new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem());
        float baseYield = AgricultureYield.Compute(tiles[0]);
        economy.ProduceResources(0f);
        Near(0f, Stock(center), "tool-aware cache priming still creates no food", 0f);
        Near(1f, center.inventory[72], "tool-aware cache priming causes no wear", 0f);
        economy.ProduceResources();
        Near(baseYield * 2f * 1.125f, Stock(center),
            "two productive tiles share one real regional tool set");
        Near(1f - 0.2f / 360f, center.inventory[72],
            "actual tool stock wears once at regional level");

        tiles[0].npp = tiles[1].npp = 0f;
        economy.InvalidateCropYieldCache();
        float foodBefore = Stock(center);
        float toolsBefore = center.inventory[72];
        economy.ProduceResources();
        Near(foodBefore, Stock(center), "barren land gains nothing from tools", 0f);
        Near(toolsBefore, center.inventory[72], "barren land causes no tool wear", 0f);
    }

    private static void InnovationFactorsReachRealProduction()
    {
        Near(1f, AgricultureProductionFactors.InnovationMultiplier(false, false, true, 0f),
            "heavy plow knowledge alone has no physical effect without tools", 0f);
        Near(1.25f, AgricultureProductionFactors.InnovationMultiplier(true, true, true, 0f),
            "rotation and plow knowledge work while heavy plow waits for tools", 0f);
        Near(1.35f, AgricultureProductionFactors.InnovationMultiplier(true, true, true, 0.5f),
            "heavy plow scales by real tool coverage");
        Near(1f, AgricultureProductionFactors.InnovationMultiplier(false, false, false, float.NaN),
            "invalid coverage cannot corrupt innovation output", 0f);

        TileData[] tiles = { YieldTile() };
        tiles[0].ownerRealmId = 1;
        TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        EconomyManager economy = new EconomyManager(
            tiles, new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem());
        InnovationTree innovations = new InnovationTree();
        economy.Innovations = innovations;
        float baseYield = AgricultureYield.Compute(tiles[0]);
        economy.ProduceResources();
        Near(baseYield, Stock(center), "uncompleted innovations do not change production");

        innovations.GrantForCheck(102);
        innovations.GrantForCheck(921);
        innovations.GrantForCheck(104);
        economy.ProduceResources();
        Near(baseYield * (1f + 1.25f), Stock(center),
            "completed rotation and plow knowledge reaches production; heavy plow remains inactive without tools");

        center.inventory[72] = 2f;
        economy.ProduceResources();
        Near(baseYield * (1f + 1.25f + 2.175f), Stock(center),
            "full tool coverage activates both the tool factor and heavy plow knowledge");
        Near(2f - 2f * 0.2f / 360f, center.inventory[72],
            "two required sets wear once during the tool-active production day");
    }

    private static void RoutePathfindingBehavior()
    {
        TileData[] land = LandTiles(25);
        land[1].passable = false;
        land[6].passable = false;
        Assert(TradeRoutePathfinding.TryFindPath(land, 5, 0, 4,
            out List<int> detour, out MyriadCreation.World.Hydrology.TransportMode detourMode),
            "a real detour exists around blocked tiles");
        Assert(detourMode == MyriadCreation.World.Hydrology.TransportMode.Land,
            "land-only map remains land transport");
        Assert(detour.Count > 5 && !detour.Contains(1) && !detour.Contains(6),
            "detour contains intermediate nodes and never crosses blocked tiles");
        Assert(TradeRoutePathfinding.IsUsablePath(land, 5,
            new TradeRoute { transportMode = detourMode, nodeTileIndices = detour }, 0, 4),
            "returned detour passes the shared continuity validator");

        land[3].passable = false;
        land[8].passable = false;
        land[9].passable = false;
        Assert(!TradeRoutePathfinding.TryFindPath(land, 5, 0, 4, out _, out _),
            "isolated destination cannot be reached by endpoint teleport");

        TileData[] roads = LandTiles(15);
        roads[1].slopeDegree = roads[2].slopeDegree = roads[3].slopeDegree = 30f;
        roads[6].passable = roads[7].passable = roads[8].passable = false;
        Assert(TradeRoutePathfinding.TryFindPath(roads, 5, 0, 4,
            out List<int> withoutRoads, out _), "rough direct row still permits a real detour");
        Assert(!withoutRoads.Contains(1) && !withoutRoads.Contains(2) && !withoutRoads.Contains(3),
            "high-cost rough row loses to a cheaper passable route");
        roads[1].roadLevel = roads[2].roadLevel = roads[3].roadLevel = GameEnums.RoadLevel.ImperialHighway;
        Assert(TradeRoutePathfinding.TryFindPath(roads, 5, 0, 4,
            out List<int> withRoads, out _), "road-equipped route is found");
        Assert(withRoads.Contains(1) && withRoads.Contains(2) && withRoads.Contains(3),
            "real road movement costs change the selected path rather than only a display bonus");

        TileData[] sea = LandTiles(5);
        for (int i = 1; i <= 3; i++)
            sea[i] = new TileData
            {
                exists = true, isLand = false, passable = false,
                oceanTier = GameEnums.OceanTier.DeepSea
            };
        Assert(TradeRoutePathfinding.TryFindPath(sea, 5, 0, 4,
            out List<int> seaPath, out MyriadCreation.World.Hydrology.TransportMode seaMode),
            "coastal centers can use connected sea water");
        Assert(seaMode == MyriadCreation.World.Hydrology.TransportMode.Sea,
            "crossing ocean tiles selects sea transport");
        Assert(seaPath.Count == 5 && seaPath[0] == 0 && seaPath[1] == 1
            && seaPath[2] == 2 && seaPath[3] == 3 && seaPath[4] == 4,
            "sea route includes both land endpoints and every contiguous water node");
        Assert(TradeRoutePathfinding.IsUsablePath(sea, 5,
            new TradeRoute { transportMode = seaMode, nodeTileIndices = seaPath }, 0, 4),
            "water route validator accepts real navigable nodes");

        TileData[] river = LandTiles(5);
        for (int i = 1; i <= 3; i++)
        {
            river[i].isRiver = true;
            river[i].riverStreamOrder = 2;
            river[i].riverWidthMeters = 25f;
            river[i].riverDepthMeters = 1f;
        }
        Assert(TradeRoutePathfinding.TryFindPath(river, 5, 0, 4,
            out List<int> riverPath, out MyriadCreation.World.Hydrology.TransportMode riverMode),
            "navigable river connects the same centers");
        Assert(riverMode == MyriadCreation.World.Hydrology.TransportMode.River && riverPath.Count == 5,
            "river-only water path remains river transport with real nodes");
    }

    private static void RouteRepairAndMovementConservation()
    {
        TileData[] tiles = LandTiles(32);
        TradeCenter origin = new TradeCenter { regionId = 0, centerTileIndex = 0 };
        TradeCenter target = new TradeCenter { regionId = 1, centerTileIndex = 7 };
        origin.tradeRoutes.Add(new TradeRoute
        {
            fromRegionId = 0, toRegionId = 1,
            nodeTileIndices = new List<int> { 0, 7 }, currentEfficiency = 1f
        });
        EconomyManager economy = new EconomyManager(tiles,
            new Dictionary<int, TradeCenter> { [0] = origin, [1] = target }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 8);
        var caravan = new Caravan
        {
            caravanId = 88, fromRegionId = 0, toRegionId = 1, toSettlementId = 42,
            currentNodeIndex = 1, moveProgress = 0.4f
        };
        caravan.cargo[0] = 25f;
        economy.RegisterCaravan(caravan);

        Assert(economy.EnsureTradeRoutes() == 0, "legacy repair is not counted as a duplicate new route");
        TradeRoute repaired = origin.tradeRoutes[0];
        Assert(repaired.nodeTileIndices.Count == 8 && repaired.fromRegionId == 0 && repaired.toRegionId == 1,
            "legacy endpoints gain the real intermediate path without changing route identity");
        Assert(caravan.caravanId == 88 && caravan.toSettlementId == 42
            && caravan.cargo[0] == 25f && Math.Abs(caravan.moveProgress - 0.4f) < 0.0001f,
            "repair preserves caravan id, destination settlement, cargo and fractional progress");
        Assert(caravan.currentNodeIndex == repaired.nodeTileIndices.Count - 1,
            "legacy final-node progress maps to the repaired final node rather than restarting");

        tiles[6].passable = tiles[14].passable = tiles[15].passable = false;
        economy.EnsureTradeRoutes();
        Assert(repaired.nodeTileIndices.Count == 0 && repaired.currentEfficiency == 0f,
            "unreachable legacy route becomes empty and inactive while recovery is impossible");
        economy.MoveCaravans();
        Assert(economy.GetActiveCaravans().Count == 1 && caravan.cargo[0] == 25f
            && target.inventory.GetValueOrDefault(0, 0f) == 0f,
            "empty failed path neither delivers nor destroys in-transit cargo");
        Assert(!caravan.MoveTick(repaired, tiles), "empty route can never be interpreted as arrival");

        tiles[6].passable = tiles[14].passable = tiles[15].passable = true;
        economy.EnsureTradeRoutes();
        Assert(repaired.nodeTileIndices.Count == 8 && caravan.cargo[0] == 25f,
            "restored terrain permits deterministic path recovery with the same cargo");
        TradeCenterDTO dto = TradeCenterDTO.FromTradeCenter(origin);
        TradeCenter restored = dto.ToTradeCenter();
        Assert(restored.tradeRoutes[0].nodeTileIndices.Count == repaired.nodeTileIndices.Count
            && restored.tradeRoutes[0].toRegionId == 1,
            "existing TradeCenterDTO keeps the complete repaired route on the main persistence path");

        TileData[] candidates = LandTiles(16);
        int[] isolated = { 2, 3, 6, 10, 11 };
        foreach (int index in isolated) candidates[index].passable = false;
        TradeCenter source = new TradeCenter { regionId = 0, centerTileIndex = 0 };
        TradeCenter blocked = new TradeCenter { regionId = 1, centerTileIndex = 7 };
        TradeCenter reachable = new TradeCenter { regionId = 2, centerTileIndex = 15 };
        source.localSupply[0] = 100f;
        source.localDemand[0] = 0f;
        blocked.localSupply[0] = reachable.localSupply[0] = 0f;
        blocked.localDemand[0] = reachable.localDemand[0] = 100f;
        EconomyManager fallback = new EconomyManager(candidates,
            new Dictionary<int, TradeCenter> { [0] = source, [1] = blocked, [2] = reachable }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 4);
        Assert(fallback.EnsureTradeRoutes() == 1 && source.tradeRoutes.Count == 1
            && source.tradeRoutes[0].toRegionId == 2
            && source.tradeRoutes[0].nodeTileIndices[source.tradeRoutes[0].nodeTileIndices.Count - 1] == 15,
            "unreachable nearest candidate does not prevent a reachable alternate route");
    }

    private static TileData[] LandTiles(int count)
    {
        var tiles = new TileData[count];
        for (int i = 0; i < tiles.Length; i++)
            tiles[i] = new TileData
            {
                exists = true, isLand = true, passable = true, stability = 50f,
                regionId = i / 16, buildingLevels = new int[6], resources = new List<TileResource>(),
                populationBlocks = new List<PopulationBlock>()
            };
        return tiles;
    }

    private static void TransportAccessibilityAndConservation()
    {
        Near(0f, AgricultureTransportAccessibility.Multiplier(false, 0f), "unreachable production cannot enter regional storage", 0f);
        Near(0f, AgricultureTransportAccessibility.Multiplier(true, float.NaN), "NaN path cost is rejected", 0f);
        Near(0f, AgricultureTransportAccessibility.Multiplier(true, float.PositiveInfinity), "infinite path cost is rejected", 0f);
        Near(0f, AgricultureTransportAccessibility.Multiplier(true, -1f), "negative path cost is rejected", 0f);
        Near(1f, AgricultureTransportAccessibility.Multiplier(true, 0f), "regional-center production has neutral transport", 0f);
        Near(1f, AgricultureTransportAccessibility.Multiplier(true, 1f), "included local haul has no extra bonus or penalty", 0f);
        Near(0.5f, AgricultureTransportAccessibility.Multiplier(true, 13f), "twelve extra cost points halve deliverable production");
        Assert(AgricultureTransportAccessibility.Multiplier(true, 25f)
            < AgricultureTransportAccessibility.Multiplier(true, 13f), "accessibility decreases with real path cost");
        Assert(AgricultureTransportAccessibility.Multiplier(true, 0.001f) <= 1f,
            "transport can never create extra agricultural output");

        TileData[] roadTiles = new TileData[5];
        for (int i = 0; i < roadTiles.Length; i++) roadTiles[i] = YieldTile();
        Assert(TradeRoutePathfinding.TryFindPath(roadTiles, 5, 4, 0,
            out List<int> roadPath, out MyriadCreation.World.Hydrology.TransportMode roadMode),
            "farm-to-center fixture has a real path");
        Assert(TradeRoutePathfinding.TryCalculatePathCost(roadTiles, 5, roadPath, roadMode, out float landCost),
            "real land path cost can be calculated");
        Near(4f, landCost, "four ordinary orthogonal land steps cost four");
        roadTiles[1].roadLevel = GameEnums.RoadLevel.ImperialHighway;
        Assert(TradeRoutePathfinding.TryFindPath(roadTiles, 5, 4, 0,
            out roadPath, out roadMode), "road fixture retains a real path");
        Assert(TradeRoutePathfinding.TryCalculatePathCost(roadTiles, 5, roadPath, roadMode, out float roadCost),
            "road path cost can be recalculated");
        Near(3.5f, roadCost, "imperial road lowers only the actual traversed tile cost");
        TradeCenter roadCenter = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        EconomyManager roadEconomy = new EconomyManager(roadTiles,
            new Dictionary<int, TradeCenter> { [0] = roadCenter }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 5);
        Near(AgricultureTransportAccessibility.Multiplier(true, roadCost),
            roadEconomy.GetAgricultureTransportMultiplier(4),
            "economy transport multiplier consumes the same real path cost");
        roadPath[2] = 99;
        Assert(!TradeRoutePathfinding.TryCalculatePathCost(roadTiles, 5, roadPath, roadMode, out _),
            "broken or out-of-map paths cannot produce a transport bonus");

        TileData[] waterTiles = new TileData[5];
        for (int i = 0; i < waterTiles.Length; i++) waterTiles[i] = YieldTile();
        waterTiles[1].isLand = waterTiles[2].isLand = waterTiles[3].isLand = false;
        waterTiles[1].oceanTier = waterTiles[2].oceanTier = waterTiles[3].oceanTier = GameEnums.OceanTier.Coast;
        Assert(TradeRoutePathfinding.TryFindPath(waterTiles, 5, 4, 0,
            out List<int> waterPath, out MyriadCreation.World.Hydrology.TransportMode waterMode)
            && waterMode == MyriadCreation.World.Hydrology.TransportMode.Sea,
            "agricultural water transport uses real continuous water nodes");
        Assert(TradeRoutePathfinding.TryCalculatePathCost(waterTiles, 5, waterPath, waterMode, out float waterCost),
            "water path cost is calculable");
        Near(4f, waterCost, "water accessibility counts actual path steps including embarkation and landing");

        TileData[] tiles = { YieldTile(), YieldTile() };
        tiles[1].passable = false;
        TradeCenter center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 100000f };
        center.inventory[AgricultureProductionFactors.FarmToolsGoodsId] = 10f;
        EconomyManager economy = new EconomyManager(tiles,
            new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 2);
        float baseYield = AgricultureYield.Compute(tiles[0]);
        Near(0f, economy.GetAgricultureTransportMultiplier(1), "isolated farm is unreachable", 0f);
        economy.ProduceResources(0f);
        Near(0f, Stock(center), "zero-day transport-cache priming creates no food", 0f);
        Near(10f, center.inventory[AgricultureProductionFactors.FarmToolsGoodsId],
            "zero-day transport-cache priming causes no tool wear", 0f);
        economy.ProduceResources(360f);
        Near(baseYield * 1.5f * 360f, Stock(center),
            "unreachable farm delivers nothing while regional-center production continues");
        Near(9.6f, center.inventory[AgricultureProductionFactors.FarmToolsGoodsId],
            "unreachable farm labor is excluded from regional tool demand and wear");
        tiles[1].passable = true;
        economy.InvalidateCropYieldCache();
        economy.ProduceResources();
        Near(baseYield * 1.5f * 360f + baseYield * 3f, Stock(center),
            "restored path rejoins production after cache invalidation");
        Assert(AgricultureYield.ComputeForLabor(tiles[1], 100f) > 0f,
            "local camp production does not pay the regional transport multiplier");
    }

    private static void ThreeFieldInnovationProgression()
    {
        Near(1f, AgricultureProductionFactors.InnovationMultiplier(false, false, false, 0f),
            "no agricultural knowledge keeps neutral production");
        Near(1.10f, AgricultureProductionFactors.InnovationMultiplier(true, false, false, 0f),
            "crop rotation preserves its established bonus");
        Near(1.25f, AgricultureProductionFactors.InnovationMultiplier(true, false, false, 0f, true),
            "three-field adds exactly one increment after crop rotation");
        Near(1f, AgricultureProductionFactors.InnovationMultiplier(false, false, false, 0f, true),
            "orphan three-field state cannot bypass crop rotation");
        Near(1.50f, AgricultureProductionFactors.InnovationMultiplier(true, true, true, 0.5f, true),
            "three-field combines once with existing tools and innovations");

        TileData[] tiles = { YieldTile(), YieldTile() };
        tiles[0].ownerRealmId = 1;
        tiles[1].ownerRealmId = 2;
        TradeCenter center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 100000f };
        EconomyManager economy = new EconomyManager(tiles,
            new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 2);
        InnovationTree innovations = new InnovationTree();
        innovations.GrantForCheck(AgricultureProductionFactors.CropRotationInnovationId);
        innovations.GrantForCheck(AgricultureProductionFactors.ThreeFieldInnovationId);
        economy.Innovations = innovations;
        float baseYield = AgricultureYield.Compute(tiles[0]);
        economy.ProduceResources(0f);
        Near(0f, Stock(center), "three-field cache priming creates no food", 0f);
        economy.ProduceResources();
        Near(baseYield * 2.25f, Stock(center),
            "only the realm owning rotation and three-field receives the increment");

        TileData[] orphanTiles = { YieldTile() };
        orphanTiles[0].ownerRealmId = 3;
        TradeCenter orphanCenter = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        EconomyManager orphanEconomy = new EconomyManager(orphanTiles,
            new Dictionary<int, TradeCenter> { [0] = orphanCenter }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 1);
        InnovationTree orphanInnovations = new InnovationTree();
        orphanInnovations.GrantForCheck(AgricultureProductionFactors.ThreeFieldInnovationId, realmId: 3);
        orphanEconomy.Innovations = orphanInnovations;
        orphanEconomy.ProduceResources();
        Near(baseYield, Stock(orphanCenter),
            "real economy also rejects an orphan three-field completion marker");

        TileData[] statelessTiles = { YieldTile() };
        TradeCenter statelessCenter = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        EconomyManager statelessEconomy = new EconomyManager(statelessTiles,
            new Dictionary<int, TradeCenter> { [0] = statelessCenter }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 1);
        statelessEconomy.Innovations = innovations;
        statelessEconomy.ProduceResources();
        Near(baseYield, Stock(statelessCenter),
            "stateless agricultural production does not read another realm's innovations");

        float beforeBarren = Stock(center);
        tiles[0].npp = tiles[1].npp = 0f;
        economy.InvalidateCropYieldCache();
        economy.ProduceResources();
        Near(beforeBarren, Stock(center),
            "three-field cannot create food on genuinely barren land", 0f);

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied for three-field content");
        using JsonDocument document = JsonDocument.Parse(Read(root,
            "MyriadCreation/Assets/StreamingAssets/Base/Innovation/Innovations.json"));
        JsonElement definition = FindById(document.RootElement.GetProperty("innovations"), "innovationId",
            AgricultureProductionFactors.ThreeFieldInnovationId);
        bool capability = false;
        foreach (JsonElement unlock in definition.GetProperty("unlocks").EnumerateArray())
            if (unlock.GetString() == "capability:three_field_system") capability = true;
        Assert(definition.GetProperty("field").GetInt32() == 1
            && definition.GetProperty("prerequisiteTree").GetProperty("innovationId").GetInt32()
                == AgricultureProductionFactors.CropRotationInnovationId
            && capability,
            "three-field content remains agriculture with a direct crop-rotation prerequisite and capability"); _wiring++;
    }

    private static void DraftAnimalAndMountedCourierConservation()
    {
        var stock = new Dictionary<int, float>
        {
            [20] = 0.20f, [21] = 0.30f, [24] = 0.25f, [25] = 0.15f, [26] = 0.10f,
            [22] = 100f, [23] = 100f
        };
        Near(1f, AgricultureProductionFactors.DraftAnimalStock(stock),
            "draft stock sums only the five real draft-animal goods in the regional inventory");
        Near(0f, AgricultureProductionFactors.DraftAnimalStock(
            new Dictionary<int, float> { [20] = float.NaN }), "NaN animal stock is rejected", 0f);
        Near(0f, AgricultureProductionFactors.DraftAnimalStock(
            new Dictionary<int, float> { [20] = -1f }), "negative animal stock is rejected", 0f);
        Near(0.5f, AgricultureProductionFactors.DraftAnimalCoverage(100f, 1f),
            "one draft team covers half of two required teams");
        Near(0.25f, AgricultureProductionFactors.DraftAnimalCoverage(200f, 1f),
            "regional labor shares the same draft team without per-tile duplication");
        Near(0f, AgricultureProductionFactors.DraftAnimalCoverage(0f, 10f),
            "no agricultural labor means no active draft coverage", 0f);
        Near(0f, AgricultureProductionFactors.DraftAnimalCoverage(100f, float.PositiveInfinity),
            "infinite draft stock cannot create coverage", 0f);

        Near(1.35f, AgricultureProductionFactors.InnovationMultiplier(
            true, true, true, 0.5f, false, false, 1f),
            "legacy innovation result is unchanged without horse collar");
        Near(1.25f, AgricultureProductionFactors.InnovationMultiplier(
            true, true, false, 0.5f, false, true, 1f),
            "orphan horse collar cannot bypass heavy plow or activate heavy-plow coverage");
        Near(1.35f, AgricultureProductionFactors.InnovationMultiplier(
            true, true, true, 0.5f, false, true, 0f),
            "horse collar has no effect without real draft coverage");
        Near(1.25f, AgricultureProductionFactors.InnovationMultiplier(
            true, true, true, 0f, false, true, 1f),
            "horse collar and heavy plow cannot work without tools");
        Near(1.475f, AgricultureProductionFactors.InnovationMultiplier(
            true, true, true, 0.5f, false, true, 1f),
            "horse collar uses the lower of tool and draft coverage exactly once");
        Near(1.575f, AgricultureProductionFactors.InnovationMultiplier(
            true, true, true, 1f, false, true, 0.5f),
            "full tools do not duplicate the same draft team into full collar coverage");
        Near(1.35f, AgricultureProductionFactors.InnovationMultiplier(
            true, true, true, 0.5f, false, true, float.NaN),
            "invalid draft coverage leaves horse collar neutral without corrupting other factors");

        TileData[] tiles = { YieldTile(), YieldTile() };
        tiles[0].ownerRealmId = 1;
        tiles[1].ownerRealmId = 2;
        TradeCenter center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 100000f };
        center.inventory[AgricultureProductionFactors.FarmToolsGoodsId] = 2f;
        center.inventory[20] = 1f;
        center.inventory[21] = 1f;
        EconomyManager economy = new EconomyManager(tiles,
            new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 2);
        InnovationTree innovations = new InnovationTree();
        innovations.GrantForCheck(AgricultureProductionFactors.HeavyPlowInnovationId, realmId: 1);
        innovations.GrantForCheck(AgricultureProductionFactors.HorseCollarInnovationId, realmId: 1);
        economy.Innovations = innovations;
        float baseYield = AgricultureYield.Compute(tiles[0]);
        economy.ProduceResources(0f);
        Near(0f, Stock(center), "draft-aware cache priming creates no food", 0f);
        Near(2f, center.inventory[20] + center.inventory[21],
            "cache priming does not consume draft animals", 0f);
        economy.ProduceResources();
        Near(baseYield * 2.78125f, Stock(center),
            "only the owning realm receives collar output while both realms share regional tool and draft coverage");
        Near(2f, center.inventory[20] + center.inventory[21],
            "durable draft animals are not consumed by agricultural use", 0f);
        Near(2f - 0.4f / 360f, center.inventory[AgricultureProductionFactors.FarmToolsGoodsId],
            "regional tools still wear once under draft-aware production");

        TileData[] orphanTiles = { YieldTile() };
        orphanTiles[0].ownerRealmId = 3;
        TradeCenter orphanCenter = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        orphanCenter.inventory[72] = 2f;
        orphanCenter.inventory[20] = 2f;
        EconomyManager orphanEconomy = new EconomyManager(orphanTiles,
            new Dictionary<int, TradeCenter> { [0] = orphanCenter }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 1);
        InnovationTree orphanInnovations = new InnovationTree();
        orphanInnovations.GrantForCheck(AgricultureProductionFactors.HorseCollarInnovationId, realmId: 3);
        orphanEconomy.Innovations = orphanInnovations;
        orphanEconomy.ProduceResources();
        Near(baseYield * 1.5f, Stock(orphanCenter),
            "real economy rejects an orphan collar while retaining the physical tool multiplier");

        var paymentGoods = FoodGoods();
        paymentGoods[60] = new GoodsDef
        {
            goodsId = 60, goodsName = "金", category = GameEnums.GoodsCategory.Metal,
            baseValue = 100f, weight = 0.05f
        };
        var realm = new RealmData { realmId = 11, treasury = 100f };
        TreasuryVault national = TreasuryLedger.NationalVault(realm);
        national.Add(0, 100f);
        national.Add(UnitProvisioningCost.HorseGoodsId, 1f);
        UnitProvisioningCost mounted = UnitProvisioningCost.ForCourier(10f, 0, 60);
        Assert(UnitProvisioning.TryFund(null, paymentGoods, realm, null,
            UnitFundingSource.NationalTreasury, -1, mounted, out UnitFunding funding, out string reason),
            "mounted national funding succeeds with a real horse: " + reason);
        Assert(funding.horsesPaid == 1 && funding.horseGoodsId == UnitProvisioningCost.HorseGoodsId,
            "funding records the actual paid horse goods and count");
        Near(100f - mounted.money, realm.treasury, "mounted funding deducts money once");
        Near(100f - mounted.food, national.Get(0), "mounted funding deducts food once");
        Near(0f, national.Get(UnitProvisioningCost.HorseGoodsId), "mounted funding removes the real horse", 0f);
        var mountedUnit = new TransportUnit();
        UnitProvisioning.Equip(mountedUnit, mounted, funding, paymentGoods);
        Assert(mountedUnit.animals.Count == 1 && mountedUnit.animals[0] == PackAnimalKind.Horse,
            "Equip creates exactly the one horse actually paid");
        Near(mounted.food, mountedUnit.GetCargoAmount(0), "paid food reaches the unit");
        Near(mounted.money, mountedUnit.GetCargoAmount(60), "paid currency reaches the unit");

        var missingRealm = new RealmData { realmId = 12, treasury = 100f };
        TreasuryVault missingVault = TreasuryLedger.NationalVault(missingRealm);
        missingVault.Add(0, 100f);
        Assert(!UnitProvisioning.TryFund(null, paymentGoods, missingRealm, null,
            UnitFundingSource.NationalTreasury, -1, mounted, out funding, out reason),
            "mounted funding fails without a real horse");
        Assert(reason.Contains("马"), "missing horse failure is explicit");
        Assert(funding.horsesPaid == 0, "failed mounted funding pays no horse");
        Near(100f, missingRealm.treasury, "missing horse does not partially spend money", 0f);
        Near(100f, missingVault.Get(0), "missing horse does not partially spend food", 0f);
        UnitProvisioningCost foot = UnitProvisioningCost.ForCourier(10f, 0, 60, mounted: false);
        Assert(foot.horses == 0 && foot.food < mounted.food,
            "foot fallback removes the mount and its daily food demand");
        Near(14.95f, foot.food, "foot courier provisions one person for travel, buffer and loss margin");
        Assert(UnitProvisioning.TryFund(null, paymentGoods, missingRealm, null,
            UnitFundingSource.NationalTreasury, -1, foot, out funding, out reason),
            "foot funding can succeed after the atomic mounted failure: " + reason);
        var footUnit = new TransportUnit();
        UnitProvisioning.Equip(footUnit, foot, funding, paymentGoods);
        Assert(footUnit.animals.Count == 0, "foot Equip never materializes a requested horse");
        Near(100f - foot.money, missingRealm.treasury,
            "mounted failure plus foot retry deducts money exactly once");
        Near(100f - foot.food, missingVault.Get(0),
            "mounted failure plus foot retry deducts only foot food");

        var regionalRealm = new RealmData { realmId = 13, treasury = 0f };
        TradeCenter regional = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        regional.inventory[0] = 100f;
        regional.inventory[60] = 100f;
        regional.inventory[UnitProvisioningCost.HorseGoodsId] = 2f;
        var world = new GameWorld
        {
            tradeCenters = new Dictionary<int, TradeCenter> { [0] = regional },
            goodsDefs = paymentGoods
        };
        Assert(UnitProvisioning.TryFund(world, paymentGoods, regionalRealm, null,
            UnitFundingSource.CityTreasury, 0, mounted, out funding, out reason),
            "regional mounted funding succeeds with real stock: " + reason);
        Assert(funding.source == UnitFundingSource.CityTreasury && funding.horsesPaid == 1,
            "regional funding records the actual payer and mount");
        Near(1f, regional.inventory[UnitProvisioningCost.HorseGoodsId],
            "regional horse stock is deducted once");
        Near(100f - mounted.food, regional.inventory[0], "regional food stock is deducted once");
        Near(100f - mounted.money, regional.inventory[60], "regional currency stock is deducted once");

        UnitProvisioningCost unpaidRequest = new UnitProvisioningCost { horses = 2 };
        var unpaidUnit = new TransportUnit();
        UnitProvisioning.Equip(unpaidUnit, unpaidRequest,
            new UnitFunding { horsesPaid = 0, horseGoodsId = UnitProvisioningCost.HorseGoodsId });
        Assert(unpaidUnit.animals.Count == 0, "requested horses are not equipped when funding paid zero");
        UnitProvisioning.Equip(unpaidUnit, unpaidRequest,
            new UnitFunding { horsesPaid = 1, horseGoodsId = UnitProvisioningCost.HorseGoodsId });
        Assert(unpaidUnit.animals.Count == 1, "Equip never exceeds the paid horse count");
    }

    private static void IrrigationCanalsRequireRealWaterAndBuildings()
    {
        TileData tile = YieldTile();
        Assert(!AgricultureProductionFactors.CanSupportIrrigation(tile),
            "dry land without a river, sufficient rain or soil water cannot support canals");
        tile.isCoast = true;
        Assert(!AgricultureProductionFactors.CanSupportIrrigation(tile), "coast alone is not a freshwater source");
        tile.annualPrecipMm = AgricultureProductionFactors.MinIrrigationPrecipitationMm;
        Assert(AgricultureProductionFactors.CanSupportIrrigation(tile), "sufficient real precipitation supports canals");
        tile.slopeDegree = AgricultureProductionFactors.MaxIrrigationSlopeDegree + 0.1f;
        Assert(!AgricultureProductionFactors.CanSupportIrrigation(tile), "excessive slope rejects canal irrigation");
        tile.slopeDegree = float.NaN;
        Assert(!AgricultureProductionFactors.CanSupportIrrigation(tile), "NaN slope is rejected");
        tile.slopeDegree = float.PositiveInfinity;
        Assert(!AgricultureProductionFactors.CanSupportIrrigation(tile), "infinite slope is rejected");
        tile.slopeDegree = 0f;
        tile.annualPrecipMm = 0f;
        tile.soilHumidityPct = AgricultureProductionFactors.MinIrrigationSoilHumidityPct;
        Assert(AgricultureProductionFactors.CanSupportIrrigation(tile), "real soil water is an alternative water condition");
        tile.soilHumidityPct = 0f;
        tile.isRiver = true;
        Assert(AgricultureProductionFactors.CanSupportIrrigation(tile), "a real river is a water source");
        tile.isLand = false;
        Assert(!AgricultureProductionFactors.CanSupportIrrigation(tile), "non-land cannot support agricultural canals");
        tile.isLand = true;

        TileData[] tiles = { tile };
        tiles[0].ownerRealmId = 1;
        TradeCenter center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        BuildingSystem buildings = new BuildingSystem(tiles);
        buildings.RestoreBuildings(new[]
        {
            new ActiveBuilding { buildingId = 101, tileIndex = 0, isComplete = false },
            new ActiveBuilding { buildingId = 101, tileIndex = 0, isComplete = true }
        });
        EconomyManager economy = new EconomyManager(tiles,
            new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 1);
        economy.Buildings = buildings;
        InnovationTree innovations = new InnovationTree();
        economy.Innovations = innovations;
        Near(1f, economy.GetAgricultureAssetMultiplier(0),
            "a completed canal on suitable land still requires the owning realm's real innovation", 0f);
        innovations.GrantForCheck(AgricultureProductionFactors.IrrigationCanalsInnovationId, realmId: 1);
        Near(AgricultureYield.AssetMultiplier(0, 0, 0, 1), economy.GetAgricultureAssetMultiplier(0),
            "one completed canal counts once while its unfinished twin does not count");
        float baseYield = AgricultureYield.Compute(tiles[0]);
        economy.ProduceResources();
        Near(baseYield * 1.3f, Stock(center),
            "innovation, completed canal, river and suitable slope reach actual food delivery");

        tiles[0].isRiver = false;
        tiles[0].annualPrecipMm = 0f;
        tiles[0].soilHumidityPct = 0f;
        economy.InvalidateCropYieldCache();
        Near(1f, economy.GetAgricultureAssetMultiplier(0),
            "restored completed canals lose their asset effect when no real water condition remains", 0f);
        float beforeDry = Stock(center);
        economy.ProduceResources();
        Near(beforeDry + AgricultureYield.Compute(tiles[0]), Stock(center),
            "the innovation marker alone cannot restore the canal bonus on dry land");

        var realm = new RealmData { realmId = 1, treasury = 10000f };
        Assert(!buildings.CanBuildBuilding(0, 101, 1, realm),
            "the existing construction entry rejects a canal without water");
        tiles[0].annualPrecipMm = AgricultureProductionFactors.MinIrrigationPrecipitationMm;
        Assert(buildings.CanBuildBuilding(0, 101, 1, realm),
            "the existing construction entry accepts suitable irrigated land with ownership and funds");
        tiles[0].slopeDegree = AgricultureProductionFactors.MaxIrrigationSlopeDegree + 1f;
        Assert(!buildings.CanBuildBuilding(0, 101, 1, realm),
            "the existing construction entry rejects excessive slope");
    }

    private static void TerracingRequiresCompletedFarmsSlopeWaterAndRealmInnovation()
    {
        TileData tile = YieldTile();
        tile.slopeDegree = 10f;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile),
            "dry sloped land without river, rain or soil water cannot support terracing");
        tile.isRiver = true;
        Assert(AgricultureProductionFactors.CanSupportTerracing(tile),
            "a real river and a suitable slope support terracing");
        tile.slopeDegree = 0f;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile),
            "flat land cannot gain a terracing asset increment");
        tile.slopeDegree = AgricultureProductionFactors.MinTerracingSlopeDegree;
        Assert(AgricultureProductionFactors.CanSupportTerracing(tile),
            "the inclusive lower slope bound supports terracing");
        tile.slopeDegree = AgricultureProductionFactors.MaxTerracingSlopeDegree;
        Assert(AgricultureProductionFactors.CanSupportTerracing(tile),
            "the inclusive upper slope bound supports terracing");
        tile.slopeDegree = AgricultureProductionFactors.MaxTerracingSlopeDegree + 0.1f;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile),
            "excessively steep land cannot gain the terracing asset");
        tile.slopeDegree = float.NaN;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile), "NaN slope is rejected");
        tile.slopeDegree = float.PositiveInfinity;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile), "infinite slope is rejected");
        tile.slopeDegree = -1f;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile), "negative slope is rejected");
        tile.slopeDegree = 10f;
        tile.isLand = false;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile), "non-land cannot support terracing");
        tile.isLand = true;
        tile.exists = false;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile), "missing tiles cannot support terracing");
        tile.exists = true;
        tile.isRiver = false;
        tile.isCoast = true;
        Assert(!AgricultureProductionFactors.CanSupportTerracing(tile), "coast alone is not terracing freshwater");
        tile.annualPrecipMm = AgricultureProductionFactors.MinIrrigationPrecipitationMm;
        Assert(AgricultureProductionFactors.CanSupportTerracing(tile),
            "real precipitation is an alternative terracing water source");
        tile.annualPrecipMm = 0f;
        tile.soilHumidityPct = AgricultureProductionFactors.MinIrrigationSoilHumidityPct;
        Assert(AgricultureProductionFactors.CanSupportTerracing(tile),
            "real soil water is an alternative terracing water source");

        TileData[] tiles = { tile };
        tiles[0].ownerRealmId = 1;
        TradeCenter center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        BuildingSystem buildings = new BuildingSystem(tiles);
        buildings.RestoreBuildings(new[]
        {
            new ActiveBuilding { buildingId = 100, tileIndex = 0, isComplete = false },
            new ActiveBuilding { buildingId = 100, tileIndex = 0, isComplete = true }
        });
        EconomyManager economy = new EconomyManager(tiles,
            new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 1);
        economy.Buildings = buildings;
        float ordinaryFarm = AgricultureYield.AssetMultiplier(0, 0, 1, 0);
        Near(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0),
            "a missing innovation service never grants terracing from the building alone", 0f);
        InnovationTree innovations = new InnovationTree();
        economy.Innovations = innovations;
        Near(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0),
            "ordinary farm output remains unchanged before terracing research", 0f);
        innovations.GrantForCheck(AgricultureProductionFactors.TerracingInnovationId, realmId: 2);
        Near(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0),
            "another realm's terracing innovation is isolated", 0f);
        innovations.GrantForCheck(AgricultureProductionFactors.TerracingInnovationId, realmId: 1);
        float terracedFarm = AgricultureYield.AssetMultiplier(0, 0, 1, 0, 1);
        Near(ordinaryFarm + AgricultureYield.TerracedFarmBuildingBonus, terracedFarm,
            "terracing adds exactly one increment to the existing completed farm");
        Near(terracedFarm, economy.GetAgricultureAssetMultiplier(0),
            "one completed farm gains one terrace while its unfinished twin gains neither asset");
        float baseYield = AgricultureYield.Compute(tiles[0]);
        economy.ProduceResources();
        Near(baseYield * terracedFarm, Stock(center),
            "terracing reaches actual regional food delivery through the existing production chain");

        tiles[0].slopeDegree = 0f;
        economy.InvalidateCropYieldCache();
        economy.ProduceResources();
        Near(baseYield * (terracedFarm + ordinaryFarm), Stock(center),
            "flat land loses only the terracing increment on the next invalidated production pass");
        Near(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0),
            "the ordinary completed farm remains after terracing becomes invalid", 0f);
        tiles[0].slopeDegree = 10f;
        tiles[0].isCoast = false;
        tiles[0].soilHumidityPct = 0f;
        economy.InvalidateCropYieldCache();
        Near(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0),
            "restored farms on dry slopes cannot keep a legacy terracing effect", 0f);
        float beforeDry = Stock(center);
        economy.ProduceResources();
        Near(beforeDry + baseYield * ordinaryFarm, Stock(center),
            "innovation alone cannot restore terracing delivery without water");

        tiles[0].ownerRealmId = -1;
        Near(ordinaryFarm, economy.GetAgricultureAssetMultiplier(0),
            "unowned land cannot borrow a realm innovation", 0f);
        Near(1f, AgricultureYield.AssetMultiplier(0, 0, 0, 0, -10),
            "negative terrace counts cannot reduce output", 0f);
        Near(AgricultureYield.MaxAssetMultiplier, AgricultureYield.AssetMultiplier(0, 0, 0, 0, 100),
            "terracing remains bounded by the existing asset cap", 0f);
    }

    private static void ChemicalFertilizerRecipeAndRegionalConsumption()
    {
        Near(1f, AgricultureProductionFactors.FertilizerCoverage(100f, 0.05f, 1f),
            "100 farmers require exactly 0.05 fertilizer for one full-coverage day");
        Near(0.5f, AgricultureProductionFactors.FertilizerCoverage(200f, 0.05f, 1f),
            "two tiles share one regional fertilizer stock");
        Near(1.25f, AgricultureProductionFactors.FertilizerMultiplier(0.5f),
            "half coverage adds half of the bounded fertilizer increment");
        Near(0.0125f, AgricultureProductionFactors.FertilizerConsumption(100f, 1f, 0.5f, 0.5f),
            "half accepted food consumes only half of the planned dose");
        Near(0f, AgricultureProductionFactors.FertilizerCoverage(100f, 0.05f, 0f),
            "zero days create no fertilizer coverage", 0f);
        Near(0f, AgricultureProductionFactors.FertilizerConsumption(100f, 1f, 0.5f, 0f),
            "zero accepted food consumes no fertilizer", 0f);
        Near(0f, AgricultureProductionFactors.FertilizerCoverage(100f, float.NaN, 1f),
            "NaN stock is rejected", 0f);
        Near(0f, AgricultureProductionFactors.FertilizerCoverage(100f, float.PositiveInfinity, 1f),
            "infinite stock is rejected", 0f);
        Near(1f, AgricultureProductionFactors.FertilizerMultiplier(float.NaN),
            "invalid coverage leaves production neutral", 0f);

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied for fertilizer recipe");
        RecipeCatalog.Initialize(Path.Combine(root, "MyriadCreation/Assets/StreamingAssets"));
        Assert(RecipeCatalog.TryGet(AgricultureProductionFactors.ChemicalFertilizerGoodsId, out GoodsRecipe recipe)
            && recipe.recipeId == "process_chemical_fertilizer",
            "real RecipeCatalog loads the shipped fertilizer recipe from JSON");
        var market = new SettlementMarket(100f);
        market.inventory[AgricultureProductionFactors.PhosphateRockGoodsId] = 2f;
        market.inventory[142] = 1f;
        var recipeInnovations = new InnovationTree();
        Assert(!SettlementProduction.TryCraft(market, AgricultureProductionFactors.ChemicalFertilizerGoodsId,
            out _, recipeInnovations, 1, _ => true), "fertilizer recipe rejects a missing innovation");
        Near(2f, market.GetStock(AgricultureProductionFactors.PhosphateRockGoodsId),
            "innovation rejection does not consume phosphate", 0f);
        Near(1f, market.GetStock(142), "innovation rejection does not consume lime", 0f);
        recipeInnovations.GrantForCheck(AgricultureProductionFactors.ChemicalFertilizerInnovationId, realmId: 2);
        Assert(!SettlementProduction.TryCraft(market, AgricultureProductionFactors.ChemicalFertilizerGoodsId,
            out _, recipeInnovations, 1, _ => true), "another realm cannot pay the recipe innovation gate");
        recipeInnovations.GrantForCheck(AgricultureProductionFactors.ChemicalFertilizerInnovationId, realmId: 1);
        Assert(!SettlementProduction.TryCraft(market, AgricultureProductionFactors.ChemicalFertilizerGoodsId,
            out _, recipeInnovations, 1, null), "fertilizer recipe rejects a missing real kiln");
        Near(2f, market.GetStock(AgricultureProductionFactors.PhosphateRockGoodsId),
            "building rejection does not consume phosphate", 0f);
        Near(1f, market.GetStock(142), "building rejection does not consume lime", 0f);
        Assert(SettlementProduction.TryCraft(market, AgricultureProductionFactors.ChemicalFertilizerGoodsId,
            out float crafted, recipeInnovations, 1, id => id == 203), "real innovation and kiln permit crafting");
        Near(1f, crafted, "one recipe batch creates one fertilizer unit");
        Near(1f, market.GetStock(AgricultureProductionFactors.PhosphateRockGoodsId),
            "crafting removes the real phosphate input");
        Near(0.75f, market.GetStock(142), "crafting removes the real lime input");
        Near(1f, market.GetStock(AgricultureProductionFactors.ChemicalFertilizerGoodsId),
            "crafted fertilizer enters the existing settlement inventory");
        market.inventory[AgricultureProductionFactors.PhosphateRockGoodsId] = 0f;
        Assert(!SettlementProduction.TryCraft(market, AgricultureProductionFactors.ChemicalFertilizerGoodsId,
            out _, recipeInnovations, 1, id => id == 203), "missing phosphate blocks the next batch");
        Near(0.75f, market.GetStock(142), "missing phosphate does not partially consume lime", 0f);

        TileData[] resourceTiles = { YieldTile() };
        resourceTiles[0].resources = new List<TileResource>
        {
            new TileResource
            {
                goodsId = AgricultureProductionFactors.PhosphateRockGoodsId,
                discovered = true, developed = true, EffectiveOutput = 2f
            }
        };
        TradeCenter resourceCenter = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        EconomyManager resourceEconomy = new EconomyManager(resourceTiles,
            new Dictionary<int, TradeCenter> { [0] = resourceCenter }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 1);
        resourceEconomy.ProduceResources();
        Near(2f, resourceCenter.inventory.GetValueOrDefault(AgricultureProductionFactors.PhosphateRockGoodsId, 0f),
            "a discovered developed phosphate deposit delivers through the existing resource chain");
        resourceTiles[0].resources[0].IsDepleted = true;
        resourceEconomy.ProduceResources();
        Near(2f, resourceCenter.inventory.GetValueOrDefault(AgricultureProductionFactors.PhosphateRockGoodsId, 0f),
            "a depleted deposit cannot duplicate phosphate output");

        TileData[] tiles = { YieldTile(), YieldTile() };
        tiles[0].ownerRealmId = tiles[1].ownerRealmId = 1;
        TradeCenter center = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId] = 0.05f;
        EconomyManager economy = new EconomyManager(tiles,
            new Dictionary<int, TradeCenter> { [0] = center }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 2);
        InnovationTree innovations = new InnovationTree();
        economy.Innovations = innovations;
        float baseYield = AgricultureYield.Compute(tiles[0]);
        economy.ProduceResources();
        Near(baseYield * 2f, Stock(center), "fertilizer stock alone does not change production");
        Near(0.05f, center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId],
            "fertilizer stock alone is not consumed");
        innovations.GrantForCheck(AgricultureProductionFactors.ChemicalFertilizerInnovationId, realmId: 2);
        economy.ProduceResources();
        Near(baseYield * 4f, Stock(center), "other-realm fertilizer research remains isolated");
        Near(0.05f, center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId],
            "other-realm research consumes no local fertilizer");
        innovations.GrantForCheck(AgricultureProductionFactors.ChemicalFertilizerInnovationId, realmId: 1);
        economy.ProduceResources(0f);
        Near(baseYield * 4f, Stock(center), "zero-day cache priming creates no fertilized food", 0f);
        Near(0.05f, center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId],
            "zero-day cache priming consumes no fertilizer", 0f);
        economy.ProduceResources();
        Near(baseYield * 6.5f, Stock(center),
            "two farms each receive 1.25x from shared half coverage rather than duplicated full coverage");
        Near(0f, center.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId],
            "shared half coverage consumes exactly the initial regional stock", 0f);
        economy.ProduceResources();
        Near(baseYield * 8.5f, Stock(center), "exhausted fertilizer returns production to baseline");

        TileData[] partialTiles = { YieldTile() };
        partialTiles[0].ownerRealmId = 1;
        float partialBase = AgricultureYield.Compute(partialTiles[0]);
        TradeCenter partialCenter = new TradeCenter
        {
            regionId = 0, centerTileIndex = 0, inventoryCapacity = partialBase * 0.75f
        };
        partialCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId] = 0.05f;
        EconomyManager partial = new EconomyManager(partialTiles,
            new Dictionary<int, TradeCenter> { [0] = partialCenter }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 1);
        partial.Innovations = new InnovationTree();
        partial.Innovations.GrantForCheck(AgricultureProductionFactors.ChemicalFertilizerInnovationId, realmId: 1);
        partial.ProduceResources();
        Near(partialBase * 0.75f, Stock(partialCenter),
            "storage accepts exactly half of the attempted fertilized delivery");
        Near(0.025f, partialCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId],
            "partial food acceptance consumes only the matching fraction of fertilizer");
        partial.ProduceResources();
        Near(0.025f, partialCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId],
            "a full food store with zero acceptance consumes no additional fertilizer", 0f);

        TileData[] unreachableTiles = new TileData[16];
        for (int i = 0; i < unreachableTiles.Length; i++)
        {
            unreachableTiles[i] = YieldTile();
            unreachableTiles[i].exists = i == 0;
            unreachableTiles[i].populationBlocks = i == 0
                ? unreachableTiles[i].populationBlocks : new List<PopulationBlock>();
        }
        unreachableTiles[0].ownerRealmId = 1;
        unreachableTiles[0].passable = false;
        TradeCenter unreachableCenter = new TradeCenter
        {
            regionId = 0, centerTileIndex = 1, inventoryCapacity = 10000f
        };
        unreachableCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId] = 1f;
        EconomyManager unreachable = new EconomyManager(unreachableTiles,
            new Dictionary<int, TradeCenter> { [0] = unreachableCenter }, FoodGoods(),
            new CurrencySystem(), new TaxSystem(), mapWidth: 4);
        unreachable.Innovations = new InnovationTree();
        unreachable.Innovations.GrantForCheck(AgricultureProductionFactors.ChemicalFertilizerInnovationId, realmId: 1);
        unreachable.ProduceResources();
        Near(0f, Stock(unreachableCenter), "unreachable fertilized crops cannot be delivered", 0f);
        Near(1f, unreachableCenter.inventory[AgricultureProductionFactors.ChemicalFertilizerGoodsId],
            "unreachable crops consume no regional fertilizer", 0f);
    }

    private static void WaterMillingStableRecipePriorityAndRiverConservation()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied for water milling");
        RecipeCatalog.Initialize(Path.Combine(root, "MyriadCreation/Assets/StreamingAssets"));
        Assert(RecipeCatalog.TryGet(100, out GoodsRecipe firstWheat) && firstWheat.recipeId == "mill_wheat",
            "legacy output lookup still selects the first hand-milling recipe");
        Assert(firstWheat.requiredInnovation == 0 && firstWheat.requiredBuilding == 0
            && firstWheat.priority == 0 && !firstWheat.requiresRiver,
            "hand milling remains an unowned, building-free and river-free baseline");
        Assert(RecipeCatalog.TryGet("watermill_wheat", out GoodsRecipe waterWheat),
            "real catalog resolves watermill wheat by stable recipe id");
        Assert(RecipeCatalog.TryGet("watermill_rice", out GoodsRecipe waterRice),
            "real catalog resolves watermill rice by stable recipe id");
        Assert(waterWheat.requiredInnovation == 106 && waterWheat.requiredBuilding == 103
            && waterWheat.priority == 10 && waterWheat.requiresRiver && waterWheat.outputAmount == 2f,
            "watermill wheat carries the real innovation, completed mill, priority and river requirement");
        Assert(waterRice.requiredInnovation == 106 && waterRice.requiredBuilding == 103
            && waterRice.priority == 10 && waterRice.requiresRiver && waterRice.outputAmount == 2f,
            "watermill rice uses the same physical gates without replacing hand milling");

        var market = new SettlementMarket(100f);
        market.inventory[0] = 2f;
        var innovations = new InnovationTree();
        Assert(!SettlementProduction.TryCraft(market, "watermill_wheat", out _, innovations, 1,
            id => id == 103, hasRiver: true), "water milling rejects a missing innovation");
        Near(2f, market.GetStock(0), "missing innovation consumes no wheat", 0f);
        Assert(SettlementProduction.TryCraft(market, "mill_wheat", out float handProduced,
            innovations, 1, null), "same-output watermill unlock refs do not lock hand milling");
        Near(1f, handProduced, "stable hand recipe executes once");
        Near(1f, market.GetStock(0), "hand milling consumes its own real input");
        innovations.GrantForCheck(BuildingSystem.WaterMillingInnovationId, realmId: 2);
        Assert(!SettlementProduction.TryCraft(market, "watermill_wheat", out _, innovations, 1,
            id => id == 103, hasRiver: true), "another realm's water milling remains isolated");
        innovations.GrantForCheck(BuildingSystem.WaterMillingInnovationId, realmId: 1);
        Assert(!SettlementProduction.TryCraft(market, "watermill_wheat", out _, innovations, 1,
            null, hasRiver: true), "missing building query never satisfies the water mill");
        Assert(!SettlementProduction.TryCraft(market, "watermill_wheat", out _, innovations, 1,
            id => id == 103, hasRiver: false), "innovation and mill cannot replace a real river");
        Near(1f, market.GetStock(0), "building and river rejection consume no wheat", 0f);
        Assert(SettlementProduction.TryCraft(market, "watermill_wheat", out float waterProduced,
            innovations, 1, id => id == 103, hasRiver: true), "all real gates permit stable watermill crafting");
        Near(2f, waterProduced, "watermill produces its configured two units");
        Near(0f, market.GetStock(0), "watermill consumes exactly one wheat", 0f);
        Near(3f, market.GetStock(100), "hand and water outputs each enter real local stock once");
        market.inventory[10] = 1f;
        Assert(SettlementProduction.TryCraft(market, "watermill_rice", out float riceProduced,
            innovations, 1, id => id == 103, hasRiver: true), "stable rice recipe executes the rice variant");
        Near(2f, riceProduced, "watermill rice produces two units");
        Near(0f, market.GetStock(10), "watermill rice consumes real paddy", 0f);
        Near(2f, market.GetStock(101), "milled rice enters the existing inventory");

        var legacyMarket = new SettlementMarket(20f);
        legacyMarket.inventory[0] = 1f;
        Assert(SettlementProduction.TryCraft(legacyMarket, 100, out float legacyProduced,
            innovations, 1, id => id == 103), "legacy output-id overload remains callable");
        Near(1f, legacyProduced, "legacy output-id overload still executes hand milling rather than the water variant");
        Near(1f, legacyMarket.GetStock(100), "legacy output enters inventory once");

        GameWorld wetWorld = MillingWorld(river: true, complete: true, innovationRealm: 1, wheat: 1f,
            out TradeCenter wetRegion, out SettlementData wetSettlement);
        new SettlementProductionRuntime(wetWorld.settlements, wetWorld.tiles, wetWorld).DailyTick();
        Near(0f, wetRegion.inventory[0], "one input is consumed by the higher-priority water mill", 0f);
        Near(2f, wetRegion.inventory[100], "one input never repeats the first hand recipe", 0f);
        Near(0f, wetSettlement.market.GetStock(100), "accepted output is not mirrored locally", 0f);
        Near(0.04f, wetSettlement.tradePower, "two delivered flour at base value two create exchange evidence once");
        wetRegion.inventory[0] = 2f;
        new SettlementProductionRuntime(wetWorld.settlements, wetWorld.tiles, wetWorld).DailyTick();
        Near(0f, wetRegion.inventory[0], "two inputs permit exactly one water and one hand batch", 0f);
        Near(5f, wetRegion.inventory[100], "second tick adds two water flour and one hand flour", 0f);
        Near(0.10f, wetSettlement.tradePower, "same-output variants record only their own real delivery");

        GameWorld dryWorld = MillingWorld(river: false, complete: true, innovationRealm: 1, wheat: 2f,
            out TradeCenter dryRegion, out SettlementData _);
        new SettlementProductionRuntime(dryWorld.settlements, dryWorld.tiles, dryWorld).DailyTick();
        Near(1f, dryRegion.inventory[0], "legacy completed mill without a river leaves watermill input untouched", 0f);
        Near(1f, dryRegion.inventory[100], "dry legacy mill retains only hand production", 0f);
        TileData restoredTile = dryWorld.tiles[0];
        restoredTile.isRiver = true;
        dryWorld.tiles[0] = restoredTile;
        dryRegion.inventory[0] = 2f;
        new SettlementProductionRuntime(dryWorld.settlements, dryWorld.tiles, dryWorld).DailyTick();
        Near(4f, dryRegion.inventory[100], "restoring a real river re-enables one water and one hand batch", 0f);
        restoredTile.isRiver = false;
        dryWorld.tiles[0] = restoredTile;
        dryRegion.inventory[0] = 2f;
        new SettlementProductionRuntime(dryWorld.settlements, dryWorld.tiles, dryWorld).DailyTick();
        Near(5f, dryRegion.inventory[100], "losing the river again stops water production without deleting the mill", 0f);
        Assert(dryWorld.Buildings.GetBuildingsAtTile(0).Count == 1
            && dryWorld.Buildings.GetBuildingsAtTile(0)[0].isComplete,
            "river changes never delete the restored building record");

        GameWorld unfinishedWorld = MillingWorld(river: true, complete: false, innovationRealm: 1, wheat: 2f,
            out TradeCenter unfinishedRegion, out SettlementData _);
        new SettlementProductionRuntime(unfinishedWorld.settlements, unfinishedWorld.tiles, unfinishedWorld).DailyTick();
        Near(1f, unfinishedRegion.inventory[0], "unfinished mill cannot consume watermill input", 0f);
        Near(1f, unfinishedRegion.inventory[100], "unfinished mill retains hand production only", 0f);
        GameWorld otherRealmWorld = MillingWorld(river: true, complete: true, innovationRealm: 2, wheat: 2f,
            out TradeCenter otherRegion, out SettlementData _);
        new SettlementProductionRuntime(otherRealmWorld.settlements, otherRealmWorld.tiles, otherRealmWorld).DailyTick();
        Near(1f, otherRegion.inventory[0], "runtime isolates another realm's innovation", 0f);
        Near(1f, otherRegion.inventory[100], "other-realm knowledge produces only the hand batch", 0f);

        TileData terrain = YieldTile();
        Assert(!BuildingSystem.CanSupportWaterMill(terrain), "dry land cannot support a water mill");
        terrain.isCoast = true;
        terrain.annualPrecipMm = 1000f;
        terrain.soilHumidityPct = 100f;
        Assert(!BuildingSystem.CanSupportWaterMill(terrain), "coast, rain and soil water cannot impersonate a river");
        terrain.isRiver = true;
        Assert(BuildingSystem.CanSupportWaterMill(terrain), "real river land supports a water mill");
        terrain.isLand = false;
        Assert(!BuildingSystem.CanSupportWaterMill(terrain), "non-land river identity is rejected");
        terrain.isLand = true;
        terrain.exists = false;
        Assert(!BuildingSystem.CanSupportWaterMill(terrain), "missing tiles are rejected");

        TileData[] constructionTiles = { YieldTile() };
        constructionTiles[0].ownerRealmId = 1;
        var construction = new BuildingSystem(constructionTiles);
        var realm = new RealmData { realmId = 1, treasury = 10000f };
        Assert(!construction.CanBuildBuilding(0, BuildingSystem.WaterMillBuildingId, 1, realm),
            "existing construction entry rejects a mill without a river");
        Assert(construction.CanBuildBuilding(0, AgricultureYield.FarmBuildingId, 1, realm),
            "watermill terrain gate does not block ordinary farms");
        constructionTiles[0].isRiver = true;
        Assert(construction.CanBuildBuilding(0, BuildingSystem.WaterMillBuildingId, 1, realm),
            "existing construction entry accepts a mill on real river land");
        Assert(construction.GetBuildingDef(BuildingSystem.WaterMillBuildingId).Value.requiredInnovation
            == BuildingSystem.WaterMillingInnovationId,
            "no-content fallback mill retains the same water-milling innovation gate");
    }

    private static GameWorld MillingWorld(bool river, bool complete, int innovationRealm, float wheat,
        out TradeCenter region, out SettlementData settlement)
    {
        TileData tile = YieldTile();
        tile.ownerRealmId = 1;
        tile.isRiver = river;
        region = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        region.inventory[0] = wheat;
        settlement = new SettlementData
        {
            tileIndex = 0, population = 60f, market = new SettlementMarket(1000f)
        };
        var world = new GameWorld
        {
            tiles = new[] { tile },
            tradeCenters = new Dictionary<int, TradeCenter> { [0] = region },
            goodsDefs = new Dictionary<int, GoodsDef>
            {
                [100] = new GoodsDef { goodsId = 100, goodsName = "面粉", baseValue = 2f },
                [101] = new GoodsDef { goodsId = 101, goodsName = "米", baseValue = 2f }
            },
            settlements = new Dictionary<int, SettlementData> { [0] = settlement }
        };
        world.Buildings = new BuildingSystem(world.tiles);
        world.Buildings.RestoreBuildings(new[]
        {
            new ActiveBuilding { buildingId = BuildingSystem.WaterMillBuildingId, tileIndex = 0, realmId = 1, isComplete = complete }
        });
        if (innovationRealm >= 0)
            world.Innovations.GrantForCheck(BuildingSystem.WaterMillingInnovationId, innovationRealm);
        return world;
    }

    private static void ContentDefinitionsAndUnityTestCoverage()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied for content checks");
        using JsonDocument goods = JsonDocument.Parse(Read(root,
            "MyriadCreation/Assets/StreamingAssets/Base/Goods/Goods.json"));
        JsonElement tool = FindById(goods.RootElement.GetProperty("goods"), "goodsId", 72);
        Assert(tool.GetProperty("goodsName").GetString() == "铁农具"
            && tool.GetProperty("category").GetInt32() == 8,
            "shipped goods catalog defines equipment farm tools 72"); _wiring++;

        using JsonDocument recipes = JsonDocument.Parse(Read(root,
            "MyriadCreation/Assets/StreamingAssets/Base/Crafting/Recipes.json"));
        JsonElement recipe = FindById(recipes.RootElement.GetProperty("recipes"), "outputGoodsId", 72);
        Assert(recipe.GetProperty("recipeId").GetString() == "forge_farm_tools"
            && recipe.GetProperty("requiredInnovation").GetInt32() == 921
            && recipe.GetProperty("requiredBuilding").GetInt32() == 200
            && recipe.GetProperty("process").GetInt32() == 3,
            "farm tools require plow knowledge and a real smithy"); _wiring++;
        Assert(HasIngredient(recipe, 52, 0.4f) && HasIngredient(recipe, 31, 0.6f),
            "farm tools consume actual iron and processed wood"); _wiring++;

        using JsonDocument innovations = JsonDocument.Parse(Read(root,
            "MyriadCreation/Assets/StreamingAssets/Base/Innovation/Innovations.json"));
        JsonElement plow = FindById(innovations.RootElement.GetProperty("innovations"), "innovationId", 921);
        bool unlockFound = false;
        foreach (JsonElement unlock in plow.GetProperty("unlockRefs").EnumerateArray())
            if (unlock.GetProperty("kind").GetInt32() == 11
                && unlock.GetProperty("id").GetInt32() == 72
                && unlock.GetProperty("key").GetString() == "forge_farm_tools") unlockFound = true;
        Assert(unlockFound, "plow innovation resolves the farm-tool recipe and goods id"); _wiring++;

        string core = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(core.Contains("AddGoodsDef(72, \"铁农具\""),
            "fallback goods catalog also contains farm tools"); _wiring++;
        string agricultureTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/AgricultureYieldTests.cs");
        string recipeTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/RecipeGateTests.cs");
        Assert(agricultureTests.Contains("FarmTools_RegionalStockLimitsActualYieldAndWears")
            && recipeTests.Contains("FarmTools_UseRealMaterialsInnovationAndSmithy"),
            "Unity test source covers real stock, wear and recipe gates"); _wiring++;

        JsonElement collar = FindById(innovations.RootElement.GetProperty("innovations"), "innovationId",
            AgricultureProductionFactors.HorseCollarInnovationId);
        bool collarCapability = false;
        foreach (JsonElement unlock in collar.GetProperty("unlocks").EnumerateArray())
            if (unlock.GetString() == "capability:horse_collar") collarCapability = true;
        Assert(collar.GetProperty("field").GetInt32() == 1
            && collar.GetProperty("prerequisiteTree").GetProperty("innovationId").GetInt32()
                == AgricultureProductionFactors.HeavyPlowInnovationId
            && collarCapability,
            "horse collar remains agriculture with a direct heavy-plow prerequisite and capability"); _wiring++;
        Assert(agricultureTests.Contains("HorseCollar_RequiresHeavyPlowToolsAndSharedRealDraftAnimals"),
            "Unity test source covers collar prerequisites and shared real draft animals"); _wiring++;
        JsonElement irrigation = FindById(innovations.RootElement.GetProperty("innovations"), "innovationId",
            AgricultureProductionFactors.IrrigationCanalsInnovationId);
        Assert(irrigation.GetProperty("field").GetInt32() == 1
            && irrigation.GetProperty("prerequisiteTree").GetProperty("innovationId").GetInt32()
                == AgricultureProductionFactors.ThreeFieldInnovationId,
            "irrigation canals retain their agricultural three-field prerequisite"); _wiring++;
        using JsonDocument buildingCatalog = JsonDocument.Parse(Read(root,
            "MyriadCreation/Assets/StreamingAssets/Base/Building/Buildings.json"));
        JsonElement canal = FindById(buildingCatalog.RootElement.GetProperty("buildings"), "buildingId",
            AgricultureYield.IrrigationBuildingId);
        Assert(canal.GetProperty("requiredInnovation").GetInt32()
            == AgricultureProductionFactors.IrrigationCanalsInnovationId,
            "the real canal building remains gated by irrigation innovation 107"); _wiring++;
        Assert(agricultureTests.Contains("Irrigation_RequiresRealWaterSuitableSlopeAndCompletedCanal"),
            "Unity test source covers water, slope, completion, restored saves and construction"); _wiring++;
        JsonElement terracing = FindById(innovations.RootElement.GetProperty("innovations"), "innovationId",
            AgricultureProductionFactors.TerracingInnovationId);
        bool terracingCapability = false;
        foreach (JsonElement unlock in terracing.GetProperty("unlocks").EnumerateArray())
            if (unlock.GetString() == "capability:terracing") terracingCapability = true;
        Assert(terracing.GetProperty("field").GetInt32() == 1
            && terracing.GetProperty("era").GetInt32() == 1
            && terracing.GetProperty("researchCost").GetSingle() == 180f
            && terracing.GetProperty("prerequisiteTree").GetProperty("innovationId").GetInt32() == 100
            && terracingCapability,
            "terracing 2213 retains its shipped agricultural definition, prerequisite and capability"); _wiring++;
        JsonElement farm = FindById(buildingCatalog.RootElement.GetProperty("buildings"), "buildingId",
            AgricultureYield.FarmBuildingId);
        Assert(farm.GetProperty("requiredInnovation").GetInt32() == 100,
            "terracing reuses the shipped farm building 100 rather than a parallel building id"); _wiring++;
        Assert(agricultureTests.Contains("Terracing_RequiresRealmInnovationCompletedFarmSlopeAndWater"),
            "Unity test source covers terracing terrain, realm isolation, completed farms and actual delivery"); _wiring++;
        JsonElement fertilizer = FindById(goods.RootElement.GetProperty("goods"), "goodsId",
            AgricultureProductionFactors.ChemicalFertilizerGoodsId);
        Assert(fertilizer.GetProperty("goodsName").GetString() == "化学肥料"
            && fertilizer.GetProperty("category").GetInt32() == 4
            && fertilizer.GetProperty("requiredInnovation").GetInt32()
                == AgricultureProductionFactors.ChemicalFertilizerInnovationId
            && !fertilizer.GetProperty("isNaturalResource").GetBoolean(),
            "chemical fertilizer 144 is a manufactured real good gated by innovation 2006"); _wiring++;
        JsonElement phosphate = FindById(goods.RootElement.GetProperty("goods"), "goodsId",
            AgricultureProductionFactors.PhosphateRockGoodsId);
        Assert(phosphate.GetProperty("goodsName").GetString() == "磷矿"
            && phosphate.GetProperty("category").GetInt32() == 5
            && phosphate.GetProperty("isNaturalResource").GetBoolean()
            && phosphate.GetProperty("resourceType").GetInt32() == 2
            && !phosphate.GetProperty("renewable").GetBoolean()
            && phosphate.GetProperty("requiredInnovation").GetInt32()
                == AgricultureProductionFactors.ChemicalFertilizerInnovationId,
            "phosphate rock 145 is a nonrenewable mineral resource with the same knowledge gate"); _wiring++;
        JsonElement fertilizerRecipe = FindById(recipes.RootElement.GetProperty("recipes"), "outputGoodsId",
            AgricultureProductionFactors.ChemicalFertilizerGoodsId);
        Assert(fertilizerRecipe.GetProperty("recipeId").GetString() == "process_chemical_fertilizer"
            && fertilizerRecipe.GetProperty("requiredInnovation").GetInt32()
                == AgricultureProductionFactors.ChemicalFertilizerInnovationId
            && fertilizerRecipe.GetProperty("requiredBuilding").GetInt32() == 203
            && fertilizerRecipe.GetProperty("process").GetInt32() == 9
            && fertilizerRecipe.GetProperty("craftDays").GetSingle() == 1f,
            "fertilizer recipe uses real masonry work, innovation 2006 and kiln 203"); _wiring++;
        Assert(HasIngredient(fertilizerRecipe, AgricultureProductionFactors.PhosphateRockGoodsId, 1f)
            && HasIngredient(fertilizerRecipe, 142, 0.25f),
            "fertilizer consumes actual phosphate rock and lime"); _wiring++;
        JsonElement chemical = FindById(innovations.RootElement.GetProperty("innovations"), "innovationId",
            AgricultureProductionFactors.ChemicalFertilizerInnovationId);
        bool fertilizerUnlock = false;
        foreach (JsonElement unlock in chemical.GetProperty("unlockRefs").EnumerateArray())
            if (unlock.GetProperty("kind").GetInt32() == 11
                && unlock.GetProperty("id").GetInt32() == AgricultureProductionFactors.ChemicalFertilizerGoodsId
                && unlock.GetProperty("key").GetString() == "process_chemical_fertilizer") fertilizerUnlock = true;
        Assert(chemical.GetProperty("prerequisiteTree").GetProperty("innovationId").GetInt32()
                == AgricultureProductionFactors.CropRotationInnovationId && fertilizerUnlock,
            "chemical fertilizer keeps crop rotation prerequisite and resolves the concrete recipe"); _wiring++;
        JsonElement kiln = FindById(buildingCatalog.RootElement.GetProperty("buildings"), "buildingId", 203);
        Assert(kiln.GetProperty("buildingName").GetString() == "窑炉",
            "the required kiln is an existing shipped building rather than a parallel chemical industry"); _wiring++;
        Assert(core.Contains("AddGoodsDef(AgricultureProductionFactors.ChemicalFertilizerGoodsId")
            && core.Contains("AddGoodsDef(AgricultureProductionFactors.PhosphateRockGoodsId")
            && core.Contains("MarkNaturalResource(AgricultureProductionFactors.PhosphateRockGoodsId"),
            "fallback catalog and natural-resource registration include both fertilizer goods"); _wiring++;
        Assert(agricultureTests.Contains("ChemicalFertilizer_SharesRealStockAndConsumesOnlyAcceptedFood")
            && recipeTests.Contains("ChemicalFertilizer_UsesRealPhosphateLimeInnovationAndKiln"),
            "Unity test source covers real recipe inputs, gates, regional sharing and accepted-delivery consumption"); _wiring++;

        JsonElement handWheat = FindByKey(recipes.RootElement.GetProperty("recipes"), "recipeId", "mill_wheat");
        JsonElement handRice = FindByKey(recipes.RootElement.GetProperty("recipes"), "recipeId", "mill_rice");
        Assert(handWheat.GetProperty("requiredInnovation").GetInt32() == 0
            && handWheat.GetProperty("requiredBuilding").GetInt32() == 0
            && handWheat.GetProperty("priority").GetInt32() == 0
            && !handWheat.GetProperty("requiresRiver").GetBoolean()
            && handRice.GetProperty("requiredInnovation").GetInt32() == 0
            && handRice.GetProperty("requiredBuilding").GetInt32() == 0
            && !handRice.GetProperty("requiresRiver").GetBoolean(),
            "shipped hand wheat and rice recipes retain their no-realm baseline"); _wiring++;
        JsonElement waterWheatJson = FindByKey(recipes.RootElement.GetProperty("recipes"), "recipeId", "watermill_wheat");
        JsonElement waterRiceJson = FindByKey(recipes.RootElement.GetProperty("recipes"), "recipeId", "watermill_rice");
        Assert(waterWheatJson.GetProperty("outputGoodsId").GetInt32() == 100
            && waterWheatJson.GetProperty("outputAmount").GetSingle() == 2f
            && waterWheatJson.GetProperty("requiredInnovation").GetInt32() == 106
            && waterWheatJson.GetProperty("requiredBuilding").GetInt32() == 103
            && waterWheatJson.GetProperty("priority").GetInt32() == 10
            && waterWheatJson.GetProperty("requiresRiver").GetBoolean()
            && HasIngredient(waterWheatJson, 0, 1f)
            && waterRiceJson.GetProperty("outputGoodsId").GetInt32() == 101
            && waterRiceJson.GetProperty("outputAmount").GetSingle() == 2f
            && HasIngredient(waterRiceJson, 10, 1f),
            "shipped watermill variants consume real grain and use the shared bounded game abstraction"); _wiring++;
        JsonElement milling = FindById(innovations.RootElement.GetProperty("innovations"), "innovationId", 106);
        bool wheatUnlock = false, riceUnlock = false;
        foreach (JsonElement unlock in milling.GetProperty("unlockRefs").EnumerateArray())
        {
            string key = unlock.GetProperty("key").GetString();
            if (unlock.GetProperty("kind").GetInt32() == 11
                && unlock.GetProperty("id").GetInt32() == 100 && key == "watermill_wheat") wheatUnlock = true;
            if (unlock.GetProperty("kind").GetInt32() == 11
                && unlock.GetProperty("id").GetInt32() == 101 && key == "watermill_rice") riceUnlock = true;
        }
        Assert(milling.GetProperty("prerequisiteTree").GetProperty("innovationId").GetInt32() == 807
            && wheatUnlock && riceUnlock,
            "water milling retains wheel-axle prerequisite and resolves both exact recipe keys"); _wiring++;
        JsonElement millBuilding = FindById(buildingCatalog.RootElement.GetProperty("buildings"), "buildingId", 103);
        Assert(millBuilding.GetProperty("requiredInnovation").GetInt32() == 106,
            "water milling reuses shipped mill building 103 and its innovation 106"); _wiring++;
        string naturalTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/NaturalSettlementChainTests.cs");
        Assert(recipeTests.Contains("WaterMillRecipes_UseStableIdsRealMillInnovationAndRiver")
            && naturalTests.Contains("WaterMillRuntime_PrioritizesStableRecipeAndRunsEachVariantOnce")
            && naturalTests.Contains("WaterMillRuntime_RequiresRealmCompletedMillAndRiver_AndConstructionChecksRiver"),
            "Unity test source covers stable ids, priority, real gates, legacy rivers and construction"); _wiring++;

        JsonElement pastureBuilding = FindById(buildingCatalog.RootElement.GetProperty("buildings"), "buildingId", 107);
        Assert(pastureBuilding.GetProperty("buildingName").GetString() == "牧场"
            && pastureBuilding.GetProperty("category").GetInt32() == 0
            && pastureBuilding.GetProperty("tier").GetInt32() == 1
            && pastureBuilding.GetProperty("buildCost").GetSingle() == 120f
            && pastureBuilding.GetProperty("buildDays").GetInt32() == 15
            && pastureBuilding.GetProperty("requiredInnovation").GetInt32() == 2215
            && pastureBuilding.GetProperty("materialCost")[0].GetProperty("goodsId").GetInt32() == 30
            && pastureBuilding.GetProperty("materialCost")[0].GetProperty("amount").GetSingle() == 20f,
            "shipped pasture is a real agricultural building with bounded materials, days and innovation"); _wiring++;
        JsonElement pastureManagement = FindById(innovations.RootElement.GetProperty("innovations"), "innovationId", 2215);
        JsonElement pastureUnlock = pastureManagement.GetProperty("unlockRefs")[0];
        Assert(pastureManagement.GetProperty("prerequisiteTree").GetProperty("innovationId").GetInt32() == 919
            && pastureUnlock.GetProperty("kind").GetInt32() == 0
            && pastureUnlock.GetProperty("id").GetInt32() == 107,
            "pasture management retains livestock domestication and unlocks the real pasture building"); _wiring++;
        string livestockTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/LivestockProductionTests.cs");
        Assert(livestockTests.Contains("Pasture_RequiresCompletedLandCurrentRealmAndSpeciesInnovation")
            && livestockTests.Contains("ProcessRegion_SharesRealFeedAndConservesDeathsAndBirths")
            && livestockTests.Contains("Slaughter_AtomicCapacityRollbackAndRealmGate")
            && livestockTests.Contains("RegionalLoading_TransfersSameCattleStockWithoutCargoCopy")
            && livestockTests.Contains("DailyTick_PeopleEatBeforeManagedLivestock"),
            "Unity test source covers real pasture, lifecycle conservation, slaughter, loading and daily order"); _wiring++;

        string provisioningTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/ProvisioningLedgerTests.cs");
        Assert(provisioningTests.Contains("MountedFunding_MissingHorseDoesNotPartiallySpend")
            && provisioningTests.Contains("Equip_NeverExceedsActuallyPaidHorseCount"),
            "Unity test source covers atomic horse payment and paid-count equipment"); _wiring++;
        Assert(provisioningTests.Contains("GenericPackAnimalFunding_NationalPaysAndEquipsActualSpecies")
            && provisioningTests.Contains("GenericPackAnimalFunding_MissingStockAndInvalidRequestsAreAtomic")
            && provisioningTests.Contains("GenericPackAnimalFunding_PersonalFallsBackToRegionalVault")
            && provisioningTests.Contains("GenericPackAnimalFunding_CityFallsBackToNationalVault")
            && provisioningTests.Contains("Equip_GenericPackAnimalsUsesPaidCountWithoutLegacyHorseCopy")
            && provisioningTests.Contains("UnitFunding_LegacyJsonDefaultsGenericPackAnimals"),
            "Unity test source covers generic payment, atomic rejection, both fallbacks, paid equipment and legacy defaults"); _wiring++;
        Assert(provisioningTests.Contains("PackAnimalManifest_NationalPaysAndEquipsMultipleSpecies")
            && provisioningTests.Contains("PackAnimalManifest_MissingOneSpeciesDoesNotPartiallySpend")
            && provisioningTests.Contains("PackAnimalManifest_PersonalFallsBackToRegionalVault")
            && provisioningTests.Contains("PackAnimalManifest_InvalidRequestsAreRejectedWithoutSpending")
            && provisioningTests.Contains("Equip_PackAnimalManifestUsesOnlyActualValidPayments")
            && provisioningTests.Contains("UnitFunding_PackAnimalManifestJsonRoundTripsAndLegacyDefaultsNull"),
            "Unity test source covers multi-species payment, atomic shortages, fallback, validation, actual equipment and JSON"); _wiring++;
    }

    private static void LivestockPastureLifecycleSlaughterAndLoading()
    {
        TileData[] tiles = LivestockTiles();
        TradeCenter center = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        EconomyManager economy = LivestockEconomy(tiles, center,
            out BuildingSystem buildings, out InnovationTree innovations);
        Assert(LivestockProduction.PastureBuildingId == 107
            && LivestockProduction.PastureManagementInnovationId == 2215
            && LivestockProduction.CattleDomesticationInnovationId == 971
            && LivestockProduction.SheepDomesticationInnovationId == 970,
            "pasture and species gates use stable shipped content ids");
        Assert(LivestockProduction.CanSupportPasture(tiles[0]), "real land supports pasture");
        TileData water = tiles[0];
        water.isLand = false;
        Assert(!LivestockProduction.CanSupportPasture(water), "water cannot host a pasture");
        Near(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21),
            "no completed pasture means no managed cattle capacity", 0f);
        buildings.RestoreBuildings(new[]
        {
            new ActiveBuilding { buildingId = 107, tileIndex = 0, isComplete = false }
        });
        Near(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21),
            "unfinished pasture provides no capacity", 0f);
        buildings.RestoreBuildings(new[]
        {
            new ActiveBuilding { buildingId = 107, tileIndex = 0, isComplete = true }
        });
        Near(100f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21),
            "one qualified completed pasture manages one hundred cattle");
        Near(100f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 22),
            "sheep use the same real pasture with their own domestication gate");
        Near(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 20),
            "horses are not implicitly added to the first breeding slice", 0f);
        Near(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21, 2),
            "another realm cannot use the current tile owner's pasture", 0f);
        tiles[0].ownerRealmId = 2;
        Near(0f, LivestockProduction.ManagedCapacity(tiles, buildings, innovations, 0, 21),
            "current tile realm isolation applies even when realm one owns innovations", 0f);
        tiles[0].ownerRealmId = 1;

        TradeCenter fed = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        fed.inventory[0] = 100f;
        fed.inventory[21] = 10f;
        fed.inventory[22] = 10f;
        float totalBefore = fed.GetTotalInventory();
        float born = LivestockProduction.ProcessRegion(fed, 100f, 100f, 1f,
            out float feed, out float deaths);
        Near(0.3f, feed, "cattle and sheep consume their shared real wheat demand");
        Assert(born > 0f && deaths > 0f, "fed breeding stock has both births and natural deaths");
        Near(totalBefore - feed - deaths + born, fed.GetTotalInventory(),
            "regional feed, deaths and births conserve the same inventory");
        Near(99.7f, fed.inventory[0], "feed is removed exactly once");
        float cattleBefore = fed.inventory[21];
        float feedBefore = fed.inventory[0];
        Near(0f, LivestockProduction.ProcessRegion(fed, 100f, 100f, 0f, out feed, out deaths),
            "zero days creates no livestock", 0f);
        Near(0f, feed, "zero days consumes no feed", 0f);
        Near(0f, deaths, "zero days causes no deaths", 0f);
        Near(cattleBefore, fed.inventory[21], "zero days preserves cattle");
        Near(feedBefore, fed.inventory[0], "zero days preserves feed");
        Near(0f, LivestockProduction.ProcessRegion(fed, 100f, 100f, float.NaN, out feed, out deaths),
            "NaN days creates no livestock", 0f);
        Near(0f, feed, "NaN days consumes no feed", 0f);
        Near(0f, LivestockProduction.ProcessRegion(fed, 100f, 100f, float.PositiveInfinity, out feed, out deaths),
            "infinite days are rejected", 0f);

        TradeCenter unfed = new TradeCenter { regionId = 0 };
        unfed.inventory[21] = 10f;
        born = LivestockProduction.ProcessRegion(unfed, 100f, 0f, 1f, out feed, out deaths);
        float unfedExpected = 10f * (1f - LivestockProduction.NaturalDeathRatePerDay)
            * (1f - LivestockProduction.StarvationDeathRatePerDay);
        Near(0f, born, "no feed means no births", 0f);
        Near(0f, feed, "no feed stock means no feed removal", 0f);
        Near(unfedExpected, unfed.inventory[21], "feed shortage adds actual mortality");
        Near(10f - unfedExpected, deaths, "reported deaths equal actual removed cattle");
        unfed.inventory[21] = 1f;
        unfed.inventory[0] = 10f;
        born = LivestockProduction.ProcessRegion(unfed, 100f, 0f, 1f, out feed, out deaths);
        Near(0f, born, "one managed head cannot reproduce", 0f);
        Assert(feed > 0f, "a single managed animal still consumes real feed");

        TradeCenter over = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        over.inventory[21] = 150f;
        over.inventory[0] = 100f;
        born = LivestockProduction.ProcessRegion(over, 100f, 0f, 1f, out feed, out deaths);
        Near(0f, born, "over-capacity legacy stock blocks further births", 0f);
        Near(2f, feed, "only the managed one hundred head consume feed");
        Near(150f - deaths, over.inventory[21], "over-capacity stock is retained, not deleted");
        Assert(deaths < 50f, "unmanaged excess does not participate in managed mortality");

        TradeCenter full = new TradeCenter
        {
            regionId = 0, useFacilityStorage = true,
            goodsStorageCapacity = 10f, foodStorageCapacity = 100f
        };
        full.inventory[21] = 10f;
        full.inventory[0] = 100f;
        born = LivestockProduction.ProcessRegion(full, 100f, 0f, 1f, out _, out _);
        Assert(born >= 0f && full.inventory[21] <= 10f + 0.0001f,
            "actual general-goods capacity limits newborn acceptance");

        center.inventory[21] = 5f;
        Assert(!economy.TrySlaughterLivestock(0, 2, 21, 2, out float meat),
            "another realm cannot slaughter through realm one's pasture");
        Near(0f, meat, "realm-gated slaughter failure produces no meat", 0f);
        Near(5f, center.inventory[21], "realm-gated slaughter failure preserves livestock");
        Assert(economy.TrySlaughterLivestock(0, 1, 21, 2, out meat),
            "qualified current realm can slaughter real cattle");
        Near(2f, meat, "two cattle produce the configured abstract meat amount");
        Near(3f, center.inventory[21], "slaughter removes exactly two cattle");
        Near(2f, center.inventory[1], "accepted meat enters the same region");
        Assert(!economy.TrySlaughterLivestock(0, 1, 20, 1, out meat),
            "unprofiled species cannot enter the first pasture slaughter contract");
        Assert(!economy.TrySlaughterLivestock(0, 1, 22, 1, out meat),
            "zero sheep stock cannot be slaughtered");

        TradeCenter noMeatCapacity = new TradeCenter
        {
            regionId = 0, useFacilityStorage = true,
            goodsStorageCapacity = 10f, foodStorageCapacity = 0f
        };
        noMeatCapacity.inventory[21] = 5f;
        Assert(!LivestockProduction.TrySlaughter(noMeatCapacity, LivestockGoods(), 21, 2, out meat),
            "meat capacity failure rejects the whole slaughter batch");
        Near(0f, meat, "failed slaughter reports zero production", 0f);
        Near(5f, noMeatCapacity.inventory[21], "failed slaughter restores all cattle");
        Assert(!noMeatCapacity.inventory.ContainsKey(1), "failed slaughter leaves no partial or zero meat entry");
        Dictionary<int, GoodsDef> invalidFlags = LivestockGoods();
        GoodsDef notLiving = invalidFlags[21];
        notLiving.isLiving = false;
        invalidFlags[21] = notLiving;
        Assert(!LivestockProduction.TrySlaughter(center, invalidFlags, 21, 1, out meat),
            "content flags must authorize a real living-goods slaughter");
        Dictionary<int, GoodsDef> missingMeat = LivestockGoods();
        missingMeat.Remove(1);
        Assert(!LivestockProduction.TrySlaughter(center, missingMeat, 21, 1, out meat)
            && meat == 0f, "slaughter output must be a registered real good");

        TradeCenter loading = new TradeCenter { regionId = 0 };
        loading.inventory[21] = 3f;
        loading.inventory[22] = 4f;
        TransportUnit unit = new TransportUnit();
        Assert(unit.TryLoadAnimalFromRegion(loading, 21, 2), "regional cattle load as real oxen");
        Near(1f, loading.inventory[21], "loading removes exactly the loaded regional stock");
        Assert(unit.animals.Count == 2 && unit.animals[0] == PackAnimalKind.Ox
            && unit.animals[1] == PackAnimalKind.Ox, "unit receives two ox animals");
        Near(0f, unit.GetCargoAmount(21), "regional loading does not copy livestock into cargo", 0f);
        Assert(!unit.TryLoadAnimalFromRegion(loading, 21, 2), "insufficient regional stock fails atomically");
        Assert(!unit.TryLoadAnimalFromRegion(loading, 22, 1), "sheep are not silently made pack animals");
        Assert(!unit.TryLoadAnimalFromRegion(loading, 21, 0), "zero-count loading is rejected");
        Near(1f, loading.inventory[21], "failed loads preserve regional cattle");
        Near(4f, loading.inventory[22], "non-pack loading preserves sheep");
        Assert(unit.animals.Count == 2, "failed loads do not duplicate unit animals");

        TileData[] dailyTiles = LivestockTiles();
        dailyTiles[0].populationBlocks.Add(new PopulationBlock
        {
            count = 100f, socialClass = GameEnums.SocialClass.Peasant
        });
        TradeCenter dailyCenter = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        dailyCenter.inventory[0] = 1f;
        dailyCenter.inventory[21] = 10f;
        EconomyManager daily = LivestockEconomy(dailyTiles, dailyCenter,
            out BuildingSystem dailyBuildings, out _);
        dailyBuildings.RestoreBuildings(new[]
        {
            new ActiveBuilding { buildingId = 107, tileIndex = 0, isComplete = true }
        });
        daily.DailyTick();
        Near(unfedExpected, dailyCenter.inventory[21],
            "daily population consumption leaves no wheat, so managed cattle receive no hidden feed priority");
        Near(0f, dailyCenter.inventory.GetValueOrDefault(0, 0f), "daily feed and population use one wheat stock");

        TileData[] constructionTiles = LivestockTiles();
        TradeCenter constructionCenter = new TradeCenter { regionId = 0 };
        EconomyManager constructionEconomy = LivestockEconomy(constructionTiles, constructionCenter,
            out BuildingSystem construction, out _);
        _ = constructionEconomy;
        RealmData realm = new RealmData { realmId = 1, treasury = 1000f };
        Assert(construction.GetBuildingDef(107).HasValue, "fallback contains the real pasture definition");
        BuildingDef pasture = construction.GetBuildingDef(107).Value;
        Assert(pasture.requiredInnovation == 2215 && pasture.buildDays == 15
            && pasture.materialCost[30] == 20f, "fallback pasture matches shipped gates, days and materials");
        Assert(construction.CanBuildBuilding(0, 107, 1, realm)
            && construction.BuildBuilding(0, 107, 1, realm), "existing construction entry starts a pasture");
        Near(0f, LivestockProduction.ManagedCapacity(constructionTiles, construction,
            construction.Innovations, 0, 21), "construction in progress provides no capacity", 0f);
        for (int i = 0; i < 15; i++) construction.DailyTick();
        Near(100f, LivestockProduction.ManagedCapacity(constructionTiles, construction,
            construction.Innovations, 0, 21), "real construction completion activates pasture capacity");
        constructionTiles[1] = LivestockTiles()[0];
        constructionTiles[1].isLand = false;
        Assert(!construction.CanBuildBuilding(1, 107, 1, realm), "existing build gate rejects non-land pasture");
        BuildingSystem noGate = new BuildingSystem(LivestockTiles()) { Innovations = new InnovationTree() };
        Assert(!noGate.CanBuildBuilding(0, 107, 1, realm), "pasture construction requires pasture management");
    }

    private static Dictionary<int, GoodsDef> ProvisioningPaymentGoods()
    {
        var goods = FoodGoods();
        goods[60] = new GoodsDef
        {
            goodsId = 60, goodsName = "金", category = GameEnums.GoodsCategory.Metal,
            baseValue = 100f, weight = 0.05f
        };
        return goods;
    }

    private static UnitProvisioningCost GenericAnimalCost(int goodsId, int count,
        float food = 0f, float money = 0f)
    {
        return new UnitProvisioningCost
        {
            food = food, money = money, foodGoodsId = 0, currencyGoodsId = 60,
            packAnimalGoodsId = goodsId, packAnimals = count
        };
    }

    private static UnitProvisioningCost ManifestAnimalCost(
        float food = 0f, float money = 0f, params int[] goodsAndCounts)
    {
        var cost = new UnitProvisioningCost
        {
            food = food, money = money, foodGoodsId = 0, currencyGoodsId = 60,
            packAnimalGoodsId = UnitProvisioningCost.InvalidGoodsId,
            packAnimalRequests = new List<PackAnimalProvisioningRequest>()
        };
        for (int i = 0; i < goodsAndCounts.Length; i += 2)
        {
            cost.packAnimalRequests.Add(new PackAnimalProvisioningRequest
            {
                goodsId = goodsAndCounts[i], count = goodsAndCounts[i + 1]
            });
        }
        return cost;
    }

    private static void GenericPackAnimalProvisioningConservation()
    {
        var goods = ProvisioningPaymentGoods();
        var realm = new RealmData { realmId = 31, treasury = 100f };
        TreasuryVault national = TreasuryLedger.NationalVault(realm);
        national.Add(0, 100f);
        national.Add(21, 2f);
        UnitProvisioningCost cost = GenericAnimalCost(21, 2, 10f, 5f);
        Assert(UnitProvisioning.TryFund(null, goods, realm, null,
            UnitFundingSource.NationalTreasury, -1, cost, out UnitFunding funding, out string reason),
            "national generic ox funding succeeds with real stock: " + reason);
        Assert(funding.source == UnitFundingSource.NationalTreasury,
            "national generic payment preserves the actual payer");
        Assert(funding.packAnimalsPaid == 2 && funding.packAnimalGoodsId == 21,
            "national funding records the actual generic species and count");
        Assert(funding.horsesPaid == 0 && funding.horseGoodsId == UnitProvisioningCost.InvalidGoodsId,
            "generic ox funding does not write the legacy horse batch");
        Near(5f, funding.moneyPaid, "national generic funding records money actually paid");
        Near(10f, funding.foodPaid, "national generic funding records food actually paid");
        Near(95f, realm.treasury, "national generic payment deducts money once");
        Near(90f, national.Get(0), "national generic payment deducts food once");
        Near(0f, national.Get(21), "national generic payment removes both real oxen", 0f);
        TransportUnit nationalUnit = new TransportUnit();
        UnitProvisioning.Equip(nationalUnit, cost, funding, goods);
        Assert(nationalUnit.animals.Count == 2 && nationalUnit.animals[0] == PackAnimalKind.Ox
            && nationalUnit.animals[1] == PackAnimalKind.Ox,
            "Equip creates exactly the two paid oxen");
        Near(10f, nationalUnit.GetCargoAmount(0), "generic provisioning still delivers paid food");
        Near(5f, nationalUnit.GetCargoAmount(60), "generic provisioning still delivers paid currency");

        var horseRealm = new RealmData { realmId = 32, treasury = 0f };
        TreasuryLedger.NationalVault(horseRealm).Add(20, 1f);
        UnitProvisioningCost horseCost = GenericAnimalCost(20, 1);
        Assert(UnitProvisioning.TryFund(null, goods, horseRealm, null,
            UnitFundingSource.NationalTreasury, -1, horseCost, out UnitFunding horseFunding, out reason),
            "a horse can use the generic batch without legacy dual accounting: " + reason);
        Assert(horseFunding.packAnimalsPaid == 1 && horseFunding.packAnimalGoodsId == 20
            && horseFunding.horsesPaid == 0 && horseFunding.horseGoodsId == UnitProvisioningCost.InvalidGoodsId,
            "generic horse payment uses only the generic actual-payment fields");
        TransportUnit horseUnit = new TransportUnit();
        UnitProvisioning.Equip(horseUnit, horseCost, horseFunding, goods);
        Assert(horseUnit.animals.Count == 1 && horseUnit.animals[0] == PackAnimalKind.Horse,
            "generic horse Equip creates one horse without a legacy copy");

        var missingRealm = new RealmData { realmId = 33, treasury = 100f };
        TreasuryVault missingNational = TreasuryLedger.NationalVault(missingRealm);
        missingNational.Add(0, 100f);
        UnitProvisioningCost missingCost = GenericAnimalCost(21, 1, 10f, 5f);
        Assert(!UnitProvisioning.TryFund(null, goods, missingRealm, null,
            UnitFundingSource.NationalTreasury, -1, missingCost, out funding, out reason),
            "missing generic stock rejects national payment");
        Assert(reason.Contains("驮畜"), "missing generic stock reports an explicit animal reason");
        Assert(funding.packAnimalsPaid == 0, "failed generic funding pays no animals");
        Near(100f, missingRealm.treasury, "missing generic stock does not partially spend money", 0f);
        Near(100f, missingNational.Get(0), "missing generic stock does not partially spend food", 0f);

        UnitProvisioningCost invalid = GenericAnimalCost(21, -1);
        Assert(!UnitProvisioning.TryFund(null, goods, missingRealm, null,
            UnitFundingSource.NationalTreasury, -1, invalid, out _, out reason)
            && reason.Contains("数量"), "negative generic count is rejected");
        invalid = GenericAnimalCost(22, 1);
        Assert(!UnitProvisioning.TryFund(null, goods, missingRealm, null,
            UnitFundingSource.NationalTreasury, -1, invalid, out _, out reason)
            && reason.Contains("驮畜"), "sheep cannot enter generic pack-animal provisioning");
        invalid = GenericAnimalCost(-1, 1);
        Assert(!UnitProvisioning.TryFund(null, goods, missingRealm, null,
            UnitFundingSource.NationalTreasury, -1, invalid, out _, out _),
            "invalid generic goods ids are rejected");
        invalid = GenericAnimalCost(21, 1);
        invalid.horses = 1;
        Assert(!UnitProvisioning.TryFund(null, goods, missingRealm, null,
            UnitFundingSource.NationalTreasury, -1, invalid, out _, out reason)
            && reason.Contains("同时"), "legacy and generic animal batches are mutually exclusive");
        Near(100f, missingRealm.treasury, "all invalid requests preserve money", 0f);
        Near(100f, missingNational.Get(0), "all invalid requests preserve food", 0f);
        UnitProvisioningCost zeroAnimals = GenericAnimalCost(22, 0);
        Assert(UnitProvisioning.TryFund(null, goods, null, null,
            UnitFundingSource.NationalTreasury, -1, zeroAnimals, out funding, out _),
            "a zero animal request does not require a realm or a valid animal id");
        Assert(funding.packAnimalsPaid == 0 && funding.packAnimalGoodsId == UnitProvisioningCost.InvalidGoodsId,
            "zero animal requests create no generic payment fact");
        UnitProvisioningCost legacyCourier = UnitProvisioningCost.ForCourier(1f);
        Assert(legacyCourier.horses == 1 && legacyCourier.packAnimals == 0
            && legacyCourier.packAnimalGoodsId == UnitProvisioningCost.InvalidGoodsId,
            "legacy courier construction remains on the old horse-only batch");

        var regionalRealm = new RealmData { realmId = 34, treasury = 0f };
        TradeCenter regional = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        regional.inventory[0] = 100f;
        regional.inventory[60] = 100f;
        regional.inventory[23] = 2f;
        regional.inventory[24] = 1f;
        var world = new GameWorld
        {
            tradeCenters = new Dictionary<int, TradeCenter> { [0] = regional }, goodsDefs = goods
        };
        UnitProvisioningCost camelCost = GenericAnimalCost(23, 1, 10f, 5f);
        Assert(UnitProvisioning.TryFund(world, goods, regionalRealm, null,
            UnitFundingSource.Personal, 0, camelCost, out funding, out reason),
            "personal generic funding falls back to the real regional vault: " + reason);
        Assert(funding.source == UnitFundingSource.CityTreasury,
            "personal fallback records the regional payer rather than the requested source");
        Assert(funding.packAnimalsPaid == 1 && funding.packAnimalGoodsId == 23,
            "personal regional fallback records the paid camel");
        Near(90f, regional.inventory[0], "personal regional fallback deducts food once");
        Near(95f, regional.inventory[60], "personal regional fallback deducts currency goods once");
        Near(1f, regional.inventory[23], "personal regional fallback removes one real camel");
        TransportUnit camelUnit = new TransportUnit();
        UnitProvisioning.Equip(camelUnit, camelCost, funding, goods);
        Assert(camelUnit.animals.Count == 1 && camelUnit.animals[0] == PackAnimalKind.Camel,
            "Equip uses the actual regional camel payment");

        UnitProvisioningCost donkeyCost = GenericAnimalCost(24, 1);
        Assert(UnitProvisioning.TryFund(world, goods, regionalRealm, null,
            UnitFundingSource.ProvinceTreasury, 0, donkeyCost, out funding, out reason),
            "province generic funding pays directly from the region: " + reason);
        Assert(funding.source == UnitFundingSource.ProvinceTreasury && funding.packAnimalsPaid == 1,
            "province direct payment retains its actual source and paid count");
        Near(0f, regional.inventory.GetValueOrDefault(24, 0f), "province payment removes the real donkey", 0f);
        Assert(!regional.inventory.ContainsKey(24), "fully spent regional animal stacks are removed");

        var cityRealm = new RealmData { realmId = 35, treasury = 100f };
        TreasuryVault cityNational = TreasuryLedger.NationalVault(cityRealm);
        cityNational.Add(0, 100f);
        cityNational.Add(21, 2f);
        TradeCenter emptyRegion = new TradeCenter { regionId = 1, inventoryCapacity = 10000f };
        var cityWorld = new GameWorld
        {
            tradeCenters = new Dictionary<int, TradeCenter> { [1] = emptyRegion }, goodsDefs = goods
        };
        UnitProvisioningCost cityCost = GenericAnimalCost(21, 1, 5f, 5f);
        Assert(UnitProvisioning.TryFund(cityWorld, goods, cityRealm, null,
            UnitFundingSource.CityTreasury, 1, cityCost, out funding, out reason),
            "city generic funding falls back to national real stock: " + reason);
        Assert(funding.source == UnitFundingSource.NationalTreasury && funding.packAnimalsPaid == 1,
            "city fallback records the national payer and paid ox");
        Near(95f, cityRealm.treasury, "city national fallback deducts money once");
        Near(95f, cityNational.Get(0), "city national fallback deducts food once");
        Near(1f, cityNational.Get(21), "city national fallback removes one real ox");
        Assert(emptyRegion.inventory.Count == 0, "city national fallback does not mutate the empty region");

        var failedRegionalRealm = new RealmData { realmId = 36, treasury = 0f };
        TradeCenter missingRegional = new TradeCenter { regionId = 2, inventoryCapacity = 10000f };
        missingRegional.inventory[0] = 100f;
        missingRegional.inventory[60] = 100f;
        var failedWorld = new GameWorld
        {
            tradeCenters = new Dictionary<int, TradeCenter> { [2] = missingRegional }, goodsDefs = goods
        };
        UnitProvisioningCost regionalMissingCost = GenericAnimalCost(21, 1, 10f, 5f);
        Assert(!UnitProvisioning.TryFund(failedWorld, goods, failedRegionalRealm, null,
            UnitFundingSource.Household, 2, regionalMissingCost, out funding, out _),
            "household fails when neither national nor regional stock can pay the ox");
        Assert(funding.packAnimalsPaid == 0, "failed household fallback pays no generic animal");
        Near(100f, missingRegional.inventory[0], "failed regional payment preserves food", 0f);
        Near(100f, missingRegional.inventory[60], "failed regional payment preserves currency", 0f);
        missingRegional.inventory[21] = float.NaN;
        Assert(!UnitProvisioning.TryFund(failedWorld, goods, failedRegionalRealm, null,
            UnitFundingSource.Household, 2, regionalMissingCost, out _, out _),
            "NaN regional animal stock cannot authorize payment");
        Assert(float.IsNaN(missingRegional.inventory[21]), "failed NaN payment leaves corrupt stock untouched");
        Near(100f, missingRegional.inventory[0], "NaN animal failure preserves regional food", 0f);
        Near(100f, missingRegional.inventory[60], "NaN animal failure preserves regional currency", 0f);

        TransportUnit requestedOnly = new TransportUnit();
        UnitProvisioning.Equip(requestedOnly, GenericAnimalCost(21, 3),
            new UnitFunding { packAnimalGoodsId = 21, packAnimalsPaid = 0 });
        Assert(requestedOnly.animals.Count == 0, "requested generic animals are not equipped when none were paid");
        UnitProvisioning.Equip(requestedOnly, GenericAnimalCost(21, 3),
            new UnitFunding { packAnimalGoodsId = 21, packAnimalsPaid = 1 });
        Assert(requestedOnly.animals.Count == 1 && requestedOnly.animals[0] == PackAnimalKind.Ox,
            "generic Equip never exceeds the actual paid count");
        TransportUnit invalidFundingUnit = new TransportUnit();
        UnitProvisioning.Equip(invalidFundingUnit, GenericAnimalCost(22, 3),
            new UnitFunding { packAnimalGoodsId = 22, packAnimalsPaid = 3 });
        Assert(invalidFundingUnit.animals.Count == 0, "Equip rejects an invalid paid animal goods id");

        var jsonOptions = new JsonSerializerOptions { IncludeFields = true };
        const string legacyJson = "{\"horsesPaid\":1,\"horseGoodsId\":20,\"foodGoodsId\":0}";
        UnitFunding legacy = JsonSerializer.Deserialize<UnitFunding>(legacyJson, jsonOptions);
        Assert(legacy.horsesPaid == 1 && legacy.horseGoodsId == 20,
            "legacy funding JSON retains its horse payment");
        Assert(legacy.packAnimalsPaid == 0 && legacy.packAnimalGoodsId == UnitProvisioningCost.InvalidGoodsId,
            "legacy funding JSON defaults generic fields to zero and invalid id");
        legacy.packAnimalsPaid = 2;
        legacy.packAnimalGoodsId = 21;
        UnitFunding restored = JsonSerializer.Deserialize<UnitFunding>(
            JsonSerializer.Serialize(legacy, jsonOptions), jsonOptions);
        Assert(restored.packAnimalsPaid == 2 && restored.packAnimalGoodsId == 21,
            "new generic funding fields survive the existing field-based serialization");
        Assert(restored.horsesPaid == 1 && restored.horseGoodsId == 20,
            "generic field serialization does not erase legacy funding fields");
    }

    private static void MultiSpeciesPackAnimalManifestConservation()
    {
        var goods = ProvisioningPaymentGoods();
        var realm = new RealmData { realmId = 41, treasury = 100f };
        TreasuryVault national = TreasuryLedger.NationalVault(realm);
        national.Add(0, 100f);
        national.Add(21, 2f);
        national.Add(23, 1f);
        UnitProvisioningCost cost = ManifestAnimalCost(10f, 5f, 21, 2, 23, 1);
        Assert(UnitProvisioning.TryFund(null, goods, realm, null,
            UnitFundingSource.NationalTreasury, -1, cost, out UnitFunding funding, out string reason),
            "national multi-species payment succeeds: " + reason);
        Assert(funding.source == UnitFundingSource.NationalTreasury,
            "national manifest preserves the actual payer");
        Assert(funding.packAnimalPayments != null && funding.packAnimalPayments.Count == 2,
            "successful manifest creates exactly two actual payment entries");
        Assert(funding.packAnimalPayments[0].goodsId == 21 && funding.packAnimalPayments[0].count == 2
            && funding.packAnimalPayments[1].goodsId == 23 && funding.packAnimalPayments[1].count == 1,
            "actual payments retain species, counts and request order");
        Assert(funding.horsesPaid == 0 && funding.packAnimalsPaid == 0
            && funding.horseGoodsId == UnitProvisioningCost.InvalidGoodsId
            && funding.packAnimalGoodsId == UnitProvisioningCost.InvalidGoodsId,
            "manifest payment does not populate legacy or single-species animal facts");
        Near(95f, realm.treasury, "national manifest deducts money once");
        Near(90f, national.Get(0), "national manifest deducts food once");
        Near(0f, national.Get(21), "national manifest removes both oxen", 0f);
        Near(0f, national.Get(23), "national manifest removes the camel", 0f);
        TransportUnit unit = new TransportUnit();
        UnitProvisioning.Equip(unit, cost, funding, goods);
        Assert(unit.animals.Count == 3 && unit.animals[0] == PackAnimalKind.Ox
            && unit.animals[1] == PackAnimalKind.Ox && unit.animals[2] == PackAnimalKind.Camel,
            "Equip creates exactly the paid multi-species animals in manifest order");
        Near(10f, unit.GetCargoAmount(0), "manifest provisioning still delivers paid food");
        Near(5f, unit.GetCargoAmount(60), "manifest provisioning still delivers paid currency");

        var missingRealm = new RealmData { realmId = 42, treasury = 100f };
        TreasuryVault missing = TreasuryLedger.NationalVault(missingRealm);
        missing.Add(0, 100f);
        missing.Add(21, 2f);
        Assert(!UnitProvisioning.TryFund(null, goods, missingRealm, null,
            UnitFundingSource.NationalTreasury, -1, cost, out funding, out reason),
            "missing the second species rejects the whole national manifest");
        Assert(reason.Contains("驮畜") && funding.packAnimalPayments == null,
            "failed manifest reports animal shortage and creates no actual list");
        Near(100f, missingRealm.treasury, "missing second species preserves money", 0f);
        Near(100f, missing.Get(0), "missing second species preserves food", 0f);
        Near(2f, missing.Get(21), "missing second species preserves the available first species", 0f);

        var invalidRealm = new RealmData { realmId = 43, treasury = 100f };
        TreasuryVault invalidStock = TreasuryLedger.NationalVault(invalidRealm);
        invalidStock.Add(0, 100f);
        invalidStock.Add(20, 3f);
        invalidStock.Add(21, 3f);
        invalidStock.Add(23, 3f);
        var invalidCosts = new List<UnitProvisioningCost>
        {
            ManifestAnimalCost(0f, 0f, 21, 0),
            ManifestAnimalCost(0f, 0f, 21, -1),
            ManifestAnimalCost(0f, 0f, 21, 1, 21, 1),
            ManifestAnimalCost(0f, 0f, 22, 1),
            ManifestAnimalCost(0f, 0f, -1, 1)
        };
        UnitProvisioningCost nullEntry = ManifestAnimalCost();
        nullEntry.packAnimalRequests.Add(null);
        invalidCosts.Add(nullEntry);
        UnitProvisioningCost mixedLegacy = ManifestAnimalCost(0f, 0f, 21, 1, 23, 1);
        mixedLegacy.horses = 1;
        invalidCosts.Add(mixedLegacy);
        UnitProvisioningCost mixedSingle = ManifestAnimalCost(0f, 0f, 21, 1, 23, 1);
        mixedSingle.packAnimals = 1;
        mixedSingle.packAnimalGoodsId = 20;
        invalidCosts.Add(mixedSingle);
        for (int i = 0; i < invalidCosts.Count; i++)
        {
            Assert(!UnitProvisioning.TryFund(null, goods, invalidRealm, null,
                UnitFundingSource.NationalTreasury, -1, invalidCosts[i], out funding, out _)
                && funding.packAnimalPayments == null,
                "invalid manifest rejected without payment at case " + i);
        }
        Near(100f, invalidRealm.treasury, "all invalid manifests preserve money", 0f);
        Near(100f, invalidStock.Get(0), "all invalid manifests preserve food", 0f);
        Near(3f, invalidStock.Get(20), "all invalid manifests preserve horses", 0f);
        Near(3f, invalidStock.Get(21), "all invalid manifests preserve oxen", 0f);
        Near(3f, invalidStock.Get(23), "all invalid manifests preserve camels", 0f);
        Assert(UnitProvisioning.TryFund(null, goods, null, null,
            UnitFundingSource.NationalTreasury, -1, ManifestAnimalCost(), out funding, out _)
            && funding.packAnimalPayments == null,
            "an empty manifest is a zero-cost request and creates no actual list");
        UnitProvisioningCost aliasedFood = ManifestAnimalCost(1f, 0f, 21, 1);
        aliasedFood.foodGoodsId = 21;
        Assert(!UnitProvisioning.TryFund(null, goods, invalidRealm, null,
            UnitFundingSource.NationalTreasury, -1, aliasedFood, out funding, out reason)
            && reason.Contains("共用") && funding.packAnimalPayments == null,
            "food and animals cannot alias the same stock and receive duplicate authorization");
        Near(3f, invalidStock.Get(21), "aliased food-animal rejection preserves the shared stock", 0f);

        var regionalRealm = new RealmData { realmId = 44, treasury = 0f };
        TradeCenter regional = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        regional.inventory[0] = 100f;
        regional.inventory[60] = 100f;
        regional.inventory[21] = 1f;
        regional.inventory[24] = 2f;
        var world = new GameWorld
        {
            tradeCenters = new Dictionary<int, TradeCenter> { [0] = regional }, goodsDefs = goods
        };
        UnitProvisioningCost regionalCost = ManifestAnimalCost(5f, 5f, 21, 1, 24, 2);
        Assert(UnitProvisioning.TryFund(world, goods, regionalRealm, null,
            UnitFundingSource.Personal, 0, regionalCost, out funding, out reason),
            "personal manifest falls back to the regional vault: " + reason);
        Assert(funding.source == UnitFundingSource.CityTreasury
            && funding.packAnimalPayments != null && funding.packAnimalPayments.Count == 2,
            "regional fallback records its real payer and actual manifest");
        Near(95f, regional.inventory[0], "regional manifest deducts food once");
        Near(95f, regional.inventory[60], "regional manifest deducts currency once");
        Assert(!regional.inventory.ContainsKey(21) && !regional.inventory.ContainsKey(24),
            "regional manifest removes both fully paid species stacks");
        TransportUnit regionalUnit = new TransportUnit();
        UnitProvisioning.Equip(regionalUnit, regionalCost, funding, goods);
        Assert(regionalUnit.animals.Count == 3 && regionalUnit.animals[0] == PackAnimalKind.Ox
            && regionalUnit.animals[1] == PackAnimalKind.Donkey
            && regionalUnit.animals[2] == PackAnimalKind.Donkey,
            "regional actual manifest equips ox and two donkeys");

        TradeCenter provinceRegion = new TradeCenter { regionId = 1, inventoryCapacity = 10000f };
        provinceRegion.inventory[26] = 1f;
        provinceRegion.inventory[28] = 2f;
        var provinceWorld = new GameWorld
        {
            tradeCenters = new Dictionary<int, TradeCenter> { [1] = provinceRegion }, goodsDefs = goods
        };
        UnitProvisioningCost provinceCost = ManifestAnimalCost(0f, 0f, 26, 1, 28, 2);
        Assert(UnitProvisioning.TryFund(provinceWorld, goods, regionalRealm, null,
            UnitFundingSource.ProvinceTreasury, 1, provinceCost, out funding, out reason),
            "province pays a multi-species manifest directly: " + reason);
        Assert(funding.source == UnitFundingSource.ProvinceTreasury
            && funding.packAnimalPayments.Count == 2,
            "province direct success retains source and actual entries");
        Assert(!provinceRegion.inventory.ContainsKey(26) && !provinceRegion.inventory.ContainsKey(28),
            "province direct payment removes yak and llama stock");

        var cityRealm = new RealmData { realmId = 45, treasury = 0f };
        TreasuryVault cityNational = TreasuryLedger.NationalVault(cityRealm);
        cityNational.Add(25, 1f);
        cityNational.Add(27, 1f);
        TradeCenter emptyRegion = new TradeCenter { regionId = 2, inventoryCapacity = 10000f };
        var cityWorld = new GameWorld
        {
            tradeCenters = new Dictionary<int, TradeCenter> { [2] = emptyRegion }, goodsDefs = goods
        };
        UnitProvisioningCost cityCost = ManifestAnimalCost(0f, 0f, 25, 1, 27, 1);
        Assert(UnitProvisioning.TryFund(cityWorld, goods, cityRealm, null,
            UnitFundingSource.CityTreasury, 2, cityCost, out funding, out reason),
            "city manifest falls back to national stock: " + reason);
        Assert(funding.source == UnitFundingSource.NationalTreasury
            && funding.packAnimalPayments.Count == 2,
            "city fallback records national payer and both actual entries");
        Near(0f, cityNational.Get(25), "city fallback removes the national mule", 0f);
        Near(0f, cityNational.Get(27), "city fallback removes the national reindeer", 0f);
        Assert(emptyRegion.inventory.Count == 0, "city national fallback leaves the empty region untouched");

        TradeCenter missingRegion = new TradeCenter { regionId = 3, inventoryCapacity = 10000f };
        missingRegion.inventory[21] = 1f;
        var failedWorld = new GameWorld
        {
            tradeCenters = new Dictionary<int, TradeCenter> { [3] = missingRegion }, goodsDefs = goods
        };
        Assert(!UnitProvisioning.TryFund(failedWorld, goods, regionalRealm, null,
            UnitFundingSource.Household, 3, ManifestAnimalCost(0f, 0f, 21, 1, 23, 1),
            out funding, out _) && funding.packAnimalPayments == null,
            "household fails atomically when neither source has the second species");
        Near(1f, missingRegion.inventory[21], "failed household manifest preserves regional ox", 0f);
        missingRegion.inventory[23] = float.NaN;
        Assert(!UnitProvisioning.TryFund(failedWorld, goods, regionalRealm, null,
            UnitFundingSource.Household, 3, ManifestAnimalCost(0f, 0f, 21, 1, 23, 1),
            out _, out _), "NaN stock for one manifest species rejects the whole payment");
        Near(1f, missingRegion.inventory[21], "NaN second species preserves first species", 0f);
        Assert(float.IsNaN(missingRegion.inventory[23]), "NaN manifest stock remains untouched");

        TransportUnit actualOnly = new TransportUnit();
        var actualFunding = new UnitFunding
        {
            packAnimalPayments = new List<PackAnimalPayment>
            {
                new PackAnimalPayment { goodsId = 21, count = 1 },
                null,
                new PackAnimalPayment { goodsId = 23, count = 0 },
                new PackAnimalPayment { goodsId = 22, count = 3 },
                new PackAnimalPayment { goodsId = 23, count = 1 }
            }
        };
        UnitProvisioning.Equip(actualOnly, ManifestAnimalCost(0f, 0f, 21, 3, 23, 2), actualFunding);
        Assert(actualOnly.animals.Count == 2 && actualOnly.animals[0] == PackAnimalKind.Ox
            && actualOnly.animals[1] == PackAnimalKind.Camel,
            "Equip ignores requested excess, null, non-positive and unmapped actual entries");

        var jsonOptions = new JsonSerializerOptions { IncludeFields = true };
        const string legacyJson = "{\"horsesPaid\":1,\"horseGoodsId\":20,\"foodGoodsId\":0}";
        UnitFunding legacy = JsonSerializer.Deserialize<UnitFunding>(legacyJson, jsonOptions);
        Assert(legacy.packAnimalPayments == null && legacy.horsesPaid == 1,
            "legacy funding JSON defaults the actual manifest to null");
        legacy.packAnimalPayments = new List<PackAnimalPayment>
        {
            new PackAnimalPayment { goodsId = 21, count = 2 },
            new PackAnimalPayment { goodsId = 23, count = 1 }
        };
        UnitFunding restored = JsonSerializer.Deserialize<UnitFunding>(
            JsonSerializer.Serialize(legacy, jsonOptions), jsonOptions);
        Assert(restored.packAnimalPayments != null && restored.packAnimalPayments.Count == 2
            && restored.packAnimalPayments[0].goodsId == 21 && restored.packAnimalPayments[0].count == 2
            && restored.packAnimalPayments[1].goodsId == 23 && restored.packAnimalPayments[1].count == 1,
            "actual manifest entries survive field-based serialization");
        Assert(restored.horsesPaid == 1 && restored.horseGoodsId == 20
            && restored.packAnimalsPaid == 0 && restored.packAnimalGoodsId == UnitProvisioningCost.InvalidGoodsId,
            "manifest serialization preserves legacy and single-species defaults");

        UnitProvisioningCost legacyCourier = UnitProvisioningCost.ForCourier(1f);
        Assert(legacyCourier.packAnimalRequests == null && legacyCourier.horses == 1,
            "legacy courier construction retains a null manifest and its old horse batch");
        var singleRealm = new RealmData { realmId = 46, treasury = 0f };
        TreasuryLedger.NationalVault(singleRealm).Add(21, 1f);
        Assert(UnitProvisioning.TryFund(null, goods, singleRealm, null,
            UnitFundingSource.NationalTreasury, -1, GenericAnimalCost(21, 1),
            out funding, out _) && funding.packAnimalPayments == null && funding.packAnimalsPaid == 1,
            "D201 single-species success does not fabricate a manifest");
    }

    private static void PackAnimalBidirectionalTransferConservation()
    {
        PackAnimalKind[] kinds =
        {
            PackAnimalKind.Horse, PackAnimalKind.Ox, PackAnimalKind.Camel,
            PackAnimalKind.Donkey, PackAnimalKind.Mule, PackAnimalKind.Yak,
            PackAnimalKind.Reindeer, PackAnimalKind.Llama
        };
        int[] goodsIds = { 20, 21, 23, 24, 25, 26, 27, 28 };
        Assert(kinds.Length == 8 && goodsIds.Length == kinds.Length,
            "the existing pack-animal table has eight concrete species");
        for (int i = 0; i < kinds.Length; i++)
        {
            Assert(PackAnimalGoods.TryGetGoodsId(kinds[i], out int goodsId),
                "reverse mapping accepts " + kinds[i]);
            Assert(goodsId == goodsIds[i], "reverse mapping keeps the stable goods id for " + kinds[i]);
            Assert(PackAnimalGoods.TryGetKind(goodsId, out PackAnimalKind kind),
                "forward mapping accepts the reverse goods id for " + kinds[i]);
            Assert(kind == kinds[i], "forward and reverse mappings are exact inverses for " + kinds[i]);
        }
        Assert(!PackAnimalGoods.TryGetGoodsId(PackAnimalKind.Exotic, out int exoticGoodsId)
            && exoticGoodsId == -1, "Exotic has no fabricated regional goods id");
        Assert(!PackAnimalGoods.TryGetGoodsId((PackAnimalKind)999, out int invalidGoodsId)
            && invalidGoodsId == -1, "invalid enum values have no regional goods id");
        Assert(!PackAnimalGoods.TryGetKind(22, out _), "sheep are not silently promoted to pack animals");
        Assert(!PackAnimalGoods.TryGetKind(-1, out _), "negative goods ids are not pack animals");

        TradeCenter region = new TradeCenter { regionId = 0, inventoryCapacity = 100f };
        region.inventory[21] = 4f;
        region.inventory[22] = 5f;
        TransportUnit unit = new TransportUnit();
        unit.animals.Add(PackAnimalKind.Horse);
        Assert(unit.TryLoadAnimalFromRegion(region, 21, 2), "two regional cattle load as oxen");
        Near(2f, region.inventory[21], "loading removes exactly two cattle");
        Assert(unit.animals.Count == 3 && unit.animals[0] == PackAnimalKind.Horse
            && unit.animals[1] == PackAnimalKind.Ox && unit.animals[2] == PackAnimalKind.Ox,
            "loading appends two real oxen beside the existing horse");
        Near(0f, unit.GetCargoAmount(21), "regional loading creates no cargo duplicate", 0f);
        unit.animals.Insert(1, PackAnimalKind.Camel);
        Assert(unit.TryUnloadAnimalToRegion(region, PackAnimalKind.Ox, 1),
            "one owned ox unloads as the same cattle goods id");
        Near(3f, region.inventory[21], "partial unloading adds exactly one regional cattle");
        Assert(unit.animals.Count == 3 && unit.animals[0] == PackAnimalKind.Horse
            && unit.animals[1] == PackAnimalKind.Camel && unit.animals[2] == PackAnimalKind.Ox,
            "partial unloading preserves every other animal and their relative order");
        Near(0f, unit.GetCargoAmount(21), "regional unloading creates no cargo duplicate", 0f);
        Assert(unit.TryUnloadAnimalToRegion(region, PackAnimalKind.Horse, 1),
            "a horse unloads through the same reverse map");
        Near(1f, region.inventory[20], "the horse enters regional horse stock");
        Assert(unit.animals.Count == 2 && unit.animals[0] == PackAnimalKind.Camel
            && unit.animals[1] == PackAnimalKind.Ox, "horse removal preserves camel and ox order");
        Assert(unit.TryUnloadAnimalToRegion(region, PackAnimalKind.Camel, 1),
            "a camel unloads through its own stable goods id");
        Near(1f, region.inventory[23], "the camel enters regional camel stock");
        Assert(unit.animals.Count == 1 && unit.animals[0] == PackAnimalKind.Ox,
            "only the requested animal species was removed");
        Assert(unit.TryLoadAnimalFromRegion(region, 21, 1), "an unloaded ox can be loaded again");
        Near(2f, region.inventory[21], "round-trip reload removes exactly one regional cattle");
        Near(4f, region.inventory[21] + unit.animals.FindAll(a => a == PackAnimalKind.Ox).Count,
            "regional cattle plus unit oxen conserve the original four-head total");
        Near(5f, region.inventory[22], "all transfers leave non-pack sheep untouched");

        TransportUnit guarded = new TransportUnit();
        guarded.animals.Add(PackAnimalKind.Ox);
        guarded.animals.Add(PackAnimalKind.Horse);
        guarded.animals.Add(PackAnimalKind.Ox);
        Assert(!guarded.TryUnloadAnimalToRegion(null, PackAnimalKind.Ox, 1),
            "a null region cannot receive animals");
        Assert(!guarded.TryUnloadAnimalToRegion(new TradeCenter(), PackAnimalKind.Ox, 0),
            "zero-count unloading is rejected");
        Assert(!guarded.TryUnloadAnimalToRegion(new TradeCenter(), PackAnimalKind.Ox, -1),
            "negative-count unloading is rejected");
        Assert(!guarded.TryUnloadAnimalToRegion(new TradeCenter(), PackAnimalKind.Ox, 3),
            "unloading cannot exceed actual owned animals");
        Assert(!guarded.TryUnloadAnimalToRegion(new TradeCenter(), PackAnimalKind.Exotic, 1),
            "Exotic cannot be unloaded into invented stock");
        Assert(!guarded.TryUnloadAnimalToRegion(new TradeCenter(), (PackAnimalKind)999, 1),
            "invalid enum animals cannot be unloaded into invented stock");
        Assert(guarded.animals.Count == 3 && guarded.animals[0] == PackAnimalKind.Ox
            && guarded.animals[1] == PackAnimalKind.Horse && guarded.animals[2] == PackAnimalKind.Ox,
            "all invalid unload requests preserve the complete animal list");

        TradeCenter nullInventory = new TradeCenter { regionId = 1 };
        nullInventory.inventory = null;
        Assert(!guarded.TryUnloadAnimalToRegion(nullInventory, PackAnimalKind.Ox, 1),
            "a null regional inventory rejects unloading");
        TradeCenter nullLoadRegion = new TradeCenter { regionId = 2 };
        nullLoadRegion.inventory[21] = 2f;
        TransportUnit nullAnimals = new TransportUnit { animals = null };
        Assert(!nullAnimals.TryLoadAnimalFromRegion(nullLoadRegion, 21, 1),
            "a null unit animal list rejects loading before mutation");
        Near(2f, nullLoadRegion.inventory[21], "null-list loading preserves regional stock");
        Assert(!nullAnimals.TryUnloadAnimalToRegion(nullLoadRegion, PackAnimalKind.Ox, 1),
            "a null unit animal list also rejects unloading");
        Near(2f, nullLoadRegion.inventory[21], "null-list unloading preserves regional stock");

        TradeCenter full = new TradeCenter { regionId = 3, inventoryCapacity = 5f };
        full.inventory[30] = 5f;
        Assert(!guarded.TryUnloadAnimalToRegion(full, PackAnimalKind.Ox, 1),
            "a full legacy-capacity warehouse rejects the whole animal batch");
        Assert(!full.inventory.ContainsKey(21), "capacity failure leaves no partial or zero cattle entry");
        Near(5f, full.inventory[30], "capacity failure preserves unrelated stock");
        Assert(guarded.animals.Count == 3, "capacity failure removes no unit animals");

        TradeCenter invalidCapacity = new TradeCenter { regionId = 4, inventoryCapacity = float.NaN };
        Assert(!guarded.TryUnloadAnimalToRegion(invalidCapacity, PackAnimalKind.Ox, 1),
            "NaN capacity cannot accept animals");
        Assert(!invalidCapacity.inventory.ContainsKey(21), "NaN capacity leaves no new inventory key");
        invalidCapacity.inventoryCapacity = float.PositiveInfinity;
        Assert(!guarded.TryUnloadAnimalToRegion(invalidCapacity, PackAnimalKind.Ox, 1),
            "infinite capacity is rejected as corrupt state");
        Assert(!invalidCapacity.inventory.ContainsKey(21), "infinite capacity leaves no new inventory key");
        Assert(guarded.animals.Count == 3, "invalid capacities preserve unit animals");

        TradeCenter invalidStock = new TradeCenter { regionId = 5, inventoryCapacity = 100f };
        invalidStock.inventory[21] = float.NaN;
        Assert(!guarded.TryUnloadAnimalToRegion(invalidStock, PackAnimalKind.Ox, 1),
            "NaN target stock rejects unloading");
        Assert(float.IsNaN(invalidStock.inventory[21]), "NaN target stock remains untouched");
        invalidStock.inventory[21] = float.PositiveInfinity;
        Assert(!guarded.TryUnloadAnimalToRegion(invalidStock, PackAnimalKind.Ox, 1),
            "infinite target stock rejects unloading");
        Assert(float.IsPositiveInfinity(invalidStock.inventory[21]), "infinite target stock remains untouched");
        invalidStock.inventory[21] = -1f;
        Assert(!guarded.TryUnloadAnimalToRegion(invalidStock, PackAnimalKind.Ox, 1),
            "negative target stock rejects unloading");
        Near(-1f, invalidStock.inventory[21], "negative target stock remains untouched", 0f);
        Assert(guarded.animals.Count == 3, "invalid target stocks preserve unit animals");

        TradeCenter classified = new TradeCenter
        {
            regionId = 6, useFacilityStorage = true,
            goodsStorageCapacity = 5f, foodStorageCapacity = 0f
        };
        classified.inventory[30] = 4f;
        Assert(!guarded.TryUnloadAnimalToRegion(classified, PackAnimalKind.Ox, 2),
            "classified general-goods capacity rejects a partially fitting batch");
        Assert(!classified.inventory.ContainsKey(21), "classified capacity failure leaves no cattle key");
        Assert(guarded.animals.Count == 3, "classified capacity failure preserves all animals");
        Assert(guarded.TryUnloadAnimalToRegion(classified, PackAnimalKind.Ox, 1),
            "one ox fits the one remaining classified general-goods slot");
        Near(1f, classified.inventory[21], "classified unloading writes real regional cattle");
        Assert(guarded.animals.Count == 2 && guarded.animals[0] == PackAnimalKind.Horse
            && guarded.animals[1] == PackAnimalKind.Ox, "successful classified unloading preserves remaining order");
        Assert(!guarded.TryUnloadAnimalToRegion(classified, PackAnimalKind.Ox, 1),
            "the now-full classified warehouse rejects the final ox");
        Near(1f, classified.inventory[21], "the final rejected ox does not partially enter storage");
        Assert(guarded.animals.Count == 2, "the final rejected ox remains on the unit");
    }

    private static TileData[] LivestockTiles()
    {
        TileData[] tiles = new TileData[16];
        tiles[0] = new TileData
        {
            exists = true, isLand = true, passable = true, regionId = 0, ownerRealmId = 1,
            buildingLevels = new int[6], resources = new List<TileResource>(),
            populationBlocks = new List<PopulationBlock>(), stability = 50f, order = 50f
        };
        return tiles;
    }

    private static EconomyManager LivestockEconomy(TileData[] tiles, TradeCenter center,
        out BuildingSystem buildings, out InnovationTree innovations)
    {
        EconomyManager economy = new EconomyManager(tiles,
            new Dictionary<int, TradeCenter> { [0] = center }, LivestockGoods(),
            new CurrencySystem(), new TaxSystem());
        buildings = new BuildingSystem(tiles);
        innovations = new InnovationTree();
        innovations.GrantForCheck(2215, 1);
        innovations.GrantForCheck(971, 1);
        innovations.GrantForCheck(970, 1);
        economy.Buildings = buildings;
        economy.Innovations = innovations;
        buildings.Innovations = innovations;
        return economy;
    }

    private static Dictionary<int, GoodsDef> LivestockGoods() => new Dictionary<int, GoodsDef>
    {
        [0] = new GoodsDef
        {
            goodsId = 0, category = GameEnums.GoodsCategory.Crop,
            baseValue = 1f, edible = true, nutrition = 1f
        },
        [1] = new GoodsDef
        {
            goodsId = 1, category = GameEnums.GoodsCategory.Food,
            baseValue = 2f, edible = true, nutrition = 1f,
            hasShelfLife = true, shelfLifeDays = 14f
        },
        [21] = new GoodsDef
        {
            goodsId = 21, category = GameEnums.GoodsCategory.Livestock,
            isLiving = true, canBeSlaughtered = true, slaughterGoodsId = 1
        },
        [22] = new GoodsDef
        {
            goodsId = 22, category = GameEnums.GoodsCategory.Livestock,
            isLiving = true, canBeSlaughtered = true, slaughterGoodsId = 1
        }
    };

    private static JsonElement FindById(JsonElement array, string property, int id)
    {
        foreach (JsonElement item in array.EnumerateArray())
            if (item.GetProperty(property).GetInt32() == id) return item;
        throw new InvalidOperationException($"missing {property}={id}");
    }

    private static JsonElement FindByKey(JsonElement array, string property, string id)
    {
        foreach (JsonElement item in array.EnumerateArray())
            if (item.GetProperty(property).GetString() == id) return item;
        throw new InvalidOperationException($"missing {property}={id}");
    }

    private static bool HasIngredient(JsonElement recipe, int goodsId, float amount)
    {
        foreach (JsonElement input in recipe.GetProperty("inputs").EnumerateArray())
            if (input.GetProperty("goodsId").GetInt32() == goodsId
                && Math.Abs(input.GetProperty("amount").GetSingle() - amount) < 0.0001f) return true;
        return false;
    }

    private static Dictionary<int, GoodsDef> FoodGoods() => new Dictionary<int, GoodsDef>
    {
        [0] = new GoodsDef
        {
            goodsId = 0, goodsName = "粮食", category = GameEnums.GoodsCategory.Food,
            baseValue = 1f, weight = 0.1f, edible = true
        }
    };

    private static TileData YieldTile() => new TileData
    {
        exists = true, isLand = true, passable = true, regionId = 0, ownerRealmId = -1,
        fertility = 0.6f, npp = 0.6f, nppInitialized = true, development = 0.2f,
        buildingLevels = new int[6], resources = new List<TileResource>(),
        populationBlocks = new List<PopulationBlock>
        {
            new PopulationBlock { count = 100f, socialClass = GameEnums.SocialClass.Peasant }
        }
    };

    private static float Stock(TradeCenter center)
        => center.inventory.TryGetValue(AgricultureYield.FoodGoodsId, out float value) ? value : 0f;

    private static void NamingGrammarAndSemanticConceptChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");
        string baseDir = Path.Combine(streaming, "Base");

        // ── 1. 语义概念目录 ──
        SemanticConceptCatalog.Reset();
        SemanticConceptCatalog.Initialize(streaming);
        Assert(SemanticConceptCatalog.IsLoaded, "semantic concept catalog loads from StreamingAssets");
        Assert(SemanticConceptCatalog.Count == 293, "semantic inventory 148 → 167 (D207) → 293 (D208: 神格/神职 split + patronage refinement), got " + SemanticConceptCatalog.Count);

        var fields = new HashSet<string>(StringComparer.Ordinal);
        foreach (SemanticConceptDef def in SemanticConceptCatalog.All)
        {
            fields.Add(def.semanticField);
            Assert(!string.IsNullOrEmpty(def.semanticField), "semanticField present: " + def.conceptId);
            Assert(!string.IsNullOrEmpty(def.gloss), "gloss present: " + def.conceptId);
            Assert(string.IsNullOrEmpty(def.parentId) || SemanticConceptCatalog.Contains(def.parentId), "parent resolves: " + def.conceptId);
            string cursor = def.parentId;
            int hops = 0;
            while (!string.IsNullOrEmpty(cursor) && hops < 64)
            {
                SemanticConceptDef up;
                Assert(SemanticConceptCatalog.TryGet(cursor, out up), "ancestor resolves: " + def.conceptId);
                cursor = up.parentId;
                hops++;
            }
            Assert(string.IsNullOrEmpty(cursor), "semantic hierarchy is acyclic: " + def.conceptId);
            if (def.IsNameable)
            {
                Assert(def.HasAnchor, "nameable concept carries a simulation anchor: " + def.conceptId);
                Assert(def.nameWeight >= 1 && def.nameWeight <= 10, "nameWeight in 1..10: " + def.conceptId);
                foreach (string scope in def.nameScopes)
                {
                    Assert(NamingScopes.IsValid(scope), "nameScope on whitelist: " + scope + " @ " + def.conceptId);
                }
            }
            else
            {
                Assert(def.nameWeight == 0, "non-nameable concept keeps weight 0: " + def.conceptId);
            }
        }
        string[] topFields = { "nature", "kin", "society", "economy", "polity", "quality", "action" };
        foreach (string field in topFields)
        {
            Assert(fields.Contains(field), "top-level semantic field present: " + field);
        }
        Assert(SemanticConceptCatalog.GetChildren(string.Empty).Count == topFields.Length, "hierarchy roots are exactly the top-level fields");

        // ── 2. 锚点必须对得上真实游戏内容（Goods.json / PlaceNameGenerator 地貌键） ──
        var goodsIds = new HashSet<int>();
        using (JsonDocument goodsDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "Goods", "Goods.json"))))
        {
            foreach (JsonElement entry in goodsDoc.RootElement.GetProperty("goods").EnumerateArray())
            {
                goodsIds.Add(entry.GetProperty("goodsId").GetInt32());
            }
        }
        string placeGeneratorSource = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/PlaceNameGenerator.cs");
        var epithetIds = new HashSet<string>(StringComparer.Ordinal);
        using (JsonDocument epithetDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "Epithet", "Epithets.json"))))
        {
            foreach (JsonElement entry in epithetDoc.RootElement.GetProperty("epithets").EnumerateArray())
            {
                epithetIds.Add(entry.GetProperty("id").GetString());
            }
        }
        var titleIds = new HashSet<string>(StringComparer.Ordinal);
        using (JsonDocument titleDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "Title", "Titles.json"))))
        {
            foreach (JsonElement entry in titleDoc.RootElement.GetProperty("titles").EnumerateArray())
            {
                titleIds.Add(entry.GetProperty("titleId").GetString());
            }
        }
        var traitIds = new HashSet<string>(StringComparer.Ordinal);
        using (JsonDocument traitDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "Trait", "Traits.json"))))
        {
            foreach (JsonElement entry in traitDoc.RootElement.GetProperty("traits").EnumerateArray())
            {
                traitIds.Add(entry.GetProperty("traitId").GetString());
            }
        }
        var religionIds = new HashSet<string>(StringComparer.Ordinal);
        using (JsonDocument religionDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(baseDir, "Religion", "Religions.json"))))
        {
            foreach (JsonElement entry in religionDoc.RootElement.GetProperty("religions").EnumerateArray())
            {
                religionIds.Add(entry.GetProperty("religionId").GetInt32().ToString());
            }
        }
        int nameableCount = 0, goodsAnchors = 0, terrainAnchors = 0, epithetAnchors = 0, titleAnchors = 0, traitAnchors = 0, religionAnchors = 0;
        var scopeCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (SemanticConceptDef def in SemanticConceptCatalog.All)
        {
            if (!def.HasAnchor)
            {
                continue;
            }
            if (def.anchorKind == "goods")
            {
                int goodsId;
                Assert(int.TryParse(def.anchorId, out goodsId) && goodsIds.Contains(goodsId), "goods anchor resolves to Goods.json: " + def.conceptId);
                goodsAnchors++;
            }
            else if (def.anchorKind == "terrain")
            {
                Assert(placeGeneratorSource.Contains("\"" + def.anchorId + "\""), "terrain anchor is a real PlaceNameGenerator key: " + def.anchorId);
                terrainAnchors++;
            }
            else if (def.anchorKind == "epithet")
            {
                Assert(epithetIds.Contains(def.anchorId), "epithet anchor resolves to Epithets.json: " + def.conceptId);
                epithetAnchors++;
            }
            else if (def.anchorKind == "title")
            {
                Assert(false, "titles are not semantic anchors since D206: " + def.conceptId);
            }
            else if (def.anchorKind == "trait")
            {
                Assert(traitIds.Contains(def.anchorId), "trait anchor resolves to Traits.json: " + def.conceptId);
                traitAnchors++;
            }
            else if (def.anchorKind == "religion")
            {
                Assert(religionIds.Contains(def.anchorId), "religion anchor resolves to Religions.json: " + def.conceptId);
                religionAnchors++;
            }
            else
            {
                Assert(false, "unknown anchorKind: " + def.anchorKind + " @ " + def.conceptId);
            }
            if (!def.IsNameable)
            {
                continue;
            }
            nameableCount++;
            foreach (string scope in def.nameScopes)
            {
                int n;
                scopeCounts[scope] = scopeCounts.TryGetValue(scope, out n) ? n + 1 : 1;
            }
        }
        Assert(goodsAnchors == goodsIds.Count, "every goods entry has one anchored semantic concept: " + goodsAnchors + "/" + goodsIds.Count);
        Assert(terrainAnchors == 10, "all ten terrain suffix keys are anchored: " + terrainAnchors);
        Assert(epithetAnchors == 21, "epithet anchors (quality/action/animal name elements): " + epithetAnchors);
        Assert(titleAnchors == 0, "no title anchors in the semantic catalog (headings live in Titles.json + language titleForms): " + titleAnchors);
        Assert(traitAnchors == 1, "trait anchor (give): " + traitAnchors);
        Assert(religionAnchors == 1, "religion anchor (divine): " + religionAnchors);
        Assert(nameableCount == 86, "naming space stays curated at 86 concepts: " + nameableCount);
        Assert(nameableCount * 10 < SemanticConceptCatalog.Count * 6, "naming space stays a minority of the catalog");
        Assert(ScopeCount(scopeCounts, NamingScopes.Goods) == 53, "goods scope: " + ScopeCount(scopeCounts, NamingScopes.Goods));
        Assert(ScopeCount(scopeCounts, NamingScopes.Settlement) == 20, "settlement scope");
        Assert(ScopeCount(scopeCounts, NamingScopes.Person) == 34, "person scope: " + ScopeCount(scopeCounts, NamingScopes.Person));
        Assert(ScopeCount(scopeCounts, NamingScopes.Polity) == 8, "polity scope: " + ScopeCount(scopeCounts, NamingScopes.Polity));
        Assert(ScopeCount(scopeCounts, NamingScopes.Dynasty) == 13, "dynasty scope: " + ScopeCount(scopeCounts, NamingScopes.Dynasty));
        Assert(SemanticConceptCatalog.IsNameable("quality.justice") && !SemanticConceptCatalog.IsNameable("quality.fate"), "epithet-anchored quality is nameable while unanchored fate stays conceptual");
        Assert(!SemanticConceptCatalog.IsNameable("society.roles.king") && !SemanticConceptCatalog.Contains("society.roles.emperor") && !SemanticConceptCatalog.Contains("society.roles.khagan") && SemanticConceptCatalog.IsNameable("society.belief.divine"), "king is a pure concept again; emperor/khagan stay out of the semantic catalog; religion anchored name element is nameable");
        Assert(SemanticConceptCatalog.Contains("society.belief") && !SemanticConceptCatalog.IsNameable("society.belief"), "belief is a category node, not a name element");
        Assert(SemanticConceptCatalog.GetByScope(NamingScopes.Goods).Count == 53, "scope index matches goods scope");
        Assert(SemanticConceptCatalog.IsNameable("economy.metal.gold") && !SemanticConceptCatalog.IsNameable("economy.metal.gold_ore"), "refined metal may be named, ore may not");
        Assert(SemanticConceptCatalog.Contains("economy.labor.slave") && !SemanticConceptCatalog.IsNameable("economy.labor.slave"), "slaves stay out of the naming space");
        Assert(SemanticConceptCatalog.Contains("economy.material.fertilizer") && !SemanticConceptCatalog.IsNameable("economy.material.fertilizer"), "chemical fertilizer stays out of the naming space");
        SemanticConceptDef goldDef;
        Assert(SemanticConceptCatalog.TryGet("economy.metal.gold", out goldDef) && goldDef.anchorKind == "goods" && goldDef.anchorId == "60" && goldDef.nameWeight > 0, "gold concept is goods-anchored");
        SemanticConceptDef valleyDef;
        Assert(SemanticConceptCatalog.TryGet("nature.landform.valley", out valleyDef) && valleyDef.anchorKind == "terrain" && valleyDef.anchorId == "valley", "valley concept is terrain-anchored");

        // ── 3. Laethis：词库 → 姓名语法 ──
        LanguageDef lang = BuildLaethisLanguage(root);
        Assert(lang.lexicon.Count == 84, "Laethis Lexicon.csv rows: " + lang.lexicon.Count);
        var lexemeForms = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (LexemeDef lexeme in lang.lexicon)
        {
            Assert(SemanticConceptCatalog.Contains(lexeme.conceptId), "lexeme binds a semantic concept: " + lexeme.conceptId);
            Assert(!string.IsNullOrEmpty(lexeme.form), "lexeme has a form: " + lexeme.conceptId);
            Assert(!lexemeForms.ContainsKey(lexeme.conceptId), "one lexeme per concept: " + lexeme.conceptId);
            lexemeForms[lexeme.conceptId] = lexeme.form;
        }
        Assert(lexemeForms.ContainsKey("nature.landform.valley") && lexemeForms["nature.landform.valley"] == "Vael", "terrain lexeme valley=Vael");
        Assert(lexemeForms.ContainsKey("economy.metal.gold") && lexemeForms["economy.metal.gold"] == "Aur", "goods lexeme gold=Aur");
        Assert(lang.maleNames.Count == 20 && lang.femaleNames.Count == 20 && lang.familyNames.Count == 20 && lang.cityNames.Count == 15, "Laethis name pools load unchanged");

        Assert(lang.nameFormats.Count == 4, "Laethis ships two person + settlement + goods formats: " + lang.nameFormats.Count);
        NameFormatDef male = FindNameFormat(lang, "laethis.person.male");
        NameFormatDef female = FindNameFormat(lang, "laethis.person.female");
        foreach (NameFormatDef format in lang.nameFormats)
        {
            Assert(format.languageId == lang.languageId, "format language matches: " + format.formatId);
            if (format.scope == NamingScopes.Person)
            {
                Assert(format.primary, "primary person format: " + format.formatId);
            }
            List<string> formatErrors = NameGrammar.ValidateFormat(format, lang);
            Assert(formatErrors.Count == 0, "format validates: " + format.formatId + " :: " + string.Join("; ", formatErrors));
        }
        Assert(male.gender == "male" && female.gender == "female", "gender tags on Laethis formats");
        Assert(NameGrammar.StructureMatches(male, new List<string> { "given", "family" }), "male structure = given + family");
        Assert(!NameGrammar.StructureMatches(male, new List<string> { "family", "given" }), "slot order is part of the grammar");
        Assert(NameGrammar.Compose(male, new List<string> { "Vaelic", "Velsor" }) == "Vaelic Velsor", "compose joins with the slot separators");

        var maleCtx = new NameGrammarContext { isMale = true, language = lang, fatherGiven = "Kaelen", selfFamily = "Velsor" };
        Assert(NameGrammar.ValidatePersonName(male, new List<string> { "given", "family" }, new List<string> { "Vaelic", "Velsor" }, maleCtx).Count == 0, "legal Laethis male name accepted");
        Assert(NameGrammar.ValidatePersonName(male, new List<string> { "given", "family" }, new List<string> { "Vaelic", "NotAPoolFamily" }, maleCtx).Count == 1, "family name outside pool rejected");
        var femaleCtx = new NameGrammarContext { isMale = false, language = lang };
        Assert(NameGrammar.ValidatePersonName(female, new List<string> { "given", "family" }, new List<string> { "Adreia", "Velsor" }, femaleCtx).Count == 0, "legal Laethis female name accepted");
        Assert(NameGrammar.ValidatePersonName(female, new List<string> { "given", "family" }, new List<string> { "Vaelic", "Velsor" }, femaleCtx).Count == 1, "male given name rejected on female format");
        Assert(NameGrammar.ValidatePersonName(male, new List<string> { "given", "family" }, new List<string> { "Vaelic", "" }, maleCtx).Count == 1, "required slot cannot be empty");

        List<string> genErrors;
        Random rng = new Random(203);
        for (int i = 0; i < 25; i++)
        {
            string generated = NameGrammar.Generate(male, maleCtx, rng, out genErrors);
            Assert(genErrors.Count == 0, "Generate produces legal names: " + string.Join("; ", genErrors));
            string[] parts = generated.Split(' ');
            Assert(parts.Length == 2 && lang.maleNames.Contains(parts[0]) && parts[1] == "Velsor", "generated male name uses male pool and inherited family: " + generated);
        }
        string firstGen = NameGrammar.Generate(male, maleCtx, new Random(203), out genErrors);
        string secondGen = NameGrammar.Generate(male, maleCtx, new Random(203), out genErrors);
        Assert(firstGen == secondGen, "same seed yields the same generated name");

        // ── 4. 词库来源：只有进入命名空间的概念词形才能进名字 ──
        string sourceError;
        Assert(NameGrammar.ValidateSource("lexicon:economy.metal.gold", lang, out sourceError), "anchored nameable concept may feed a name slot: " + sourceError);
        Assert(NameGrammar.ValidateSource("lexicon:quality.glory", lang, out sourceError), "epithet-anchored quality lexeme may feed a name slot: " + sourceError);
        Assert(!NameGrammar.ValidateSource("lexicon:society.roles.king", lang, out sourceError), "role concept without anchor is rejected as a name source (D206: titles are not semantic anchors)");
        Assert(!NameGrammar.ValidateSource("lexicon:quality.fate", lang, out sourceError), "concept outside the naming space rejected as name source");
        Assert(!NameGrammar.ValidateSource("lexicon:economy.labor.slave", lang, out sourceError), "slave rejected as name source");
        Assert(!NameGrammar.ValidateSource("lexicon:no.such.concept", lang, out sourceError), "unknown concept rejected as name source");
        Assert(!NameGrammar.ValidateSource("myth:zeus", lang, out sourceError), "unknown source kind rejected");
        Assert(!NameGrammar.ValidateSource("kin:grandfather.given", lang, out sourceError), "unknown kin source rejected");

        // ── 5. 各文明姓名格式的合成验证（与真实内容同一套语法） ──
        // 罗马 tria nomina：praenomen + nomen + cognomen（可选），cognomen 取自锚定词库概念「金」=Aur
        NameFormatDef roman = new NameFormatDef
        {
            formatId = "test.person.roman",
            languageId = lang.languageId,
            scope = NamingScopes.Person,
            gender = "male",
            primary = true,
            slots = new List<NameSlotDef>
            {
                new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "", gender = "male" },
                new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
                new NameSlotDef { role = NameSlotRoles.Epithet, source = "lexicon:economy.metal.gold", separator = " ", required = false },
            },
        };
        Assert(NameGrammar.ValidateFormat(roman, lang).Count == 0, "Roman-style tria nomina format validates");
        Assert(NameGrammar.ValidatePersonName(roman, new List<string> { "given", "family", "epithet" }, new List<string> { "Vaelic", "Velsor", "Aur" }, maleCtx).Count == 0, "cognomen comes from the anchored gold lexeme");
        Assert(NameGrammar.ValidatePersonName(roman, new List<string> { "given", "family", "epithet" }, new List<string> { "Vaelic", "Velsor", "Auro" }, maleCtx).Count == 1, "cognomen must equal the lexeme form");
        Assert(NameGrammar.ValidatePersonName(roman, new List<string> { "given", "family" }, new List<string> { "Vaelic", "Velsor" }, maleCtx).Count == 0, "optional cognomen may be absent");
        Assert(NameGrammar.Compose(roman, new List<string> { "Vaelic", "Velsor", "Aur" }) == "Vaelic Velsor Aur", "tria nomina composed");

        // 阿拉伯 nasab 链（ism + 父名，最多两级）
        NameFormatDef arabic = new NameFormatDef
        {
            formatId = "test.person.arabic",
            languageId = lang.languageId,
            scope = NamingScopes.Person,
            gender = "any",
            slots = new List<NameSlotDef>
            {
                new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " ", maxCount = 2 },
            },
        };
        Assert(NameGrammar.ValidateFormat(arabic, lang).Count == 0, "Arabic-style nasab format validates");
        Assert(NameGrammar.StructureMatches(arabic, new List<string> { "given", "patronymic" }), "nasab chain of one");
        Assert(NameGrammar.StructureMatches(arabic, new List<string> { "given", "patronymic", "patronymic" }), "nasab chain of two");
        Assert(!NameGrammar.StructureMatches(arabic, new List<string> { "given", "patronymic", "patronymic", "patronymic" }), "nasab chain bounded by maxCount");
        var arabicCtx = new NameGrammarContext { isMale = true, language = lang, fatherGiven = "Kaelen" };
        Assert(NameGrammar.ValidatePersonName(arabic, new List<string> { "given", "patronymic" }, new List<string> { "Vaelic", "Kaelen" }, arabicCtx).Count == 0, "ism + nasab accepted");
        Assert(NameGrammar.ValidatePersonName(arabic, new List<string> { "given", "patronymic" }, new List<string> { "Vaelic", "Thorwin" }, arabicCtx).Count == 1, "nasab must repeat the real father's given name");

        // 俄语：名 + 父称（父名派生）+ 姓
        NameFormatDef russian = new NameFormatDef
        {
            formatId = "test.person.russian",
            languageId = lang.languageId,
            scope = NamingScopes.Person,
            gender = "any",
            slots = new List<NameSlotDef>
            {
                new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " " },
                new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
            },
        };
        Assert(NameGrammar.ValidateFormat(russian, lang).Count == 0, "Russian-style patronymic format validates");
        Assert(NameGrammar.ValidatePersonName(russian, new List<string> { "given", "patronymic", "family" }, new List<string> { "Vaelic", "Kaelen", "Velsor" }, maleCtx).Count == 0, "given + patronymic + family accepted");
        Assert(NameGrammar.ValidatePersonName(russian, new List<string> { "given", "patronymic", "family" }, new List<string> { "Vaelic", "Kaelen", "Velsor" }, new NameGrammarContext { isMale = true, language = lang, fatherGiven = "Thorwin" }).Count == 1, "patronymic must match the real father's given name");
        Assert(NameGrammar.ValidatePersonName(russian, new List<string> { "given", "patronymic", "family" }, new List<string> { "Vaelic", "Kaelen", "Velsor" }, new NameGrammarContext { isMale = true, language = lang }).Count == 1, "missing father context rejects a patronymic");

        // 西班牙双姓：名 + 父姓 + 母姓
        NameFormatDef spanish = new NameFormatDef
        {
            formatId = "test.person.spanish",
            languageId = lang.languageId,
            scope = NamingScopes.Person,
            gender = "any",
            slots = new List<NameSlotDef>
            {
                new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                new NameSlotDef { role = NameSlotRoles.Family, source = "kin:father.family", separator = " " },
                new NameSlotDef { role = NameSlotRoles.Family, source = "kin:mother.family", separator = " " },
            },
        };
        Assert(NameGrammar.ValidateFormat(spanish, lang).Count == 0, "Spanish two-family format validates");
        var spanishCtx = new NameGrammarContext { isMale = false, language = lang, fatherFamily = "Velsor", motherFamily = "Kaerth" };
        Assert(NameGrammar.ValidatePersonName(spanish, new List<string> { "given", "family", "family" }, new List<string> { "Adreia", "Velsor", "Kaerth" }, spanishCtx).Count == 0, "double surname accepted");
        Assert(NameGrammar.ValidatePersonName(spanish, new List<string> { "given", "family", "family" }, new List<string> { "Adreia", "Velsor", "Velsor" }, spanishCtx).Count == 1, "maternal surname must match the mother");

        // 汉语：姓在前 + 名；避讳字与同辈重名
        var zh = new LanguageDef
        {
            languageId = "test_zh",
            maleNames = new List<string> { "泽东", "建国" },
            femaleNames = new List<string> { "秀兰" },
            familyNames = new List<string> { "毛" },
        };
        NameFormatDef chinese = new NameFormatDef
        {
            formatId = "test.person.chinese",
            languageId = "test_zh",
            scope = NamingScopes.Person,
            gender = "any",
            separator = "",
            slots = new List<NameSlotDef>
            {
                new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = "" },
                new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
            },
        };
        Assert(NameGrammar.ValidateFormat(chinese, zh).Count == 0, "Chinese surname-first format validates");
        Assert(NameGrammar.Compose(chinese, new List<string> { "毛", "泽东" }) == "毛泽东", "Chinese name composed without separator");
        var zhCtx = new NameGrammarContext { isMale = true, language = zh, tabooCharacters = "泽" };
        Assert(NameGrammar.ValidatePersonName(chinese, new List<string> { "family", "given" }, new List<string> { "毛", "泽东" }, zhCtx).Count == 1, "taboo character rejected");
        zhCtx.tabooCharacters = string.Empty;
        zhCtx.siblingGivenNames.Add("建国");
        Assert(NameGrammar.ValidatePersonName(chinese, new List<string> { "family", "given" }, new List<string> { "毛", "泽东" }, zhCtx).Count == 0, "non-duplicate sibling name accepted");
        Assert(NameGrammar.ValidatePersonName(chinese, new List<string> { "family", "given" }, new List<string> { "毛", "建国" }, zhCtx).Count == 1, "duplicate sibling given name rejected");

        // 王朝/氏族：继承 clan 槽（kin:parent.clan）
        NameFormatDef dynasty = new NameFormatDef
        {
            formatId = "test.dynasty",
            languageId = lang.languageId,
            scope = NamingScopes.Dynasty,
            gender = "any",
            slots = new List<NameSlotDef>
            {
                new NameSlotDef { role = NameSlotRoles.Clan, source = "kin:parent.clan", separator = "" },
            },
        };
        Assert(NameGrammar.ValidateFormat(dynasty, lang).Count == 0, "dynasty clan format validates without a given slot");
        var dynastyCtx = new NameGrammarContext { language = lang, clanName = "Velsor" };
        Assert(NameGrammar.ValidatePersonName(dynasty, new List<string> { "clan" }, new List<string> { "Velsor" }, dynastyCtx).Count == 0, "dynasty inherits the parent clan name");
        Assert(NameGrammar.ValidatePersonName(dynasty, new List<string> { "clan" }, new List<string> { "Kaerth" }, dynastyCtx).Count == 1, "dynasty clan must match the parent clan");

        // 畸形格式定义必须被拒
        NameFormatDef noGiven = new NameFormatDef
        {
            formatId = "test.bad.nogiven",
            scope = NamingScopes.Person,
            slots = new List<NameSlotDef> { new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family" } },
        };
        Assert(NameGrammar.ValidateFormat(noGiven, lang).Count >= 1, "person format without a given slot rejected");
        NameFormatDef badScopeAndSource = new NameFormatDef
        {
            formatId = "test.bad.scope",
            scope = "constellation",
            slots = new List<NameSlotDef> { new NameSlotDef { role = NameSlotRoles.Given, source = "myth:zeus" } },
        };
        Assert(NameGrammar.ValidateFormat(badScopeAndSource, lang).Count >= 2, "unknown scope + unknown source reported");
        NameFormatDef unbounded = new NameFormatDef
        {
            formatId = "test.bad.maxcount",
            scope = NamingScopes.Person,
            slots = new List<NameSlotDef>
            {
                new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given" },
                new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", maxCount = 99 },
            },
        };
        Assert(NameGrammar.ValidateFormat(unbounded, lang).Count >= 1, "maxCount outside 1..8 rejected");

        // 重置后目录清空（ContentRegistry.Reset 的语义）
        SemanticConceptCatalog.Reset();
        Assert(!SemanticConceptCatalog.IsLoaded && SemanticConceptCatalog.Count == 0, "reset clears the semantic catalog");
    }

    private static string FindPlaceSuffix(LanguageDef language, string semantic)
    {
        for (int i = 0; i < language.placeSuffixes.Count; i++)
        {
            if (language.placeSuffixes[i].semantic == semantic)
            {
                return language.placeSuffixes[i].word;
            }
        }
        return "";
    }

    private static void NamingConsumersChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");

        SemanticConceptCatalog.Reset();
        SemanticConceptCatalog.Initialize(streaming);
        LanguageDef laethis = BuildLaethisLanguage(root);

        // ── 1. Laethis Language.json 的 placeSuffixes 进入语言定义 ──
        Assert(laethis.placeSuffixes.Count == 5, "Laethis placeSuffixes loads from Language.json, got " + laethis.placeSuffixes.Count);
        Assert(FindPlaceSuffix(laethis, "city") == "hold" && FindPlaceSuffix(laethis, "port") == "port"
            && FindPlaceSuffix(laethis, "fort") == "wick" && FindPlaceSuffix(laethis, "region") == "mark"
            && FindPlaceSuffix(laethis, "home") == "stead", "Laethis place suffix words");

        // ── 2. NameGrammar.GenerateParts：分槽结果与 Generate 一致 ──
        NameFormatDef male = PersonNaming.FindPrimaryFormat(laethis, true);
        NameFormatDef female = PersonNaming.FindPrimaryFormat(laethis, false);
        Assert(male != null && male.formatId == "laethis.person.male", "male primary format found");
        Assert(female != null && female.formatId == "laethis.person.female", "female primary format found");
        Assert(ReferenceEquals(male, PersonNaming.FindPrimaryFormat(laethis, true)), "primary format lookup is stable");
        var maleCtx = new NameGrammarContext { isMale = true, language = laethis };
        NameGrammarResult parts = NameGrammar.GenerateParts(male, maleCtx, new Random(12345));
        Assert(parts.errors.Count == 0, "GenerateParts: valid Laethis male name has no errors");
        Assert(parts.roles.Count == 2 && parts.roles[0] == NameSlotRoles.Given && parts.roles[1] == NameSlotRoles.Family, "GenerateParts reports slot roles in format order");
        Assert(laethis.maleNames.Contains(parts.GetValue(NameSlotRoles.Given)), "GenerateParts given comes from male pool");
        Assert(laethis.familyNames.Contains(parts.GetValue(NameSlotRoles.Family)), "GenerateParts family comes from family pool");
        string pipelineDisplay = NameGrammar.Generate(male, maleCtx, new Random(12345), out var pipelineErrors);
        Assert(pipelineErrors.Count == 0 && pipelineDisplay == parts.display, "Generate equals GenerateParts display for same rng");
        Assert(parts.display == parts.GetValue("given") + " " + parts.GetValue("family"), "display joins given and family with format separator");
        Assert(parts.GetValue(NameSlotRoles.Patronymic) == "", "absent role returns empty string");
        NameGrammarResult wrongGender = NameGrammar.GenerateParts(male, new NameGrammarContext { isMale = false, language = laethis }, new Random(1));
        Assert(wrongGender.errors.Count > 0, "GenerateParts still reports invalid combinations (female in male slot)");
        NameGrammarResult nullCtx = NameGrammar.GenerateParts(laethis.nameFormats[0], null, new Random(2));
        Assert(nullCtx.roles.Count == 2, "GenerateParts tolerates null context");
        Assert(NameGrammar.GenerateParts(null, maleCtx, new Random(1)).errors.Count == 1, "GenerateParts rejects null format with one error");

        // ── 3. PersonNaming：按性别/姓氏取词、确定性、不千人一面、缺父名不硬造、无格式交回旧词池 ──
        Assert(PersonNaming.HasPersonFormat(laethis), "Laethis has person formats");
        Assert(!PersonNaming.HasPersonFormat(null) && !PersonNaming.HasPersonFormat(new LanguageDef { languageId = "none" }), "missing language or formats report no person format");
        Assert(PersonNaming.FindPrimaryFormat(null, true) == null && PersonNaming.FindPrimaryFormat(new LanguageDef { languageId = "none" }, false) == null, "primary lookup tolerates missing data");
        Assert(PersonNaming.GenerateNamePart(new LanguageDef { languageId = "none" }, 0, 1, 1, 1) == "", "no formats → empty part so caller falls back");
        var distinctMale = new HashSet<string>(StringComparer.Ordinal);
        var distinctFamily = new HashSet<string>(StringComparer.Ordinal);
        for (int entityId = 1; entityId <= 40; entityId++)
        {
            string maleName = PersonNaming.GenerateNamePart(laethis, 0, 20261226, 7, entityId);
            string femaleName = PersonNaming.GenerateNamePart(laethis, 1, 20261226, 7, entityId);
            string familyName = PersonNaming.GenerateNamePart(laethis, 2, 20261226, 7, entityId);
            Assert(laethis.maleNames.Contains(maleName), "type 0 yields a male pool name: " + maleName);
            Assert(laethis.femaleNames.Contains(femaleName), "type 1 yields a female pool name: " + femaleName);
            Assert(laethis.familyNames.Contains(familyName), "type 2 yields a family pool name: " + familyName);
            Assert(maleName == PersonNaming.GenerateNamePart(laethis, 0, 20261226, 7, entityId), "same seed/day/entity/type yields the same name");
            distinctMale.Add(maleName);
            distinctFamily.Add(familyName);
        }
        Assert(distinctMale.Count >= 8, "40 characters yield at least 8 distinct male names, got " + distinctMale.Count);
        Assert(distinctFamily.Count >= 8, "40 characters yield at least 8 distinct family names, got " + distinctFamily.Count);
        Assert(PersonNaming.GenerateNamePart(laethis, 0, 99, 1, 5) != PersonNaming.GenerateNamePart(laethis, 0, 99, 2, 5)
            || PersonNaming.GenerateNamePart(laethis, 0, 99, 1, 6) != PersonNaming.GenerateNamePart(laethis, 0, 99, 1, 5),
            "day or entity id changes the derived name stream");

        var ru = new LanguageDef { languageId = "test_ru" };
        ru.maleNames.Add("Ivan");
        ru.familyNames.Add("Petrov");
        ru.nameFormats.Add(new NameFormatDef
        {
            formatId = "test.ru.male",
            languageId = "test_ru",
            scope = NamingScopes.Person,
            gender = "male",
            primary = true,
            separator = " ",
            slots = new List<NameSlotDef>
            {
                new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "", gender = "male" },
                new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " " },
                new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
            },
        });
        Assert(PersonNaming.HasPersonFormat(ru), "synthetic patronymic language has a person format");
        Assert(PersonNaming.GenerateNamePart(ru, 0, 1, 1, 1) == "", "required patronymic without father yields empty part (no invented patronymic)");
        Assert(!PersonNaming.TryGenerate(ru, true, new NameGrammarContext(), new Random(3), out var missingGiven, out var missingFamily, out var missingErrors)
            && missingErrors.Count > 0 && missingGiven == "" && missingFamily == "", "TryGenerate reports the missing father instead of a name");
        Assert(PersonNaming.TryGenerate(ru, true, new NameGrammarContext { fatherGiven = "Anton" }, new Random(3), out var ruGiven, out var ruFamily, out var ruErrors),
            "TryGenerate succeeds once the father name is supplied: " + string.Join(";", ruErrors));
        Assert(ruGiven == "Ivan" && ruFamily == "Petrov" && ruErrors.Count == 0, "patronymic format keeps given and family slots, got " + ruGiven + "/" + ruFamily);
        Assert(PersonNaming.TryGenerate(ru, false, new NameGrammarContext(), new Random(3), out _, out _, out var femaleErrors) == false && femaleErrors.Count > 0,
            "male-only language cannot generate a female person name (caller falls back)");

        // ── 4. PlaceNameGenerator：词库地貌词、加权抽词、聚落整名、规则与回退 ──
        Assert(PlaceNameGenerator.FindTerrainWord(laethis, "valley") == "Vael", "catalog loaded → terrain word comes from lexicon (valley→Vael)");
        Assert(PlaceNameGenerator.FindTerrainWord(laethis, "mountain") == "Karn" && PlaceNameGenerator.FindTerrainWord(laethis, "river") == "Laemor", "lexicon terrain words used");
        Assert(PlaceNameGenerator.FindTerrainWord(laethis, "tundra") == "", "unknown terrain semantic yields empty word");
        Assert(PlaceNameGenerator.Generate("river", "city", laethis) == "Laemorhold", "Generate uses lexicon terrain word + place suffix");
        Assert(PlaceNameGenerator.Generate("cliff", "port", laethis) == "", "combination rules still restrict cliff+port");
        Assert(PlaceNameGenerator.GenerateFromLanguage(null, "city", new Random(1)) == "", "null language yields no place name");
        Assert(PlaceNameGenerator.GenerateFromLanguage(laethis, "metropolis", new Random(1)) == "", "unknown suffix semantic yields no place name");

        string cityA = PlaceNameGenerator.GenerateFromLanguage(laethis, "city", new Random(7));
        string cityB = PlaceNameGenerator.GenerateFromLanguage(laethis, "city", new Random(7));
        Assert(cityA.Length > "hold".Length && cityA.EndsWith("hold", StringComparison.Ordinal), "composed city name ends with hold: " + cityA);
        Assert(cityA == cityB, "composed place names are deterministic for same seed");
        var lexiconTerrainForms = new HashSet<string>(StringComparer.Ordinal);
        var lexiconForms = new HashSet<string>(StringComparer.Ordinal);
        foreach (LexemeDef lexeme in laethis.lexicon)
        {
            lexiconForms.Add(lexeme.form);
            SemanticConceptDef concept;
            if (SemanticConceptCatalog.TryGet(lexeme.conceptId, out concept) && concept.anchorKind == "terrain")
            {
                lexiconTerrainForms.Add(lexeme.form);
            }
        }
        Assert(cityA.Substring(0, cityA.Length - "hold".Length) is string stemA && lexiconTerrainForms.Contains(stemA), "city stem is a lexicon terrain form: " + cityA);

        string homeName = PlaceNameGenerator.GenerateFromLanguage(laethis, "home", new Random(11));
        Assert(homeName.Length > "stead".Length && homeName.EndsWith("stead", StringComparison.Ordinal), "home suffix composes wilderness settlement names: " + homeName);

        var seenStems = new HashSet<string>(StringComparer.Ordinal);
        int plain = 0, desert = 0, total = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            string name = PlaceNameGenerator.GenerateFromLanguage(laethis, "city", new Random(seed));
            Assert(name.EndsWith("hold", StringComparison.Ordinal), "every city name uses hold suffix");
            string stem = name.Substring(0, name.Length - "hold".Length);
            Assert(lexiconTerrainForms.Contains(stem), "every city stem is a lexicon terrain form: " + name);
            Assert(stem != "Thal", "sea declares no settlement scope and must never stem a settlement name");
            seenStems.Add(stem);
            total++;
            if (stem == "Leth") plain++;
            if (stem == "Sahr") desert++;
        }
        Assert(total == 400 && seenStems.Count >= 6, "sampling covers multiple terrain stems, got " + seenStems.Count);
        Assert(plain > desert, "nameWeight is honoured: plain(6) drawn more often than desert(2), got plain=" + plain + " desert=" + desert);
        Assert(plain + desert >= 20, "weighted sampling produces enough plain/desert draws: " + (plain + desert));

        for (int seed = 0; seed < 60; seed++)
        {
            string port = PlaceNameGenerator.GenerateFromLanguage(laethis, "port", new Random(seed));
            Assert(port == "Mereport" || port == "Laemorport", "port only combines water-edge stems (coast/river): " + port);
        }
        Assert(PlaceNameGenerator.PickTerrainSemantic(laethis, "city", null).Length > 0, "PickTerrainSemantic tolerates null rng");

        // ── 5. 目录未载入 / 旧语言回退 ──
        SemanticConceptCatalog.Reset();
        var legacy = new LanguageDef { languageId = "test_legacy" };
        legacy.terrainWords.Add(new PlaceSuffixDef { semantic = "cliff", word = "崖" });
        legacy.terrainWords.Add(new PlaceSuffixDef { semantic = "plain", word = "原" });
        legacy.terrainWords.Add(new PlaceSuffixDef { semantic = "river", word = "川" });
        legacy.placeSuffixes.Add(new PlaceSuffixDef { semantic = "city", word = "城" });
        legacy.placeSuffixes.Add(new PlaceSuffixDef { semantic = "port", word = "港" });
        Assert(PlaceNameGenerator.FindTerrainWord(legacy, "cliff") == "崖", "without catalog, terrainWords fallback keeps working");
        Assert(PlaceNameGenerator.Generate("cliff", "city", legacy) == "崖城" && PlaceNameGenerator.Generate("cliff", "port", legacy) == "", "legacy tuple combine keeps its rules");
        string legacyGenerated = PlaceNameGenerator.GenerateFromLanguage(legacy, "city", new Random(3));
        Assert(legacyGenerated.Length == 2 && legacyGenerated.EndsWith("城", StringComparison.Ordinal), "legacy language composes via terrainWords fallback: " + legacyGenerated);
        Assert(legacyGenerated == PlaceNameGenerator.GenerateFromLanguage(legacy, "city", new Random(3)), "legacy fallback generation is deterministic");
        Assert(PlaceNameGenerator.GenerateFromLanguage(new LanguageDef { languageId = "empty" }, "city", new Random(1)) == "", "language without suffixes/terrain yields empty name");
        Assert(PlaceNameGenerator.FindLexiconForm(laethis, "nature.landform.valley") == "Vael" && PlaceNameGenerator.FindLexiconForm(laethis, "nope") == "", "lexicon form lookup by concept id");
        SemanticConceptCatalog.Reset();

        // ── 6. 真实消费者接线（文本断言） ──
        string characterManager = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CharacterManager.cs");
        Assert(!characterManager.Contains("static string GenerateName"), "GenerateName is an instance method bound to world naming state");
        string generateName = Between(characterManager, "private string GenerateName(int cultureId, int type, int faithId = -1)", "public void CreateInitialRulers");
        Assert(generateName.Contains("ContentResolvers.Languages.TryGet(value.data.languageId, out var language)")
            && generateName.Contains("PersonNaming.GenerateNamePart(language, type, NamingSeed, NamingDay, _nextCharacterId, ctx)")
            && generateName.Contains("if (text.Length > 0)")
            && generateName.Contains("return ContentQueries.GetRandomName(value, type);"),
            "character naming resolves culture→language→person names with legacy pool fallback"); _wiring++;
        Assert(characterManager.Contains("public int NamingSeed { get; set; }") && characterManager.Contains("public int NamingDay { get; set; }"),
            "CharacterManager exposes naming seed/day injected by the world"); _wiring++;
        Assert(!characterManager.Contains("new Random(0)"), "character naming no longer collapses every character onto a fixed-seed random"); _wiring++;

        string worldCore = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(worldCore.Contains("_characterManager.NamingSeed = randomSeed;") && worldCore.Contains("_characterManager.NamingDay = currentDay;"),
            "GameWorld injects the world seed and current day into CharacterManager"); _wiring++;

        string worldSim = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
        Assert(worldSim.Contains("PlaceNameGenerator.GenerateFromLanguage(value2, \"city\", MyriadCreation.Core.DeterministicRandom.Create(randomSeed, currentDay, num * 31 + 1))")
            && worldSim.Contains("PlaceNameGenerator.GenerateFromLanguage(value3, \"home\", MyriadCreation.Core.DeterministicRandom.Create(randomSeed, currentDay, num * 31 + 2))"),
            "settlements derive toponyms from world seed/day/anchor id"); _wiring++;
        string citySection = Between(worldSim, "string text = \"\";\n\t\tCharacterData characterData = _characterManager?.GetCharacter(founderCharId);", "text = \"新市镇\";");
        Assert(citySection.Contains("GenerateFromLanguage(value2, \"city\"") && citySection.Contains("FounderCity(characterData.firstName + characterData.lastName, value2)"),
            "city naming composes from language with founder memorial fallback"); _wiring++;
        string wildSection = Between(worldSim, "string text = \"新拓居地\";", "SettlementData settlementData = new SettlementData");
        Assert(wildSection.Contains("GenerateFromLanguage(value3, \"home\"") && wildSection.Contains("FounderCity(characterData.firstName + characterData.lastName, value3)")
            && wildSection.Contains("if (!string.IsNullOrEmpty(generated))"),
            "wilderness settlement naming composes from language with founder fallback and keeps the default on empty"); _wiring++;

        string langJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/Laethis/Language.json");
        Assert(langJson.Contains("\"placeSuffixes\"") && langJson.Contains("\"semantic\": \"city\"") && langJson.Contains("\"word\": \"hold\""),
            "Laethis Language.json carries place suffix words"); _wiring++;

        string placeGen = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/PlaceNameGenerator.cs");
        Assert(placeGen.Contains("public static string FindTerrainWord(LanguageDef lang, string semantic)")
            && placeGen.Contains("public static string FindLexiconForm(LanguageDef lang, string conceptId)")
            && placeGen.Contains("public static string PickTerrainSemantic(LanguageDef lang, string suffixSemantic, System.Random rng)")
            && placeGen.Contains("public static string GenerateFromLanguage(LanguageDef lang, string suffixSemantic, System.Random rng)")
            && placeGen.Contains("def.nameWeight") && placeGen.Contains("NamingScopes.Settlement"),
            "place naming consumes semantic weights, the settlement scope and lexicon terrain forms"); _wiring++;

        string personNaming = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/PersonNaming.cs");
        Assert(personNaming.Contains("public static NameFormatDef FindPrimaryFormat(LanguageDef language, bool isMale)")
            && personNaming.Contains("public static bool HasPersonFormat(LanguageDef language)")
            && personNaming.Contains("public static bool TryGenerate(LanguageDef language, bool isMale, NameGrammarContext ctx, Random rng, out string given, out string family, out List<string> errors)")
            && personNaming.Contains("public static string GenerateNamePart(LanguageDef language, int type, int seed, int day, int entityId)")
            && personNaming.Contains("DeterministicRandom.Create(seed, day, entityId * 131 + type * 17 + 7)"),
            "person naming facade is the single deterministic consumer entry"); _wiring++;

        string grammar = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammar.cs");
        Assert(grammar.Contains("public static NameGrammarResult GenerateParts(NameFormatDef format, NameGrammarContext ctx, Random rng)")
            && grammar.Contains("result.display = Compose(format, result.values);")
            && grammar.Contains("public string GetValue(string role)"),
            "NameGrammar exposes slot-level results for consumers and Generate delegates to it"); _wiring++;

        string namingTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
        Assert(namingTests.Contains("GenerateParts_ExposesSlotsConsistentWithGenerate")
            && namingTests.Contains("PersonNaming_GeneratesByGenderAndFamily_AndIsDeterministic")
            && namingTests.Contains("PersonNaming_RequiresFather_WhenPrimaryFormatHasPatronymic")
            && namingTests.Contains("PlaceNameGenerator_UsesLexiconTerrainWords_AndComposesSettlementNames"),
            "Unity EditMode tests cover the naming consumers"); _wiring++;
        string placeTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/PlaceNameGeneratorTests.cs");
        Assert(placeTests.Contains("Generate_ValidCombination") && placeTests.Contains("Generate_RuleRestriction") && placeTests.Contains("FounderCity_MemorialName"),
            "legacy place-name tests remain in place alongside the new consumers"); _wiring++;
        SemanticConceptCatalog.Reset();
    }


    // ─────────────────────────────────────────────────────────────
    // D205：复合语素来源（compound）与古今文明姓名类型学样本
    // ─────────────────────────────────────────────────────────────

    private static int _typologySamples;
    private static readonly HashSet<string> _archetypeSampleHits = new HashSet<string>(StringComparer.Ordinal);

    private static LexemeDef LexemeOf(string conceptId, string form)
    {
        return new LexemeDef(conceptId, form, "noun");
    }

    private static NameSlotDef TypologySlot(string role, string source, string separator, bool required = true, string gender = "any", int maxCount = 1, string suffix = "")
    {
        return new NameSlotDef { role = role, source = source, separator = separator, required = required, gender = gender, maxCount = maxCount, suffix = suffix };
    }

    private static NameFormatDef TypologyFormat(string formatId, string languageId, string gender, string separator, params NameSlotDef[] slots)
    {
        return new NameFormatDef
        {
            formatId = formatId,
            languageId = languageId,
            scope = NamingScopes.Person,
            gender = gender,
            primary = true,
            separator = separator,
            slots = new List<NameSlotDef>(slots),
        };
    }

    private static LanguageDef TypologyLanguage(string languageId, LexemeDef[] lexicon, NameFormatDef format, string[] maleNames = null, string[] familyNames = null, string[] cityNames = null, string[] femaleNames = null, TitleFormDef[] titleForms = null)
    {
        var language = new LanguageDef { languageId = languageId };
        if (titleForms != null)
        {
            language.titleForms.AddRange(titleForms);
        }
        if (lexicon != null)
        {
            language.lexicon.AddRange(lexicon);
        }
        if (maleNames != null)
        {
            language.maleNames.AddRange(maleNames);
        }
        if (femaleNames != null)
        {
            language.femaleNames.AddRange(femaleNames);
        }
        if (familyNames != null)
        {
            language.familyNames.AddRange(familyNames);
        }
        if (cityNames != null)
        {
            language.cityNames.AddRange(cityNames);
        }
        language.nameFormats.Add(format);
        return language;
    }

    /// <summary>跑一个类型学样本：格式合法 → 角色序列吻合 → 期望名通过校验 → 组合串等于期望 → 生成器复现同一结果 → 篡改末槽被拒。</summary>
    private static NameGrammarResult RunTypologySample(string id, NameFormatDef format, NameGrammarContext ctx, string expectedDisplay, string[] expectedRoles, string[] expectedValues)
    {
        _typologySamples++;
        if (ctx.language == null)
        {
            throw new InvalidOperationException("sample needs a language: " + id);
        }
        Assert(!string.IsNullOrEmpty(format.archetypeId), id + ": sample declares an abstract archetypeId (samples are instances, archetypes are the reusable format)");
        Assert(NameFormatArchetypeCatalog.IsLoaded && NameFormatArchetypeCatalog.Contains(format.archetypeId), id + ": sample archetype exists in catalog: " + format.archetypeId);
        Assert(NameFormatArchetypeCatalog.Matches(format.archetypeId, format), id + ": sample format conforms to archetype " + format.archetypeId);
        _archetypeSampleHits.Add(format.archetypeId);
        List<string> formatErrors = NameGrammar.ValidateFormat(format, ctx.language);
        Assert(formatErrors.Count == 0, id + ": format validates :: " + string.Join("; ", formatErrors));
        Assert(NameGrammar.StructureMatches(format, expectedRoles), id + ": expected role sequence matches template");
        Assert(expectedValues.Length == expectedRoles.Length, id + ": roles and values line up");
        Assert(NameGrammar.Compose(format, expectedValues) == expectedDisplay, id + ": composed display == " + expectedDisplay + ", got " + NameGrammar.Compose(format, expectedValues));
        List<string> errors = NameGrammar.ValidatePersonName(format, expectedRoles, expectedValues, ctx);
        Assert(errors.Count == 0, id + ": expected name passes ValidatePersonName :: " + string.Join("; ", errors));
        NameGrammarResult result = NameGrammar.GenerateParts(format, ctx, new Random(205));
        Assert(result.errors.Count == 0, id + ": GenerateParts has no errors :: " + string.Join("; ", result.errors));
        Assert(result.display == expectedDisplay, id + ": generated display == " + expectedDisplay + ", got " + result.display);
        for (int i = 0; i < expectedRoles.Length; i++)
        {
            Assert(i < result.values.Count && result.values[i] == expectedValues[i], id + ": generated slot " + expectedRoles[i] + " = " + expectedValues[i] + ", got " + (i < result.values.Count ? result.values[i] : ""));
        }
        string sameSeed = NameGrammar.Generate(format, ctx, new Random(205), out var repeatErrors);
        Assert(repeatErrors.Count == 0 && sameSeed == expectedDisplay, id + ": same seed reproduces the same name");
        var tampered = new List<string>(expectedValues);
        tampered[tampered.Count - 1] = tampered[tampered.Count - 1] + "X";
        Assert(NameGrammar.ValidatePersonName(format, expectedRoles, tampered, ctx).Count > 0, id + ": tampered last slot is rejected");
        return result;
    }

    private static void NamingTypologyChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");

        SemanticConceptCatalog.Reset();
        SemanticConceptCatalog.Initialize(streaming);
        NameFormatArchetypeCatalog.Reset();
        NameFormatArchetypeCatalog.Initialize(streaming);
        LanguageDef laethis = BuildLaethisLanguage(root);

        // ── 1. compound 来源语法（真实 Laethis 词库：glory=Glor / king=Rik / gold=Aur） ──
        string sourceError;
        Assert(NameGrammar.ValidateSource("compound:lexicon:quality.glory+title:title_king", laethis, out sourceError),
            "compound of a Laethis lexeme and the Laethis title word validates: " + sourceError);
        Assert(!NameGrammar.ValidateSource("title:title_missing_form", laethis, out sourceError), "language without a title form rejects that title source");
        Assert(NameGrammar.ValidateSource("title:title_king", laethis, out sourceError), "Laethis carries a title word (Rik) usable inside names: " + sourceError);
        Assert(NameGrammar.ValidateSource("compound:lexicon:quality.great+lexicon:quality.glory+lexicon:quality.freedom+lexicon:economy.metal.gold", laethis, out sourceError),
            "compound supports up to four segments: " + sourceError);
        Assert(!NameGrammar.ValidateSource("compound:lexicon:quality.glory", laethis, out sourceError), "single-segment compound rejected");
        Assert(!NameGrammar.ValidateSource("compound:lexicon:quality.glory+", laethis, out sourceError), "empty trailing segment rejected");
        Assert(!NameGrammar.ValidateSource("compound:lexicon:quality.glory+lexicon:quality.fate", laethis, out sourceError), "compound segment outside the naming space rejected");
        Assert(!NameGrammar.ValidateSource("compound:compound:lexicon:quality.glory+title:title_king", laethis, out sourceError), "nested compound rejected");
        Assert(!NameGrammar.ValidateSource("compound:lexicon:quality.great+lexicon:quality.glory+lexicon:quality.freedom+lexicon:society.roles.king+lexicon:economy.metal.gold", laethis, out sourceError),
            "compound with five segments rejected");
        Assert(!NameGrammar.ValidateSource("compound:lexicon:quality.glory+pool:nonesuch", laethis, out sourceError), "compound propagates invalid segment error");

        NameFormatDef laethisCompound = TypologyFormat("laethis.person.compound", laethis.languageId, "any", " ",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:quality.glory+title:title_king", ""),
            TypologySlot(NameSlotRoles.Family, "pool:family", " "));
        Assert(NameGrammar.ValidateFormat(laethisCompound, laethis).Count == 0, "compound Laethis-style format validates");
        var laethisCtx = new NameGrammarContext { isMale = true, language = laethis, selfFamily = "Velsor" };
        Assert(NameGrammar.GenerateParts(laethisCompound, laethisCtx, new Random(1)).display == "GlorRik Velsor", "compound given Glor+Rik composes GlorRik");
        NameGrammarResult laethisCompoundResult = NameGrammar.GenerateParts(laethisCompound, laethisCtx, new Random(9));
        Assert(laethisCompoundResult.errors.Count == 0 && laethisCompoundResult.GetValue("given") == "GlorRik", "compound given slot carries the joined form");
        Assert(NameGrammar.ValidatePersonName(laethisCompound, new List<string> { "given", "family" }, new List<string> { "GlorRik", "Velsor" }, laethisCtx).Count == 0, "GlorRik accepted as compound given");
        Assert(NameGrammar.ValidatePersonName(laethisCompound, new List<string> { "given", "family" }, new List<string> { "RikGlor", "Velsor" }, laethisCtx).Count > 0, "swapping the two morphemes is rejected");
        Assert(NameGrammar.ValidatePersonName(laethisCompound, new List<string> { "given", "family" }, new List<string> { "Glor", "Velsor" }, laethisCtx).Count > 0, "half a compound name is rejected");
        Assert(NameGrammar.ValidatePersonName(laethisCompound, new List<string> { "given", "family" }, new List<string> { "GlorRikX", "Velsor" }, laethisCtx).Count > 0, "trailing junk breaks compound validation");

        // ── 2. 各文明姓名类型学样本（合成语言，与真实内容共用同一套语义目录锚点） ──

        // 2.1 阿卡德/巴比伦：神名+祈使动词的句子式名（Nabû-iddin「那布赐予」）
        NameFormatDef akkadian = TypologyFormat("akkadian.sentence.male", "akkadian_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:society.belief.divine+lexicon:action.give", ""));
        akkadian.archetypeId = "person.theophoric";
        LanguageDef akkadianLang = TypologyLanguage("akkadian_lang",
            new[] { LexemeOf("society.belief.divine", "Nab"), LexemeOf("action.give", "iddin"), LexemeOf("quality.protection", "šumu") }, akkadian);
        RunTypologySample("akkadian_theophoric_sentence", akkadian,
            new NameGrammarContext { isMale = true, language = akkadianLang }, "Nabiddin", new[] { "given" }, new[] { "Nabiddin" });
        NameFormatDef akkadianLong = TypologyFormat("akkadian.sentence.long", "akkadian_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:society.belief.divine+lexicon:quality.protection+lexicon:action.give", ""));
        akkadianLong.archetypeId = "person.theophoric";
        akkadianLang.nameFormats.Add(akkadianLong);
        RunTypologySample("akkadian_three_part_sentence", akkadianLong,
            new NameGrammarContext { isMale = true, language = akkadianLang }, "Nabšumuiddin", new[] { "given" }, new[] { "Nabšumuiddin" });
        Assert(NameGrammar.ValidatePersonName(akkadian, new List<string> { "given" }, new List<string> { "Nabid" },
            new NameGrammarContext { isMale = true, language = akkadianLang }).Count > 0, "a half-spelled theophoric sentence name is rejected");

        // 2.2 古埃及：神名+祈愿语素（Amun + hotep＝「阿蒙满足」，对应 Amenhotep 等神名式王名）
        NameFormatDef egyptian = TypologyFormat("egyptian.throne.male", "egyptian_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:society.belief.divine+lexicon:quality.peace", ""));
        egyptian.archetypeId = "person.theophoric";
        LanguageDef egyptianLang = TypologyLanguage("egyptian_lang",
            new[] { LexemeOf("society.belief.divine", "Amen"), LexemeOf("quality.peace", "hotep") }, egyptian);
        RunTypologySample("egyptian_theophoric", egyptian,
            new NameGrammarContext { isMale = true, language = egyptianLang }, "Amenhotep", new[] { "given" }, new[] { "Amenhotep" });

        // 2.3 古希腊：双词干名（Theo + doros，男女两式）
        NameFormatDef greekMale = TypologyFormat("greek.dithematic.male", "greek_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:society.belief.divine+lexicon:action.give", "", true, "male"));
        greekMale.archetypeId = "person.theophoric";
        NameFormatDef greekFemale = TypologyFormat("greek.dithematic.female", "greek_lang", "female", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:society.belief.divine+lexicon:quality.love", "", true, "female"));
        greekFemale.archetypeId = "person.theophoric";
        LanguageDef greekLang = TypologyLanguage("greek_lang",
            new[] { LexemeOf("society.belief.divine", "Theo"), LexemeOf("action.give", "doros"), LexemeOf("quality.love", "philē") }, greekMale);
        greekLang.nameFormats.Add(greekFemale);
        greekLang.femaleNames.Add("Anna");
        RunTypologySample("greek_dithematic_male", greekMale,
            new NameGrammarContext { isMale = true, language = greekLang }, "Theodoros", new[] { "given" }, new[] { "Theodoros" });
        RunTypologySample("greek_dithematic_female", greekFemale,
            new NameGrammarContext { isMale = false, language = greekLang }, "Theophilē", new[] { "given" }, new[] { "Theophilē" });
        Assert(NameGrammar.ValidatePersonName(greekMale, new List<string> { "given" }, new List<string> { "Theophilē" },
            new NameGrammarContext { isMale = true, language = greekLang }).Count > 0, "female compound element does not fit the male format");

        // 2.4 希伯来：神名+动词（Yeho + natan）+ ben 父名
        NameFormatDef hebrew = TypologyFormat("hebrew.patronymic.male", "hebrew_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:society.belief.divine+lexicon:action.give", ""),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ben "));
        hebrew.archetypeId = "person.given_patronymic";
        LanguageDef hebrewLang = TypologyLanguage("hebrew_lang",
            new[] { LexemeOf("society.belief.divine", "Yeho"), LexemeOf("action.give", "natan") }, hebrew);
        RunTypologySample("hebrew_theophoric_patronymic", hebrew,
            new NameGrammarContext { isMale = true, language = hebrewLang, fatherGiven = "David" }, "Yehonatan ben David",
            new[] { "given", "patronymic" }, new[] { "Yehonatan", "David" });
        Assert(NameGrammar.ValidatePersonName(hebrew, new List<string> { "given", "patronymic" }, new List<string> { "Yehonatan", "Saul" },
            new NameGrammarContext { isMale = true, language = hebrewLang, fatherGiven = "David" }).Count > 0, "patronymic must equal the real father name");

        // 2.5 日耳曼：双词干名（Æþel + ræd）
        NameFormatDef germanic = TypologyFormat("germanic.dithematic.male", "germanic_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:quality.great+lexicon:quality.wisdom", ""));
        germanic.archetypeId = "person.compound_given";
        LanguageDef germanicLang = TypologyLanguage("germanic_lang",
            new[] { LexemeOf("quality.great", "Æþel"), LexemeOf("quality.wisdom", "ræd") }, germanic);
        RunTypologySample("germanic_dithematic", germanic,
            new NameGrammarContext { isMale = true, language = germanicLang }, "Æþelræd", new[] { "given" }, new[] { "Æþelræd" });

        // 2.6 凯尔特：双词干名（Cingeto + rix，对应 Vercingetorix 的「战+王」构式）——rix 由头衔词形供词（头衔变名字）
        NameFormatDef celtic = TypologyFormat("celtic.dithematic.male", "celtic_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:action.fight+title:title_king", ""));
        celtic.archetypeId = "person.compound_given";
        LanguageDef celticLang = TypologyLanguage("celtic_lang",
            new[] { LexemeOf("action.fight", "Cingeto") }, celtic,
            titleForms: new[] { new TitleFormDef { titleId = "title_king", word = "rix" } });
        RunTypologySample("celtic_dithematic", celtic,
            new NameGrammarContext { isMale = true, language = celticLang }, "Cingetorix", new[] { "given" }, new[] { "Cingetorix" });

        // 2.7 斯拉夫：神+赐祈愿式（Bog + dan）
        NameFormatDef slavic = TypologyFormat("slavic.theophoric.male", "slavic_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:society.belief.divine+lexicon:action.give", ""));
        slavic.archetypeId = "person.theophoric";
        LanguageDef slavicLang = TypologyLanguage("slavic_lang",
            new[] { LexemeOf("society.belief.divine", "Bog"), LexemeOf("action.give", "dan") }, slavic);
        RunTypologySample("slavic_theophoric", slavic,
            new NameGrammarContext { isMale = true, language = slavicLang }, "Bogdan", new[] { "given" }, new[] { "Bogdan" });

        // 2.8 伊朗：神+护佑（Baga + buxša）
        NameFormatDef iranian = TypologyFormat("iranian.theophoric.male", "iranian_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:society.belief.divine+lexicon:quality.protection", ""));
        iranian.archetypeId = "person.theophoric";
        LanguageDef iranianLang = TypologyLanguage("iranian_lang",
            new[] { LexemeOf("society.belief.divine", "Baga"), LexemeOf("quality.protection", "buxša") }, iranian);
        RunTypologySample("iranian_theophoric", iranian,
            new NameGrammarContext { isMale = true, language = iranianLang }, "Bagabuxša", new[] { "given" }, new[] { "Bagabuxša" });

        // 2.9 古罗马：tria nomina + 可选 cognomen（取自词缀锚定的品质概念 fortune→Felix）
        NameFormatDef roman = TypologyFormat("roman.tria_nomina", "roman_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Family, "pool:family", " "),
            TypologySlot(NameSlotRoles.Epithet, "lexicon:quality.fortune", " ", false));
        roman.archetypeId = "person.given_family_epithet";
        LanguageDef romanLang = TypologyLanguage("roman_lang",
            new[] { LexemeOf("quality.fortune", "Felix") }, roman,
            maleNames: new[] { "Marcus" }, familyNames: new[] { "Valerius" }, femaleNames: new[] { "Julia" });
        RunTypologySample("roman_tria_nomina", roman,
            new NameGrammarContext { isMale = true, language = romanLang }, "Marcus Valerius Felix",
            new[] { "given", "family", "epithet" }, new[] { "Marcus", "Valerius", "Felix" });
        Assert(NameGrammar.ValidatePersonName(roman, new List<string> { "given", "family" }, new List<string> { "Marcus", "Valerius" },
            new NameGrammarContext { isMale = true, language = romanLang }).Count == 0, "roman cognomen stays optional");
        Assert(NameGrammar.ValidatePersonName(roman, new List<string> { "given", "family", "epithet" }, new List<string> { "Marcus", "Valerius", "Maximus" },
            new NameGrammarContext { isMale = true, language = romanLang }).Count > 0, "cognomen outside the anchored lexeme is rejected");

        // 2.10 阿拉伯：ism + nasab（ibn 父名）+ nisba（籍贯/族属）
        NameFormatDef arabic = TypologyFormat("arabic.nasab", "arabic_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ibn "),
            TypologySlot(NameSlotRoles.Nisba, "pool:city", " al-"));
        arabic.archetypeId = "person.given_lineage_nisba";
        LanguageDef arabicLang = TypologyLanguage("arabic_lang", null, arabic,
            maleNames: new[] { "Muhammad" }, cityNames: new[] { "Hāšimī" }, femaleNames: new[] { "Aisha" });
        RunTypologySample("arabic_nasab_nisba", arabic,
            new NameGrammarContext { isMale = true, language = arabicLang, fatherGiven = "Abdullah" }, "Muhammad ibn Abdullah al-Hāšimī",
            new[] { "given", "patronymic", "nisba" }, new[] { "Muhammad", "Abdullah", "Hāšimī" });

        // 2.11 汉语：姓 + 行辈字（generation）+ 复合名（智+勇）
        NameFormatDef chinese = TypologyFormat("chinese.generation_compound", "chinese_lang", "any", "",
            TypologySlot(NameSlotRoles.Family, "pool:family", ""),
            TypologySlot(NameSlotRoles.Generation, "lexicon:quality.patience", ""),
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:quality.wisdom+lexicon:quality.courage", ""));
        chinese.archetypeId = "person.family_generation_given";
        LanguageDef chineseLang = TypologyLanguage("chinese_lang",
            new[] { LexemeOf("quality.patience", "仁"), LexemeOf("quality.wisdom", "智"), LexemeOf("quality.courage", "勇") }, chinese,
            familyNames: new[] { "王" });
        RunTypologySample("chinese_generation_compound", chinese,
            new NameGrammarContext { isMale = true, language = chineseLang }, "王仁智勇",
            new[] { "family", "generation", "given" }, new[] { "王", "仁", "智勇" });
        var tabooCtx = new NameGrammarContext { isMale = true, language = chineseLang, tabooCharacters = "仁" };
        Assert(NameGrammar.ValidatePersonName(chinese, new List<string> { "family", "generation", "given" }, new List<string> { "王", "仁", "智勇" }, tabooCtx).Count > 0,
            "generation character colliding with a taboo character is rejected");

        // 2.12 蒙古：父名属格后缀（-iin，D206 起由槽位 suffix 承载，不再借后一槽位的 separator）+ 本名
        NameFormatDef mongol = TypologyFormat("mongol.patronymic", "mongol_lang", "male", " ",
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", "", true, "any", 1, "iin"),
            TypologySlot(NameSlotRoles.Given, "pool:given", " ", true, "male"));
        mongol.archetypeId = "person.patronymic_given";
        LanguageDef mongolLang = TypologyLanguage("mongol_lang", null, mongol, maleNames: new[] { "Elbegdorj" }, femaleNames: new[] { "Altantsetseg" });
        RunTypologySample("mongol_genitive_patronymic", mongol,
            new NameGrammarContext { isMale = true, language = mongolLang, fatherGiven = "Tsakhiag" }, "Tsakhiagiin Elbegdorj",
            new[] { "patronymic", "given" }, new[] { "Tsakhiagiin", "Elbegdorj" });
        Assert(NameGrammar.ValidatePersonName(mongol, new List<string> { "patronymic", "given" }, new List<string> { "Tsakhiag", "Elbegdorj" },
            new NameGrammarContext { isMale = true, language = mongolLang, fatherGiven = "Tsakhiag" }).Count > 0, "patronymic without the -iin suffix is rejected");

        // 2.13 埃塞俄比亚：本名 + 父名（无姓）
        NameFormatDef ethiopian = TypologyFormat("ethiopian.patronymic", "ethiopian_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " "));
        ethiopian.archetypeId = "person.given_patronymic";
        LanguageDef ethiopianLang = TypologyLanguage("ethiopian_lang", null, ethiopian, maleNames: new[] { "Täsfaye" }, femaleNames: new[] { "Hirut" });
        RunTypologySample("ethiopian_patronymic", ethiopian,
            new NameGrammarContext { isMale = true, language = ethiopianLang, fatherGiven = "Mariam" }, "Täsfaye Mariam",
            new[] { "given", "patronymic" }, new[] { "Täsfaye", "Mariam" });

        // 2.14 泰米尔：父名首字母前置 + 本名（缩写点由槽位 suffix 承载）
        NameFormatDef tamil = TypologyFormat("tamil.initial", "tamil_lang", "male", "",
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", "", true, "any", 1, "."),
            TypologySlot(NameSlotRoles.Given, "pool:given", " ", true, "male"));
        tamil.archetypeId = "person.patronymic_given";
        LanguageDef tamilLang = TypologyLanguage("tamil_lang", null, tamil, maleNames: new[] { "Duraisamy" }, femaleNames: new[] { "Kavitha" });
        RunTypologySample("tamil_patronymic_initial", tamil,
            new NameGrammarContext { isMale = true, language = tamilLang, fatherGiven = "K" }, "K. Duraisamy",
            new[] { "patronymic", "given" }, new[] { "K.", "Duraisamy" });

        // 2.15 纳瓦特尔（阿兹特克）：历法日符单名（mononym，取狼之日 Cuetlachtli）
        NameFormatDef nahuatl = TypologyFormat("nahuatl.calendar.male", "nahuatl_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "lexicon:nature.animal.wolf", "", true, "male"));
        nahuatl.archetypeId = "person.mononym";
        LanguageDef nahuatlLang = TypologyLanguage("nahuatl_lang", new[] { LexemeOf("nature.animal.wolf", "Cuetlachtli") }, nahuatl);
        RunTypologySample("nahuatl_calendar_mononym", nahuatl,
            new NameGrammarContext { isMale = true, language = nahuatlLang }, "Cuetlachtli", new[] { "given" }, new[] { "Cuetlachtli" });

        // 2.16 阿坎：日名单名（Kwame，无姓）
        NameFormatDef akan = TypologyFormat("akan.dayname.male", "akan_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"));
        akan.archetypeId = "person.mononym";
        LanguageDef akanLang = TypologyLanguage("akan_lang", null, akan, maleNames: new[] { "Kwame" }, femaleNames: new[] { "Ama" });
        RunTypologySample("akan_dayname_mononym", akan,
            new NameGrammarContext { isMale = true, language = akanLang }, "Kwame", new[] { "given" }, new[] { "Kwame" });

        // 2.17 诺斯：本名 + 绰号（byname，后来梗化为姓）
        NameFormatDef norse = TypologyFormat("norse.byname", "norse_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Epithet, "lexicon:quality.courage", " ", false));
        norse.archetypeId = "person.given_nickname";
        LanguageDef norseLang = TypologyLanguage("norse_lang", new[] { LexemeOf("quality.courage", "rauði") }, norse, maleNames: new[] { "Thorstein" }, femaleNames: new[] { "Astrid" });
        RunTypologySample("norse_byname", norse,
            new NameGrammarContext { isMale = true, language = norseLang }, "Thorstein rauði",
            new[] { "given", "epithet" }, new[] { "Thorstein", "rauði" });

        // 2.18 古诺斯（母名式）：本名 + 母名 + -jarson 后缀（如 Loki Laufeyjarson：Laufey + jarson）
        NameFormatDef norseMatronymic = TypologyFormat("norse.matronymic", "norse_mat_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Matronymic, "kin:mother.given", " ", true, "any", 1, "jarson"));
        norseMatronymic.archetypeId = "person.given_matronymic";
        LanguageDef norseMatLang = TypologyLanguage("norse_mat_lang", null, norseMatronymic, maleNames: new[] { "Loki" }, femaleNames: new[] { "Laufey" });
        RunTypologySample("norse_matronymic", norseMatronymic,
            new NameGrammarContext { isMale = true, language = norseMatLang, motherGiven = "Laufey" }, "Loki Laufeyjarson",
            new[] { "given", "matronymic" }, new[] { "Loki", "Laufeyjarson" });

        Assert(_typologySamples >= 18, "typology library covers at least 18 ancient/modern name-structure samples, got " + _typologySamples);

        // ── 3. 接线：语法实现、锚点文档与 EditMode 测试都在位 ──
        string grammar = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammar.cs");
        Assert(grammar.Contains("MaxCompoundParts") && grammar.Contains("SplitCompound") && grammar.Contains("CompoundMatches")
            && grammar.Contains("kind == \"compound\"") && grammar.Contains("compound 不允许嵌套 compound"),
            "NameGrammar implements compound sources (split/generate/validate)"); _wiring++;
        string slotDef = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/NameSlotDef.cs");
        Assert(slotDef.Contains("compound:&lt;src1&gt;+&lt;src2&gt;"), "NameSlotDef documents the compound source syntax"); _wiring++;
        string conceptDef = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/SemanticConceptDef.cs");
        Assert(conceptDef.Contains("\"epithet\"") && conceptDef.Contains("\"trait\"") && conceptDef.Contains("\"religion\"") && conceptDef.Contains("D206"),
            "SemanticConceptDef documents the anchor kinds and that titles are not semantic anchors"); _wiring++;
        string conceptsJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/SemanticConcepts.json");
        Assert(conceptsJson.Contains("\"anchorKind\": \"epithet\"") && conceptsJson.Contains("\"anchorKind\": \"religion\"")
            && conceptsJson.Contains("\"anchorKind\": \"trait\"") && !conceptsJson.Contains("\"anchorKind\": \"title\""),
            "SemanticConcepts.json carries epithet/trait/religion anchored elements and no title anchors"); _wiring++;
        string namingTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
        Assert(namingTests.Contains("CompoundSource_JoinsSegmentsAndValidatesDecomposition")
            && namingTests.Contains("TypologySamples_CoverAncientAndModernNameStructures"),
            "Unity EditMode tests cover compound sources and the typology samples"); _wiring++;
        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
    }

    private static void TitleAffixDeityChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");
        SemanticConceptCatalog.Reset();
        SemanticConceptCatalog.Initialize(streaming);
        NameFormatArchetypeCatalog.Reset();
        NameFormatArchetypeCatalog.Initialize(streaming);
        LanguageDef laethis = BuildLaethisLanguage(root);

        // ── 1. 头衔不是语义概念：king 回归纯概念，emperor/khagan 退出语义目录 ──
        Assert(!SemanticConceptCatalog.Contains("society.roles.emperor") && !SemanticConceptCatalog.Contains("society.roles.khagan"),
            "D206: emperor/khagan are not semantic concepts");
        Assert(SemanticConceptCatalog.Contains("society.roles.king") && !SemanticConceptCatalog.IsNameable("society.roles.king"),
            "king stays a pure concept; title semantics live in Titles.json");

        var titleNames = new Dictionary<string, string>(StringComparer.Ordinal);
        using (JsonDocument titleDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(streaming, "Base", "Title", "Titles.json"))))
        {
            foreach (JsonElement entry in titleDoc.RootElement.GetProperty("titles").EnumerateArray())
            {
                string id = entry.GetProperty("titleId").GetString();
                string titleName = entry.TryGetProperty("titleName", out JsonElement nameEl) ? nameEl.GetString() : "";
                Assert(!string.IsNullOrEmpty(titleName), "D206: every title carries a canonical titleName: " + id);
                titleNames[id] = titleName;
            }
        }
        Assert(titleNames.Count == 15, "title library stays at 15 entries: " + titleNames.Count);
        Assert(titleNames["title_king"] == "王" && titleNames["title_emperor"] == "皇帝" && titleNames["title_khagan"] == "大汗" && titleNames["title_duke"] == "公爵",
            "titleName carries the canonical words (王/皇帝/大汗/公爵) that used to be hardcoded in RealmTitleEvolution");

        // ── 2. 语言词形 + 模式 → 统治者称谓（RealmTitleEvolution 消费 TitleNaming） ──
        Assert(TitleNaming.FindTitleWord(laethis, "title_king") == "Rik", "Laethis title_king word read from Language.json titleForms");
        Assert(TitleNaming.FindTitleWord(laethis, "title_missing_form") == "", "missing title form yields empty string");
        Assert(laethis.titlePattern == "{title} {base}", "Laethis declares its ruler title pattern");
        Assert(TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", laethis) == "Rik 拉希斯人", "language form + pattern compose the ruler title");
        Assert(TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", null) == "拉希斯人之王", "no language falls back to canonical word + 之 pattern");
        Assert(TitleNaming.ComposeRulerTitle("拉希斯", "title_missing_form", "公爵", laethis) == "公爵 拉希斯", "missing form falls back to canonical word, pattern still from language");
        var rexLang = new LanguageDef { languageId = "rex_lang" };
        rexLang.titleForms.Add(new TitleFormDef { titleId = "title_king", word = "Rex" });
        Assert(TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", rexLang) == "拉希斯人 Rex", "form without pattern falls back to '{base} {title}'");
        rexLang.titlePattern = "{title} of {base}";
        Assert(TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", rexLang) == "Rex of 拉希斯人", "explicit titlePattern wins");

        string realmTitle = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/RealmTitleEvolution.cs");
        Assert(realmTitle.Contains("TitleNaming.ComposeRulerTitle") && realmTitle.Contains("ResolveLanguage(primaryCultureId)")
            && realmTitle.Contains("titleDef.titleName") && !realmTitle.Contains("title_emperor") && !realmTitle.Contains("title_khagan") && !realmTitle.Contains("TitleWord("),
            "RealmTitleEvolution composes ruler titles through TitleNaming and no longer hardcodes title words"); _wiring++;
        string titleDefSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/TitleDef.cs");
        Assert(titleDefSrc.Contains("public string titleName"), "TitleDef carries titleName"); _wiring++;
        string titleDefinitionSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Definitions/TitleDefinition.cs");
        Assert(titleDefinitionSrc.Contains("public string titleName"), "TitleDefinition carries titleName"); _wiring++;
        string titleManagerSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/TitleManager.cs");
        Assert(titleManagerSrc.Contains("titleName = def.titleName"), "TitleManager copies titleName from content to runtime"); _wiring++;
        string titleNamingSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/TitleNaming.cs");
        Assert(titleNamingSrc.Contains("FindTitleWord") && titleNamingSrc.Contains("{base}之{title}") && titleNamingSrc.Contains("{title}"),
            "TitleNaming owns the canonical/localized patterns"); _wiring++;
        string languageDefSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/LanguageDef.cs");
        Assert(languageDefSrc.Contains("List<TitleFormDef> titleForms") && languageDefSrc.Contains("string titlePattern"),
            "LanguageDef declares titleForms and titlePattern"); _wiring++;
        string titleFormSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/TitleFormDef.cs");
        Assert(titleFormSrc.Contains("public string titleId") && titleFormSrc.Contains("public string word"), "TitleFormDef carries titleId + word"); _wiring++;
        string laethisLanguageJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/Laethis/Language.json");
        Assert(laethisLanguageJson.Contains("\"titleForms\"") && laethisLanguageJson.Contains("\"title_king\"") && laethisLanguageJson.Contains("\"Rik\""),
            "Laethis Language.json supplies the title_king word"); _wiring++;

        // ── 3. 头衔变名字：title:<titleId> 源 ──
        string sourceError;
        Assert(NameGrammar.ValidateSource("title:title_king", laethis, out sourceError), "title source resolves against language titleForms: " + sourceError);
        Assert(!NameGrammar.ValidateSource("title:title_missing_form", laethis, out sourceError), "title without a language form is rejected");
        NameFormatDef laethisTitleName = TypologyFormat("laethis.person.title_given", laethis.languageId, "male", " ",
            TypologySlot(NameSlotRoles.Given, "title:title_king", "", true, "male"),
            TypologySlot(NameSlotRoles.Family, "pool:family", " "));
        laethisTitleName.archetypeId = "person.given_family";
        var laethisNameCtx = new NameGrammarContext { isMale = true, language = laethis, selfFamily = "Velsor" };
        RunTypologySample("laethis_title_as_given_name", laethisTitleName, laethisNameCtx, "Rik Velsor",
            new[] { "given", "family" }, new[] { "Rik", "Velsor" });
        Assert(NameGrammar.ValidatePersonName(laethisTitleName, new List<string> { "given", "family" }, new List<string> { "Rex", "Velsor" }, laethisNameCtx).Count > 0,
            "title source rejects a word that is not the language's title form");

        // ── 4. 派生后缀语法：各文明后缀样本 + 边界 ──
        // 4.1 俄语：名 + 父称（-ovich / -ovna）+ 姓
        NameFormatDef russianMale = TypologyFormat("russian.patronymic.male", "russian_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ", true, "any", 1, "ovich"),
            TypologySlot(NameSlotRoles.Family, "pool:family", " "));
        russianMale.archetypeId = "person.given_patronymic_family";
        LanguageDef russianLang = TypologyLanguage("russian_lang", null, russianMale,
            maleNames: new[] { "Ivan" }, familyNames: new[] { "Petrov" }, femaleNames: new[] { "Olga" });
        RunTypologySample("russian_patronymic_male", russianMale,
            new NameGrammarContext { isMale = true, language = russianLang, fatherGiven = "Anton" }, "Ivan Antonovich Petrov",
            new[] { "given", "patronymic", "family" }, new[] { "Ivan", "Antonovich", "Petrov" });
        NameFormatDef russianFemale = TypologyFormat("russian.patronymic.female", "russian_lang", "female", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "female"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ", true, "any", 1, "ovna"),
            TypologySlot(NameSlotRoles.Family, "pool:family", " "));
        russianFemale.archetypeId = "person.given_patronymic_family";
        LanguageDef russianFemaleLang = TypologyLanguage("russian_female_lang", null, russianFemale,
            maleNames: new[] { "Ivan" }, familyNames: new[] { "Petrova" }, femaleNames: new[] { "Olga" });
        RunTypologySample("russian_patronymic_female", russianFemale,
            new NameGrammarContext { isMale = false, language = russianFemaleLang, fatherGiven = "Anton" }, "Olga Antonovna Petrova",
            new[] { "given", "patronymic", "family" }, new[] { "Olga", "Antonovna", "Petrova" });
        Assert(NameGrammar.ValidatePersonName(russianMale, new List<string> { "given", "patronymic", "family" },
            new List<string> { "Ivan", "Anton", "Petrov" }, new NameGrammarContext { isMale = true, language = russianLang, fatherGiven = "Anton" }).Count > 0,
            "patronymic without its -ovich suffix is rejected");
        Assert(NameGrammar.ValidatePersonName(russianMale, new List<string> { "given", "patronymic", "family" },
            new List<string> { "Ivan", "Borisovich", "Petrov" }, new NameGrammarContext { isMale = true, language = russianLang, fatherGiven = "Anton" }).Count > 0,
            "patronymic with a foreign base name is rejected even with the right suffix");

        // 4.2 冰岛：名 + 父名（-sson / -sdóttir）
        NameFormatDef icelandicMale = TypologyFormat("icelandic.patronymic.male", "icelandic_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ", true, "any", 1, "sson"));
        icelandicMale.archetypeId = "person.given_patronymic";
        LanguageDef icelandicLang = TypologyLanguage("icelandic_lang", null, icelandicMale,
            maleNames: new[] { "Bjorn" }, femaleNames: new[] { "Astrid" });
        RunTypologySample("icelandic_patronymic_male", icelandicMale,
            new NameGrammarContext { isMale = true, language = icelandicLang, fatherGiven = "Erik" }, "Bjorn Eriksson",
            new[] { "given", "patronymic" }, new[] { "Bjorn", "Eriksson" });
        NameFormatDef icelandicFemale = TypologyFormat("icelandic.patronymic.female", "icelandic_lang", "female", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "female"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ", true, "any", 1, "sdóttir"));
        icelandicFemale.archetypeId = "person.given_patronymic";
        LanguageDef icelandicFemaleLang = TypologyLanguage("icelandic_female_lang", null, icelandicFemale,
            maleNames: new[] { "Bjorn" }, femaleNames: new[] { "Astrid" });
        RunTypologySample("icelandic_patronymic_female", icelandicFemale,
            new NameGrammarContext { isMale = false, language = icelandicFemaleLang, fatherGiven = "Erik" }, "Astrid Eriksdóttir",
            new[] { "given", "patronymic" }, new[] { "Astrid", "Eriksdóttir" });

        // 4.3 赫梯：地名 + 籍属后缀 -ili（Hattusa → Hattusili，哈图西里式的籍属名）
        NameFormatDef hittite = TypologyFormat("hittite.ethnicon.male", "hittite_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "pool:city", "", true, "male", 1, "ili"));
        hittite.archetypeId = "person.mononym";
        LanguageDef hittiteLang = TypologyLanguage("hittite_lang", null, hittite, cityNames: new[] { "Hattus" });
        RunTypologySample("hittite_ethnicon_given", hittite,
            new NameGrammarContext { isMale = true, language = hittiteLang }, "Hattusili", new[] { "given" }, new[] { "Hattusili" });
        Assert(NameGrammar.ValidatePersonName(hittite, new List<string> { "given" }, new List<string> { "Hattus" },
            new NameGrammarContext { isMale = true, language = hittiteLang }).Count > 0, "city stem without -ili is rejected");

        // 4.4 古希腊：本名 + 父称形容词 -ides（Perikles + Xanthipp + ides）
        NameFormatDef greek = TypologyFormat("greek.patronymic.male", "greek_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ", true, "any", 1, "ides"));
        greek.archetypeId = "person.given_patronymic";
        LanguageDef greekLang = TypologyLanguage("greek_lang", null, greek, maleNames: new[] { "Perikles" }, femaleNames: new[] { "Aspasia" });
        RunTypologySample("greek_patronymic_ides", greek,
            new NameGrammarContext { isMale = true, language = greekLang, fatherGiven = "Xanthipp" }, "Perikles Xanthippides",
            new[] { "given", "patronymic" }, new[] { "Perikles", "Xanthippides" });

        // 4.5 日本：姓 + 名（源頼朝，无分隔）
        NameFormatDef japanese = TypologyFormat("japanese.family_given.male", "japanese_lang", "male", "",
            TypologySlot(NameSlotRoles.Family, "pool:family", ""),
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"));
        japanese.archetypeId = "person.family_given";
        LanguageDef japaneseLang = TypologyLanguage("japanese_lang", null, japanese,
            maleNames: new[] { "頼朝" }, familyNames: new[] { "源" }, femaleNames: new[] { "政子" });
        RunTypologySample("japanese_family_given", japanese,
            new NameGrammarContext { isMale = true, language = japaneseLang }, "源頼朝",
            new[] { "family", "given" }, new[] { "源", "頼朝" });

        // 4.6 朝鲜：姓 + 两字名（智+勇→敏俊，以语义语素合成）
        NameFormatDef korean = TypologyFormat("korean.family_compound.male", "korean_lang", "male", "",
            TypologySlot(NameSlotRoles.Family, "pool:family", ""),
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:quality.wisdom+lexicon:quality.courage", ""));
        korean.archetypeId = "person.family_given";
        LanguageDef koreanLang = TypologyLanguage("korean_lang",
            new[] { LexemeOf("quality.wisdom", "敏"), LexemeOf("quality.courage", "俊") }, korean,
            maleNames: new[] { "敏俊" }, familyNames: new[] { "金" });
        RunTypologySample("korean_family_compound", korean,
            new NameGrammarContext { isMale = true, language = koreanLang }, "金敏俊",
            new[] { "family", "given" }, new[] { "金", "敏俊" });

        // 4.7 后缀边界：格式校验期拒绝过长/含空白的后缀；同一格式缺后缀被拒
        var longSuffixFormat = TypologyFormat("suffix.too_long", "suffix_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male", 1, "abcdefghijklm"));
        LanguageDef suffixLang = TypologyLanguage("suffix_lang", null, longSuffixFormat, maleNames: new[] { "X" }, femaleNames: new[] { "Y" });
        Assert(NameGrammar.ValidateFormat(longSuffixFormat, suffixLang).Count > 0, "suffix longer than 12 chars is rejected at format validation");
        var blankSuffixFormat = TypologyFormat("suffix.blank", "suffix_lang", "male", "",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male", 1, " ric"));
        Assert(NameGrammar.ValidateFormat(blankSuffixFormat, suffixLang).Count > 0, "suffix containing whitespace is rejected at format validation");
        Assert(_typologySamples >= 28, "v36 typology library covers at least 28 samples including suffix-derived and East Asian formats, got " + _typologySamples);

        // 4.8 西班牙：本名 + 父姓 + 母姓（双家姓，两个亲属继承来源）
        NameFormatDef spanish = TypologyFormat("spanish.double_family", "spanish_lang", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Family, "kin:father.family", " "),
            TypologySlot(NameSlotRoles.Family, "kin:mother.family", " "));
        spanish.archetypeId = "person.given_double_family";
        LanguageDef spanishLang = TypologyLanguage("spanish_lang", null, spanish, maleNames: new[] { "Juan" }, femaleNames: new[] { "María" });
        RunTypologySample("spanish_double_family", spanish,
            new NameGrammarContext { isMale = true, language = spanishLang, fatherFamily = "García", motherFamily = "López" }, "Juan García López",
            new[] { "given", "family", "family" }, new[] { "Juan", "García", "López" });

        // ── 5. 宗教神祇：D208 起区分神职（office）/神格（nature）/主保对象（patronage），不再存专名；ReligionDef → FaithSystem 接线 ──
        string religionDefSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/Faith/ReligionDef.cs");
        Assert(religionDefSrc.Contains("public string chiefDeityOffice") && religionDefSrc.Contains("public List<Deity> deities") && religionDefSrc.Contains("public FaithType faithType"),
            "ReligionDef declares chiefDeityOffice, deities and faithType"); _wiring++;
        string deitySrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/Faith/Deity.cs");
        Assert(deitySrc.Contains("public string officeConceptId") && deitySrc.Contains("public string natureConceptId")
            && deitySrc.Contains("public string patronageConceptId") && deitySrc.Contains("public float importance") && !deitySrc.Contains("public string name"),
            "Deity separates office (神职), nature (神格) and patronage (主保对象), and carries no proper name"); _wiring++;
        string faithTypeSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/Faith/FaithType.cs");
        Assert(faithTypeSrc.Contains("Dualistic"), "FaithType carries Dualistic for dualist religions"); _wiring++;
        string gameWorldCore = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(gameWorldCore.Contains("faithSystem.type = value.faithType") && gameWorldCore.Contains("faithSystem.chiefDeityOffice = value.chiefDeityOffice")
            && gameWorldCore.Contains("faithSystem.deities.AddRange(value.deities)"),
            "GameWorld.Core copies faithType and deity entries (office/nature/patronage) into the runtime FaithSystem"); _wiring++;
        string faithSystemSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Faith/Runtime/FaithSystem.cs");
        Assert(faithSystemSrc.Contains("public List<Deity> deities") && faithSystemSrc.Contains("public string chiefDeityOffice") && !faithSystemSrc.Contains("public string chiefDeity;"),
            "FaithSystem keeps the office-based deity fields"); _wiring++;

        string religionsJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Religion/Religions.json");
        Assert(!religionsJson.Contains("\"chiefDeity\"") && !religionsJson.Contains("\"domain\"") && !religionsJson.Contains("\"symbol\""),
            "D206/D207: Religions.json no longer stores proper deity names/domains/symbols");
        Assert(!religionsJson.Contains("仙教") && religionsJson.Contains("\"religionName\": \"道教\""),
            "D208: the Daoist faith is named 道教 (the invented label 仙教 is removed)");
        Assert(!religionsJson.Contains("雅威") && !religionsJson.Contains("安拉") && !religionsJson.Contains("太上老君")
            && !religionsJson.Contains("阿胡拉·马兹达") && !religionsJson.Contains("明尊"),
            "D207: canonical deity names (YHWH/Allah/Lord Lao/Ahura Mazda/Father of Greatness) are out of the religion content (sect names such as 祖尔万派 and founder notes stay historical text)");
        var chiefOfficeByFaith = new Dictionary<int, string>();
        var faithTypeByFaith = new Dictionary<int, int>();
        var firstNatureByFaith = new Dictionary<int, string>();
        var firstPatronageByFaith = new Dictionary<int, string>();
        int withChiefOffice = 0, totalReligionEntries = 0, faithLayerEntries = 0, entriesWithDeities = 0, entriesWithPatronage = 0;
        using (JsonDocument religionDoc = JsonDocument.Parse(religionsJson))
        {
            foreach (JsonElement entry in religionDoc.RootElement.GetProperty("religions").EnumerateArray())
            {
                int id = entry.GetProperty("religionId").GetInt32();
                int nodeType = entry.GetProperty("nodeType").GetInt32();
                totalReligionEntries++;
                if (nodeType != 0 && nodeType != 1)
                {
                    continue;
                }
                Assert(entry.TryGetProperty("chiefDeityOffice", out _) && entry.TryGetProperty("deities", out _) && entry.TryGetProperty("faithType", out _),
                    "D207/D208: religion/faith entry declares chiefDeityOffice/deities/faithType: " + id);
                JsonElement ftEl = entry.GetProperty("faithType");
                string chief = entry.GetProperty("chiefDeityOffice").GetString() ?? "";
                JsonElement deities = entry.GetProperty("deities");
                bool hasDeities = deities.GetArrayLength() > 0;
                if (hasDeities)
                {
                    entriesWithDeities++;
                }
                if (chief.Length > 0)
                {
                    withChiefOffice++;
                    Assert(hasDeities, "a faith with a chief office carries a deity roster: " + id);
                    string topOffice = deities[0].GetProperty("officeConceptId").GetString() ?? "";
                    Assert(topOffice == chief, "deity roster leads with the chief office: " + id);
                    Assert(Math.Abs(deities[0].GetProperty("importance").GetSingle() - 1f) < 0.001f, "chief office weighs 1.0: " + id);
                }
                else if (id == 601)
                {
                    Assert(hasDeities, "polytheistic folk religion carries a patron-bearing roster without a single chief: " + id);
                }
                else
                {
                    Assert(!hasDeities, "non-theistic / mana faiths keep an empty deity roster: " + id);
                }
                float previous = 2f;
                for (int i = 0; i < deities.GetArrayLength(); i++)
                {
                    JsonElement deity = deities[i];
                    int propertyCount = 0;
                    foreach (JsonProperty property in deity.EnumerateObject())
                    {
                        propertyCount++;
                        Assert(property.Name == "officeConceptId" || property.Name == "natureConceptId"
                            || property.Name == "patronageConceptId" || property.Name == "importance",
                            "deity entry carries only office/nature/patronage concept ids + importance (no name/domain/symbol/festivals): " + id + "." + property.Name);
                    }
                    Assert(deity.TryGetProperty("officeConceptId", out _) && deity.TryGetProperty("importance", out _),
                        "deity entry declares officeConceptId + importance: " + id);
                    string office = deity.GetProperty("officeConceptId").GetString() ?? "";
                    Assert(office.StartsWith("society.belief.office.", StringComparison.Ordinal) && SemanticConceptCatalog.Contains(office),
                        "deity office (神职) resolves into the semantic catalog: " + id + " → " + office);
                    Assert(!SemanticConceptCatalog.IsNameable(office), "divine-office concepts stay out of the naming space: " + office);
                    Assert(SemanticConceptCatalog.GetChildren(office).Count == 0, "deity office is a leaf concept: " + office);
                    string nature = deity.TryGetProperty("natureConceptId", out JsonElement natureEl) ? (natureEl.GetString() ?? "") : "";
                    if (nature.Length > 0)
                    {
                        Assert(nature.StartsWith("society.belief.nature.", StringComparison.Ordinal) && SemanticConceptCatalog.Contains(nature),
                            "deity nature (神格) resolves into the semantic catalog: " + id + " → " + nature);
                        Assert(!SemanticConceptCatalog.IsNameable(nature), "divine-nature concepts stay out of the naming space: " + nature);
                        Assert(SemanticConceptCatalog.GetChildren(nature).Count == 0, "deity nature is a leaf concept: " + nature);
                    }
                    string patronage = deity.TryGetProperty("patronageConceptId", out JsonElement patronageEl) ? (patronageEl.GetString() ?? "") : "";
                    if (patronage.Length > 0)
                    {
                        entriesWithPatronage++;
                        Assert(patronage.StartsWith("society.belief.patronage.", StringComparison.Ordinal) && SemanticConceptCatalog.Contains(patronage),
                            "deity patronage (主保对象) resolves into the semantic catalog: " + id + " → " + patronage);
                        Assert(!SemanticConceptCatalog.IsNameable(patronage), "patronage concepts stay out of the naming space: " + patronage);
                        Assert(SemanticConceptCatalog.GetChildren(patronage).Count == 0, "patronage concept is a leaf: " + patronage);
                    }
                    if (i == 0)
                    {
                        firstNatureByFaith[id] = nature;
                        firstPatronageByFaith[id] = patronage;
                    }
                    float importance = deity.GetProperty("importance").GetSingle();
                    Assert(importance > 0f && importance <= 1f + 0.0001f, "importance within (0,1]: " + id);
                    Assert(importance <= previous + 0.0001f, "deity entries stay ordered by importance: " + id);
                    previous = importance;
                }
                chiefOfficeByFaith[id] = chief;
                faithTypeByFaith[id] = ftEl.GetInt32();
                if (nodeType == 1)
                {
                    faithLayerEntries++;
                }
            }
        }
        Assert(totalReligionEntries == 45, "religion library stays at 45 entries: " + totalReligionEntries);
        Assert(faithLayerEntries == 23 && chiefOfficeByFaith.Count == 30, "faith-level entries: " + faithLayerEntries + ", root+faith entries: " + chiefOfficeByFaith.Count);
        Assert(withChiefOffice == 24, "religion entries carrying a chief office (7 roots + 17 theistic faiths): " + withChiefOffice);
        Assert(entriesWithDeities == 25 && entriesWithPatronage == 6, "D208: 24 chief-bearing entries + folk roster carry deity entries; the folk religion carries 6 patron-bearing entries");
        Assert(chiefOfficeByFaith[104] == "society.belief.office.cosmic.creator" && chiefOfficeByFaith[105] == "society.belief.office.cosmic.creator"
            && chiefOfficeByFaith[102] == "society.belief.office.cosmic.creator" && chiefOfficeByFaith[103] == "society.belief.office.cosmic.creator"
            && chiefOfficeByFaith[120] == "society.belief.office.cosmic.creator", "Christian faiths share the creator office");
        Assert(chiefOfficeByFaith[201] == "society.belief.office.cosmic.creator" && chiefOfficeByFaith[202] == "society.belief.office.cosmic.creator"
            && chiefOfficeByFaith[203] == "society.belief.office.cosmic.creator", "Islamic faiths share the creator office");
        Assert(chiefOfficeByFaith[301] == "" && chiefOfficeByFaith[302] == "" && chiefOfficeByFaith[303] == "",
            "Buddhist schools stay non-theistic (empty deity roster by design)");
        Assert(chiefOfficeByFaith[401] == "society.belief.office.cosmic.sovereign" && chiefOfficeByFaith[403] == "society.belief.office.cosmic.creator",
            "Chinese faiths: sovereign office for Ruism, creator office for Daoism (道教)");
        Assert(chiefOfficeByFaith[501] == "society.belief.office.cosmic.creator" && chiefOfficeByFaith[503] == "society.belief.office.celestial.time"
            && chiefOfficeByFaith[504] == "society.belief.office.cosmic.creator" && chiefOfficeByFaith[505] == "society.belief.office.cosmic.sovereign",
            "Iranian faiths: creator (Ahura Mazda / Mazdakism), time (Zurvan), sovereign (Manichaean Father of Greatness)");
        Assert(chiefOfficeByFaith[601] == "", "generic folk religion holds no single canonical office");
        Assert(firstNatureByFaith[104] == "society.belief.nature.cosmic.light" && firstNatureByFaith[401] == "society.belief.nature.astral.sky"
            && firstNatureByFaith[403] == "society.belief.nature.cosmic.primordial" && firstNatureByFaith[501] == "society.belief.nature.life.wisdom"
            && firstNatureByFaith[503] == "society.belief.nature.cosmic.time" && firstNatureByFaith[505] == "society.belief.nature.cosmic.light",
            "D208: each faith's primary office is paired with a distinct nature (神格), not conflated with it");
        Assert(firstPatronageByFaith[601] == "society.belief.patronage.city" && firstNatureByFaith[601] != "",
            "D208: folk religion's city guardian carries a patronage target (主保对象)");
        Assert(faithTypeByFaith[104] == (int)FaithType.Monotheistic && faithTypeByFaith[201] == (int)FaithType.Monotheistic
            && faithTypeByFaith[301] == (int)FaithType.Atheistic && faithTypeByFaith[401] == (int)FaithType.Henotheistic
            && faithTypeByFaith[403] == (int)FaithType.Polytheistic && faithTypeByFaith[501] == (int)FaithType.Dualistic
            && faithTypeByFaith[503] == (int)FaithType.Dualistic && faithTypeByFaith[505] == (int)FaithType.Dualistic
            && faithTypeByFaith[600] == (int)FaithType.Animistic && faithTypeByFaith[601] == (int)FaithType.Polytheistic,
            "faithType in content matches each religion's worldview (monotheistic/atheistic/henotheistic/polytheistic/dualistic/animistic)");

        // ── 6. 文档与 Unity 测试接线 ──
        string namingTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
        Assert(namingTests.Contains("SuffixSource_AppendsDerivationAndValidatesBase")
            && namingTests.Contains("TitleSource_UsesLanguageTitleFormsAsNameElement")
            && namingTests.Contains("TitleNaming_ComposesRulerTitleFromLanguageForms"),
            "Unity EditMode tests cover suffix derivations and the title-to-name bridge"); _wiring++;
        Assert(namingTests.Contains("lexicon:society.roles.king\", lang, out error), \"D206")
            || namingTests.Contains("D206：头衔归 Titles.json"),
            "Unity EditMode tests pin the D206 decision that king is not a naming-space concept"); _wiring++;
        Assert(laethis.titleForms != null && laethis.titleForms.Count == 15, "D212: Laethis carries all 15 title forms: " + (laethis.titleForms == null ? 0 : laethis.titleForms.Count));
        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
    }

    // ─────────────────────────────────────────────────────────────
    // D207：姓名格式原型库（样本 → 抽象格式）+ 神职/神格语义
    // ─────────────────────────────────────────────────────────────

    private static void ArchetypeAndOfficeChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");
        SemanticConceptCatalog.Reset();
        SemanticConceptCatalog.Initialize(streaming);
        NameFormatArchetypeCatalog.Reset();
        NameFormatArchetypeCatalog.Initialize(streaming);

        // ── 1. 格式原型库：抽象格式而非文明名单；每条原型都有真实样本落到它上面 ──
        Assert(NameFormatArchetypeCatalog.Count == 16, "D211: archetype library ships 14 person + settlement + goods abstract formats, got " + NameFormatArchetypeCatalog.Count);
        foreach (string id in new[] { "person.mononym", "person.compound_given", "person.theophoric", "person.given_patronymic", "person.patronymic_given",
            "person.given_patronymic_family", "person.given_lineage_nisba", "person.given_family", "person.family_given", "person.family_generation_given",
            "person.given_family_epithet", "person.given_nickname", "person.given_double_family", "person.given_matronymic" })
        {
            Assert(NameFormatArchetypeCatalog.Contains(id), "abstract format exists: " + id);
        }
        Assert(!NameFormatArchetypeCatalog.Contains("person.dithematic") && !NameFormatArchetypeCatalog.Contains("person.nasab_nisba")
            && !NameFormatArchetypeCatalog.Contains("person.family_compound_given") && !NameFormatArchetypeCatalog.Contains("person.given_family_two"),
            "culture-bound archetype ids are gone (formats are now named by structure, not by one civilization)");
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (NameFormatArchetypeDef archetype in NameFormatArchetypeCatalog.All)
        {
            Assert(seenIds.Add(archetype.archetypeId), "archetype ids are unique: " + archetype.archetypeId);
            if (archetype.scope != NamingScopes.Person)
            {
                continue;
            }
            Assert(archetype.scope == NamingScopes.Person, "archetype scope is person: " + archetype.archetypeId);
            Assert(!string.IsNullOrEmpty(archetype.label) && !string.IsNullOrEmpty(archetype.description), "archetype carries label + description: " + archetype.archetypeId);
            Assert(archetype.slots != null && archetype.slots.Count >= 1, "archetype has slots: " + archetype.archetypeId);
            foreach (NameFormatArchetypeSlotDef slot in archetype.slots)
            {
                Assert(NameSlotRoles.IsValid(slot.role), "archetype slot role is valid: " + archetype.archetypeId + "/" + slot.role);
                Assert(slot.maxCount >= 1, "archetype slot maxCount >= 1: " + archetype.archetypeId);
                Assert(slot.sourceKinds != null && slot.sourceKinds.Count >= 1, "archetype slot declares source kinds: " + archetype.archetypeId + "/" + slot.role);
                Assert(slot.sourceKinds.Contains("compound") == (slot.compoundSegmentKinds != null && slot.compoundSegmentKinds.Count > 0),
                    "compound declaration is consistent: " + archetype.archetypeId + "/" + slot.role);
                foreach (string kind in slot.sourceKinds)
                {
                    Assert(kind == "pool" || kind == "lexicon" || kind == "title" || kind == "kin" || kind == "compound",
                        "archetype source kind is known: " + archetype.archetypeId + "/" + kind);
                }
                foreach (string concept in slot.requiredConcepts)
                {
                    Assert(SemanticConceptCatalog.Contains(concept), "archetype required concept resolves in the semantic catalog: " + archetype.archetypeId + "/" + concept);
                }
                foreach (string concept in slot.forbiddenConcepts)
                {
                    Assert(SemanticConceptCatalog.Contains(concept), "archetype forbidden concept resolves in the semantic catalog: " + archetype.archetypeId + "/" + concept);
                }
            }
            Assert(_archetypeSampleHits.Contains(archetype.archetypeId), "every abstract format is instantiated by at least one sample: " + archetype.archetypeId);
        }
        Assert(_archetypeSampleHits.Count == 14, "all 14 person archetypes are hit by the typology samples: " + _archetypeSampleHits.Count);

        // ── 2. 真实消费者：Laethis 格式标注原型并通过校验；错配/未知/越权后缀被拒 ──
        LanguageDef laethis = BuildLaethisLanguage(root);
        foreach (NameFormatDef format in laethis.nameFormats)
        {
            if (format.scope != NamingScopes.Person)
            {
                continue;
            }
            Assert(format.archetypeId == "person.given_family", "Laethis format declares its archetype: " + format.formatId);
            Assert(NameFormatArchetypeCatalog.Matches(format.archetypeId, format), "Laethis format conforms to its archetype: " + format.formatId);
            Assert(NameGrammar.ValidateFormat(format, laethis).Count == 0, "Laethis format validates with the archetype catalog loaded: " + format.formatId);
        }
        Assert(NameFormatArchetypeCatalog.FindMatching(laethis.nameFormats[0]).Contains("person.given_family"), "FindMatching reports the archetype of the shipped Laethis format");

        NameFormatDef swapped = TypologyFormat("neg.swapped", laethis.languageId, "male", " ",
            TypologySlot(NameSlotRoles.Family, "pool:family", ""), TypologySlot(NameSlotRoles.Given, "pool:given", " "));
        Assert(!NameFormatArchetypeCatalog.Matches("person.given_family", swapped), "swapped slot order does not conform to given_family");
        Assert(NameFormatArchetypeCatalog.Matches("person.family_given", swapped), "swapped slot order conforms to family_given instead");
        swapped.archetypeId = "person.given_family";
        Assert(NameGrammar.ValidateFormat(swapped, laethis).Count > 0, "ValidateFormat rejects a format that mislabels its archetype");
        swapped.archetypeId = "person.nonesuch";
        Assert(NameGrammar.ValidateFormat(swapped, laethis).Count > 0, "ValidateFormat rejects an unknown archetype id");

        NameFormatDef compoundNoDivine = TypologyFormat("neg.dithematic", laethis.languageId, "male", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:quality.great+lexicon:quality.glory", ""));
        compoundNoDivine.archetypeId = "person.theophoric";
        Assert(NameGrammar.ValidateFormat(compoundNoDivine, laethis).Count > 0, "a compound without the divine morpheme is rejected as theophoric");
        compoundNoDivine.archetypeId = "person.compound_given";
        Assert(NameGrammar.ValidateFormat(compoundNoDivine, laethis).Count == 0, "the same compound conforms to compound_given");
        compoundNoDivine.slots[0].suffix = "ric";
        Assert(NameGrammar.ValidateFormat(compoundNoDivine, laethis).Count > 0, "compound_given archetype does not allow a derivational suffix");

        NameFormatDef hybrid = TypologyFormat("neg.hybrid", laethis.languageId, "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", ""),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " "),
            TypologySlot(NameSlotRoles.Family, "pool:family", " "),
            TypologySlot(NameSlotRoles.Epithet, "lexicon:quality.glory", " ", false));
        Assert(NameFormatArchetypeCatalog.FindMatching(hybrid).Count == 0, "a four-slot hybrid format conforms to no archetype");
        Assert(NameFormatArchetypeCatalog.Matches((NameFormatArchetypeDef)null, laethis.nameFormats[0]) == false, "null archetype never matches");

        // ── 3. 神职/神格语义：office 概念入语义目录（非具名、不进命名空间） ──
        Assert(SemanticConceptCatalog.Contains("society.belief.office") && !SemanticConceptCatalog.IsNameable("society.belief.office"),
            "society.belief.office is a pure category node");
        List<SemanticConceptDef> officeCategories = SemanticConceptCatalog.GetChildren("society.belief.office");
        Assert(officeCategories.Count == 5, "D208: society.belief.office has five branch categories (cosmic/warfare/celestial/life/society), got " + officeCategories.Count);
        int officeNodeCount = 0;
        foreach (SemanticConceptDef def in SemanticConceptCatalog.All)
        {
            if (!def.conceptId.StartsWith("society.belief.office.", StringComparison.Ordinal))
            {
                continue;
            }
            officeNodeCount++;
            Assert(def.semanticField == "society" && !string.IsNullOrEmpty(def.gloss), "office node carries gloss + field: " + def.conceptId);
            Assert(def.nameScopes != null && def.nameScopes.Count == 0 && def.nameWeight == 0 && !def.HasAnchor,
                "office is a semantic concept, not a name element: " + def.conceptId);
        }
        Assert(officeNodeCount == 65, "D208: office branch holds 65 nodes below the category (5 categories + 60 leaves), got " + officeNodeCount);
        Assert(SemanticConceptCatalog.Contains("society.belief.office.cosmic.creator") && SemanticConceptCatalog.Contains("society.belief.office.cosmic.sovereign")
            && SemanticConceptCatalog.Contains("society.belief.office.warfare.war_itself") && SemanticConceptCatalog.Contains("society.belief.office.warfare.war_god")
            && SemanticConceptCatalog.Contains("society.belief.office.warfare.army_god") && SemanticConceptCatalog.Contains("society.belief.office.celestial.time")
            && SemanticConceptCatalog.Contains("society.belief.office.life.psychopomp") && SemanticConceptCatalog.Contains("society.belief.office.society.city_guardian"),
            "the fine-grained office vocabulary used by the religion content exists");
        Assert(SemanticConceptCatalog.Contains("society.belief.nature.cosmic.light") && SemanticConceptCatalog.Contains("society.belief.nature.life.wisdom")
            && SemanticConceptCatalog.Contains("society.belief.patronage.thieves") && SemanticConceptCatalog.Contains("society.belief.nature"),
            "D208 adds separate nature (神格) and patronage (主保对象) branches");
        Assert(SemanticConceptCatalog.Count == 293, "semantic catalog expanded to 293 (D208: 神格/神职 split + patronage refinement), got " + SemanticConceptCatalog.Count);
        Assert(SemanticConceptCatalog.GetByScope(NamingScopes.Person).Count == 34, "naming space unchanged (person 34)");
        int nameable = 0;
        foreach (SemanticConceptDef def in SemanticConceptCatalog.All)
        {
            if (SemanticConceptCatalog.IsNameable(def.conceptId))
            {
                nameable++;
            }
        }
        Assert(nameable == 86 && nameable * 10 < SemanticConceptCatalog.Count * 6, "naming space stays at 86 and a minority of the expanded catalog: " + nameable);
        Assert(SemanticConceptCatalog.Contains("society.belief.divine") && SemanticConceptCatalog.IsNameable("society.belief.divine"),
            "divine stays the theophoric name element (office concepts are the religion-side identity)");

        // ── 4. 接线：原型库被格式与加载器真实消费 ──
        string defSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/NameFormatArchetypeDef.cs");
        string catalogSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/NameFormatArchetypeCatalog.cs");
        Assert(defSrc.Contains("class NameFormatArchetypeDef") && defSrc.Contains("class NameFormatArchetypeSlotDef") && catalogSrc.Contains("public static bool Matches("),
            "archetype definition + catalog are shipped"); _wiring++;
        Assert(Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/NameFormatDef.cs").Contains("public string archetypeId"),
            "NameFormatDef declares archetypeId"); _wiring++;
        Assert(Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammar.cs").Contains("NameFormatArchetypeCatalog.Matches(format.archetypeId, format)"),
            "NameGrammar.ValidateFormat checks format/archetype conformance"); _wiring++;
        string registry = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Modding/ContentRegistry.cs");
        Assert(registry.Contains("NameFormatArchetypeCatalog.Initialize(streamingAssetsPath)") && registry.Contains("WarnNameFormatArchetypes()")
            && registry.Contains("NameFormatArchetypeCatalog.Reset()"),
            "ContentRegistry loads, validates and resets the archetype catalog"); _wiring++;
        Assert(Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/Laethis/NameFormats.json").Contains("\"archetypeId\": \"person.given_family\""),
            "Laethis formats reference the given_family archetype"); _wiring++;
        string archetypesJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/NameFormatArchetypes.json");
        Assert(archetypesJson.Contains("person.theophoric") && archetypesJson.Contains("society.belief.divine") && archetypesJson.Contains("person.given_lineage_nisba"),
            "archetype JSON carries the abstract formats and the divine-morpheme constraint"); _wiring++;
        string namingTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
        Assert(namingTests.Contains("FormatArchetypes_MatchLaethisFormatsAndRejectMismatches"), "Unity EditMode tests cover the archetype library"); _wiring++;

        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
    }


    private static void SemanticOfficeRefinementChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");
        SemanticConceptCatalog.Reset();
        SemanticConceptCatalog.Initialize(streaming);
        NameFormatArchetypeCatalog.Reset();
        NameFormatArchetypeCatalog.Initialize(streaming);

        // ── 1. 神格 / 神职 / 主保对象 三支分离且层级细化，全部不进入命名空间 ──
        Assert(SemanticConceptCatalog.Contains("society.belief.nature") && SemanticConceptCatalog.Contains("society.belief.office")
            && SemanticConceptCatalog.Contains("society.belief.patronage"), "D208: nature (神格), office (神职) and patronage (主保对象) are three separate branches");
        Assert(!SemanticConceptCatalog.IsNameable("society.belief.nature") && !SemanticConceptCatalog.IsNameable("society.belief.patronage"),
            "nature/patronage category nodes stay non-nameable");
        Assert(SemanticConceptCatalog.GetChildren("society.belief.nature").Count == 4, "nature has four branch categories (cosmic/astral/earth/life)");
        Assert(SemanticConceptCatalog.GetChildren("society.belief.office").Count == 5, "office has five branch categories (cosmic/warfare/celestial/life/society)");
        Assert(SemanticConceptCatalog.GetChildren("society.belief.patronage").Count == 25, "patronage lists 25 patron targets");
        Assert(SemanticConceptCatalog.GetChildren("society.belief.nature.cosmic").Count == 9
            && SemanticConceptCatalog.GetChildren("society.belief.nature.astral").Count == 13
            && SemanticConceptCatalog.GetChildren("society.belief.nature.earth").Count == 9
            && SemanticConceptCatalog.GetChildren("society.belief.nature.life").Count == 17, "nature leaf counts: cosmic 9 / astral 13 / earth 9 / life 17");
        Assert(SemanticConceptCatalog.GetChildren("society.belief.office.cosmic").Count == 10
            && SemanticConceptCatalog.GetChildren("society.belief.office.warfare").Count == 10
            && SemanticConceptCatalog.GetChildren("society.belief.office.celestial").Count == 13
            && SemanticConceptCatalog.GetChildren("society.belief.office.life").Count == 15
            && SemanticConceptCatalog.GetChildren("society.belief.office.society").Count == 12, "office leaf counts: cosmic 10 / warfare 10 / celestial 13 / life 15 / society 12");
        int natureNodes = 0, officeNodes = 0, patronageNodes = 0;
        foreach (SemanticConceptDef def in SemanticConceptCatalog.All)
        {
            string id = def.conceptId;
            bool isBeliefLeafCandidate = id.StartsWith("society.belief.nature.", StringComparison.Ordinal)
                || id.StartsWith("society.belief.office.", StringComparison.Ordinal)
                || id.StartsWith("society.belief.patronage.", StringComparison.Ordinal);
            if (!isBeliefLeafCandidate)
            {
                continue;
            }
            if (id.StartsWith("society.belief.nature.", StringComparison.Ordinal)) natureNodes++;
            else if (id.StartsWith("society.belief.office.", StringComparison.Ordinal)) officeNodes++;
            else patronageNodes++;
            Assert(def.semanticField == "society", "belief sub-concept keeps society field: " + id);
            Assert(!string.IsNullOrEmpty(def.gloss), "belief sub-concept carries a gloss: " + id);
            Assert(SemanticConceptCatalog.Contains(def.parentId), "belief sub-concept parent resolves: " + id);
            Assert(def.nameScopes != null && def.nameScopes.Count == 0 && def.nameWeight == 0 && !def.HasAnchor,
                "belief sub-concept is non-nameable with no anchor: " + id);
        }
        Assert(natureNodes == 52 && officeNodes == 65 && patronageNodes == 25, "branch node totals 52/65/25, got " + natureNodes + "/" + officeNodes + "/" + patronageNodes);
        Assert(SemanticConceptCatalog.Count == 293, "catalog total 293 after D208 refinement, got " + SemanticConceptCatalog.Count);
        Assert(SemanticConceptCatalog.IsNameable("society.belief.divine") && SemanticConceptCatalog.GetByScope(NamingScopes.Person).Count == 34
            && SemanticConceptCatalog.GetByScope(NamingScopes.Goods).Count == 53 && SemanticConceptCatalog.GetByScope(NamingScopes.Settlement).Count == 20
            && SemanticConceptCatalog.GetByScope(NamingScopes.Polity).Count == 8 && SemanticConceptCatalog.GetByScope(NamingScopes.Dynasty).Count == 13,
            "naming space stays unchanged (86 nameable: person 34 / goods 53 / settlement 20 / polity 8 / dynasty 13)");

        // ── 2. 神职细化：战争之神 ≠ 战神 ≠ 军神，各自语义定义不同 ──
        SemanticConceptDef warItself = null, warGod = null, armyGod = null;
        Assert(SemanticConceptCatalog.TryGet("society.belief.office.warfare.war_itself", out warItself)
            && SemanticConceptCatalog.TryGet("society.belief.office.warfare.war_god", out warGod)
            && SemanticConceptCatalog.TryGet("society.belief.office.warfare.army_god", out armyGod),
            "D208: war_itself / war_god / army_god are three distinct office concepts");
        Assert(warItself.gloss.Contains("战争本体") && warGod.gloss.Contains("主宰战事") && armyGod.gloss.Contains("军队"),
            "war trio glosses encode different scopes (war itself / war-god who decides battles / army patron)");
        Assert(warItself.gloss != warGod.gloss && warGod.gloss != armyGod.gloss && warItself.gloss != armyGod.gloss, "war trio glosses are pairwise distinct");
        Assert(warItself.parentId == "society.belief.office.warfare" && warGod.parentId == "society.belief.office.warfare" && armyGod.parentId == "society.belief.office.warfare",
            "war trio lives under the warfare branch");
        foreach (string id in new[] { "society.belief.office.warfare.victory", "society.belief.office.warfare.strategy", "society.belief.office.warfare.valor",
            "society.belief.office.warfare.terror", "society.belief.office.warfare.slaughter", "society.belief.office.warfare.duel", "society.belief.office.warfare.border" })
        {
            Assert(SemanticConceptCatalog.Contains(id), "warfare office specialization exists: " + id);
        }
        foreach (string id in new[] { "society.belief.office.cosmic.sustainer", "society.belief.office.cosmic.destroyer", "society.belief.office.cosmic.messenger",
            "society.belief.office.cosmic.scribe", "society.belief.office.cosmic.guardian", "society.belief.office.life.psychopomp", "society.belief.office.life.underworld_judge",
            "society.belief.office.life.hearth", "society.belief.office.life.door", "society.belief.office.society.city_guardian", "society.belief.office.society.local_land",
            "society.belief.office.society.wealth", "society.belief.office.society.knowledge", "society.belief.office.society.craft" })
        {
            Assert(SemanticConceptCatalog.Contains(id), "fine-grained office exists: " + id);
        }

        // ── 3. 旧混合 id 退役：旧的 office.wisdom/light/... /war 迁到 nature 或拆细，不再挂在 office 下 ──
        foreach (string oldId in new[] { "society.belief.office.wisdom", "society.belief.office.light", "society.belief.office.time", "society.belief.office.fate",
            "society.belief.office.storm", "society.belief.office.sun", "society.belief.office.sea", "society.belief.office.war", "society.belief.office.fertility",
            "society.belief.office.death", "society.belief.office.healing", "society.belief.office.craft", "society.belief.office.fire" })
        {
            Assert(!SemanticConceptCatalog.Contains(oldId), "old conflated office/nature id is retired: " + oldId);
        }
        foreach (string natureId in new[] { "society.belief.nature.life.wisdom", "society.belief.nature.cosmic.light", "society.belief.nature.cosmic.time",
            "society.belief.nature.cosmic.fate", "society.belief.nature.astral.storm", "society.belief.nature.astral.sun", "society.belief.nature.earth.sea",
            "society.belief.nature.life.fertility", "society.belief.nature.life.death", "society.belief.nature.life.healing", "society.belief.nature.life.craft",
            "society.belief.nature.astral.fire" })
        {
            Assert(SemanticConceptCatalog.Contains(natureId), "old attribute now lives in nature (神格): " + natureId);
        }

        // ── 4. 主保对象：盗贼等 patron targets 存在且与神职分离 ──
        foreach (string target in new[] { "thieves", "travelers", "merchants", "sailors", "fishermen", "scholars", "craftsmen", "farmers", "soldiers",
            "healers", "lovers", "children", "women_childbirth", "dead", "prisoners", "lost_causes", "gamblers", "miners", "hunters", "musicians",
            "poets", "messengers", "exiles", "household", "city" })
        {
            Assert(SemanticConceptCatalog.Contains("society.belief.patronage." + target), "patronage target exists: " + target);
        }
        SemanticConceptDef thieves = null;
        Assert(SemanticConceptCatalog.TryGet("society.belief.patronage.thieves", out thieves) && thieves.gloss.Contains("盗贼")
            && thieves.gloss.Contains("Hermes") && thieves.parentId == "society.belief.patronage",
            "patronage.thieves names the target (盗贼) and its real-world exemplars");

        // ── 5. 宗教内容：去神名、道教正名、神职/神格/主保三类字段分别落在各自分支 ──
        string religionsJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Religion/Religions.json");
        Assert(!religionsJson.Contains("仙教"), "D208: the sample library no longer contains the invented label 仙教");
        Assert(religionsJson.Contains("\"religionName\": \"道教\"") && religionsJson.Contains("张道陵"), "D208: 403 is 道教 with its historical founder 张道陵");
        using (JsonDocument doc = JsonDocument.Parse(religionsJson))
        {
            int entryCount = 0, withPatronage = 0;
            foreach (JsonElement entry in doc.RootElement.GetProperty("religions").EnumerateArray())
            {
                int nodeType = entry.GetProperty("nodeType").GetInt32();
                if (nodeType != 0 && nodeType != 1) continue;
                entryCount++;
                int id = entry.GetProperty("religionId").GetInt32();
                if (id == 403)
                {
                    Assert(entry.GetProperty("religionName").GetString() == "道教", "403 religionName is 道教");
                    Assert(!entry.GetProperty("school").GetString().Contains("黄老道") || entry.GetProperty("school").GetString().Contains("天师道"),
                        "403 school no longer presents 黄老道 as the religion's identity");
                }
                JsonElement deities = entry.GetProperty("deities");
                for (int i = 0; i < deities.GetArrayLength(); i++)
                {
                    JsonElement d = deities[i];
                    string office = d.GetProperty("officeConceptId").GetString() ?? "";
                    string nature = d.GetProperty("natureConceptId").GetString() ?? "";
                    string patronage = d.TryGetProperty("patronageConceptId", out JsonElement p) ? (p.GetString() ?? "") : "";
                    Assert(office.StartsWith("society.belief.office.", StringComparison.Ordinal) && SemanticConceptCatalog.Contains(office) && SemanticConceptCatalog.GetChildren(office).Count == 0,
                        "D208: officeConceptId is a leaf of the office (神职) branch: " + id + " → " + office);
                    Assert(nature.StartsWith("society.belief.nature.", StringComparison.Ordinal) && SemanticConceptCatalog.Contains(nature) && SemanticConceptCatalog.GetChildren(nature).Count == 0,
                        "D208: natureConceptId is a leaf of the nature (神格) branch: " + id + " → " + nature);
                    Assert(office != nature, "D208: office and nature never collapse to the same id: " + id);
                    if (patronage.Length > 0)
                    {
                        withPatronage++;
                        Assert(patronage.StartsWith("society.belief.patronage.", StringComparison.Ordinal) && SemanticConceptCatalog.Contains(patronage),
                            "D208: patronageConceptId is a leaf of the patronage branch: " + id + " → " + patronage);
                    }
                    Assert(!SemanticConceptCatalog.IsNameable(office) && !SemanticConceptCatalog.IsNameable(nature) && (patronage.Length == 0 || !SemanticConceptCatalog.IsNameable(patronage)),
                        "D208: deity concept ids stay out of the naming space");
                }
            }
            Assert(entryCount == 30, "30 nodeType 0/1 entries checked: " + entryCount);
            Assert(withPatronage == 6, "D208: 6 patron-bearing deity entries in the folk religion sample, got " + withPatronage);
        }

        // ── 6. 原型库普适性：id 按结构命名、来源放宽（复合本名可入 given_family/family_given，家姓可承自父母），旧文明专名 id 清除 ──
        Assert(NameFormatArchetypeCatalog.Count == 16, "D211: archetype library ships 14 person + settlement + goods abstract formats, got " + NameFormatArchetypeCatalog.Count);
        foreach (string oldId in new[] { "person.dithematic", "person.nasab_nisba", "person.family_compound_given", "person.given_family_two" })
        {
            Assert(!NameFormatArchetypeCatalog.Contains(oldId), "culture-bound archetype id is removed: " + oldId);
        }
        NameFormatArchetypeDef givenFamily = null, familyGiven = null, givenPatronymic = null, theophoric = null, compoundGiven = null, givenMatronymic = null;
        Assert(NameFormatArchetypeCatalog.TryGet("person.given_family", out givenFamily) && NameFormatArchetypeCatalog.TryGet("person.family_given", out familyGiven)
            && NameFormatArchetypeCatalog.TryGet("person.given_patronymic", out givenPatronymic) && NameFormatArchetypeCatalog.TryGet("person.theophoric", out theophoric)
            && NameFormatArchetypeCatalog.TryGet("person.compound_given", out compoundGiven) && NameFormatArchetypeCatalog.TryGet("person.given_matronymic", out givenMatronymic),
            "universal structural archetypes exist");
        Assert(givenFamily.slots[0].sourceKinds.Contains("compound") && givenFamily.slots[1].sourceKinds.Contains("kin")
            && familyGiven.slots[1].sourceKinds.Contains("compound") && familyGiven.slots[0].sourceKinds.Contains("kin")
            && givenPatronymic.slots[0].sourceKinds.Contains("compound") && givenMatronymic.slots[1].sourceKinds.Contains("kin") && givenMatronymic.slots[1].suffixAllowed,
            "D208: archetypes are widened to universal sources (compound given + inherited family + matronymic) instead of one-culture shapes");
        Assert(theophoric.slots[0].requiredConcepts.Contains("society.belief.divine") && compoundGiven.slots[0].forbiddenConcepts.Contains("society.belief.divine"),
            "theophoric vs compound_given keep their semantic distinction");
        LanguageDef laethis = BuildLaethisLanguage(root);
        NameFormatDef compoundFamily = TypologyFormat("neg.compound_family", laethis.languageId, "male", " ",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:quality.great+lexicon:quality.glory", ""),
            TypologySlot(NameSlotRoles.Family, "kin:father.family", " "));
        compoundFamily.archetypeId = "person.given_family";
        Assert(NameFormatArchetypeCatalog.Matches("person.given_family", compoundFamily), "D208: compound given + inherited family conforms to person.given_family");
        Assert(NameGrammar.ValidateFormat(compoundFamily, laethis).Count == 0, "D208: compound given + inherited family passes ValidateFormat under person.given_family");
        NameFormatDef familyCompound = TypologyFormat("neg.family_compound", laethis.languageId, "male", "",
            TypologySlot(NameSlotRoles.Family, "pool:family", ""),
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:quality.great+lexicon:quality.glory", ""));
        familyCompound.archetypeId = "person.family_given";
        Assert(NameFormatArchetypeCatalog.Matches("person.family_given", familyCompound) && NameGrammar.ValidateFormat(familyCompound, laethis).Count == 0,
            "D208: family-first + compound given conforms to person.family_given (no separate culture-bound archetype)");
        string v38Source = Read(root, "verifier/v38/Program.cs");
        Assert(v38Source.Contains("Amenhotep") && v38Source.Contains("al-Hāšimī") && v38Source.Contains("Loki Laufeyjarson")
            && !v38Source.Contains("LexemeOf(\"society.belief.divine\", \"Aten\")") && !v38Source.Contains("new[] { \"Hāšim\" }")
            && v38Source.Contains("纳瓦特尔（阿兹特克）"),
            "D208 sample corrections stay in place (Amenhotep, al-Hāšimī, Nahuatl-only label, Norse matronymic)");
        Assert(_typologySamples >= 30, "typology library now covers at least 30 samples (29 + Norse matronymic), got " + _typologySamples);

        // ── 7. 接线：Deity 三字段由内容 → ReligionDef → FaithSystem ──
        string deitySrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/Faith/Deity.cs");
        Assert(deitySrc.Contains("officeConceptId") && deitySrc.Contains("natureConceptId") && deitySrc.Contains("patronageConceptId")
            && deitySrc.Contains("神职") && deitySrc.Contains("神格") && deitySrc.Contains("主保对象"),
            "Deity documents and declares the office/nature/patronage separation"); _wiring++;
        string religionDefSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/Faith/ReligionDef.cs");
        Assert(religionDefSrc.Contains("神职") && religionDefSrc.Contains("神格") && religionDefSrc.Contains("chiefDeityOffice"),
            "ReligionDef documents chiefDeityOffice as 神职 (distinct from 神格)"); _wiring++;
        string gameWorldCore = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(gameWorldCore.Contains("faithSystem.deities.AddRange(value.deities)") && gameWorldCore.Contains("D208"),
            "GameWorld.Core carries the three-part deity entries into runtime FaithSystem"); _wiring++;

        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
    }

    private static string FindLexeme(LanguageDef language, string conceptId)
    {
        foreach (LexemeDef lexeme in language.lexicon)
        {
            if (lexeme != null && lexeme.conceptId == conceptId)
            {
                return lexeme.form ?? "";
            }
        }
        return "";
    }

    private static bool TryFindFaithNode(JsonElement element, int religionId, out string office, out string nature)
    {
        office = "";
        nature = "";
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("religionId", out JsonElement idElement) && idElement.ValueKind == JsonValueKind.Number
                && idElement.GetInt32() == religionId)
            {
                if (element.TryGetProperty("chiefDeityOffice", out JsonElement chiefElement) && chiefElement.ValueKind == JsonValueKind.String)
                {
                    office = chiefElement.GetString() ?? "";
                }
                if (element.TryGetProperty("deities", out JsonElement deitiesElement) && deitiesElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement deity in deitiesElement.EnumerateArray())
                    {
                        if (deity.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }
                        string dOffice = deity.TryGetProperty("officeConceptId", out JsonElement oe) && oe.ValueKind == JsonValueKind.String ? (oe.GetString() ?? "") : "";
                        string dNature = deity.TryGetProperty("natureConceptId", out JsonElement ne) && ne.ValueKind == JsonValueKind.String ? (ne.GetString() ?? "") : "";
                        if (dNature.Length > 0 && (office.Length == 0 || dOffice == office))
                        {
                            nature = dNature;
                            if (dOffice.Length > 0)
                            {
                                office = dOffice;
                            }
                            return true;
                        }
                    }
                }
                return office.Length > 0;
            }
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (TryFindFaithNode(property.Value, religionId, out office, out nature))
                {
                    return true;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement child in element.EnumerateArray())
            {
                if (TryFindFaithNode(child, religionId, out office, out nature))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static void ReligionContextNamingChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");
        SemanticConceptCatalog.Initialize(streaming);
        NameFormatArchetypeCatalog.Initialize(streaming);
        try
        {
            LanguageDef laethis = BuildLaethisLanguage(root);
            Assert(laethis.lexicon.Count == 84, "D211: Laethis Lexicon.csv has 41 prior forms + 43 goods forms = 84, got " + laethis.lexicon.Count);
            Assert(FindLexeme(laethis, "society.belief.office.cosmic.creator") == "Ael"
                && FindLexeme(laethis, "society.belief.nature.cosmic.light") == "Lux"
                && FindLexeme(laethis, "society.belief.office.warfare.war_god") == "Bell"
                && FindLexeme(laethis, "society.belief.nature.life.wisdom") == "Vid"
                && FindLexeme(laethis, "society.belief.office.life.healing") == "Med"
                && FindLexeme(laethis, "society.belief.nature.life.fortune") == "Fel",
                "D209: language lexicon supplies forms for six office/nature concepts");
            Assert(!SemanticConceptCatalog.IsNameable("society.belief.office.cosmic.creator")
                && !SemanticConceptCatalog.IsNameable("society.belief.nature.cosmic.light")
                && SemanticConceptCatalog.GetByScope(NamingScopes.Person).Count == 34,
                "D209: office/nature lexemes do NOT enter the naming space (86 nameable concepts stay 86)");

            string err;
            Assert(!NameGrammar.ValidateSource("office:society.belief.office.cosmic.creator", laethis, out err),
                "D209: bare office: is rejected outside a compound segment");
            Assert(!NameGrammar.ValidateSource("nature:society.belief.nature.cosmic.light", laethis, out err),
                "D209: bare nature: is rejected outside a compound segment");
            Assert(NameGrammar.ValidateSource("compound:office:society.belief.office.cosmic.creator+lexicon:quality.glory", laethis, out err),
                "D209: office leaf + nameable quality in compound is a valid source: " + err);
            Assert(NameGrammar.ValidateSource("compound:nature:society.belief.nature.cosmic.light+lexicon:quality.great", laethis, out err),
                "D209: nature leaf + nameable quality in compound is a valid source: " + err);
            Assert(!NameGrammar.ValidateSource("compound:office:society.belief.office.cosmic+lexicon:quality.glory", laethis, out err),
                "D209: office category node (not a leaf) is rejected");
            Assert(!NameGrammar.ValidateSource("compound:office:society.belief.office.wisdom+lexicon:quality.glory", laethis, out err),
                "D209: retired mixed office.wisdom id is rejected");
            Assert(!NameGrammar.ValidateSource("compound:office:society.belief.nature.cosmic.light+lexicon:quality.great", laethis, out err),
                "D209: nature concept under office: prefix is rejected");
            Assert(!NameGrammar.ValidateSource("compound:office:society.roles.king+lexicon:quality.great", laethis, out err),
                "D209: non-deity concept under office: prefix is rejected");
            Assert(!NameGrammar.ValidateSource("compound:office:society.belief.office.war_itself+lexicon:quality.great", laethis, out err),
                "D209: missing language form for a valid office leaf is rejected");

            NameFormatDef officeFormat = TypologyFormat("d209.office.male", laethis.languageId, "male", "",
                TypologySlot(NameSlotRoles.Given, "compound:office:society.belief.office.cosmic.creator+lexicon:quality.glory", ""));
            officeFormat.archetypeId = "person.theophoric";
            Assert(NameFormatArchetypeCatalog.Matches("person.theophoric", officeFormat),
                "D209: office-bearing compound conforms to the theophoric archetype");
            Assert(NameGrammar.ValidateFormat(officeFormat, laethis).Count == 0,
                "D209: office-bearing theophoric format validates: " + string.Join("; ", NameGrammar.ValidateFormat(officeFormat, laethis)));
            officeFormat.archetypeId = "person.compound_given";
            Assert(!NameFormatArchetypeCatalog.Matches("person.compound_given", officeFormat),
                "D209: compound_given forbids office-bearing divine compounds");
            Assert(NameGrammar.ValidateFormat(officeFormat, laethis).Count > 0,
                "D209: mislabelling an office compound as compound_given fails ValidateFormat");
            officeFormat.archetypeId = "person.theophoric";

            NameFormatDef natureFormat = TypologyFormat("d209.nature.male", laethis.languageId, "male", "",
                TypologySlot(NameSlotRoles.Given, "compound:nature:society.belief.nature.cosmic.light+lexicon:quality.great", ""));
            natureFormat.archetypeId = "person.theophoric";
            Assert(NameFormatArchetypeCatalog.Matches("person.theophoric", natureFormat)
                && NameGrammar.ValidateFormat(natureFormat, laethis).Count == 0,
                "D209: nature-bearing compound conforms to theophoric and validates");

            NameGrammarContext officeCtx = new NameGrammarContext { isMale = true, language = laethis };
            PersonNaming.ApplyFaithContext(officeCtx, 100, "society.belief.office.cosmic.creator", "society.belief.nature.cosmic.light", "");
            Assert(officeCtx.religionId == 100
                && officeCtx.primaryOfficeConceptId == "society.belief.office.cosmic.creator"
                && officeCtx.primaryNatureConceptId == "society.belief.nature.cosmic.light"
                && officeCtx.patronageConceptId == "",
                "D209: ApplyFaithContext fills religionId + primary office/nature/patronage");
            RunTypologySample("d209_theophoric_office_creator_glory", officeFormat, officeCtx, "AelGlor", new[] { "given" }, new[] { "AelGlor" });
            RunTypologySample("d209_theophoric_nature_light_great", natureFormat, officeCtx, "LuxMor", new[] { "given" }, new[] { "LuxMor" });
            Assert(_typologySamples >= 32, "D209 typology library covers at least 32 samples (30 + office/nature theophoric), got " + _typologySamples);

            NameGrammarContext emptyCtx = new NameGrammarContext { isMale = true, language = laethis };
            Assert(NameGrammar.ValidatePersonName(officeFormat, new List<string> { "given" }, new List<string> { "AelGlor" }, emptyCtx).Count > 0,
                "D209: no religion context rejects an office-bearing name");
            NameGrammarContext wrongCtx = new NameGrammarContext
            {
                isMale = true, language = laethis,
                primaryOfficeConceptId = "society.belief.office.warfare.war_god",
                primaryNatureConceptId = "society.belief.nature.cosmic.light"
            };
            Assert(NameGrammar.ValidatePersonName(officeFormat, new List<string> { "given" }, new List<string> { "AelGlor" }, wrongCtx).Count > 0,
                "D209: a different primary office rejects the office mora");
            NameGrammarResult noContextResult = NameGrammar.GenerateParts(officeFormat, emptyCtx, new Random(1));
            Assert(noContextResult.errors.Count > 0 && noContextResult.display == "",
                "D209: generating an office-bearing name without religion context fails instead of inventing a deity");
            Assert(NameGrammar.ValidatePersonName(officeFormat, new List<string> { "given" }, new List<string> { "LuxGlor" }, officeCtx).Count > 0,
                "D209: office slot does not accept a nature form");

            NameFormatDef patronymic = TypologyFormat("d209.office.patronymic", laethis.languageId, "male", " ",
                TypologySlot(NameSlotRoles.Given, "compound:office:society.belief.office.cosmic.creator+lexicon:quality.glory", ""),
                TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " "));
            patronymic.archetypeId = "person.given_patronymic";
            Assert(NameFormatArchetypeCatalog.Matches("person.given_patronymic", patronymic)
                && NameGrammar.ValidateFormat(patronymic, laethis).Count == 0,
                "D209: an office-bearing compound given + patronymic conforms to given_patronymic");
            NameGrammarContext patCtx = new NameGrammarContext
            {
                isMale = true, language = laethis, fatherGiven = "Velsor",
                primaryOfficeConceptId = "society.belief.office.cosmic.creator",
                primaryNatureConceptId = "society.belief.nature.cosmic.light"
            };
            Assert(NameGrammar.ValidatePersonName(patronymic, new List<string> { "given", "patronymic" }, new List<string> { "AelGlor", "Velsor" }, patCtx).Count == 0,
                "D209: theophoric office compound + patronymic validates");

            string religionsPath = Path.Combine(streaming, "Base/Religion/Religions.json");
            using (JsonDocument faithDoc = JsonDocument.Parse(File.ReadAllText(religionsPath)))
            {
                string realOffice = "", realNature = "";
                bool found = false;
                foreach (JsonProperty property in faithDoc.RootElement.EnumerateObject())
                {
                    if (TryFindFaithNode(property.Value, 100, out realOffice, out realNature))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    found = TryFindFaithNode(faithDoc.RootElement, 100, out realOffice, out realNature);
                }
                Assert(found && realOffice == "society.belief.office.cosmic.creator"
                    && realNature == "society.belief.nature.cosmic.light",
                    "D209: Religions.json faith 100 carries chief office creator + nature light, got " + realOffice + "/" + realNature);
                NameGrammarContext realCtx = new NameGrammarContext { isMale = true, language = laethis };
                PersonNaming.ApplyFaithContext(realCtx, 100, realOffice, realNature, "");
                List<string> realErrors = new List<string>();
                string realName = NameGrammar.Generate(officeFormat, realCtx, new Random(7), out realErrors);
                Assert(realErrors.Count == 0 && realName == "AelGlor",
                    "D209: real faith 100 (creator+light) generates a legal theophoric name, got " + realName + " :: " + string.Join("; ", realErrors));
            }

            LanguageDef namingLang = new LanguageDef { languageId = "d209_naming_lang" };
            namingLang.lexicon.Add(LexemeOf("society.belief.office.cosmic.creator", "Ael"));
            namingLang.lexicon.Add(LexemeOf("society.belief.nature.cosmic.light", "Lux"));
            namingLang.lexicon.Add(LexemeOf("quality.glory", "Glor"));
            namingLang.lexicon.Add(LexemeOf("quality.great", "Mor"));
            namingLang.nameFormats.Add(officeFormat);
            string viaPart = PersonNaming.GenerateNamePart(namingLang, 0, 99, 7, 12, officeCtx);
            Assert(viaPart == "AelGlor", "D209: PersonNaming.GenerateNamePart consumes the faith context, got " + viaPart);
            Assert(PersonNaming.GenerateNamePart(namingLang, 0, 99, 7, 12, officeCtx) == viaPart,
                "D209: faith-context naming stays deterministic");
            Assert(PersonNaming.GenerateNamePart(namingLang, 0, 99, 7, 12) == "",
                "D209: the contextless overload returns empty for a theophoric-only language (caller falls back)");

            string grammarSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammar.cs");
            Assert(grammarSrc.Contains("ValidateSourceInternal") && grammarSrc.Contains("MatchesDeityContext") && grammarSrc.Contains("FindDeityForm")
                && grammarSrc.Contains("primaryOfficeConceptId") && grammarSrc.Contains("primaryNatureConceptId"),
                "D209: NameGrammar implements office:/nature: sources gated by the religion context"); _wiring++;
            string contextSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammarContext.cs");
            Assert(contextSrc.Contains("public int religionId = -1") && contextSrc.Contains("public string primaryOfficeConceptId")
                && contextSrc.Contains("public string primaryNatureConceptId") && contextSrc.Contains("public string patronageConceptId"),
                "D209: NameGrammarContext carries religionId + primary office/nature/patronage"); _wiring++;
            string personNamingSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/PersonNaming.cs");
            Assert(personNamingSrc.Contains("public static void ApplyFaithContext") && personNamingSrc.Contains("GenerateNamePart(LanguageDef language, int type, int seed, int day, int entityId, NameGrammarContext ctx)"),
                "D209: PersonNaming exposes faith context + context-aware name generation"); _wiring++;
            string managerSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CharacterManager.cs");
            Assert(managerSrc.Contains("public System.Func<int, FaithSystem> FaithResolver") && managerSrc.Contains("BuildNameContext(faithId)")
                && managerSrc.Contains("PersonNaming.ApplyFaithContext") && managerSrc.Contains("GenerateName(int cultureId, int type, int faithId = -1)"),
                "D209: CharacterManager resolves the character's faith into naming context"); _wiring++;
            string worldSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
            Assert(worldSrc.Contains("_characterManager.FaithResolver = GetFaithSystem"),
                "D209: GameWorld injects the faith resolver into CharacterManager"); _wiring++;
            string archetypesJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/NameFormatArchetypes.json");
            Assert(archetypesJson.Contains("\"office\"") && archetypesJson.Contains("\"nature\""),
                "D209: archetype compound segment kinds admit office/nature sources"); _wiring++;
            string namingTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
            Assert(namingTests.Contains("ReligionContext_GatesOfficeAndNatureTheophoricMorphemes") && namingTests.Contains("ApplyFaithContext"),
                "D209: EditMode NamingGrammarTests covers office/nature theophoric morphemes gated by religion context"); _wiring++;
        }
        finally
        {
            SemanticConceptCatalog.Reset();
            NameFormatArchetypeCatalog.Reset();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // D210：家庭上下文、root/truncate 派生、姓前式显示
    // ─────────────────────────────────────────────────────────────
    private static void FamilyDerivationChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");
        SemanticConceptCatalog.Initialize(streaming);
        NameFormatArchetypeCatalog.Initialize(streaming);
        // ── 1. 词位替代形 + 派生方式：数据驱动、后向兼容 ──
        var ru = new LanguageDef { languageId = "d210_ru" };
        ru.maleNames.Add("Ivan");
        ru.femaleNames.Add("Olga");
        ru.familyNames.Add("Petrov");
        ru.lexicon.Add(new LexemeDef("action.guard", "Александр", "noun", new List<string> { "Саша" }));
        ru.lexicon.Add(new LexemeDef("quality.protection", "Jón", "noun", new List<string> { "Jóns" }));
        ru.lexicon.Add(new LexemeDef("quality.glory", "Glor", "noun"));
        Assert(new LexemeDef("quality.glory", "Glor", "noun").alternateForms.Count == 0,
            "D210: old 3-arg LexemeDef constructor leaves alternateForms empty (backward compatible)");

        NameFormatDef nick = TypologyFormat("d210_ru.nickname", ru.languageId, "male", " ",
            TypologySlot(NameSlotRoles.Given, "lexicon:action.guard", "", true, "male"),
            TypologySlot(NameSlotRoles.Family, "pool:family", " "));
        nick.slots[0].derivation = NameDerivations.Truncate;
        nick.archetypeId = "person.given_family";
        ru.nameFormats.Add(nick);
        Assert(NameGrammar.ValidateFormat(nick, ru).Count == 0, "D210: truncate lexicon slot format validates");
        var nickCtx = new NameGrammarContext { isMale = true, language = ru, selfFamily = "Petrov" };
        NameGrammarResult nickResult = NameGrammar.GenerateParts(nick, nickCtx, new Random(205));
        Assert(nickResult.errors.Count == 0, "D210: truncate generates without errors :: " + string.Join("; ", nickResult.errors));
        Assert(nickResult.display == "Саша Petrov", "D210: truncate picks alternateForms (Саша), got " + nickResult.display);
        Assert(NameGrammar.ValidatePersonName(nick, new List<string> { "given", "family" }, new List<string> { "Саша", "Petrov" }, nickCtx).Count == 0,
            "D210: alternate form passes validation");
        Assert(NameGrammar.ValidatePersonName(nick, new List<string> { "given", "family" }, new List<string> { "Александр", "Petrov" }, nickCtx).Count > 0,
            "D210: truncate slot rejects the base lexicon form");

        // 多个替代形：随机取其一，都合法；不改变确定性。
        ru.lexicon[0].alternateForms.Add("Шура");
        string multi = PersonNaming.GenerateNamePart(ru, 0, 77, 3, 9, new NameGrammarContext { isMale = true, language = ru, selfFamily = "Petrov" });
        Assert(multi == PersonNaming.GenerateNamePart(ru, 0, 77, 3, 9, new NameGrammarContext { isMale = true, language = ru, selfFamily = "Petrov" }),
            "D210: alternate-form selection is deterministic");
        Assert(multi == "Саша" || multi == "Шура", "D210: multiple alternate forms both valid, got " + multi);
        ru.lexicon[0].alternateForms.Remove("Шура");

        // 无替代形：生成失败，不硬切。
        NameFormatDef noAlt = TypologyFormat("d210_ru.noalt", ru.languageId, "any", "",
            TypologySlot(NameSlotRoles.Given, "lexicon:quality.glory", "", true, "any"));
        noAlt.slots[0].derivation = NameDerivations.Truncate;
        NameGrammarResult noAltResult = NameGrammar.GenerateParts(noAlt, new NameGrammarContext { isMale = true, language = ru }, new Random(1));
        Assert(noAltResult.errors.Count > 0, "D210: truncate without alternateForms fails instead of hard-clipping");

        // root：去词尾变格，把替代形 Jóns 还原为词库基形 Jón。
        NameFormatDef rootFormat = TypologyFormat("d210_ru.root", ru.languageId, "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ", true, "any"));
        rootFormat.slots[1].derivation = NameDerivations.Root;
        rootFormat.archetypeId = "person.given_patronymic";
        var rootCtx = new NameGrammarContext { isMale = true, language = ru, fatherGiven = "Jóns" };
        Assert(NameGrammar.ValidateFormat(rootFormat, ru).Count == 0, "D210: root derivation format validates");
        NameGrammarResult rootResult = NameGrammar.GenerateParts(rootFormat, rootCtx, new Random(1));
        Assert(rootResult.errors.Count == 0 && rootResult.display == "Ivan Jón", "D210: root normalizes Jóns -> Jón, got " + rootResult.display);
        Assert(NameGrammar.ValidatePersonName(rootFormat, new List<string> { "given", "patronymic" }, new List<string> { "Ivan", "Jón" }, rootCtx).Count == 0,
            "D210: root-normalized value passes validation");
        Assert(NameGrammar.ValidatePersonName(rootFormat, new List<string> { "given", "patronymic" }, new List<string> { "Ivan", "Jóns" }, rootCtx).Count > 0,
            "D210: root slot rejects the un-normalized inflected form");

        // 边界：未知派生、suffix 缺后缀、compound 整体派生均被拒。
        var badDerivation = TypologyFormat("d210.bad", ru.languageId, "any", "",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "any"));
        badDerivation.slots[0].derivation = "magic";
        Assert(NameGrammar.ValidateFormat(badDerivation, ru).Count > 0, "D210: unknown derivation rejected");
        var suffixMissing = TypologyFormat("d210.suffix", ru.languageId, "any", "",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "any"));
        suffixMissing.slots[0].derivation = NameDerivations.Suffix;
        Assert(NameGrammar.ValidateFormat(suffixMissing, ru).Count > 0, "D210: suffix derivation requires suffix text");
        var compoundDerived = TypologyFormat("d210.compound", ru.languageId, "any", "",
            TypologySlot(NameSlotRoles.Given, "compound:lexicon:quality.protection+lexicon:action.guard", "", true, "any"));
        compoundDerived.slots[0].derivation = NameDerivations.Truncate;
        Assert(NameGrammar.ValidateFormat(compoundDerived, ru).Count > 0, "D210: root/truncate on compound is rejected");

        // ── 2. 家庭上下文：父/母名姓、同辈名写入；父称/母称用真实亲属值 ──
        var famCtx = new NameGrammarContext();
        PersonNaming.ApplyFamilyContext(famCtx, "Anton", "Olga", "Petrov", "Petrova", "Petrov", new[] { "Ivan", "", "Ivan", "Boris" });
        Assert(famCtx.fatherGiven == "Anton" && famCtx.motherGiven == "Olga" && famCtx.fatherFamily == "Petrov" && famCtx.motherFamily == "Petrova" && famCtx.selfFamily == "Petrov",
            "D210: ApplyFamilyContext fills parent names, families and self family");
        Assert(famCtx.siblingGivenNames.Count == 2 && famCtx.siblingGivenNames[0] == "Ivan" && famCtx.siblingGivenNames[1] == "Boris",
            "D210: sibling names deduplicated and blanks skipped");

        // ── 3. 类型学样本（+4）：冰岛属格基形、俄语家庭父称、汉语姓前、俄语昵称 ──
        NameFormatDef icelandic = TypologyFormat("icelandic.genitive.stem", "icelandic_d210", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ", true, "any", 1, "son"));
        icelandic.slots[1].derivation = NameDerivations.Truncate;
        icelandic.archetypeId = "person.given_patronymic";
        LanguageDef icelandicLang = TypologyLanguage("icelandic_d210", ru.lexicon.ToArray(), icelandic,
            maleNames: new[] { "Bjorn" }, femaleNames: new[] { "Astrid" });
        RunTypologySample("icelandic_genitive_stem", icelandic,
            new NameGrammarContext { isMale = true, language = icelandicLang, fatherGiven = "Jón" }, "Bjorn Jónsson",
            new[] { "given", "patronymic" }, new[] { "Bjorn", "Jónsson" });

        NameFormatDef russianFam = TypologyFormat("russian.family_context", "russian_d210", "male", " ",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"),
            TypologySlot(NameSlotRoles.Patronymic, "kin:father.given", " ", true, "any", 1, "ovich"),
            TypologySlot(NameSlotRoles.Family, "kin:father.family", " "));
        russianFam.slots[1].derivation = NameDerivations.Suffix;
        russianFam.archetypeId = "person.given_patronymic_family";
        LanguageDef russianLang = TypologyLanguage("russian_d210", null, russianFam,
            maleNames: new[] { "Ivan" }, femaleNames: new[] { "Olga" }, familyNames: new[] { "Petrov" });
        var russianCtx = new NameGrammarContext { isMale = true, language = russianLang };
        PersonNaming.ApplyFamilyContext(russianCtx, "Anton", "Olga", "Petrov", "Petrova", "Petrov", null);
        RunTypologySample("russian_family_context_patronymic", russianFam, russianCtx, "Ivan Antonovich Petrov",
            new[] { "given", "patronymic", "family" }, new[] { "Ivan", "Antonovich", "Petrov" });

        NameFormatDef chinese = TypologyFormat("chinese.surname_first.display", "chinese_d210", "male", "",
            TypologySlot(NameSlotRoles.Family, "pool:family", ""),
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"));
        chinese.archetypeId = "person.family_given";
        LanguageDef chineseLang = TypologyLanguage("chinese_d210", null, chinese,
            maleNames: new[] { "泽东" }, femaleNames: new[] { "慧" }, familyNames: new[] { "毛" });
        RunTypologySample("chinese_surname_first", chinese,
            new NameGrammarContext { isMale = true, language = chineseLang }, "毛泽东",
            new[] { "family", "given" }, new[] { "毛", "泽东" });
        Assert(PersonNaming.GetDisplayStyle(chineseLang, true, out bool zhFamilyFirst, out string zhSep) && zhFamilyFirst && zhSep == "",
            "D210: Chinese person format yields family-first display with empty separator");
        Assert(PersonNaming.GetDisplayStyle(ru, true, out bool ruFamilyFirst, out string ruSep) && !ruFamilyFirst && ruSep == " ",
            "D210: given-family format keeps given-first display with space");

        NameFormatDef russianNick = TypologyFormat("russian.nickname.truncate", "russian_nick_d210", "male", " ",
            TypologySlot(NameSlotRoles.Given, "lexicon:action.guard", "", true, "male"),
            TypologySlot(NameSlotRoles.Family, "pool:family", " "));
        russianNick.slots[0].derivation = NameDerivations.Truncate;
        russianNick.archetypeId = "person.given_family";
        LanguageDef russianNickLang = TypologyLanguage("russian_nick_d210",
            new[] { new LexemeDef("action.guard", "Александр", "noun", new List<string> { "Саша" }) }, russianNick,
            maleNames: new[] { "Ivan" }, femaleNames: new[] { "Olga" }, familyNames: new[] { "Petrov" });
        RunTypologySample("russian_nickname_truncate", russianNick,
            new NameGrammarContext { isMale = true, language = russianNickLang, selfFamily = "Petrov" }, "Саша Petrov",
            new[] { "given", "family" }, new[] { "Саша", "Petrov" });
        Assert(_typologySamples >= 36, "D210 typology library now covers at least 36 samples (32 + 4), got " + _typologySamples);

        // ── 4. 同辈重名避免：同一入口重试有限次数后稳定失败，不重复生成同辈名 ──
        var oneNameLang = new LanguageDef { languageId = "d210_sibling" };
        oneNameLang.maleNames.Add("Ivan");
        oneNameLang.femaleNames.Add("Olga");
        var mono = TypologyFormat("d210.sibling.mono", oneNameLang.languageId, "male", "",
            TypologySlot(NameSlotRoles.Given, "pool:given", "", true, "male"));
        mono.archetypeId = "person.mononym";
        oneNameLang.nameFormats.Add(mono);
        Assert(PersonNaming.GenerateNamePart(oneNameLang, 0, 7, 1, 5, new NameGrammarContext { isMale = true, language = oneNameLang }) == "Ivan",
            "D210: without siblings the single-name pool generates Ivan");
        Assert(PersonNaming.GenerateNamePart(oneNameLang, 0, 7, 1, 5, new NameGrammarContext { isMale = true, language = oneNameLang, siblingGivenNames = new List<string> { "Ivan" } }) == "",
            "D210: sibling-used name is rejected and retries exhaust to empty (caller falls back)");

        // ── 5. 接线（文本断言）──
        string lexemeSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/LexemeDef.cs");
        Assert(lexemeSrc.Contains("public List<string> alternateForms") && lexemeSrc.Contains("LexemeDef(string conceptId, string form, string wordClass, List<string> alternateForms)"),
            "D210: LexemeDef carries alternateForms with backward-compatible constructors"); _wiring++;
        string contentIndex = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/ContentDefinitionIndex.cs");
        Assert(contentIndex.Contains("parts.Length >= 4") && contentIndex.Contains("Split('|')") && contentIndex.Contains("alternateForms"),
            "D210: Lexicon.csv parser reads optional 4th alternateForms column and keeps 3-column compatibility"); _wiring++;
        string slotSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/NameSlotDef.cs");
        Assert(slotSrc.Contains("public static class NameDerivations") && slotSrc.Contains("public const string Root") && slotSrc.Contains("public const string Truncate")
            && slotSrc.Contains("public string derivation"),
            "D210: NameSlotDef declares derivation + NameDerivations none/suffix/root/truncate"); _wiring++;
        string grammarSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammar.cs");
        Assert(grammarSrc.Contains("ApplyDerivation") && grammarSrc.Contains("NormalizeRoot") && grammarSrc.Contains("AlternateFormsFor") && grammarSrc.Contains("CandidateRawValues"),
            "D210: NameGrammar implements root normalization and alternate-form derivation in generation + validation"); _wiring++;
        string personSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/PersonNaming.cs");
        Assert(personSrc.Contains("public static void ApplyFamilyContext") && personSrc.Contains("public static bool GetDisplayStyle")
            && personSrc.Contains("attempt < 8"),
            "D210: PersonNaming exposes family context, display style and bounded retry"); _wiring++;
        string charDataSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/CharacterData.cs");
        Assert(charDataSrc.Contains("nameFamilyFirst") && charDataSrc.Contains("nameDisplaySeparator") && charDataSrc.Contains("family + (nameDisplaySeparator ?? string.Empty) + given"),
            "D210: CharacterData.fullName composes family-first display without changing stored names"); _wiring++;
        string managerSrc = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CharacterManager.cs");
        Assert(managerSrc.Contains("private string GenerateName(int cultureId, int type, int faithId, int fatherId, int motherId, string selfFamily, string fallbackName)")
            && managerSrc.Contains("private NameGrammarContext BuildNameContext(int faithId, int fatherId, int motherId, string selfFamily)")
            && managerSrc.Contains("PersonNaming.ApplyFamilyContext")
            && managerSrc.Contains("ApplyDisplayNameStyle(characterData3, cultureId, isMale)")
            && managerSrc.Contains("GenerateName(cultureId, 2, faithId, fatherId, motherId, character.lastName, character.lastName)"),
            "D210: CharacterManager wires parents/siblings into birth naming and applies display style"); _wiring++;
        string testSrc = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
        Assert(testSrc.Contains("DerivedNameSlots_SupportRootAndTruncate_FromLexiconAlternateForms")
            && testSrc.Contains("FamilyContext_FeedsPatronymic_AndSiblingNamesAreAvoided")
            && testSrc.Contains("DisplayStyle_AndFullName_RespectSurnameFirstLanguages"),
            "D210: EditMode tests cover derivation, family context and surname-first display"); _wiring++;
        string lexCsv = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/Laethis/Lexicon.csv");
        string[] lexLines = lexCsv.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        Assert(lexLines[0].Trim() == "conceptId,form,wordClass,alternateForms" && lexLines.Length == 85,
            "D211: Laethis Lexicon.csv has optional alternateForms header and 84 entries, got " + (lexLines.Length - 1));
        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
    }

    private static void NonPersonNamingChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? Directory.GetCurrentDirectory();
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");
        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
        SemanticConceptCatalog.Initialize(streaming);
        NameFormatArchetypeCatalog.Initialize(streaming);
        Assert(NameFormatArchetypeCatalog.Count == 16, "D211: archetype library has 16 archetypes (14 person + settlement + goods)");
        Assert(NameFormatArchetypeCatalog.Contains("settlement.lexeme_suffix") && NameFormatArchetypeCatalog.Contains("goods.lexeme_origin"),
            "D211: settlement and goods archetypes exist");

        LanguageDef laethis = BuildLaethisLanguage(root);
        Assert(laethis.lexicon.Count == 84, "D211: Laethis lexicon covers prior 41 + 43 goods forms");
        NameFormatDef goodsFormat = FindNameFormat(laethis, "laethis.goods.generic");
        NameFormatDef settlementFormat = FindNameFormat(laethis, "laethis.settlement.generic");
        Assert(goodsFormat != null && goodsFormat.scope == NamingScopes.Goods && goodsFormat.archetypeId == "goods.lexeme_origin",
            "D211: Laethis ships a goods scope format bound to goods archetype");
        Assert(settlementFormat != null && settlementFormat.scope == NamingScopes.Settlement && settlementFormat.archetypeId == "settlement.lexeme_suffix",
            "D211: Laethis ships a settlement scope format bound to settlement archetype");
        List<string> formatErrors = NameGrammar.ValidateFormat(goodsFormat, laethis);
        Assert(formatErrors.Count == 0, "D211: goods format validates: " + string.Join("; ", formatErrors));
        formatErrors = NameGrammar.ValidateFormat(settlementFormat, laethis);
        Assert(formatErrors.Count == 0, "D211: settlement format validates: " + string.Join("; ", formatErrors));
        Assert(NameFormatArchetypeCatalog.Matches("goods.lexeme_origin", goodsFormat), "D211: goods format conforms to its archetype");
        Assert(NameFormatArchetypeCatalog.Matches("settlement.lexeme_suffix", settlementFormat), "D211: settlement format conforms to its archetype");

        List<SemanticConceptDef> goodsConcepts = SemanticConceptCatalog.GetByScope(NamingScopes.Goods);
        Assert(goodsConcepts.Count == 53, "D211: goods naming scope still has 53 concepts");
        foreach (SemanticConceptDef concept in goodsConcepts)
        {
            List<string> errors;
            string name = GoodsNaming.Generate(laethis, concept.conceptId, new Random(202611), out errors);
            Assert(errors.Count == 0 && name.Length > 0, "D211: goods concept generates a valid name: " + concept.conceptId + " :: " + string.Join("; ", errors));
            string withOrigin = GoodsNaming.Generate(laethis, concept.conceptId, new Random(202611), out errors, "Karnhold");
            Assert(errors.Count == 0 && withOrigin == name + " Karnhold", "D211: goods name + optional origin: " + concept.conceptId + " got " + withOrigin);
        }
        List<string> badErrors;
        Assert(GoodsNaming.Generate(laethis, "nature.landform.mountain", new Random(1), out badErrors) == string.Empty && badErrors.Count > 0,
            "D211: non-goods concept rejected by GoodsNaming");
        Assert(GoodsNaming.Generate(laethis, "economy.metal.gold", new Random(1), out badErrors, "X") == "Aur X",
            "D211: gold concept uses lexicon form Aur plus origin");

        NameGrammarContext settlementCtx = new NameGrammarContext { language = laethis, placeSuffixSemantic = "home" };
        List<string> settlementErrors;
        string settle1 = NameGrammar.Generate(NamingScopes.Settlement, laethis, settlementCtx, new Random(77), out settlementErrors);
        Assert(settlementErrors.Count == 0 && settle1.EndsWith("stead", StringComparison.Ordinal),
            "D211: settlement name uses semantic scope + place suffix word: " + settle1 + " :: " + string.Join("; ", settlementErrors));
        string settle2 = NameGrammar.Generate(NamingScopes.Settlement, laethis, settlementCtx, new Random(77), out settlementErrors);
        Assert(settle1 == settle2, "D211: settlement naming is deterministic by rng");
        settlementCtx.placeSuffixSemantic = "city";
        string city = NameGrammar.Generate(NamingScopes.Settlement, laethis, settlementCtx, new Random(77), out settlementErrors);
        Assert(settlementErrors.Count == 0 && city.EndsWith("hold", StringComparison.Ordinal), "D211: city suffix semantic resolves to hold: " + city);
        settlementCtx.placeSuffixSemantic = "nonesuch";
        NameGrammar.Generate(NamingScopes.Settlement, laethis, settlementCtx, new Random(77), out settlementErrors);
        Assert(settlementErrors.Count > 0, "D211: unknown place suffix semantic fails loudly");

        string anchorSrc = Read(root, "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Anchor/AnchorGenerator.cs");
        Assert(!anchorSrc.Contains("private string GenerateName("), "D211: AnchorGenerator no longer owns a hardcoded GenerateName");
        foreach (string oldLiteral in new[] { "\"山\"", "\"海\"", "\"原\"", "\"润\"", "\"干\"", "\"丰\"", "\"寨\"", "\"营\"", "\"城\"", "\"村\"" })
        {
            Assert(!anchorSrc.Contains(oldLiteral), "D211: old hardcoded settlement name literal removed: " + oldLiteral);
        }
        Assert(anchorSrc.Contains("public Func<TileData, SiteMode, SettlementForm, string> NameResolver;")
            && anchorSrc.Contains("NameResolver(reference, mode, type)"), "D211: AnchorGenerator accepts injected name resolver");
        string worldGen = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Generation.cs");
        Assert(worldGen.Contains("anchorGenerator.NameResolver = GenerateInitialSettlementName;")
            && worldGen.Contains("NameGrammar.Generate(NamingScopes.Settlement, language, ctx, rng, out errors)"),
            "D211: GameWorld injects NameGrammar-backed settlement naming");
        string dynamicGoods = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Economy/DynamicGoodsRegistry.cs");
        Assert(dynamicGoods.Contains("GoodsNaming.Generate(language, semanticConceptId, namingRng, out namingErrors, originName)")
            && dynamicGoods.Contains("LanguageDef language = null, string semanticConceptId = null, string originName = null"),
            "D211: DynamicGoodsRegistry routes optional language naming through GoodsNaming consumer");
        string catalogSrc = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/NameFormatArchetypeCatalog.cs");
        Assert(catalogSrc.Contains("LoadFile(ContentPaths.ModsPath(streamingAssetsRoot, RelativePath), true)")
            && catalogSrc.Contains("[NameFormatArchetypeCatalog] Mod 覆盖原型 "),
            "D211: mod archetype overrides emit warning");
        string testSrc = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
        Assert(testSrc.Contains("GoodsNaming_AllGoodsConcepts_GenerateValidNames_WithOptionalOrigin")
            && testSrc.Contains("SettlementFormat_GeneratesViaSemanticScopeAndPlaceSuffix"),
            "D211: EditMode tests cover goods and settlement non-person naming"); _wiring++;
        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
    }

    private static void MultiLanguageModSaveChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? Directory.GetCurrentDirectory();
        string streaming = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets");
        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
        SemanticConceptCatalog.Initialize(streaming);
        NameFormatArchetypeCatalog.Initialize(streaming);

        string[] languageDirs = Directory.GetDirectories(Path.Combine(streaming, "Base/Language"));
        Assert(languageDirs.Length == 3, "D212: base ships exactly three language packs (Laethis + Palimar + Solenne), got " + languageDirs.Length);
        foreach (string requiredDir in new[] { "Laethis", "Palimar", "Solenne" })
        {
            Assert(Directory.Exists(Path.Combine(streaming, "Base/Language", requiredDir)), "D212: language pack directory exists: " + requiredDir);
        }

        List<string> titleIds = new List<string>();
        using (JsonDocument titleDoc = JsonDocument.Parse(Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Title/Titles.json")))
        {
            foreach (JsonElement entry in titleDoc.RootElement.GetProperty("titles").EnumerateArray())
            {
                string id = entry.GetProperty("titleId").GetString() ?? "";
                Assert(id.Length > 0 && !titleIds.Contains(id), "D212: title id unique: " + id);
                titleIds.Add(id);
            }
        }
        Assert(titleIds.Count == 15, "D212: Titles.json still defines 15 titles, got " + titleIds.Count);

        LanguageDef[] languages =
        {
            BuildLanguagePack(root, "Laethis", "laethis_lang"),
            BuildLanguagePack(root, "Palimar", "palimar_lang"),
            BuildLanguagePack(root, "Solenne", "solenne_lang")
        };
        foreach (LanguageDef language in languages)
        {
            Assert(language.lexicon.Count == 84, "D212: language pack lexicon covers the 84 shared concepts: " + language.languageId + " rows=" + language.lexicon.Count);
            HashSet<string> conceptIds = new HashSet<string>();
            HashSet<string> lexiconForms = new HashSet<string>();
            for (int i = 0; i < language.lexicon.Count; i++)
            {
                LexemeDef lexeme = language.lexicon[i];
                Assert(SemanticConceptCatalog.Contains(lexeme.conceptId), "D212: lexicon concept exists: " + language.languageId + " → " + lexeme.conceptId);
                Assert(conceptIds.Add(lexeme.conceptId), "D212: lexicon has one form per concept: " + language.languageId + " → " + lexeme.conceptId);
                Assert(!string.IsNullOrEmpty(lexeme.form) && lexiconForms.Add(lexeme.form), "D212: lexicon forms are non-empty and unique: " + language.languageId + " → " + lexeme.form);
            }
            Assert(language.nameFormats.Count == 4, "D212: each pack ships male + female + settlement + goods formats: " + language.languageId);
            foreach (NameFormatDef format in language.nameFormats)
            {
                List<string> formatErrors = NameGrammar.ValidateFormat(format, language);
                Assert(formatErrors.Count == 0, "D212: format validates: " + format.formatId + " :: " + string.Join("; ", formatErrors));
                Assert(!string.IsNullOrEmpty(format.archetypeId) && NameFormatArchetypeCatalog.Matches(format.archetypeId, format),
                    "D212: format conforms to a declared archetype: " + format.formatId + " → " + format.archetypeId);
            }
            Assert(language.titleForms != null && language.titleForms.Count == 15, "D212: language carries all 15 title forms: " + language.languageId + " got " + (language.titleForms == null ? 0 : language.titleForms.Count));
            HashSet<string> titleIdsSeen = new HashSet<string>();
            HashSet<string> titleWordsSeen = new HashSet<string>();
            for (int i = 0; i < language.titleForms.Count; i++)
            {
                TitleFormDef form = language.titleForms[i];
                Assert(form != null && titleIds.Contains(form.titleId), "D212: title form points to a real title: " + language.languageId + " → " + (form == null ? "<null>" : form.titleId));
                Assert(titleIdsSeen.Add(form.titleId), "D212: title form id unique per language: " + language.languageId + " → " + form.titleId);
                Assert(!string.IsNullOrEmpty(form.word) && form.word.Length <= 24 && form.word.IndexOfAny(new[] { ' ', '\t' }) < 0,
                    "D212: title word is a single non-empty token: " + language.languageId + " → " + form.titleId + " = " + form.word);
                Assert(titleWordsSeen.Add(form.word), "D212: title words are distinct within a language: " + language.languageId + " → " + form.word);
                Assert(TitleNaming.FindTitleWord(language, form.titleId) == form.word, "D212: TitleNaming reads the language title form: " + language.languageId + " → " + form.titleId);
            }
            Assert(titleIdsSeen.Count == titleIds.Count, "D212: language covers every title id: " + language.languageId);
            Assert(!string.IsNullOrEmpty(language.titlePattern) && language.titlePattern.Contains("{title}") && language.titlePattern.Contains("{base}"),
                "D212: language declares a ruler title pattern with {title} and {base}: " + language.languageId);

            foreach (SemanticConceptDef goods in SemanticConceptCatalog.GetByScope(NamingScopes.Goods))
            {
                List<string> errors;
                string goodsName = GoodsNaming.Generate(language, goods.conceptId, new Random(212), out errors);
                Assert(errors.Count == 0 && goodsName.Length > 0, "D212: goods concept names in " + language.languageId + ": " + goods.conceptId + " :: " + string.Join("; ", errors));
            }
            string homeWord = FindPlaceSuffix(language, "home");
            Assert(!string.IsNullOrEmpty(homeWord), "D212: home place suffix present: " + language.languageId);
            var settlementCtx = new NameGrammarContext { language = language, placeSuffixSemantic = "home" };
            List<string> settlementErrors;
            string settlement = NameGrammar.Generate(NamingScopes.Settlement, language, settlementCtx, new Random(212), out settlementErrors);
            Assert(settlementErrors.Count == 0 && settlement.EndsWith(homeWord, StringComparison.Ordinal),
                "D212: settlement names use the language place suffix: " + language.languageId + " → " + settlement + " :: " + string.Join("; ", settlementErrors));

            Assert(PersonNaming.HasPersonFormat(language), "D212: language ships usable person formats: " + language.languageId);
            string malePart = PersonNaming.GenerateNamePart(language, 0, 212, 1, 7);
            string femalePart = PersonNaming.GenerateNamePart(language, 1, 212, 1, 8);
            Assert(!string.IsNullOrEmpty(malePart) && !string.IsNullOrEmpty(femalePart), "D212: person naming consumer generates given names: " + language.languageId);
            Assert(PersonNaming.GetDisplayStyle(language, true, out bool familyFirst, out string displaySeparator), "D212: display style resolves: " + language.languageId);
            Assert(displaySeparator == " ", "D212: display separator is a single space: " + language.languageId);
            if (language.languageId == "solenne_lang")
            {
                Assert(familyFirst, "D212: Solenne uses family-first display");
            }
            else
            {
                Assert(!familyFirst, "D212: Laethis/Palimar use given-first display: " + language.languageId);
            }
        }

        LanguageDef laethis = languages[0];
        LanguageDef palimar = languages[1];
        LanguageDef solenne = languages[2];
        Assert(TitleNaming.FindTitleWord(laethis, "title_king") == "Rik", "D212: Laethis keeps Rik for king");
        Assert(TitleNaming.FindTitleWord(palimar, "title_king") == "Ariki", "D212: Palimar title word");
        Assert(TitleNaming.FindTitleWord(solenne, "title_emperor") == "Imperator", "D212: Solenne title word");
        Assert(TitleNaming.ComposeRulerTitle("X", "title_king", "王", laethis) == "Rik X", "D212: Laethis title pattern composes title-first");
        Assert(TitleNaming.ComposeRulerTitle("X", "title_king", "王", palimar) == "Ariki X", "D212: Palimar title pattern composes title-first");
        Assert(TitleNaming.ComposeRulerTitle("X", "title_emperor", "皇帝", solenne) == "X Imperator", "D212: Solenne title pattern composes base-first");
        Assert(TitleNaming.ComposeRulerTitle("X", "title_missing_form", "王", laethis) == "王 X", "D212: missing title form still falls back to canonical word with language pattern");

        // ── Mod 语义覆盖合并：临时拼 Base + Mods 两层，验证按 conceptId 覆盖与追加 ──
        string tempRoot = Path.Combine(Path.GetTempPath(), "myriad_mod_merge_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(tempRoot, "Base/Language"));
        Directory.CreateDirectory(Path.Combine(tempRoot, "Mods/Language"));
        string sampleMod = Path.Combine(root, "docs/plan-v3/examples/mods/Language/SemanticConcepts.json");
        Assert(File.Exists(sampleMod), "D212: semantic mod merge example ships in docs");
        File.Copy(Path.Combine(streaming, "Base/Language/SemanticConcepts.json"), Path.Combine(tempRoot, "Base/Language/SemanticConcepts.json"));
        File.Copy(sampleMod, Path.Combine(tempRoot, "Mods/Language/SemanticConcepts.json"));
        try
        {
            SemanticConceptCatalog.Initialize(tempRoot);
            Assert(SemanticConceptCatalog.Count == 294, "D212: mod merge keeps 293 base concepts and adds one: " + SemanticConceptCatalog.Count);
            SemanticConceptDef mergedGreat;
            Assert(SemanticConceptCatalog.TryGet("quality.great", out mergedGreat) && mergedGreat.gloss.Contains("Mod 合并示例"),
                "D212: mod override wins by conceptId for quality.great");
            SemanticConceptDef addedSerenity;
            Assert(SemanticConceptCatalog.TryGet("quality.serenity", out addedSerenity) && !SemanticConceptCatalog.IsNameable("quality.serenity")
                && addedSerenity.nameScopes.Count == 0 && addedSerenity.nameWeight == 0,
                "D212: mod-added concept is readable and stays outside the naming space");
            int nameableCount = 0;
            foreach (SemanticConceptDef def in SemanticConceptCatalog.All) { if (def.IsNameable) nameableCount++; }
            Assert(nameableCount == 86, "D212: mod merge leaves the 86 nameable concepts unchanged, got " + nameableCount);
        }
        finally
        {
            SemanticConceptCatalog.Reset();
            SemanticConceptCatalog.Initialize(streaming);
            try { Directory.Delete(tempRoot, true); } catch { }
        }

        // ── 旧存档姓名迁移：显示字段持久化 + 文档 ──
        string saveData = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/CharacterSaveData.cs");
        Assert(saveData.Contains("public bool nameFamilyFirst;") && saveData.Contains("public string nameDisplaySeparator = \" \";"),
            "D212: CharacterSaveData persists nameFamilyFirst and nameDisplaySeparator with legacy defaults");
        Assert(saveData.Contains("nameFamilyFirst = c.nameFamilyFirst") && saveData.Contains("nameDisplaySeparator = c.nameDisplaySeparator ?? \" \""),
            "D212: CharacterSaveData captures display style from runtime");
        Assert(saveData.Contains("nameFamilyFirst = nameFamilyFirst") && saveData.Contains("nameDisplaySeparator = this.nameDisplaySeparator ?? \" \""),
            "D212: CharacterSaveData restores display style with legacy defaults");
        string charData = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/CharacterData.cs");
        Assert(charData.Contains("public bool nameFamilyFirst;") && charData.Contains("public string nameDisplaySeparator = \" \"")
            && charData.Contains("if (nameFamilyFirst)"), "D212: CharacterData keeps stored names and only switches display order");
        string migrationDoc = Read(root, "docs/plan-v3/NAME_SAVE_MIGRATION.md");
        Assert(migrationDoc.Contains("不重命名") && migrationDoc.Contains("nameFamilyFirst") && migrationDoc.Contains("nameDisplaySeparator") && migrationDoc.Contains("firstName"),
            "D212: old-save name migration strategy is documented (no rename, display fields defaulted)");
        string modDoc = Read(root, "docs/plan-v3/MOD_SEMANTICS_MERGE.md");
        Assert(modDoc.Contains("examples/mods/Language/SemanticConcepts.json") && modDoc.Contains("conceptId") && modDoc.Contains("只有覆盖与追加"),
            "D212: semantic mod merge schema and example are documented");
        string namingTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
        Assert(namingTests.Contains("MultiLanguagePacks_LoadAndCompleteTitleForms") && namingTests.Contains("ModSemanticOverlay_MergesByConceptId"),
            "D212: EditMode tests cover language packs, title forms and semantic mod merge"); _wiring++;

        SemanticConceptCatalog.Reset();
        NameFormatArchetypeCatalog.Reset();
    }

    private static LanguageDef BuildLanguagePack(string root, string directoryName, string expectedLanguageId)
    {
        string dir = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets/Base/Language", directoryName);
        var language = new LanguageDef { languageId = expectedLanguageId };
        ReadNamePool(Path.Combine(dir, "CharacterFirstNames_Male.csv"), language.maleNames);
        ReadNamePool(Path.Combine(dir, "CharacterFirstNames_Female.csv"), language.femaleNames);
        ReadNamePool(Path.Combine(dir, "CharacterLastNames.csv"), language.familyNames);
        ReadNamePool(Path.Combine(dir, "CityNames.csv"), language.cityNames);
        foreach (string line in File.ReadAllLines(Path.Combine(dir, "Lexicon.csv")))
        {
            string text = line.Trim();
            if (text.Length == 0 || text.StartsWith("#"))
            {
                continue;
            }
            string[] parts = text.Split(',');
            if (parts.Length < 2)
            {
                continue;
            }
            string conceptId = parts[0].Trim();
            string form = parts[1].Trim();
            if (conceptId == "conceptId" || conceptId.Length == 0 || form.Length == 0)
            {
                continue;
            }
            var lexeme = new LexemeDef(conceptId, form, parts.Length >= 3 ? parts[2].Trim() : "noun");
            if (parts.Length >= 4)
            {
                foreach (string alternate in parts[3].Split('|'))
                {
                    string alt = alternate.Trim();
                    if (alt.Length > 0)
                    {
                        lexeme.alternateForms.Add(alt);
                    }
                }
            }
            language.lexicon.Add(lexeme);
        }
        var options = new JsonSerializerOptions { IncludeFields = true };
        LanguageFile langFile = JsonSerializer.Deserialize<LanguageFile>(File.ReadAllText(Path.Combine(dir, "Language.json")), options);
        if (langFile != null)
        {
            language.titlePattern = langFile.titlePattern ?? "";
            if (langFile.placeSuffixes != null)
            {
                for (int i = 0; i < langFile.placeSuffixes.Count; i++)
                {
                    PlaceSuffixDef suffix = langFile.placeSuffixes[i];
                    if (suffix != null && !string.IsNullOrEmpty(suffix.semantic) && !string.IsNullOrEmpty(suffix.word))
                    {
                        language.placeSuffixes.Add(new PlaceSuffixDef { semantic = suffix.semantic, word = suffix.word });
                    }
                }
            }
            if (langFile.titleForms != null)
            {
                for (int i = 0; i < langFile.titleForms.Count; i++)
                {
                    TitleFormDef form = langFile.titleForms[i];
                    if (form != null && !string.IsNullOrEmpty(form.titleId) && !string.IsNullOrEmpty(form.word))
                    {
                        language.titleForms.Add(new TitleFormDef { titleId = form.titleId, word = form.word });
                    }
                }
            }
        }
        NameFormatsFile wrapper = JsonSerializer.Deserialize<NameFormatsFile>(File.ReadAllText(Path.Combine(dir, "NameFormats.json")), options);
        if (wrapper != null && wrapper.formats != null)
        {
            for (int i = 0; i < wrapper.formats.Count; i++)
            {
                if (wrapper.formats[i] != null && !string.IsNullOrEmpty(wrapper.formats[i].formatId))
                {
                    language.nameFormats.Add(wrapper.formats[i]);
                }
            }
        }
        return language;
    }

    private static void RunWiringChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string economy = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/EconomyManager.cs");
        string invalidate = Between(economy, "public void InvalidateCropYieldCache()", "private void RefreshCropYieldCache()");
        Assert(invalidate.Contains("_cropYieldPrimed = false") && invalidate.Contains("_cropYieldCursor = 0"),
            "cache invalidation resets both full-prime state and rolling cursor"); _wiring++;
        string simulation = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
        string calculate = Between(simulation, "public void CalculateClimate()", "public void RecalculateHydrology()");
        Assert(calculate.Contains("_economyManager?.InvalidateCropYieldCache()"),
            "GameWorld annual climate entry invokes the real economy invalidator"); _wiring++;
        string tests = Read(root, "MyriadCreation/Assets/Tests/EditMode/AgricultureYieldTests.cs");
        Assert(tests.Contains("ClimateInvalidation_RecomputesRollingCropCacheBeforeNextProduction")
            && tests.Contains("AgricultureAssets_RequireRealFacilitiesAndCompletedBuildings"),
            "Unity test source covers rolling cache invalidation and real agriculture assets"); _wiring++;
        string assets = Between(economy, "public float GetAgricultureAssetMultiplier(int tileIndex)",
            "public void InvalidateCropYieldCache()");
        Assert(assets.Contains("Buildings.GetBuildingsAtTile(tileIndex)")
            && assets.Contains("building.isComplete") && !assets.Contains("buildingLevels"),
            "agriculture assets use completed concrete buildings rather than category tier"); _wiring++;
        Assert(assets.Contains("AgricultureProductionFactors.CanSupportIrrigation(tile)")
            && assets.Contains("AgricultureProductionFactors.IrrigationCanalsInnovationId")
            && assets.Contains("irrigationTerrain && irrigationUnlocked"),
            "canal asset effects require terrain, completion and the current realm's real innovation"); _wiring++;
        Assert(assets.Contains("AgricultureProductionFactors.CanSupportTerracing(tile)")
            && assets.Contains("AgricultureProductionFactors.TerracingInnovationId")
            && assets.Contains("terracingTerrain && terracingUnlocked")
            && assets.Contains("farmFacilities, manorFacilities, farmBuildings, irrigationBuildings, terracedFarmBuildings"),
            "terracing requires current-realm innovation, real terrain and completed farms in the same asset chain"); _wiring++;
        string yieldSource = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/AgricultureYield.cs");
        Assert(yieldSource.Contains("int irrigationBuildings, int terracedFarmBuildings = 0")
            && yieldSource.Contains("Mathf.Max(0, terracedFarmBuildings) * TerracedFarmBuildingBonus"),
            "the optional fifth asset count preserves existing four-argument callers and adds one bounded increment"); _wiring++;
        string buildingSystem = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/BuildingSystem.cs");
        string canBuild = Between(buildingSystem, "public bool CanBuildBuilding", "private bool HasInnovationGate");
        Assert(canBuild.Contains("buildingId == AgricultureYield.IrrigationBuildingId")
            && canBuild.Contains("AgricultureProductionFactors.CanSupportIrrigation(_tiles[tileIndex])"),
            "the existing construction gate rejects canals without suitable real terrain and water"); _wiring++;
        string complete = Between(buildingSystem, "private bool OnBuildingComplete", "private bool CompleteStorageEntity");
        string demolish = Between(buildingSystem, "public bool DemolishBuilding", "private void RecalculateBuildingLevel");
        Assert(complete.Contains("def.category == BuildingCategory.Agriculture")
            && complete.Contains("InvalidateCropYieldCache()")
            && demolish.Contains("completed.category == BuildingCategory.Agriculture")
            && demolish.Contains("InvalidateCropYieldCache()"),
            "agricultural completion and demolition both invalidate the existing crop cache"); _wiring++;
        string core = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(core.Contains("_economyManager.Buildings = _buildingSystem;"),
            "GameWorld injects the real BuildingSystem into agriculture production"); _wiring++;
        string entities = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.SettlementEntities.cs");
        string create = Between(entities, "public bool TryCreateIndependentEstate", "public void ReconcileOrganizations()");
        Assert(create.Contains("settlements[anchorId] = settlement;")
            && create.Contains("_economyManager?.InvalidateCropYieldCache();")
            && create.IndexOf("settlements[anchorId] = settlement;", StringComparison.Ordinal)
                < create.IndexOf("_economyManager?.InvalidateCropYieldCache();", StringComparison.Ordinal),
            "successful independent estate creation invalidates agriculture after the real entity is registered"); _wiring++;

        string pathfinding = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/TradeRoutePathfinding.cs");
        Assert(pathfinding.Contains("BarrierSystem.CalculateBaseMovementCost")
            && pathfinding.Contains("RiverNavigability.IsBoatPassable"),
            "route pathfinding consumes real terrain costs and navigability"); _wiring++;
        string ensure = Between(economy, "public int EnsureTradeRoutes()", "/// <summary>水运容量");
        Assert(ensure.Contains("RepairTradeRoutePaths()") && ensure.Contains("TradeRoutePathfinding.TryFindPath")
            && !ensure.Contains("new List<int> { origin.centerTileIndex, target.centerTileIndex }"),
            "new and legacy routes both use the real pathfinder without endpoint-only creation"); _wiring++;
        string caravan = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Caravan.cs");
        Assert(caravan.Contains("route.nodeTileIndices.Count == 0")
            && caravan.Contains("route.currentEfficiency <= 0f"),
            "caravan movement rejects empty or inactive paths"); _wiring++;
        string routeTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/EconomyConservationTests.cs");
        Assert(routeTests.Contains("TradeRoutePathfinding_DetoursAroundImpassableAndRejectsIsolatedTarget")
            && routeTests.Contains("TradeRoutePathfinding_WaterPathHasRealNodes")
            && routeTests.Contains("EnsureTradeRoutes_RepairsLegacyPathWithoutResettingCaravan"),
            "Unity test source covers detours, real water nodes and legacy caravan preservation"); _wiring++;

        string transport = Between(economy, "public float GetAgricultureTransportMultiplier(int tileIndex)",
            "public void InvalidateCropYieldCache()");
        Assert(transport.Contains("TradeRoutePathfinding.TryFindPath")
            && transport.Contains("TradeRoutePathfinding.TryCalculatePathCost")
            && transport.Contains("AgricultureTransportAccessibility.Multiplier"),
            "agricultural transport consumes real paths and their calculated costs"); _wiring++;
        string refresh = Between(economy, "private void RefreshCropYieldCache()", "private void ProcessConsumption");
        Assert(refresh.Contains("_cropTransportCache[i] = GetAgricultureTransportMultiplier(i)")
            && refresh.Contains("_cropTransportCache[index] = GetAgricultureTransportMultiplier(index)"),
            "full and rolling crop-cache refreshes both recalculate transport accessibility"); _wiring++;
        Assert(economy.Contains("cachedYield > 0f && transport > 0f")
            && economy.Contains("GetAgricultureInnovationMultiplier(")
            && economy.Contains("tile, toolCoverage, draftAnimalCoverage) * transport"),
            "unreachable farms neither wear shared tools nor deliver regional food"); _wiring++;
        Assert(calculate.Contains("RecalculatePassability()")
            && calculate.Contains("BarrierSystem.CalculatePassability") == false
            && simulation.Contains("BarrierSystem.CalculatePassability(tiles, mapWidth"),
            "annual climate finalization recalculates real passability through the shared world entry"); _wiring++;
        Assert(core.Contains("ClimateRecalculated = () =>")
            && core.Contains("RecalculatePassability();")
            && core.Contains("_economyManager?.InvalidateCropYieldCache();"),
            "full and incremental world-map recalculation refresh passability and crop transport"); _wiring++;
        string save = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveSystem.cs");
        string apply = Between(save, "private static void ApplyToWorld", "private static void CapturePersistentEntities");
        Assert(apply.IndexOf("world.tiles = data.tiles;", StringComparison.Ordinal) >= 0
            && apply.IndexOf("world.tiles = data.tiles;", StringComparison.Ordinal)
                < apply.IndexOf("world.RecalculatePassability();", StringComparison.Ordinal)
            && apply.Contains("world.GetEconomyManager()?.InvalidateCropYieldCache();"),
            "loaded tiles are restored before passability and agricultural transport caches are refreshed"); _wiring++;
        Assert(tests.Contains("AgricultureTransport_UsesRealPathCostAndRoads")
            && tests.Contains("AgricultureTransport_UnreachableTileDoesNotDeliverOrWearTools"),
            "Unity test source covers real path costs, roads, unreachable delivery and tool conservation"); _wiring++;
        string innovation = Between(economy, "private float GetAgricultureInnovationMultiplier", "public int EnsureTradeRoutes()");
        Assert(innovation.Contains("AgricultureProductionFactors.ThreeFieldInnovationId")
            && innovation.Contains("Innovations.HasInnovation(tile.ownerRealmId")
            && innovation.Contains("toolCoverage,"),
            "economy passes the current realm's real three-field completion into the existing production factor"); _wiring++;
        Assert(tests.Contains("ThreeFieldSystem_AddsOneIncrementAfterCropRotation"),
            "Unity test source covers crop-rotation prerequisite and one three-field increment"); _wiring++;

        Assert(economy.Contains("AgricultureProductionFactors.DraftAnimalStock(tradeCenter.inventory)")
            && economy.Contains("AgricultureProductionFactors.DraftAnimalCoverage(regionalFarmers, draftAnimalStock)")
            && innovation.Contains("AgricultureProductionFactors.HorseCollarInnovationId")
            && innovation.Contains("draftAnimalCoverage"),
            "economy shares real regional draft stock and passes current-realm collar completion into production"); _wiring++;
        string ledger = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/TreasuryLedger.cs");
        string national = Between(ledger, "private static bool TryPayNational", "\n\t}\n}");
        Assert(national.Contains("treasuryVault.Has(UnitProvisioningCost.HorseGoodsId, cost.horses)")
            && national.IndexOf("treasuryVault.Has(UnitProvisioningCost.HorseGoodsId", StringComparison.Ordinal)
                < national.IndexOf("RealmTreasury.Spend", StringComparison.Ordinal)
            && national.Contains("funding.horsesPaid = cost.horses"),
            "national payment validates horses before spending and records the paid count"); _wiring++;
        Assert(ledger.Contains("if (cost.packAnimals < 0)")
            && ledger.Contains("if (cost.horses > 0 && cost.packAnimals > 0)")
            && ledger.Contains("cost.packAnimals > 0 && !PackAnimalGoods.TryGetKind(cost.packAnimalGoodsId, out _)")
            && ledger.Contains("cost.packAnimals > 0\n\t\t\t? cost.packAnimalGoodsId : UnitProvisioningCost.InvalidGoodsId"),
            "generic requests reject negative, dual-batch and unmapped animals and retain only one actual goods id"); _wiring++;
        Assert(national.Contains("treasuryVault.Has(cost.packAnimalGoodsId, cost.packAnimals)")
            && national.IndexOf("treasuryVault.Has(cost.packAnimalGoodsId, cost.packAnimals)", StringComparison.Ordinal)
                < national.IndexOf("RealmTreasury.Spend", StringComparison.Ordinal)
            && national.Contains("treasuryVault.TrySpend(cost.packAnimalGoodsId, cost.packAnimals)")
            && national.Contains("funding.packAnimalsPaid = cost.packAnimals"),
            "national payment validates generic animals before every spend and records their actual paid count"); _wiring++;
        Assert(ledger.Split(new[] { "funding.packAnimalsPaid = cost.packAnimals;" }, StringSplitOptions.None).Length - 1 == 3,
            "national, direct-regional and personal-regional success paths all record actual generic payment"); _wiring++;
        string regionalCheck = Between(ledger, "private static bool CanPayFromRegional", "private static void SpendRegional");
        Assert(regionalCheck.Contains("tc.inventory.TryGetValue(cost.packAnimalGoodsId, out float packAnimals)")
            && regionalCheck.Contains("float.IsNaN(packAnimals) || float.IsInfinity(packAnimals)")
            && regionalCheck.Contains("packAnimals + 0.0001f < cost.packAnimals"),
            "regional payment validates the selected real animal stock and rejects non-finite or insufficient balances"); _wiring++;
        string regionalSpend = Between(ledger, "private static void SpendRegional", "private static bool TryPayNational");
        Assert(regionalSpend.Contains("tc.inventory[UnitProvisioningCost.HorseGoodsId] -= cost.horses"),
            "regional payment removes horses from the same real inventory"); _wiring++;
        Assert(regionalSpend.Contains("tc.inventory[cost.packAnimalGoodsId] -= cost.packAnimals")
            && regionalSpend.Contains("tc.inventory.Remove(cost.packAnimalGoodsId)"),
            "regional payment removes exactly the selected generic animal stock after full validation"); _wiring++;
        string provisioning = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitProvisioning.cs");
        string equip = Between(provisioning, "public static void Equip", "\n\t}\n}");
        Assert(equip.Contains("funding != null ? funding.horsesPaid : 0")
            && !equip.Contains("i < cost.horses"),
            "Equip consumes paid horse count rather than requested horse count"); _wiring++;
        Assert(equip.Contains("funding != null ? funding.packAnimalsPaid : 0")
            && equip.Contains("? funding.packAnimalGoodsId : UnitProvisioningCost.InvalidGoodsId")
            && equip.Contains("PackAnimalGoods.TryGetKind(packAnimalGoodsId, out PackAnimalKind packAnimalKind)")
            && equip.Contains("i < packAnimalsPaid")
            && !equip.Contains("i < cost.packAnimals"),
            "Equip maps only the actually paid generic batch and never uses its requested count"); _wiring++;
        Assert(ledger.Contains("bool hasPackAnimalRequests = cost.packAnimalRequests != null && cost.packAnimalRequests.Count > 0")
            && ledger.Contains("hasPackAnimalRequests && (cost.horses > 0 || cost.packAnimals > 0)")
            && ledger.Contains("HashSet<int> requestedGoods = new HashSet<int>()")
            && ledger.Contains("request == null")
            && ledger.Contains("request.count <= 0")
            && ledger.Contains("!PackAnimalGoods.TryGetKind(request.goodsId, out _)")
            && ledger.Contains("!requestedGoods.Add(request.goodsId)")
            && ledger.Contains("&& !hasPackAnimalRequests"),
            "manifest validation rejects mixed representations, null, non-positive, duplicate and unmapped entries while empty lists stay free"); _wiring++;
        Assert(national.Contains("treasuryVault.Has(request.goodsId, request.count)")
            && national.IndexOf("treasuryVault.Has(request.goodsId, request.count)", StringComparison.Ordinal)
                < national.IndexOf("RealmTreasury.Spend", StringComparison.Ordinal)
            && national.Contains("treasuryVault.TrySpend(request.goodsId, request.count)"),
            "national manifest validates every species before any spend and only then removes each real stack"); _wiring++;
        string manifestRegionalCheck = Between(ledger, "private static bool CanPayFromRegional", "private static void SpendRegional");
        Assert(manifestRegionalCheck.Contains("tc.inventory.TryGetValue(request.goodsId, out float packAnimals)")
            && manifestRegionalCheck.Contains("packAnimals + 0.0001f < request.count")
            && manifestRegionalCheck.Contains("float.IsNaN(packAnimals) || float.IsInfinity(packAnimals)")
            && regionalSpend.Contains("tc.inventory[request.goodsId] -= request.count")
            && regionalSpend.Contains("tc.inventory.Remove(request.goodsId)"),
            "regional manifest validates every selected stock and deducts each species only after full validation"); _wiring++;
        Assert(ledger.Split(new[] { "RecordPackAnimalPayments(funding, cost);" }, StringSplitOptions.None).Length - 1 == 3
            && ledger.Contains("funding.packAnimalPayments = new List<PackAnimalPayment>(cost.packAnimalRequests.Count)")
            && ledger.Contains("goodsId = request.goodsId")
            && ledger.Contains("count = request.count"),
            "all three successful payment branches copy the request into actual manifest facts"); _wiring++;
        Assert(equip.Contains("funding != null && funding.packAnimalPayments != null")
            && equip.Contains("PackAnimalPayment payment = funding.packAnimalPayments[i]")
            && equip.Contains("payment == null || payment.count <= 0")
            && equip.Contains("PackAnimalGoods.TryGetKind(payment.goodsId, out PackAnimalKind manifestKind)")
            && equip.Contains("j < payment.count")
            && !equip.Contains("cost.packAnimalRequests"),
            "Equip consumes only valid actual manifest payments and never reads the requested manifest"); _wiring++;
        string provisioningCostSource = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitProvisioningCost.cs");
        string fundingSource = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/UnitFunding.cs");
        Assert(provisioningCostSource.Contains("public class PackAnimalProvisioningRequest")
            && provisioningCostSource.Contains("public List<PackAnimalProvisioningRequest> packAnimalRequests")
            && fundingSource.Contains("public class PackAnimalPayment")
            && fundingSource.Contains("public List<PackAnimalPayment> packAnimalPayments"),
            "request and actual manifest types remain embedded in the existing provisioning files"); _wiring++;
        Assert(ledger.Contains("UsesAnimalGoods(cost, funding.foodGoodsId)")
            && ledger.Contains("UsesAnimalGoods(cost, funding.currencyGoodsId)"),
            "money, food and animal stock cannot alias into duplicate payment authorization"); _wiring++;
        string couriers = Between(simulation, "private void SpawnDecreeCouriers", "private void TickDecreeOrders");
        Assert(couriers.Contains("mounted: false")
            && couriers.IndexOf("mounted: false", StringComparison.Ordinal)
                < couriers.LastIndexOf("UnitProvisioning.TryFund", StringComparison.Ordinal),
            "failed mounted provisioning retries with real foot provisioning before failing an order"); _wiring++;
        Assert(economy.Contains("AgricultureProductionFactors.FertilizerCoverage(")
            && economy.Contains("regionalFertilizerFarmers, fertilizerStock, days")
            && economy.Contains("AgricultureProductionFactors.FertilizerMultiplier(fertilizerCoverage)"),
            "regional eligible labor shares the same real fertilizer stock and bounded coverage"); _wiring++;
        string fertilizerGate = Between(economy, "private bool HasChemicalFertilizerInnovation",
            "private float GetAgricultureInnovationMultiplier");
        Assert(fertilizerGate.Contains("Innovations != null") && fertilizerGate.Contains("tile.ownerRealmId >= 0")
            && fertilizerGate.Contains("Innovations.HasInnovation(tile.ownerRealmId")
            && fertilizerGate.Contains("AgricultureProductionFactors.ChemicalFertilizerInnovationId"),
            "fertilizer effects require the current tile realm's completed innovation"); _wiring++;
        Assert(economy.Contains("accepted / attemptedCropYield")
            && economy.Contains("AgricultureProductionFactors.FertilizerConsumption(")
            && economy.Contains("Mathf.Min(fertilizerStock, fertilizerUsed + dose)")
            && economy.Contains("tradeCenter.RemoveGoods(AgricultureProductionFactors.ChemicalFertilizerGoodsId, fertilizerUsed)"),
            "actual accepted food scales fertilizer consumption and removal never exceeds initial stock"); _wiring++;
        string recipeCatalogSource = Read(root,
            "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/RecipeCatalog.cs");
        string settlementProduction = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/SettlementProduction.cs");
        Assert(!recipeCatalogSource.Contains("input == null") && !settlementProduction.Contains("input == null"),
            "value-type RecipeIngredient inputs no longer carry uncompilable null checks"); _wiring++;
        string productionRuntime = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/SettlementProductionRuntime.cs");
        Assert(productionRuntime.Contains("_recipes[insertAt - 1].priority < recipe.priority")
            && productionRuntime.Contains("market, region, recipe.recipeId")
            && productionRuntime.Contains("BuildingSystem.CanSupportWaterMill(tile)"),
            "runtime uses stable priority, exact recipe ids and current-tile river state"); _wiring++;
        Assert(settlementProduction.Contains("ProcessRegionalRecipeCore(market, region, recipe")
            && settlementProduction.Contains("TryCraftCore(market, recipe")
            && settlementProduction.Contains("InnovationUnlockKind.Recipe, recipe.recipeId")
            && settlementProduction.Contains("!recipe.requiresRiver || hasRiver"),
            "selected recipe objects survive the whole transaction and use keyed innovation plus river gates"); _wiring++;
        Assert(canBuild.Contains("buildingId == WaterMillBuildingId")
            && canBuild.Contains("CanSupportWaterMill(_tiles[tileIndex])"),
            "the existing construction entry shares the real river gate"); _wiring++;
        Assert(!yieldSource.Contains("WaterMill") && !yieldSource.Contains("watermill")
            && !economy.Contains("watermill_wheat") && !economy.Contains("watermill_rice"),
            "water milling stays in recipe production rather than agricultural yield or crop multiplication"); _wiring++;
        string livestock = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/LivestockProduction.cs");
        string dailyTick = Between(economy, "public void DailyTick", "public int ProduceResources");
        Assert(dailyTick.IndexOf("ProcessConsumption(span);", StringComparison.Ordinal) >= 0
            && dailyTick.IndexOf("ProcessConsumption(span);", StringComparison.Ordinal)
                < dailyTick.IndexOf("ProcessLivestock(span);", StringComparison.Ordinal),
            "population consumption precedes pasture feed consumption in the real daily tick"); _wiring++;
        string livestockTick = Between(economy, "public float ProcessLivestock", "public bool TrySlaughterLivestock");
        Assert(livestockTick.Contains("LivestockProduction.ManagedCapacity")
            && livestockTick.Contains("LivestockProduction.ProcessRegion")
            && livestockTick.Contains("cattleCapacity") && livestockTick.Contains("sheepCapacity"),
            "economy routes completed pasture capacities and real regional stock into livestock production"); _wiring++;
        string slaughterGate = Between(economy, "public bool TrySlaughterLivestock", "private float GetAgricultureInnovationMultiplier");
        Assert(slaughterGate.Contains("regionId, livestockGoodsId, realmId")
            && slaughterGate.Contains("LivestockProduction.TrySlaughter(center, _goodsDefs"),
            "slaughter combines current-realm spatial capacity with the real goods transaction"); _wiring++;
        Assert(canBuild.Contains("buildingId == LivestockProduction.PastureBuildingId")
            && canBuild.Contains("LivestockProduction.CanSupportPasture(_tiles[tileIndex])"),
            "the existing construction entry rejects pasture on non-land"); _wiring++;
        Assert(livestock.Contains("center.RemoveGoods(FeedGoodsId, requestedFeed)")
            && livestock.Contains("center.AddGoodsReturningAccepted(profile.goodsId, requestedBirths)")
            && livestock.Contains("capacity - remainingStock")
            && livestock.Contains("managed < 2f || feedCoverage <= 0f"),
            "feed, deaths and births all use real stock with capacity and minimum-herd gates"); _wiring++;
        string slaughterTransaction = Between(livestock, "public static bool TrySlaughter", "\n\t}\n}");
        Assert(slaughterTransaction.Contains("center.RemoveGoods(livestockGoodsId, count)")
            && slaughterTransaction.Contains("center.AddGoodsReturningAccepted(meatGoodsId, expectedMeat)")
            && slaughterTransaction.Contains("!goodsDefs.ContainsKey(livestock.slaughterGoodsId)")
            && slaughterTransaction.Contains("center.inventory[livestockGoodsId] = rawLivestockBefore")
            && slaughterTransaction.Contains("center.inventory[meatGoodsId] = meatBefore"),
            "slaughter removes real livestock and restores both exact sides on capacity failure"); _wiring++;
        string transportUnit = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/TransportUnit.cs");
        string packAnimalGoods = Read(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/PackAnimalGoods.cs");
        Assert(packAnimalGoods.Contains("public static bool TryGetGoodsId(PackAnimalKind kind, out int goodsId)")
            && packAnimalGoods.Contains("case PackAnimalKind.Horse:")
            && packAnimalGoods.Contains("case PackAnimalKind.Ox:")
            && packAnimalGoods.Contains("case PackAnimalKind.Llama:")
            && packAnimalGoods.Contains("goodsId = -1;"),
            "the reverse animal-goods map covers concrete species and rejects unmapped values"); _wiring++;
        string regionalLoad = Between(transportUnit, "public bool TryLoadAnimalFromRegion", "public bool TryUnloadAnimalToRegion");
        Assert(regionalLoad.Contains("animals == null"),
            "regional loading validates the destination animal list before removing real stock"); _wiring++;
        Assert(regionalLoad.Contains("PackAnimalGoods.TryGetKind")
            && regionalLoad.Contains("region.RemoveGoods(goodsId, count)")
            && regionalLoad.IndexOf("region.RemoveGoods(goodsId, count)", StringComparison.Ordinal)
                < regionalLoad.IndexOf("animals.Add(kind)", StringComparison.Ordinal)
            && !regionalLoad.Contains("AddCargo"),
            "regional loading transfers mapped animals without creating a cargo copy"); _wiring++;
        string regionalUnload = Between(transportUnit, "public bool TryUnloadAnimalToRegion", "public float ManagementBurden");
        Assert(regionalUnload.Contains("PackAnimalGoods.TryGetGoodsId")
            && regionalUnload.Contains("owned < count")
            && regionalUnload.Contains("region.GetCapacityLeftForGoods(goodsId)")
            && regionalUnload.Contains("region.AddGoodsReturningAccepted(goodsId, count)")
            && !regionalUnload.Contains("AddCargo"),
            "regional unloading checks real ownership and whole-batch capacity before using real stock"); _wiring++;
        Assert(regionalUnload.Contains("if (hadStockKey) region.inventory[goodsId] = stockBefore")
            && regionalUnload.Contains("else region.inventory.Remove(goodsId)")
            && regionalUnload.IndexOf("region.AddGoodsReturningAccepted(goodsId, count)", StringComparison.Ordinal)
                < regionalUnload.IndexOf("animals.Remove(kind)", StringComparison.Ordinal),
            "failed acceptance restores the exact inventory key and animals are removed only after success"); _wiring++;
        string transportTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/TransportUnitTests.cs");
        Assert(transportTests.Contains("AnimalGoods_ReverseMappingIsExactAndRejectsExotic")
            && transportTests.Contains("RegionalUnloading_RoundTripConservesStockAndAnimalOrder")
            && transportTests.Contains("RegionalUnloading_CapacityAndInvalidInputAreAtomic")
            && transportTests.Contains("RegionalLoading_NullAnimalListDoesNotRemoveRegionalStock"),
            "Unity test source covers inverse maps, round trips, order, capacities and invalid stock"); _wiring++;
        Assert(!livestock.Contains("AgricultureYield") && !livestock.Contains("Fertilizer")
            && !livestock.Contains("ProcessShelfLife"),
            "livestock lifecycle stays outside crop yield, fertilizer and shelf-life multipliers"); _wiring++;
        string facilityTypes = Read(root,
            "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Settlement/FacilityType.cs");
        Assert(!facilityTypes.Contains("Pasture"),
            "pasture is hosted by the real building system rather than a parallel facility type"); _wiring++;

        string constants = Read(root, "MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Constants/GameConstants.cs");
        Assert(constants.Contains("public const int SaveVersion = 19;"),
            "multi-species pack-animal provisioning keeps SaveVersion 19"); _wiring++;
        string contentIndex = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/ContentDefinitionIndex.cs");
        Assert(contentIndex.Contains("PackLexicon(def.lexicon") && contentIndex.Contains("LoadNameFormats(def.nameFormats"),
            "language loading packs Lexicon.csv and NameFormats.json into LanguageDef"); _wiring++;
        string contentRegistry = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Modding/ContentRegistry.cs");
        Assert(contentRegistry.Contains("SemanticConceptCatalog.Initialize(streamingAssetsPath)")
            && contentRegistry.Contains("SemanticConceptCatalog.Reset()"),
            "ContentRegistry initializes and resets the semantic catalog together with the rest of the content"); _wiring++;
        string namingTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/NamingGrammarTests.cs");
        Assert(namingTests.Contains("SemanticConceptCatalog_LoadsWithResolvableParentsAndAnchors")
            && namingTests.Contains("LexiconSource_MustStayInsideNamingSpace")
            && namingTests.Contains("ChineseStyle_TabooCharactersAndSiblingDuplicationRejected")
            && namingTests.Contains("ArabicNasabChain_AllowsBoundedRepetition")
            && namingTests.Contains("SpanishTwoFamilySlots_BothParentsMustMatch"),
            "Unity EditMode tests cover the semantic catalog, naming grammar styles and the naming-space guard"); _wiring++;
        string languageDefSource = Read(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/LanguageDef.cs");
        Assert(languageDefSource.Contains("public List<LexemeDef> lexicon") && languageDefSource.Contains("public List<NameFormatDef> nameFormats"),
            "LanguageDef carries lexicon and nameFormats as additive defaulted fields"); _wiring++;
        string grammarSource = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Generation/NameGrammar.cs");
        Assert(grammarSource.Contains("SemanticConceptCatalog.IsNameable(arg)"),
            "name grammar refuses lexemes outside the naming space"); _wiring++;
        string semanticJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/SemanticConcepts.json");
        Assert(semanticJson.Contains("\"anchorKind\": \"goods\"") && semanticJson.Contains("\"nameScopes\"") && semanticJson.Contains("\"economy.labor.slave\""),
            "semantic catalog ships as data with anchors, scopes and explicit exclusions"); _wiring++;
        string lexCsv = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/Laethis/Lexicon.csv");
        Assert(lexCsv.Contains("conceptId,form,wordClass") && lexCsv.Contains("nature.landform.valley,Vael"),
            "Laethis lexicon is a concept-bound CSV"); _wiring++;
        string formatsJson = Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/Laethis/NameFormats.json");
        Assert(formatsJson.Contains("laethis.person.male") && formatsJson.Contains("laethis.person.female")
            && !formatsJson.Contains("lexicon:quality"), "Laethis ships person formats whose lexicon sources stay inside the naming space"); _wiring++;

    }

    private class NameFormatsFile
    {
        public List<NameFormatDef> formats = new List<NameFormatDef>();
    }

    private class LanguageFile
    {
        public List<PlaceSuffixDef> placeSuffixes = new List<PlaceSuffixDef>();

        public List<TitleFormDef> titleForms = new List<TitleFormDef>();

        public string titlePattern = "";
    }

    private static int ScopeCount(Dictionary<string, int> counts, string scope)
    {
        int n;
        return counts.TryGetValue(scope, out n) ? n : 0;
    }

    private static NameFormatDef FindNameFormat(LanguageDef language, string formatId)
    {
        for (int i = 0; i < language.nameFormats.Count; i++)
        {
            if (language.nameFormats[i].formatId == formatId)
            {
                return language.nameFormats[i];
            }
        }
        Assert(false, "missing name format: " + formatId);
        return null;
    }

    private static LanguageDef BuildLaethisLanguage(string root)
    {
        string dir = Path.Combine(root, "MyriadCreation/Assets/StreamingAssets/Base/Language/Laethis");
        var language = new LanguageDef { languageId = "laethis_lang" };
        ReadNamePool(Path.Combine(dir, "CharacterFirstNames_Male.csv"), language.maleNames);
        ReadNamePool(Path.Combine(dir, "CharacterFirstNames_Female.csv"), language.femaleNames);
        ReadNamePool(Path.Combine(dir, "CharacterLastNames.csv"), language.familyNames);
        ReadNamePool(Path.Combine(dir, "CityNames.csv"), language.cityNames);
        foreach (string line in File.ReadAllLines(Path.Combine(dir, "Lexicon.csv")))
        {
            string text = line.Trim();
            if (text.Length == 0 || text.StartsWith("#"))
            {
                continue;
            }
            string[] parts = text.Split(',');
            if (parts.Length < 2)
            {
                continue;
            }
            string conceptId = parts[0].Trim();
            string form = parts[1].Trim();
            if (conceptId == "conceptId" || conceptId.Length == 0 || form.Length == 0)
            {
                continue;
            }
            language.lexicon.Add(new LexemeDef(conceptId, form, parts.Length >= 3 ? parts[2].Trim() : "noun"));
        }
        var options = new JsonSerializerOptions { IncludeFields = true };
        LanguageFile langFile = JsonSerializer.Deserialize<LanguageFile>(File.ReadAllText(Path.Combine(dir, "Language.json")), options);
        if (langFile != null && langFile.placeSuffixes != null)
        {
            for (int i = 0; i < langFile.placeSuffixes.Count; i++)
            {
                PlaceSuffixDef suffix = langFile.placeSuffixes[i];
                if (suffix != null && !string.IsNullOrEmpty(suffix.semantic) && !string.IsNullOrEmpty(suffix.word))
                {
                    language.placeSuffixes.Add(new PlaceSuffixDef { semantic = suffix.semantic, word = suffix.word });
                }
            }
        }
        if (langFile != null)
        {
            language.titlePattern = langFile.titlePattern ?? "";
            if (langFile.titleForms != null)
            {
                for (int i = 0; i < langFile.titleForms.Count; i++)
                {
                    TitleFormDef form = langFile.titleForms[i];
                    if (form != null && !string.IsNullOrEmpty(form.titleId) && !string.IsNullOrEmpty(form.word))
                    {
                        language.titleForms.Add(new TitleFormDef { titleId = form.titleId, word = form.word });
                    }
                }
            }
        }
        NameFormatsFile wrapper = JsonSerializer.Deserialize<NameFormatsFile>(File.ReadAllText(Path.Combine(dir, "NameFormats.json")), options);
        if (wrapper != null && wrapper.formats != null)
        {
            for (int i = 0; i < wrapper.formats.Count; i++)
            {
                if (wrapper.formats[i] != null && !string.IsNullOrEmpty(wrapper.formats[i].formatId))
                {
                    language.nameFormats.Add(wrapper.formats[i]);
                }
            }
        }
        return language;
    }

    private static void ReadNamePool(string path, List<string> target)
    {
        foreach (string line in File.ReadAllLines(path))
        {
            string[] parts = line.Split(',');
            if (parts.Length >= 2)
            {
                string name = parts[1].Trim();
                if (name.Length > 0)
                {
                    target.Add(name);
                }
            }
        }
    }

    private static string Between(string source, string start, string end)
    {
        int startIndex = source.IndexOf(start, StringComparison.Ordinal);
        Assert(startIndex >= 0, "source section start found: " + start);
        int endIndex = source.IndexOf(end, startIndex + start.Length, StringComparison.Ordinal);
        Assert(endIndex > startIndex, "source section end found: " + end);
        return source.Substring(startIndex, endIndex - startIndex);
    }

    private static string Read(string root, string relative)
    {
        string path = Path.Combine(root, relative);
        Assert(File.Exists(path), "source exists: " + relative);
        return File.ReadAllText(path);
    }
}
