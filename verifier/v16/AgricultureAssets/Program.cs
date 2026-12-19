using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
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
            RunWiringChecks();
            Console.WriteLine($"AGRICULTURE_ASSETS_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("AGRICULTURE_ASSETS_CORE_CHECK_FAILED " + ex);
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
