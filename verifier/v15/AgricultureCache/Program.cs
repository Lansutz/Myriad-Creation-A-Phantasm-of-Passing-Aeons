using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;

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
            RunWiringChecks();
            Console.WriteLine($"AGRICULTURE_CACHE_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("AGRICULTURE_CACHE_CORE_CHECK_FAILED " + ex);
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
        Assert(tests.Contains("ClimateInvalidation_RecomputesRollingCropCacheBeforeNextProduction"),
            "Unity test source covers rolling cache invalidation"); _wiring++;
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
