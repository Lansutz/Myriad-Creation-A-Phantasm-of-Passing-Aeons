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
            new Dictionary<int, Province> { [0] = matureFixture.province }, 17)
            .Generate(false, out Dictionary<int, GeneratedPopulationSeed> maturePopulation);
        Assert(mature.settlements.Count == 4, "mature baseline preserves the existing settlement count");
        foreach (SettlementData settlement in mature.settlements.Values)
        {
            Assert(settlement.development >= 1f && settlement.development <= 50f,
                "mature initial development remains in its designed range");
            float expectedTileDevelopment = settlement.development / 50f;
            Assert(Math.Abs(matureFixture.tiles[settlement.tileIndex].development
                - expectedTileDevelopment) < 0.0001f,
                "tile development derives from population and site preparation");
            Assert(settlement.siteMode == SiteMode.FortifiedOutpost
                || maturePopulation.ContainsKey(settlement.anchorId),
                "every populated mature candidate exposes its exact generated population record");
        }

        var foragerFixture = Fixture();
        var forager = new AnchorGenerator(foragerFixture.tiles, width, height,
            new Dictionary<int, Province> { [0] = foragerFixture.province }, 17)
            .Generate(true, out Dictionary<int, GeneratedPopulationSeed> foragerPopulation);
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
            Assert(foragerPopulation.TryGetValue(candidate.anchorId, out GeneratedPopulationSeed seed)
                && seed.tileIndex == candidate.tileIndex && seed.blockIndex == 0,
                "each generated population record points to its exact tile and block");
        }

        // 直接执行真实移除算法：既有块、生成块、后追加块同时存在时，只能移除生成块。
        var precisionFixture = Fixture();
        precisionFixture.tiles[0].populationBlocks = new List<PopulationBlock>
        {
            new PopulationBlock { count = 11111f, cultureId = 41 }
        };
        var precision = new AnchorGenerator(precisionFixture.tiles, width, height,
            new Dictionary<int, Province> { [0] = precisionFixture.province }, 17)
            .Generate(true, out Dictionary<int, GeneratedPopulationSeed> precisionPopulation);
        SettlementData precisionCandidate = precision.settlements[0];
        GeneratedPopulationSeed precisionSeed = precisionPopulation[precisionCandidate.anchorId];
        Assert(precisionSeed.tileIndex == 0 && precisionSeed.blockIndex == 1,
            "generated population is recorded after the pre-existing block");
        float expectedGenerated = precisionFixture.tiles[0].populationBlocks[1].count;
        precisionFixture.tiles[0].populationBlocks.Add(new PopulationBlock { count = 22222f, cultureId = 42 });
        Assert(AnchorGenerator.TryRemoveGeneratedPopulation(precisionFixture.tiles, precisionCandidate,
            precisionPopulation, out float removedPopulation), "exact generated population removal succeeds");
        Assert(Math.Abs(removedPopulation - expectedGenerated) < 0.0001f,
            "transfer returns the generated population rather than the last block");
        Assert(precisionFixture.tiles[0].populationBlocks.Count == 2
            && Math.Abs(precisionFixture.tiles[0].populationBlocks[0].count - 11111f) < 0.0001f
            && Math.Abs(precisionFixture.tiles[0].populationBlocks[1].count - 22222f) < 0.0001f,
            "pre-existing and subsequently appended population blocks both survive");
        Assert(!AnchorGenerator.TryRemoveGeneratedPopulation(precisionFixture.tiles, precisionCandidate,
            precisionPopulation, out _)
            && precisionFixture.tiles[0].populationBlocks.Count == 2,
            "a consumed generation record cannot delete a later block on retry");

        // 同一地块的多个生成候选：先删低索引块后，未消费记录必须随 List.RemoveAt 同步左移。
        var sharedTile = new TileData
        {
            tileIndex = 0, exists = true, isLand = true,
            populationBlocks = new List<PopulationBlock>
            {
                new PopulationBlock { count = 100f },
                new PopulationBlock { count = 200f },
                new PopulationBlock { count = 300f },
                new PopulationBlock { count = 400f }
            }
        };
        var sharedTiles = new[] { sharedTile };
        var sharedCandidates = new Dictionary<int, SettlementData>
        {
            [10] = new SettlementData { anchorId = 10, anchor = new AnchorData { tileIndex = 0 } },
            [11] = new SettlementData { anchorId = 11, anchor = new AnchorData { tileIndex = 0 } }
        };
        var sharedRecords = new Dictionary<int, GeneratedPopulationSeed>
        {
            [10] = new GeneratedPopulationSeed(0, 1),
            [11] = new GeneratedPopulationSeed(0, 2)
        };
        Assert(AnchorGenerator.TryRemoveGeneratedPopulation(sharedTiles, sharedCandidates[10],
            sharedRecords, out float firstSharedPopulation)
            && Math.Abs(firstSharedPopulation - 200f) < 0.0001f,
            "the first same-tile candidate removes its own generated block");
        Assert(sharedRecords.TryGetValue(11, out GeneratedPopulationSeed shiftedSeed)
            && shiftedSeed.blockIndex == 1,
            "the remaining same-tile record shifts after List.RemoveAt compacts the blocks");
        Assert(AnchorGenerator.TryRemoveGeneratedPopulation(sharedTiles, sharedCandidates[11],
            sharedRecords, out float secondSharedPopulation)
            && Math.Abs(secondSharedPopulation - 300f) < 0.0001f,
            "the second same-tile candidate still removes its own population rather than failing or taking a neighbor");
        Assert(sharedTiles[0].populationBlocks.Count == 2
            && Math.Abs(sharedTiles[0].populationBlocks[0].count - 100f) < 0.0001f
            && Math.Abs(sharedTiles[0].populationBlocks[1].count - 400f) < 0.0001f
            && sharedRecords.Count == 0,
            "same-tile cleanup preserves unrelated blocks and consumes both generation records");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string options = Read(root, "MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Generation/WorldSetupOptions.cs");
        Assert(options.Contains("worldSetupOptions.startWithForagerCamps = true;")
            && options.Contains("worldSetupOptions.initialContent = InitialContentMode.Standard;")
            && options.Contains("if (initialContent != InitialContentMode.Custom) startWithForagerCamps = false;")
            && options.Contains("worldSetupOptions.Normalize();"),
            "natural default opts into foragers while every mature preset clears and normalizes that mode"); _wiring++;
        string generation = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Generation.cs");
        Assert(generation.Contains("ConvertCandidatesToForagerCamps(generatedPopulation);")
            && generation.Contains("Camps.EstablishCamp(CampType.Forager")
            && generation.Contains("AdoptSettlements(null);"),
            "GameWorld converts candidates through the existing camp and settlement tables"); _wiring++;
        Assert(generation.Contains("IDictionary<int, GeneratedPopulationSeed> generatedPopulation")
            && !generation.Contains("IReadOnlyDictionary<int, GeneratedPopulationSeed> generatedPopulation"),
            "forager conversion uses the mutable dictionary required by one-time record consumption"); _wiring++;
        Assert(generation.Contains("AnchorGenerator.TryRemoveGeneratedPopulation(tiles, candidate, generatedPopulation")
            && generation.Contains("Mathf.RoundToInt(population)"),
            "candidate population is removed by exact generation record before transfer to CampData"); _wiring++;
        Assert(generation.Contains("if (!retained.Contains(dropped.anchorId))")
            && generation.Contains("AnchorGenerator.TryRemoveGeneratedPopulation(tiles, dropped, generatedPopulation"),
            "settlement count truncation also removes rejected candidate population"); _wiring++;
        Assert(generation.Contains("GenerateSettlements(GenConfig.GetActualSeed());")
            && !generation.Contains("new AnchorGenerator(tiles, mapWidth, mapHeight, provinces, actualSeed).Generate();"),
            "the public settlement entry shares the natural baseline and cleanup pipeline"); _wiring++;
        string unityTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/WorldGenerationSmokeTests.cs");
        Assert(unityTests.Contains("DefaultNaturalSetup_GeneratesOnlyRealForagerCampsWithoutPopulationDuplication")
            && unityTests.Contains("PopulationLedger.Total(world.tiles[camp.tileIndex])"),
            "Unity smoke test covers real default generation and population non-duplication"); _wiring++;
        Assert(unityTests.Contains("SettlementCountLimit_DropsCandidatePopulationWithRejectedSite")
            && unityTests.Contains("remainingTilePopulation"),
            "Unity smoke test covers population cleanup when candidate sites are truncated"); _wiring++;
        string lifecycleTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/SettlementLifecycleTests.cs");
        Assert(lifecycleTests.Contains("ForagerCamp_UsesRenewablePlantsAndEvolvesThroughExistingChain")
            && lifecycleTests.Contains("Assert.IsTrue(camp.CanEvolveToSettlement")
            && lifecycleTests.Contains("SettlementEvolutionSystem.DailyTick(world)"),
            "Unity lifecycle test asserts eligibility before covering the existing transfer chain"); _wiring++;
        string campManager = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Actors/CampManager.cs");
        string campTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/CampMobilityTests.cs");
        Assert(campManager.Contains("GetDefaultCampName(type) + \"#\" + campData.campId")
            && campManager.Contains("_world.anchors.TryGetValue(camp.anchorId, out AnchorData restoredAnchor)")
            && campTests.Contains("DefaultCampName_UsesAssignedCampId")
            && campTests.Contains("RestoreCamp_ReconnectsRuntimeAnchorFromWorld"),
            "camp default identity and restored runtime anchors have product wiring and Unity regressions"); _wiring++;

        Console.WriteLine($"FORAGER_GENERATION_REVIEW_CHECK_OK assertions={_assertions} wiring={_wiring}");
        return 0;
    }

    private static string Read(string root, string relative)
    {
        string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert(File.Exists(path), "required source exists: " + relative);
        return File.ReadAllText(path);
    }
}
