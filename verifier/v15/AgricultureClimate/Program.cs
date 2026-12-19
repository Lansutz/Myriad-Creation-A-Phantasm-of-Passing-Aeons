using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Climate;
using MyriadCreation.World.Terrain;

internal static class Program
{
    private const int Width = 4;
    private const int Height = 4;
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
            ClimateProducerMarksOnlyRecalculatedNpp();
            YieldDistinguishesLegacyAndComputedZero();
            InvalidInputsCannotCreateYield();
            RunWiringChecks();
            Console.WriteLine($"AGRICULTURE_CLIMATE_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("AGRICULTURE_CLIMATE_CORE_CHECK_FAILED " + ex);
            return 1;
        }
    }

    private static void ClimateProducerMarksOnlyRecalculatedNpp()
    {
        TileData[] tiles = new TileData[Width * Height];
        for (int i = 0; i < tiles.Length; i++)
        {
            bool land = i % 5 != 0;
            tiles[i] = new TileData
            {
                tileIndex = i, exists = true, isLand = land, isCoast = i % 4 == 0,
                elevation01 = land ? 0.1f + i % 3 * 0.05f : -0.2f,
                waterAdjacentWeight = i % 4 == 0 ? 0.7f : 0.2f,
                slopeDegree = 8f, fertility = 0.5f, provinceId = -1,
                ownerRealmId = -1, occupyingRealmId = -1
            };
        }
        PlanetClimateSimulator simulator = new PlanetClimateSimulator(
            new WorldConfig(), tiles, Width, Height, null)
        {
            ResolveGlobalTemperatureOffset = () => 2f,
            ConfigureCirculation = gcm =>
            {
                gcm.MonsoonStrength = 0.8f;
                gcm.OrographicPrecipFactor = 800f;
                gcm.RainShadowFactor = 0.3f;
            }
        };
        simulator.RecalculateAll();
        for (int i = 0; i < tiles.Length; i++)
        {
            Assert(tiles[i].nppInitialized, $"full climate recalculation marks NPP initialized at {i}");
            Near(EcologyModel.ComputeNpp(tiles[i].annualTemp, tiles[i].annualPrecipMm), tiles[i].npp,
                $"NPP remains derived from the real ecology model at {i}");
        }

        TileData[] annual = (TileData[])tiles.Clone();
        simulator.UpdateForSeason(1);
        for (int i = 0; i < tiles.Length; i++)
        {
            Near(annual[i].npp, tiles[i].npp, $"seasonal update preserves NPP at {i}", 0f);
            Assert(tiles[i].nppInitialized == annual[i].nppInitialized,
                $"seasonal update preserves initialization state at {i}");
        }

        const int dirty = 6;
        const int clean = 7;
        tiles[clean].npp = 0.25f;
        tiles[clean].nppInitialized = false;
        tiles[dirty].elevation01 = 0.75f;
        simulator.RecalculateDirty(new HashSet<int> { dirty, -1, Width * Height + 1 });
        Near(0.25f, tiles[clean].npp, "clean NPP sentinel survives dirty recalculation", 0f);
        Assert(!tiles[clean].nppInitialized, "clean initialization sentinel survives dirty recalculation");
        Assert(tiles[dirty].nppInitialized, "dirty recalculation marks the rewritten NPP initialized");

        int climateNotifications = 0;
        SeaLandGenerator seaLand = new SeaLandGenerator();
        WorldMapSimulationSystem worldMap = new WorldMapSimulationSystem(seaLand, simulator)
        {
            ClimateRecalculated = () => climateNotifications++
        };
        worldMap.RecalculateAll();
        Assert(climateNotifications == 1 && seaLand.FullCalls == 1,
            "world-map full climate recalculation emits one completion notification");
        worldMap.RecalculateDirty();
        Assert(climateNotifications == 1 && seaLand.DirtyCalls == 0,
            "clean world-map dirty pass does not emit a false climate notification");
        worldMap.MarkClimateDirty(clean);
        worldMap.RecalculateDirty();
        Assert(climateNotifications == 2 && tiles[clean].nppInitialized,
            "world-map incremental climate recalculation emits one notification and rewrites NPP state");
    }

    private static void YieldDistinguishesLegacyAndComputedZero()
    {
        TileData legacy = YieldTile(0f);
        Assert(AgricultureYield.Compute(legacy) > 0f, "legacy missing NPP retains neutral fallback");
        Near(0.5f, AgricultureYield.EffectiveNpp(legacy), "legacy zero NPP uses the legacy neutral value");
        legacy.npp = 0.2f;
        Near(0.2f, AgricultureYield.EffectiveNpp(legacy), "legacy positive NPP is preserved");

        TileData barren = YieldTile(0f);
        barren.nppInitialized = true;
        Near(0f, AgricultureYield.EffectiveNpp(barren), "computed zero NPP does not use legacy fallback", 0f);
        Near(0f, AgricultureYield.Compute(barren), "computed barren ordinary land produces no crops", 0f);
        barren.npp = 0.2f;
        Assert(AgricultureYield.Compute(barren) > 0f, "positive computed NPP restores production");

        TileData river = YieldTile(0f);
        river.nppInitialized = true;
        river.isRiver = true;
        Near(0.65f, AgricultureYield.EffectiveNpp(river), "river water floor remains explicit");
        Assert(AgricultureYield.Compute(river) > 0f, "river irrigation remains productive");
        TileData coast = YieldTile(0f);
        coast.nppInitialized = true;
        coast.isCoast = true;
        Near(0.45f, AgricultureYield.EffectiveNpp(coast), "coast water floor remains explicit");
        Assert(AgricultureYield.Compute(coast) > 0f, "coast water condition remains productive");
    }

    private static void InvalidInputsCannotCreateYield()
    {
        float[] invalid = { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -0.1f };
        foreach (float value in invalid)
        {
            TileData tile = YieldTile(0.5f);
            tile.nppInitialized = true;
            tile.npp = value;
            tile.isRiver = true;
            Near(0f, AgricultureYield.Compute(tile), $"invalid NPP {value} returns zero even on river", 0f);
        }
        TileData farmers = YieldTile(0.5f);
        farmers.populationBlocks[0].count = float.PositiveInfinity;
        Near(0f, AgricultureYield.Compute(farmers), "infinite farmer count returns zero", 0f);
        Near(0f, AgricultureYield.ComputeForLabor(YieldTile(0.5f), float.NaN), "NaN labor returns zero", 0f);
        TileData fertility = YieldTile(0.5f);
        fertility.fertility = float.NaN;
        Near(0f, AgricultureYield.Compute(fertility), "NaN fertility returns zero", 0f);
        TileData development = YieldTile(0.5f);
        development.development = float.PositiveInfinity;
        Near(0f, AgricultureYield.Compute(development), "infinite development returns zero", 0f);
    }

    private static TileData YieldTile(float npp) => new TileData
    {
        exists = true, isLand = true, passable = true, fertility = 0.5f, development = 0.3f, npp = npp,
        populationBlocks = new List<PopulationBlock>
        {
            new PopulationBlock { count = 100f, socialClass = GameEnums.SocialClass.Peasant }
        }
    };

    private static void RunWiringChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string simulation = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
        string calculate = Between(simulation, "public void CalculateClimate()", "public void RecalculateHydrology()");
        Assert(calculate.Contains("_climateSimulator?.RecalculateAll()")
            && calculate.Contains("_economyManager?.InvalidateCropYieldCache()")
            && calculate.IndexOf("_climateSimulator?.RecalculateAll()", StringComparison.Ordinal)
                < calculate.IndexOf("_economyManager?.InvalidateCropYieldCache()", StringComparison.Ordinal),
            "annual climate recalculation invalidates agriculture cache afterwards"); _wiring++;
        string core = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(core.Contains("_worldMapSimulation.ClimateRecalculated = () =>")
            && core.Contains("RecalculatePassability();")
            && core.Contains("_economyManager?.InvalidateCropYieldCache();"),
            "world-map full and dirty climate completions refresh passability and reach the same economy invalidator"); _wiring++;
        string terrain = Read(root, "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Terrain/PlanetTerrainGenerator.cs");
        Assert(terrain.Contains("reference.nppInitialized = true;"),
            "terrain generator also marks its directly computed NPP initialized"); _wiring++;
        string save = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveData.cs");
        Assert(save.Contains("public TileData[] tiles;"), "NPP initialization follows the existing main-save tile array"); _wiring++;
        string constants = Read(root, "MyriadCreation/Assets/Scripts/Core/MyriadCreation.Core.Constants/GameConstants.cs");
        Assert(constants.Contains("public const int SaveVersion = 19;"), "optional tile flag does not bump save version"); _wiring++;
        string tests = Read(root, "MyriadCreation/Assets/Tests/EditMode/AgricultureYieldTests.cs");
        Assert(tests.Contains("ComputedZeroNpp_IsNotTreatedAsLegacyMissingValue")
            && tests.Contains("InvalidAgricultureInputs_ReturnZeroInsteadOfNonFiniteYield")
            && tests.Contains("NppInitializationFlag_LegacyJsonDefaultsFalse_AndRoundTripsTrue"),
            "Unity tests cover computed zero, invalid inputs and real JSON compatibility"); _wiring++;
        string climateTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/AnnualClimateConsistencyTests.cs");
        Assert(climateTests.Contains("Assert.IsTrue(tile.nppInitialized")
            && climateTests.Contains("WorldMapClimateEntries_NotifyOnlyAfterActualRecalculation"),
            "Unity climate tests check the producer marker and world-map completion notifications"); _wiring++;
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
