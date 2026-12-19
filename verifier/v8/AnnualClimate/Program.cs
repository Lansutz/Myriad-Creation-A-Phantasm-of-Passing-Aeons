using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.World.Biome;
using MyriadCreation.World.Climate;
using MyriadCreation.World.Terrain;
using UnityEngine;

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
            RunBehaviorChecks();
            RunWiringChecks();
            Console.WriteLine($"ANNUAL_CLIMATE_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ANNUAL_CLIMATE_CORE_CHECK_FAILED " + ex);
            return 1;
        }
    }

    private static void RunBehaviorChecks()
    {
        TileData[] tiles = CreateTiles();
        float globalOffset = 2f;
        AtmosphericCirculation lastCirculation = null;
        int configureCalls = 0;
        PlanetClimateSimulator simulator = new PlanetClimateSimulator(
            new WorldConfig(), tiles, Width, Height, null)
        {
            ResolveGlobalTemperatureOffset = () => globalOffset,
            ConfigureCirculation = gcm =>
            {
                configureCalls++;
                lastCirculation = gcm;
                Configure(gcm);
            }
        };

        simulator.RecalculateAll();
        Assert(configureCalls == 1, "annual recalculation injects the current GCM configuration once");
        AtmosphericCirculation expectedAnnual = RunIndependent(tiles, 2f, false, 0);
        for (int i = 0; i < tiles.Length; i++)
        {
            AssertAnnualTile(tiles, i, 2f);
            Near(expectedAnnual.Precipitation[i], tiles[i].annualPrecipMm,
                $"annual precipitation comes from the real GCM at {i}");
            Near(Mathf.Clamp(expectedAnnual.SpecificHumidity[i] * 10000f, 0f, 100f),
                tiles[i].airHumidityPct, $"annual humidity comes from the real GCM at {i}");
        }

        TileData[] annualSnapshot = (TileData[])tiles.Clone();
        foreach (int season in new[] { 1, 2, 3, 0 })
        {
            simulator.UpdateForSeason(season);
            Near(Mathf.Repeat(season, 4f) / 4f, lastCirculation.Season,
                $"season {season} uses the corresponding GCM phase");
            AtmosphericCirculation expectedSeason = RunIndependent(annualSnapshot, 2f, true, season);
            for (int i = 0; i < tiles.Length; i++)
            {
                AssertAnnualUnchanged(annualSnapshot[i], tiles[i], i, season);
                Near(Mathf.Clamp(expectedSeason.SpecificHumidity[i] * 10000f, 0f, 100f),
                    tiles[i].airHumidityPct, $"seasonal air humidity at {i}/{season}");
                float expectedSoil = Mathf.Clamp(tiles[i].airHumidityPct * 0.7f
                    + expectedSeason.Precipitation[i] / 1000f * 30f, 0f, 100f);
                Near(expectedSoil, tiles[i].soilHumidityPct, $"seasonal soil humidity at {i}/{season}");
            }
        }
        Assert(configureCalls == 5, "annual and four seasonal runs share the same injected configuration");

        const int elevated = 6;
        float lowlandTemperature = tiles[elevated].annualTemp;
        tiles[elevated].elevation01 = 0.8f;
        tiles[elevated].vegetation = 0.123f;
        tiles[elevated].wildlife = 0.234f;
        simulator.RecalculateDirty(new HashSet<int> { elevated });
        Assert(tiles[elevated].annualTemp < lowlandTemperature,
            $"higher relative elevation lowers annual temperature; before={lowlandTemperature}, after={tiles[elevated].annualTemp}");
        AssertAnnualTile(tiles, elevated, 2f);
        Near(0.123f, tiles[elevated].vegetation, "annual climate recalculation does not reset vegetation");
        Near(0.234f, tiles[elevated].wildlife, "annual climate recalculation does not reset wildlife");

        globalOffset = -3f;
        simulator.RecalculateAll();
        for (int i = 0; i < tiles.Length; i++) AssertAnnualTile(tiles, i, -3f);

        TileData[] dirtyTiles = CreateTiles();
        PlanetClimateSimulator dirtySimulator = new PlanetClimateSimulator(
            new WorldConfig(), dirtyTiles, Width, Height, null)
        {
            ResolveGlobalTemperatureOffset = () => 2f,
            ConfigureCirculation = Configure
        };
        dirtySimulator.RecalculateAll();
        const int clean = 7;
        TileData sentinel = dirtyTiles[clean];
        sentinel.annualTemp = 1234.5f;
        sentinel.annualPrecipMm = 777.5f;
        sentinel.climateZone = GameEnums.ClimateZone.Tropical;
        sentinel.biome = GameEnums.BiomeType.TemperateGrassland;
        sentinel.fertility = 0.5f;
        sentinel.npp = 0.25f;
        sentinel.accumulatedTemp = 4567f;
        sentinel.frostFreeDays = 123f;
        dirtyTiles[clean] = sentinel;
        dirtyTiles[elevated].elevation01 = 0.75f;
        dirtySimulator.RecalculateDirty(new HashSet<int> { elevated, -1, Width * Height + 10 });
        Near(1234.5f, dirtyTiles[clean].annualTemp, "clean annual temperature sentinel survives dirty recalculation");
        Near(777.5f, dirtyTiles[clean].annualPrecipMm, "clean annual precipitation sentinel survives dirty recalculation");
        Assert(dirtyTiles[clean].climateZone == GameEnums.ClimateZone.Tropical, "clean climate zone is not overwritten");
        Assert(dirtyTiles[clean].biome == GameEnums.BiomeType.TemperateGrassland, "clean biome is not overwritten");
        Near(0.5f, dirtyTiles[clean].fertility, "clean fertility is not overwritten");
        Near(0.25f, dirtyTiles[clean].npp, "clean NPP is not overwritten");
        Near(4567f, dirtyTiles[clean].accumulatedTemp, "clean accumulated temperature is not overwritten");
        Near(123f, dirtyTiles[clean].frostFreeDays, "clean frost-free days are not overwritten");
        AssertAnnualTile(dirtyTiles, elevated, 2f);
    }

    private static void AssertAnnualUnchanged(TileData expected, TileData actual, int index, int season)
    {
        Near(expected.annualTemp, actual.annualTemp, $"annual temperature invariant at {index}/{season}", 0f);
        Near(expected.annualPrecipMm, actual.annualPrecipMm, $"annual precipitation invariant at {index}/{season}", 0f);
        Assert(expected.climateZone == actual.climateZone, $"climate zone invariant at {index}/{season}");
        Assert(expected.biome == actual.biome, $"biome invariant at {index}/{season}");
        Near(expected.fertility, actual.fertility, $"fertility invariant at {index}/{season}", 0f);
        Near(expected.npp, actual.npp, $"NPP invariant at {index}/{season}", 0f);
        Near(expected.accumulatedTemp, actual.accumulatedTemp, $"accumulated temperature invariant at {index}/{season}", 0f);
        Near(expected.frostFreeDays, actual.frostFreeDays, $"frost-free days invariant at {index}/{season}", 0f);
        Near(expected.movementCost, actual.movementCost, $"movement cost invariant at {index}/{season}", 0f);
    }

    private static void AssertAnnualTile(TileData[] tiles, int index, float globalOffset)
    {
        TileData tile = tiles[index];
        float latitude = Latitude(index);
        float elevation = tile.isLand ? Mathf.Clamp01(tile.elevation01) : 0f;
        float expectedTemperature = AnnualClimateModel.ComputeBaseTemperature(
            latitude, elevation, tile.isLand, tile.isCoast, globalOffset);
        Near(expectedTemperature, tile.annualTemp, $"shared annual temperature at {index}");
        Assert(tile.climateZone == AnnualClimateModel.ClassifyClimateZone(tile.annualTemp, tile.annualPrecipMm),
            $"shared climate zone at {index}");
        GameEnums.BiomeType expectedBiome = HoldridgeBiomeClassifier.Classify(
            tile.annualTemp, tile.annualPrecipMm, tile.elevation01, tile.isLand, tile.isCoast,
            tile.isRiver, tile.slopeDegree, Mathf.Abs(latitude));
        Assert(tile.biome == expectedBiome, $"Holdridge biome at {index}");
        float expectedFertility = tile.isLand
            ? HoldridgeBiomeClassifier.CalculateFertility(tile.annualTemp, tile.annualPrecipMm,
                tile.elevation01, tile.slopeDegree, tile.biome)
            : 0f;
        Near(expectedFertility, tile.fertility, $"derived fertility at {index}");
        Near(EcologyModel.ComputeNpp(tile.annualTemp, tile.annualPrecipMm), tile.npp, $"derived NPP at {index}");
        Near(BiomeAttributes.GetMovementCost(tile.biome), tile.movementCost, $"derived movement cost at {index}");
        Near(Mathf.Max(0f, tile.annualTemp - 10f) * 365f, tile.accumulatedTemp, $"annual accumulated temperature at {index}");
        Near(Mathf.Clamp((tile.annualTemp + 5f) / 30f * 365f, 0f, 365f), tile.frostFreeDays,
            $"annual frost-free days at {index}");
    }

    private static AtmosphericCirculation RunIndependent(TileData[] tiles, float globalOffset, bool seasonal, int season)
    {
        float[] elevation = new float[tiles.Length];
        bool[] isLand = new bool[tiles.Length];
        float[] temperature = new float[tiles.Length];
        for (int i = 0; i < tiles.Length; i++)
        {
            elevation[i] = tiles[i].elevation01;
            isLand[i] = tiles[i].isLand;
            temperature[i] = seasonal
                ? tiles[i].annualTemp
                : AnnualClimateModel.ComputeBaseTemperature(Latitude(i),
                    tiles[i].isLand ? Mathf.Clamp01(tiles[i].elevation01) : 0f,
                    tiles[i].isLand, tiles[i].isCoast, globalOffset);
        }
        AtmosphericCirculation gcm = new AtmosphericCirculation(Width, Height);
        Configure(gcm);
        if (seasonal) gcm.Season = Mathf.Repeat(season, 4f) / 4f;
        gcm.Run(elevation, isLand, temperature);
        return gcm;
    }

    private static void Configure(AtmosphericCirculation gcm)
    {
        gcm.MonsoonStrength = 0.8f;
        gcm.OrographicPrecipFactor = 800f;
        gcm.RainShadowFactor = 0.3f;
    }

    private static float Latitude(int index) => 90f - (float)(index / Width) / Height * 180f;

    private static TileData[] CreateTiles()
    {
        TileData[] tiles = new TileData[Width * Height];
        for (int i = 0; i < tiles.Length; i++)
        {
            bool land = i % 5 != 0;
            tiles[i] = new TileData
            {
                tileIndex = i,
                exists = true,
                isLand = land,
                isCoast = i % 4 == 0,
                elevation01 = land ? 0.1f + i % 3 * 0.05f : -0.2f,
                waterAdjacentWeight = i % 4 == 0 ? 0.7f : 0.2f,
                slopeDegree = 8f,
                fertility = 0.5f,
                provinceId = -1,
                ownerRealmId = -1,
                occupyingRealmId = -1
            };
        }
        return tiles;
    }

    private static void RunWiringChecks()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string terrain = Read(root, "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Terrain/PlanetTerrainGenerator.cs");
        Assert(terrain.Contains("return AnnualClimateModel.ComputeBaseTemperature("),
            "terrain generator delegates annual base temperature"); _wiring++;
        Assert(terrain.Contains("return AnnualClimateModel.ClassifyClimateZone("),
            "terrain generator delegates climate-zone classification"); _wiring++;
        string climate = Read(root, "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Climate/PlanetClimateSimulator.cs");
        Assert(!climate.Contains("DetermineBiome") && !climate.Contains("CalculateEquatorBaseTemp")
            && !climate.Contains("CalculateITCZPrecipitation"), "dead and duplicate climate formulas are removed"); _wiring++;
        string seasonal = Between(climate, "private void ApplySeasonalHumidity", "private float ResolveAirHumidity");
        Assert(!seasonal.Contains("annualTemp") && !seasonal.Contains("annualPrecipMm")
            && !seasonal.Contains("climateZone") && !seasonal.Contains("biome")
            && !seasonal.Contains("fertility") && !seasonal.Contains("npp"),
            "seasonal application cannot write annual or classification fields"); _wiring++;
        string core = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(core.Contains("ConfigureCirculation = gcm => GenConfig.ApplyToGCM(gcm)")
            && core.Contains("ResolveGlobalTemperatureOffset = () =>"),
            "GameWorld injects current generation configuration into World climate"); _wiring++;
        Assert(!core.Contains("private AtmosphericCirculation _atmosphericCirculation"),
            "GameWorld no longer owns a duplicate circulation field"); _wiring++;
        string simulation = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
        string calculate = Between(simulation, "public void CalculateClimate()", "public void RecalculateHydrology()");
        Assert(calculate.Contains("_climateSimulator?.RecalculateAll()")
            && !calculate.Contains("_atmosphericCirculation") && !calculate.Contains("HoldridgeBiomeClassifier"),
            "GameWorld CalculateClimate only delegates to the unified annual entry"); _wiring++;
        string worldMap = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/WorldMapSimulationSystem.cs");
        Assert(worldMap.Contains("_climateSimulator.RecalculateAll()")
            && worldMap.Contains("_climateSimulator.RecalculateDirty(_climateDirtyTiles)"),
            "full and dirty terrain recalculation use the same climate simulator"); _wiring++;
        string generation = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Generation.cs");
        string seedGeneration = Between(generation, "public void GenerateTerrain(int seed = 42)", "/// <summary>");
        Assert(seedGeneration.Contains("GenerateTerrainBase(seed);")
            && seedGeneration.Contains("CalculateClimate();")
            && seedGeneration.IndexOf("CalculateClimate();", StringComparison.Ordinal) < seedGeneration.IndexOf("InitializeDefaultRealms();", StringComparison.Ordinal),
            "seed generation applies configured climate before downstream world generation"); _wiring++;
        string generateAll = Between(generation, "public void GenerateAll()", "private int ResolveCellsPerProvince()");
        Assert(!generateAll.Contains("CalculateClimate();") && generateAll.Contains("RecalculateHydrology();"),
            "GenerateAll avoids a redundant climate pass before required hydrology recalculation"); _wiring++;
        Assert(File.Exists(Path.Combine(root, "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Climate/AnnualClimateModel.cs.meta")),
            "new annual model has Unity metadata"); _wiring++;
        string tests = Read(root, "MyriadCreation/Assets/Tests/EditMode/AnnualClimateConsistencyTests.cs");
        Assert(tests.Contains("SeasonalUpdates_PreserveAnnualClimateBiomeFertilityAndNpp")
            && tests.Contains("AnnualRecalculation_UsesSharedTemperatureHoldridgeFertilityAndNpp")
            && tests.Contains("DirtyRecalculation_DoesNotOverwriteCleanTileAnnualState"),
            "Unity tests cover seasonal, annual and dirty invariants"); _wiring++;
        Assert(tests.Contains("TerrainGeneratorDelegatesSharedAnnualModel"),
            "Unity tests cover generator wrapper delegation"); _wiring++;
        Assert(File.Exists(Path.Combine(root, "MyriadCreation/Assets/Tests/EditMode/AnnualClimateConsistencyTests.cs.meta")),
            "new Unity climate tests have metadata"); _wiring++;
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
