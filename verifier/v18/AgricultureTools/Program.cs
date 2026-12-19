using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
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
            ToolFactorsAndRegionalConservation();
            InnovationFactorsReachRealProduction();
            ContentDefinitionsAndUnityTestCoverage();
            RunWiringChecks();
            Console.WriteLine($"AGRICULTURE_TOOLS_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("AGRICULTURE_TOOLS_CORE_CHECK_FAILED " + ex);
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
    }

    private static JsonElement FindById(JsonElement array, string property, int id)
    {
        foreach (JsonElement item in array.EnumerateArray())
            if (item.GetProperty(property).GetInt32() == id) return item;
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
