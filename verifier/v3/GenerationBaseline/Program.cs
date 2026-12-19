using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.World;
using MyriadCreation.World.Anchor;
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

    private static (TileData[] tiles, Province province) Fixture()
    {
        const int width = 12;
        const int height = 10;
        var tiles = new TileData[width * height];
        var province = new Province { provinceId = 0, centerTileIndex = 0 };
        for (int i = 0; i < tiles.Length; i++)
        {
            tiles[i] = new TileData
            {
                tileIndex = i, provinceId = 0, exists = true, isLand = true,
                fertility = 0.8f, npp = 0.8f, annualPrecipMm = 700f, annualTemp = 16f
            };
            province.memberTiles.Add(i);
        }
        return (tiles, province);
    }

    public static int Main()
    {
        const int width = 12;
        const int height = 10;
        var matureFixture = Fixture();
        var mature = new AnchorGenerator(matureFixture.tiles, width, height,
            new Dictionary<int, Province> { [0] = matureFixture.province }, 17).Generate();
        Assert(mature.settlements.Count == 4, "mature baseline preserves the existing settlement count");
        foreach (SettlementData settlement in mature.settlements.Values)
        {
            Assert(settlement.development >= 1f && settlement.development <= 50f,
                "mature initial development remains in its designed range");
            float expectedTileDevelopment = settlement.development / 50f;
            Assert(Math.Abs(matureFixture.tiles[settlement.tileIndex].development
                - expectedTileDevelopment) < 0.0001f,
                "tile development derives from population and site preparation");
        }

        var foragerFixture = Fixture();
        var forager = new AnchorGenerator(foragerFixture.tiles, width, height,
            new Dictionary<int, Province> { [0] = foragerFixture.province }, 17).Generate(true);
        Assert(forager.settlements.Count == 4, "forager baseline reuses the same site count pipeline");
        foreach (SettlementData candidate in forager.settlements.Values)
        {
            Assert(!candidate.hasMarket && !candidate.isPort && candidate.siteMode != SiteMode.FortifiedOutpost,
                "forager candidates contain no preset market, port or fortress");
            Assert(candidate.siteClass != "farm" && candidate.siteClass != "manor",
                "forager baseline does not spawn mature independent estates");
            Assert(candidate.development >= 0f && candidate.development <= 1f,
                "forager development stays at a low population/site-derived baseline");
            Assert(foragerFixture.tiles[candidate.tileIndex].development <= 0.0200001f,
                "forager settlement development maps to minimal land preparation");
            Assert(foragerFixture.tiles[candidate.tileIndex].populationBlocks != null
                && foragerFixture.tiles[candidate.tileIndex].populationBlocks.Count == 1,
                "each candidate seeds exactly one population block before GameWorld transfer");
        }

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string options = Read(root, "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Generation/WorldSetupOptions.cs");
        Assert(options.Contains("worldSetupOptions.startWithForagerCamps = true;")
            && options.Contains("worldSetupOptions.initialContent = InitialContentMode.Standard;"),
            "natural default opts into foragers while the mature sandbox remains separate"); _wiring++;
        string generation = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Generation.cs");
        Assert(generation.Contains("ConvertCandidatesToForagerCamps(generatedPopulation);")
            && generation.Contains("Camps.EstablishCamp(CampType.Forager")
            && generation.Contains("AdoptSettlements(null);"),
            "GameWorld converts candidates through the existing camp and settlement tables"); _wiring++;
        Assert(generation.Contains("AnchorGenerator.TryRemoveGeneratedPopulation(tiles, candidate, generatedPopulation")
            && generation.Contains("Mathf.RoundToInt(population)"),
            "candidate population is removed from the tile before transfer to CampData"); _wiring++;
        Assert(generation.Contains("if (!retained.Contains(dropped.anchorId))")
            && generation.Contains("AnchorGenerator.TryRemoveGeneratedPopulation(tiles, dropped, generatedPopulation"),
            "settlement count truncation also removes rejected candidate population"); _wiring++;
        string unityTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/WorldGenerationSmokeTests.cs");
        Assert(unityTests.Contains("DefaultNaturalSetup_GeneratesOnlyRealForagerCampsWithoutPopulationDuplication")
            && unityTests.Contains("PopulationLedger.Total(world.tiles[camp.tileIndex])"),
            "Unity smoke test covers real default generation and population non-duplication"); _wiring++;
        Assert(unityTests.Contains("SettlementCountLimit_DropsCandidatePopulationWithRejectedSite")
            && unityTests.Contains("remainingTilePopulation"),
            "Unity smoke test covers population cleanup when candidate sites are truncated"); _wiring++;
        string lifecycleTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/SettlementLifecycleTests.cs");
        Assert(lifecycleTests.Contains("ForagerCamp_UsesRenewablePlantsAndEvolvesThroughExistingChain")
            && lifecycleTests.Contains("SettlementEvolutionSystem.DailyTick(world)"),
            "Unity lifecycle test covers the existing camp-to-settlement transfer chain"); _wiring++;

        Console.WriteLine($"FORAGER_GENERATION_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
        return 0;
    }

    private static string Read(string root, string relative)
    {
        string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert(File.Exists(path), "required source exists: " + relative);
        return File.ReadAllText(path);
    }
}
