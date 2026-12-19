using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Content.Modding;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;
using MyriadCreation.World.Settlement;

internal static class Program
{
    private static int _assertions;
    private static int _wiring;
    private static string _root;

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new InvalidOperationException($"ASSERT {_assertions}: {message}");
    }

    private static void Near(float actual, float expected, string message, float epsilon = 0.001f)
        => Assert(Math.Abs(actual - expected) <= epsilon, $"{message}; expected={expected}, actual={actual}");

    private static void Wire(bool condition, string message)
    {
        _wiring++;
        if (!condition) throw new InvalidOperationException($"WIRING {_wiring}: {message}");
    }

    private static GoodsRecipe Recipe(int output, int innovation = 0) => new GoodsRecipe
    {
        outputGoodsId = output,
        outputAmount = 3f,
        requiredInnovation = innovation,
        inputs = new List<RecipeIngredient> { new RecipeIngredient { goodsId = 1, amount = 2f } }
    };

    private static TradeCenter Region(float input = 20f)
    {
        TradeCenter region = new TradeCenter { regionId = 0, inventoryCapacity = 1000f };
        region.inventory[1] = input;
        return region;
    }

    private static void ProductionConservation()
    {
        RecipeCatalog.Reset();
        RecipeCatalog.Register(Recipe(100));
        RecipeCatalog.Register(Recipe(101, 999));
        InnovationTree innovations = new InnovationTree();
        TradeCenter region = Region();
        SettlementMarket market = new SettlementMarket(100f);
        Assert(SettlementProduction.ProcessRegionalRecipe(market, region, 100,
            out float produced, out float delivered, innovations, -1, null), "unowned basic recipe succeeds");
        Near(produced, 3f, "real recipe output");
        Near(delivered, 3f, "output actually enters region");
        Near(region.inventory[1], 18f, "exact input amount leaves region");
        Near(region.inventory[100], 3f, "no duplicated output remains locally");
        Near(market.GetStock(1), 0f, "transferred inputs are consumed");
        Near(market.GetStock(100), 0f, "delivered output leaves local stock");

        TradeCenter gatedRegion = Region();
        SettlementMarket gatedMarket = new SettlementMarket(100f);
        Assert(!SettlementProduction.ProcessRegionalRecipe(gatedMarket, gatedRegion, 101,
            out produced, out delivered, innovations, -1, null), "innovation gate rejects unowned recipe");
        Near(produced + delivered, 0f, "rejected recipe has no product");
        Near(gatedRegion.inventory[1], 20f, "rejected recipe does not pre-consume input");
        Near(gatedMarket.TotalStock(), 0f, "rejected recipe does not stage input locally");

        GoodsRecipe buildingRecipe = Recipe(102);
        buildingRecipe.requiredBuilding = 200;
        RecipeCatalog.Register(buildingRecipe);
        TradeCenter buildingRegion = Region();
        SettlementMarket buildingMarket = new SettlementMarket(100f);
        Assert(!SettlementProduction.ProcessRegionalRecipe(buildingMarket, buildingRegion, 102,
            out produced, out delivered, innovations, -1, null), "missing building query never satisfies building gate");
        Near(buildingRegion.inventory[1], 20f, "missing building query does not consume input");
        Assert(!SettlementProduction.ProcessRegionalRecipe(buildingMarket, buildingRegion, 102,
            out produced, out delivered, innovations, -1, _ => false), "absent real building rejects recipe");
        Assert(SettlementProduction.ProcessRegionalRecipe(buildingMarket, buildingRegion, 102,
            out produced, out delivered, innovations, -1, _ => true), "completed building callback permits recipe");
        Near(buildingRegion.inventory[102], 3f, "building-gated output is actually delivered");

        TradeCenter shortRegion = Region(1f);
        SettlementMarket shortMarket = new SettlementMarket(100f);
        Assert(!SettlementProduction.ProcessRegionalRecipe(shortMarket, shortRegion, 100,
            out produced, out delivered, innovations, -1, null), "insufficient input rejects craft");
        Near(shortRegion.inventory[1], 1f, "insufficient input is not partially removed");
        Near(shortMarket.TotalStock(), 0f, "insufficient input is not partially staged");

        region.inventoryCapacity = region.GetTotalInventory();
        Assert(SettlementProduction.ProcessRegionalRecipe(market, region, 100,
            out produced, out delivered, innovations, -1, null), "craft can succeed when region output is full");
        Near(produced, 3f, "full-region craft still produces real local output");
        Near(delivered, 2f, "consuming regional inputs frees exactly two units of output capacity");
        Near(market.GetStock(100), 1f, "unaccepted output remains local without duplication");
        Near(region.inventory[1], 16f, "second craft consumes exactly two more inputs");
        Near(region.inventory[100], 5f, "region holds first delivery and actual partial second delivery");

        region.inventory[1] = 0f;
        region.inventoryCapacity = 1000f;
        Assert(SettlementProduction.ProcessRegionalRecipe(market, region, 100,
            out produced, out delivered, innovations, -1, null), "stored output resumes delivery");
        Near(produced, 0f, "no new craft without input");
        Near(delivered, 1f, "previous local output is delivered first");
        Near(region.inventory[100], 6f, "region contains all actual full and partial deliveries");
        Near(market.GetStock(100), 0f, "resumed delivery does not duplicate local output");
    }

    private static void ExchangeAndRuntime()
    {
        SettlementData settlement = new SettlementData { population = 40f };
        SettlementMarketEmergence.RecordExchange(settlement, 100f);
        Near(settlement.tradePower, 1f, "real exchange accumulates trade power");
        Assert(!SettlementMarketEmergence.TryForm(settlement, 100f), "population below fifty has no fixed market");
        settlement.population = 60f;
        SettlementMarketEmergence.RecordExchange(settlement, 5000f);
        Assert(SettlementMarketEmergence.TryForm(settlement, 5000f), "population and real delivery form market");
        Near(settlement.tradePower, 51f, "trade power accumulates actual delivered value");
        Assert(settlement.hasMarket && settlement.market != null, "market object and flag agree");
        settlement.market.AddStock(77, 2f);
        SettlementMarketEmergence.RecordExchange(settlement, 100f);
        SettlementMarketEmergence.TryForm(settlement, 100f);
        Near(settlement.market.GetStock(77), 2f, "repeated exchange preserves existing inventory");
        float before = settlement.tradePower;
        SettlementMarketEmergence.RecordExchange(settlement, 0f);
        SettlementMarketEmergence.RecordExchange(settlement, float.NaN);
        Near(settlement.tradePower, before, "zero and NaN do not create trade power");

        RecipeCatalog.Reset();
        RecipeCatalog.Register(Recipe(100));
        RecipeCatalog.Register(Recipe(101, 999));
        TradeCenter region = Region();
        GameWorld world = new GameWorld
        {
            tiles = new[] { new TileData { regionId = 0, ownerRealmId = -1 } },
            tradeCenters = new Dictionary<int, TradeCenter> { [0] = region },
            goodsDefs = new Dictionary<int, GoodsDef> { [100] = new GoodsDef { goodsId = 100, baseValue = 2f } }
        };
        SettlementData natural = new SettlementData { tileIndex = 0, population = 60f, hasMarket = false };
        var settlements = new Dictionary<int, SettlementData> { [0] = natural };
        new SettlementProductionRuntime(settlements, world.tiles, world).DailyTick();
        Near(region.inventory[1], 18f, "runtime allows basic production before a realm");
        Near(region.inventory[100], 3f, "runtime delivers actual output");
        Assert(natural.hasMarket && natural.market != null, "actual local output forms natural market");
        Near(natural.tradePower, 0.06f, "runtime values real delivery using goods definition");

        RecipeCatalog.Reset();
        GoodsRecipe buildingOnly = Recipe(102);
        buildingOnly.requiredBuilding = 200;
        RecipeCatalog.Register(buildingOnly);
        TradeCenter buildingRegion = Region();
        GameWorld buildingWorld = new GameWorld
        {
            tiles = new[] { new TileData { regionId = 0, ownerRealmId = -1 } },
            tradeCenters = new Dictionary<int, TradeCenter> { [0] = buildingRegion },
            goodsDefs = new Dictionary<int, GoodsDef> { [102] = new GoodsDef { goodsId = 102, baseValue = 1f } }
        };
        SettlementData craftSettlement = new SettlementData { tileIndex = 0, population = 60f };
        var craftSettlements = new Dictionary<int, SettlementData> { [0] = craftSettlement };
        new SettlementProductionRuntime(craftSettlements, buildingWorld.tiles, buildingWorld).DailyTick();
        Near(buildingRegion.inventory[1], 20f, "runtime without completed building consumes nothing");
        Near(buildingRegion.inventory.GetValueOrDefault(102), 0f, "runtime without completed building has no output");
        buildingWorld.Buildings.ByTile[0] = new List<ActiveBuilding>
        {
            new ActiveBuilding { buildingId = 200, isComplete = false }
        };
        new SettlementProductionRuntime(craftSettlements, buildingWorld.tiles, buildingWorld).DailyTick();
        Near(buildingRegion.inventory[1], 20f, "unfinished building does not unlock runtime recipe");
        buildingWorld.Buildings.ByTile[0][0].isComplete = true;
        new SettlementProductionRuntime(craftSettlements, buildingWorld.tiles, buildingWorld).DailyTick();
        Near(buildingRegion.inventory[1], 18f, "same-tile completed building unlocks real input consumption");
        Near(buildingRegion.inventory[102], 3f, "same-tile completed building produces real output");
    }

    private static SettlementData LaborWorld(out GameWorld world, float food = 2000f)
    {
        world = new GameWorld
        {
            tiles = new[]
            {
                new TileData
                {
                    regionId = 0,
                    ownerRealmId = -1,
                    populationBlocks = new List<PopulationBlock>
                    {
                        new PopulationBlock { count = 1000f, raceId = 2, cultureId = 3, faithId = 4, socialClass = GameEnums.SocialClass.Peasant }
                    }
                }
            }
        };
        StateFormationSystem.AvailableFood = food;
        return new SettlementData { tileIndex = 0, population = 1000f, hasMarket = true, tradePower = 60f };
    }

    private static float CountClass(GameWorld world, GameEnums.SocialClass socialClass)
    {
        float total = 0f;
        foreach (PopulationBlock block in world.tiles[0].populationBlocks)
            if (block.socialClass == socialClass) total += block.count;
        return total;
    }

    private static void LaborConservation()
    {
        SettlementData settlement = LaborWorld(out GameWorld world);
        Near(SettlementLocalSpecialization.DifferentiateLocalLabor(world, settlement, 90), 45f,
            "ninety-day batch scales population transfer");
        Near(PopulationLedger.Total(world.tiles[0]), 1000f, "first transfer conserves total population");
        Near(CountClass(world, GameEnums.SocialClass.MerchantFreeman), 45f, "first real freeman population");
        Near(SettlementLocalSpecialization.DifferentiateLocalLabor(world, settlement, 90), 45f,
            "second batch continues gradual differentiation");
        Near(SettlementLocalSpecialization.DifferentiateLocalLabor(world, settlement, 90), 30f,
            "third batch stops at twelve percent target");
        Near(SettlementLocalSpecialization.DifferentiateLocalLabor(world, settlement, 90), 0f,
            "satisfied target does not create population");
        Near(CountClass(world, GameEnums.SocialClass.MerchantFreeman), 120f,
            "unowned settlement reaches required nonfarm share through real labor");
        Near(CountClass(world, GameEnums.SocialClass.Peasant), 880f,
            "remaining peasants are exact complement");
        Near(PopulationLedger.Total(world.tiles[0]), 1000f, "all transfers conserve total population");
        Assert(SettlementLocalSpecialization.HasCentralPlaceRole(settlement), "real trade accumulation supplies central-place role");

        SettlementData hungry = LaborWorld(out GameWorld hungryWorld, 100f);
        Near(SettlementLocalSpecialization.DifferentiateLocalLabor(hungryWorld, hungry, 90), 0f,
            "insufficient food prevents nonfarm expansion");
        Near(CountClass(hungryWorld, GameEnums.SocialClass.MerchantFreeman), 0f,
            "hungry world has no manufactured freeman population");
        SettlementData noMarket = LaborWorld(out GameWorld noMarketWorld);
        noMarket.hasMarket = false;
        Near(SettlementLocalSpecialization.DifferentiateLocalLabor(noMarketWorld, noMarket, 90), 0f,
            "no market means no exchange-driven specialization");
        noMarket.hasMarket = true;
        noMarket.tradePower = 0f;
        Near(SettlementLocalSpecialization.DifferentiateLocalLabor(noMarketWorld, noMarket, 90), 0f,
            "no trade or central function means no target nonfarm share");

        SettlementData split = LaborWorld(out GameWorld splitWorld);
        splitWorld.tiles[0].populationBlocks = new List<PopulationBlock>
        {
            new PopulationBlock { count = 10f, raceId = 2, cultureId = 3, faithId = 4, socialClass = GameEnums.SocialClass.Peasant },
            new PopulationBlock { count = 990f, raceId = 2, cultureId = 3, faithId = 4, socialClass = GameEnums.SocialClass.Peasant }
        };
        Near(SettlementLocalSpecialization.DifferentiateLocalLabor(splitWorld, split, 90), 45f,
            "small first peasant block does not stall the requested batch");
        Near(CountClass(splitWorld, GameEnums.SocialClass.MerchantFreeman), 45f,
            "batch continues into later real peasant blocks");
        Near(PopulationLedger.Total(splitWorld.tiles[0]), 1000f,
            "multi-block transfer conserves exact population");
    }

    private static GoodsRecipe DuplicateRecipe(int output, float outputAmount = 2f)
    {
        return new GoodsRecipe
        {
            outputGoodsId = output,
            outputAmount = outputAmount,
            inputs = new List<RecipeIngredient>
            {
                new RecipeIngredient { goodsId = 1, amount = 0.75f },
                new RecipeIngredient { goodsId = 1, amount = 0.75f }
            }
        };
    }

    private static void DuplicateIngredientsAndAtomicity()
    {
        RecipeCatalog.Reset();
        RecipeCatalog.Register(DuplicateRecipe(200));
        InnovationTree innovations = new InnovationTree();
        SettlementMarket local = new SettlementMarket(20f);
        local.AddStock(1, 1f);
        Assert(!SettlementProduction.TryCraft(local, 200, out float produced),
            "duplicate entries cannot each spend the same local stock");
        Near(produced, 0f, "rejected duplicate recipe has no output");
        Near(local.GetStock(1), 1f, "rejected duplicate recipe does not partially consume");
        Near(local.GetStock(200), 0f, "rejected duplicate recipe creates no product");
        Assert(local.AddStock(1, 0.5f), "combined requirement can be completed with real stock");
        Assert(SettlementProduction.TryCraft(local, 200, out produced),
            "combined duplicate requirement succeeds when total input exists");
        Near(produced, 2f, "valid duplicate recipe output");
        Near(local.GetStock(1), 0f, "combined duplicate requirement consumes exact total");
        Near(local.GetStock(200), 2f, "valid duplicate recipe creates one batch");

        TradeCenter shortRegion = Region(1f);
        SettlementMarket shortLocal = new SettlementMarket(20f);
        Assert(!SettlementProduction.ProcessRegionalRecipe(shortLocal, shortRegion, 200,
            out produced, out float delivered, innovations, -1, null),
            "regional duplicate inputs use combined requirement");
        Near(produced + delivered, 0f, "insufficient regional duplicate recipe has no production or delivery");
        Near(shortRegion.inventory[1], 1f, "insufficient regional duplicate recipe does not remove input");
        Near(shortLocal.TotalStock(), 0f, "insufficient regional duplicate recipe stages nothing");
        Near(shortRegion.AddGoodsReturningAccepted(1, 0.5f), 0.5f, "real regional stock completes duplicate requirement");
        Assert(SettlementProduction.ProcessRegionalRecipe(shortLocal, shortRegion, 200,
            out produced, out delivered, innovations, -1, null), "regional duplicate recipe succeeds with total stock");
        Near(produced, 2f, "regional duplicate recipe produces real output");
        Near(delivered, 2f, "regional duplicate output is actually delivered");
        Near(shortRegion.inventory.GetValueOrDefault(1), 0f, "regional duplicate input is fully consumed");
        Near(shortRegion.inventory[200], 2f, "regional duplicate output has one authoritative copy");
        Near(shortLocal.GetStock(200), 0f, "delivered duplicate output is not mirrored locally");

        RecipeCatalog.Reset();
        GoodsRecipe changingGate = Recipe(201);
        changingGate.requiredBuilding = 200;
        RecipeCatalog.Register(changingGate);
        TradeCenter rollbackRegion = Region();
        SettlementMarket rollbackLocal = new SettlementMarket(100f);
        int gateChecks = 0;
        Assert(!SettlementProduction.ProcessRegionalRecipe(rollbackLocal, rollbackRegion, 201,
            out produced, out delivered, innovations, -1, _ => ++gateChecks == 1),
            "second gate failure rejects the batch after regional transfer");
        Assert(gateChecks == 2, "failure probe actually reaches the post-transfer gate");
        Near(produced + delivered, 0f, "post-transfer failure has no product or delivery");
        Near(rollbackRegion.inventory[1], 20f, "post-transfer failure restores exact regional input");
        Near(rollbackLocal.TotalStock(), 0f, "post-transfer failure restores exact local input");

        RecipeCatalog.Reset();
        RecipeCatalog.Register(DuplicateRecipe(202, float.NaN));
        SettlementMarket invalidOutput = new SettlementMarket(20f);
        invalidOutput.AddStock(1, 2f);
        Assert(!SettlementProduction.TryCraft(invalidOutput, 202, out produced), "NaN output is rejected before mutation");
        Near(produced, 0f, "NaN output reports no production");
        Near(invalidOutput.GetStock(1), 2f, "NaN output does not consume inputs");
        Near(invalidOutput.GetStock(202), 0f, "NaN output creates no stock");
    }

    private static void InvalidInventoryMutations()
    {
        SettlementMarket invalidCapacity = new SettlementMarket(float.NaN);
        Near(invalidCapacity.capacity, 0f, "NaN local capacity becomes closed storage");
        Assert(!invalidCapacity.AddStock(1, 1f), "NaN capacity cannot accept stock");
        SettlementMarket local = new SettlementMarket(20f);
        Assert(local.AddStock(1, 5f), "valid local stock baseline");
        Assert(!local.AddStock(1, float.NaN), "local stock rejects NaN addition");
        Assert(!local.AddStock(1, float.PositiveInfinity), "local stock rejects infinite addition");
        Assert(!local.AddStock(1, -1f), "local stock rejects negative addition");
        Assert(!local.TryTake(1, float.NaN), "local stock rejects NaN removal");
        Assert(!local.TryTake(1, -1f), "negative local removal cannot create stock");
        Near(local.GetStock(1), 5f, "rejected local mutations preserve original stock");
        local.inventory[2] = float.NaN;
        Assert(!local.TryTake(2, 1f), "poisoned local stack cannot be removed as valid input");
        Assert(!local.AddStock(1, 1f), "poisoned local total rejects further additions");
        Assert(float.IsNaN(local.inventory[2]), "failed mutation does not erase evidence or convert it to valid stock");

        TradeCenter region = Region(5f);
        Near(region.AddGoodsReturningAccepted(1, float.NaN), 0f, "region rejects NaN addition");
        Near(region.AddGoodsReturningAccepted(1, float.PositiveInfinity), 0f, "region rejects infinite addition");
        Near(region.AddGoodsReturningAccepted(1, -1f), 0f, "region rejects negative addition");
        Assert(!region.RemoveGoods(1, float.NaN), "region rejects NaN removal");
        Assert(!region.RemoveGoods(1, -1f), "negative regional removal cannot create stock");
        Near(region.inventory[1], 5f, "rejected regional mutations preserve original stock");
        region.inventory[2] = float.NaN;
        Near(region.AddGoodsReturningAccepted(2, 1f), 0f, "poisoned regional stack rejects addition");
        Assert(!region.RemoveGoods(2, 1f), "poisoned regional stack rejects removal");
        Assert(float.IsNaN(region.inventory[2]), "regional failure preserves the invalid stack for diagnostics");
    }

    private static string Read(string relative) => File.ReadAllText(Path.Combine(_root, relative));

    private static void Wiring()
    {
        const string sim = "MyriadCreation/Assets/Scripts/Simulation/";
        const string system = sim + "MyriadCreation.Simulation.Systems/";
        string runtime = Read(system + "SettlementProductionRuntime.cs");
        Wire(runtime.Contains("SettlementProduction.ProcessRegionalRecipe"), "runtime uses real regional recipe executor");
        Wire(!runtime.Contains("if (realmId < 0) continue"), "runtime has no pre-state production deadlock");
        Wire(runtime.Contains("SettlementMarketEmergence.RecordExchange")
            && runtime.Contains("SettlementMarketEmergence.TryForm"), "runtime records real exchange before market formation");
        string economy = Read(system + "EconomyManager.cs");
        Wire(economy.Contains("SettlementMarketEmergence.RecordExchange(settlement, deliveredValue)")
            && economy.Contains("SettlementMarketEmergence.TryForm(settlement, deliveredValue"), "caravan delivery shares exchange facts");
        Wire(economy.Contains("byFaceValue") && economy.Contains("a.CompareTo(b)"), "multi-metal coinage has deterministic value priority");
        Wire(economy.Contains("读档不得静默销毁既有在途货物"), "restored cargo is not silently capacity-truncated");
        string settlementSystem = Read(system + "SettlementSimulationSystem.cs");
        Wire(settlementSystem.Contains("SettlementLocalSpecialization.DifferentiateLocalLabor"), "typology tick drives real local specialization");
        string evolution = Read(system + "SettlementEvolutionSystem.cs");
        Wire(evolution.Contains("SettlementLocalSpecialization.HasCentralPlaceRole"), "urbanization reads shared central-place rule");
        Wire(evolution.Contains("SettlementTypologySystem.DeriveInitialType"), "camp evolution derives real geographic type");
        string urban = evolution.Substring(0, evolution.IndexOf("EnvironmentalCollapseDays", StringComparison.Ordinal));
        Wire(!urban.Contains("Innovation"), "city formation has no new innovation prerequisite");
        string host = Read(system + "StateFormationRuntime/StateFormationHost.cs");
        Wire(host.Contains("GrantInnovation"), "founding knowledge remains post-formation grant");

        string generation = Read(sim + "MyriadCreation.Simulation.WorldState/GameWorld.Generation.cs");
        Wire(generation.Contains("异步入口与同步入口使用同一最终气候"), "async generation receives unified climate finalization");
        int climate = generation.IndexOf("CalculateClimate();", StringComparison.Ordinal);
        int clamp = generation.IndexOf("ClampFertilityToCurrentClimate();", climate, StringComparison.Ordinal);
        Wire(climate >= 0 && clamp > climate, "seed generation clamps fertility after final climate");
        Wire(!generation.Contains("因此仅保留 RecalculateHydrology 内部那一次"), "GenerateAll comment matches two necessary recalculations");

        using (JsonDocument recipes = JsonDocument.Parse(Read("MyriadCreation/Assets/StreamingAssets/Base/Crafting/Recipes.json")))
        {
            bool wheatBasic = false, riceBasic = false, bronzeStillGated = false;
            foreach (JsonElement recipe in recipes.RootElement.GetProperty("recipes").EnumerateArray())
            {
                string id = recipe.GetProperty("recipeId").GetString();
                int innovation = recipe.GetProperty("requiredInnovation").GetInt32();
                if (id == "mill_wheat") wheatBasic = innovation == 0;
                if (id == "mill_rice") riceBasic = innovation == 0;
                if (id == "alloy_bronze") bronzeStillGated = innovation > 0;
            }
            Wire(wheatBasic && riceBasic, "real hand milling recipes are available without formal innovation");
            Wire(bronzeStillGated, "metallurgy remains innovation-gated in real content");
        }

        string saveRoundTrip = Read("MyriadCreation/Assets/Tests/EditMode/SaveSystemRoundTripTests.cs");
        Wire(saveRoundTrip.Contains("caravans") && saveRoundTrip.Contains("nextCaravanId"), "Unity main-save caravan test source remains present");
        string naturalTests = Read("MyriadCreation/Assets/Tests/EditMode/NaturalSettlementChainTests.cs");
        Wire(naturalTests.Contains("RecipeCatalog.Initialize(Application.streamingAssetsPath)")
            && naturalTests.Contains("SettlementEvolutionSystem.TryUrbanize"), "Unity natural chain tests use real content and urbanization");

        string production = Read(system + "SettlementProduction.cs");
        Wire(production.Contains("TryAggregateInputs") && production.Contains("CaptureStocks")
            && production.Contains("RestoreStocks"), "production uses aggregate requirements and exact stock restoration");
        Wire((production.Contains("|| !TryCraftCore(market, outputGoodsId")
                || production.Contains("|| !TryCraftCore(market, recipe"))
            && production.Contains("RestoreStocks(market.inventory, inputIds, localBefore)"),
            "post-transfer craft failure restores both inventory sides");
        Wire(production.Contains("accepted > stock + 0.0001f")
            && production.Contains("RestoreStocks(region.inventory, goodsIds, regionBefore)"),
            "delivery rejects invalid acceptance and restores region on local removal failure");
        Wire(!production.Contains("transferredIndices"), "old best-effort partial transfer rollback is removed");
        string catalog = Read("MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Modding/RecipeCatalog.cs");
        Wire(catalog.Contains("var required = new Dictionary<int, float>()")
            && catalog.Contains("required.GetValueOrDefault"), "real recipe catalog validates combined duplicate ingredients");
        string localMarket = Read("MyriadCreation/Assets/Scripts/World/MyriadCreation.World.Settlement/SettlementMarket.cs");
        string tradeCenter = Read(sim + "MyriadCreation.Simulation.State/TradeCenter.cs");
        Wire(localMarket.Contains("!IsFinite(amount)") && localMarket.Contains("!IsFinite(resultingTotal)"),
            "local stock mutation rejects non-finite input and results");
        Wire(tradeCenter.Contains("float.IsNaN(resultingStock)")
            && tradeCenter.Contains("amount <= 0f || float.IsNaN(amount)"),
            "regional stock mutation rejects invalid additions and removals");
        string recipeTests = Read("MyriadCreation/Assets/Tests/EditMode/RecipeTests.cs");
        string marketTests = Read("MyriadCreation/Assets/Tests/EditMode/SettlementMarketTests.cs");
        string economyTests = Read("MyriadCreation/Assets/Tests/EditMode/EconomyConservationTests.cs");
        Wire(recipeTests.Contains("CanCraft_DuplicateIngredientsUseCombinedRequirement_AndRejectInvalidAmounts")
            && marketTests.Contains("StockMutations_RejectNonFiniteAndNegativeAmounts_WithoutChangingInventory")
            && economyTests.Contains("TradeCenter_MutationsRejectInvalidAmounts_WithoutCreatingOrRemovingStock"),
            "Unity test sources include aggregate recipe and invalid stock regressions");
    }

    public static void Main()
    {
        _root = Environment.GetEnvironmentVariable("PROJECT_ROOT")
            ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
        ProductionConservation();
        ExchangeAndRuntime();
        LaborConservation();
        DuplicateIngredientsAndAtomicity();
        InvalidInventoryMutations();
        Wiring();
        Console.WriteLine($"PRODUCTION_TRANSACTION_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
    }
}
