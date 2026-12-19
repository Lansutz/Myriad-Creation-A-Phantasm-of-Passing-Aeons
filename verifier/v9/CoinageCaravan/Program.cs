using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.Units;
using MyriadCreation.World.Hydrology;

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

    private static GoodsDef Metal(int id = 53, float value = 5f) => new GoodsDef
    { goodsId = id, goodsName = "铜", category = GameEnums.GoodsCategory.Metal, baseValue = value, weight = 0.15f };

    private static GoodsDef Food() => new GoodsDef
    { goodsId = 0, goodsName = "粮食", category = GameEnums.GoodsCategory.Food, baseValue = 1f, weight = 0.1f, edible = true };

    private static EconomyManager Economy(Dictionary<int, RealmData> realms = null,
        Dictionary<int, TradeCenter> centers = null, Dictionary<int, GoodsDef> goods = null)
        => new EconomyManager(new TileData[0], centers ?? new Dictionary<int, TradeCenter>(),
            goods ?? new Dictionary<int, GoodsDef> { [0] = Food(), [53] = Metal() },
            new CurrencySystem(), new TaxSystem(), realms);

    private static void DirectMinting()
    {
        CurrencySystem currency = new CurrencySystem();
        RealmData realm = new RealmData { realmId = 1, treasury = 0f, currencySystem = currency };
        TreasuryVault vault = TreasuryLedger.NationalVault(realm);
        vault.Add(53, 10f);
        vault.Add(0, 5f);
        Assert(!currency.TryMintCoin(realm, 53, 10f, Metal(), out float face, out _), "locked coinage fails");
        Near(face, 0f, "locked coinage returns zero face value");
        Near(vault.Get(53), 10f, "locked coinage does not consume metal");
        Near(realm.treasury, 0f, "locked coinage does not create money");
        Assert(currency.UnlockCoinage(), "first innovation unlock advances the stage");
        Assert(!currency.UnlockCoinage(), "repeated unlock is idempotent");
        Near(realm.treasury, 0f, "unlock alone does not issue currency");
        Near(vault.Get(53), 10f, "unlock alone does not consume reserve metal");
        Assert(!currency.TryMintCoin(realm, 0, 5f, Food(), out face, out _), "food cannot be minted as metal coin");
        Near(vault.Get(0), 5f, "invalid mint does not consume food");
        Assert(currency.TryMintCoin(realm, 53, 10f, Metal(), out face, out string reason), "real metal mint succeeds: " + reason);
        Near(face, 50f, "ten copper units at base value five yield fifty");
        Near(realm.treasury, 50f, "face value enters the unique treasury balance");
        Near(vault.Get(53), 0f, "mint consumes the actual metal once");
        Near(currency.mintedCoinInCirculation, 50f, "coin circulation records issued face value");
        Assert(!currency.TryMintCoin(realm, 53, 10f, Metal(), out face, out _), "empty reserve cannot mint again");
        Near(realm.treasury, 50f, "failed mint does not duplicate treasury income");
    }

    private static void ScheduledCoinage()
    {
        RealmData realm = new RealmData { realmId = 2, treasury = 0f };
        realm.currencySystem.UnlockCoinage();
        TreasuryVault vault = TreasuryLedger.NationalVault(realm);
        vault.Add(53, 20f);
        EconomyManager economy = Economy(new Dictionary<int, RealmData> { [2] = realm });
        Assert(economy.ProcessCoinage(100) == 1, "first scheduled mint operation");
        Near(realm.treasury, 50f, "daily metal budget limits first mint");
        Near(vault.Get(53), 10f, "first scheduled mint consumes ten units");
        Assert(economy.ProcessCoinage(101) == 1, "second scheduled mint operation");
        Near(realm.treasury, 100f, "second mint reaches treasury target");
        Near(vault.Get(53), 0f, "second mint consumes remaining required metal");
        Near(realm.currencySystem.mintedCoinInCirculation, 100f, "circulation accumulates actual issued value");
        vault.Add(53, 10f);
        Assert(economy.ProcessCoinage(102) == 0, "treasury target prevents automatic stock draining");
        Near(vault.Get(53), 10f, "satisfied treasury leaves new reserve intact");
        RealmTreasury.Set(realm, 0f);
        realm.currencySystem.DebaseCoin(0.5f);
        Near(realm.currencySystem.inflationRate, 0.25f, "debasement inflation uses actual purity reduction");
        Assert(economy.ProcessCoinage(103) == 1, "debased scheduled mint succeeds");
        Near(realm.treasury, 100f, "half purity doubles face value per metal unit");
        Near(vault.Get(53), 0f, "debased mint still consumes physical metal");
        Near(realm.currencySystem.mintedCoinInCirculation, 200f, "circulation tracks both issuance episodes");
        realm.currencySystem.DebaseCoin(10f);
        Near(realm.currencySystem.coinPurity, 0.1f, "purity is clamped");
        Near(realm.currencySystem.inflationRate, 0.45f, "clamped debasement adds only actual reduction");
    }

    private static void CaravanRoundTrip()
    {
        TradeCenter origin = new TradeCenter { regionId = 0, inventoryCapacity = 10000f };
        TradeCenter destination = new TradeCenter { regionId = 1, inventoryCapacity = 10000f };
        destination.inventory[99] = 10000f;
        origin.tradeRoutes.Add(new TradeRoute { fromRegionId = 0, toRegionId = 1 });
        var centers = new Dictionary<int, TradeCenter> { [0] = origin, [1] = destination };
        EconomyManager source = Economy(centers: centers);
        Caravan caravan = new Caravan
        {
            caravanId = 7, fromRegionId = 0, toRegionId = 1, currentNodeIndex = 2,
            capacity = 333f, speed = 1.75f, isMoving = false,
            transportMode = TransportMode.Sea, moveProgress = 0.375f
        };
        caravan.cargo[0] = 50f;
        source.RegisterCaravan(caravan);
        source.MoveCaravans();
        List<CaravanSaveData> saved = source.CaptureCaravans();
        var jsonOptions = new JsonSerializerOptions { IncludeFields = true };
        string json = JsonSerializer.Serialize(saved, jsonOptions);
        List<CaravanSaveData> deserialized = JsonSerializer.Deserialize<List<CaravanSaveData>>(json, jsonOptions);
        EconomyManager restored = Economy(centers: centers);
        restored.RestoreCaravans(deserialized, source.NextCaravanId);
        List<CaravanSaveData> loaded = restored.CaptureCaravans();
        Assert(loaded.Count == 1, "one saved caravan restored once");
        Assert(loaded[0].caravanId == 7 && loaded[0].fromRegionId == 0 && loaded[0].toRegionId == 1, "route endpoints survive");
        Assert(loaded[0].currentNodeIndex == 2, "current route node survives");
        Near(loaded[0].capacity, 333f, "capacity survives");
        Near(loaded[0].speed, 1.75f, "speed survives");
        Assert(!loaded[0].isMoving && loaded[0].transportMode == TransportMode.Sea, "arrival and transport mode survive");
        Near(loaded[0].moveProgress, 0.375f, "move progress survives");
        Assert(loaded[0].stuckDays == 1, "stuck day survives");
        Assert(loaded[0].cargo.Count == 1 && loaded[0].cargo[0].goodsId == 0, "cargo id survives");
        Near(loaded[0].cargo[0].amount, 50f, "cargo amount survives");
        Assert(restored.NextCaravanId == 8, "next id advances beyond restored id");
        for (int day = 2; day <= 4; day++) restored.MoveCaravans();
        Assert(restored.GetActiveCaravans().Count == 1, "restored grace period does not retire early");
        restored.MoveCaravans();
        Assert(restored.GetActiveCaravans().Count == 0, "fifth accumulated stuck day retires");
        Near(origin.inventory.GetValueOrDefault(0, 0f), 50f, "retired restored caravan returns real cargo");
        restored.RestoreCaravans(null, 0);
        Assert(restored.GetActiveCaravans().Count == 0 && restored.NextCaravanId == 1,
            "legacy null segment restores an empty queue and safe id default");
    }

    private static void ResumeMovementAndInvalidEntries()
    {
        TradeCenter origin = new TradeCenter { regionId = 0, inventoryCapacity = 1000f };
        TradeCenter destination = new TradeCenter { regionId = 1, inventoryCapacity = 1000f };
        origin.tradeRoutes.Add(new TradeRoute
        {
            fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f,
            nodeTileIndices = new List<int> { 0, 1 }
        });
        var centers = new Dictionary<int, TradeCenter> { [0] = origin, [1] = destination };
        EconomyManager source = Economy(centers: centers);
        Caravan caravan = new Caravan
        { caravanId = 20, fromRegionId = 0, toRegionId = 1, currentNodeIndex = 0,
          speed = 1f, isMoving = true, moveProgress = 0.75f };
        caravan.cargo[0] = 5f;
        source.RegisterCaravan(caravan);
        EconomyManager restored = Economy(centers: centers);
        restored.RestoreCaravans(source.CaptureCaravans(), source.NextCaravanId);
        restored.MoveCaravans();
        CaravanSaveData moving = restored.CaptureCaravans()[0];
        Assert(moving.currentNodeIndex == 1 && moving.isMoving, "movement resumes from saved progress rather than restarting");
        Near(moving.moveProgress, 0f, "completed edge resets only the edge progress");
        Assert(destination.inventory.GetValueOrDefault(0, 0f) == 0f, "intermediate node does not deliver early");
        restored.MoveCaravans();
        Assert(restored.GetActiveCaravans().Count == 0, "arrival after resumed movement delivers and retires");
        Near(destination.inventory.GetValueOrDefault(0, 0f), 5f, "resumed movement conserves delivered cargo");
        Assert(restored.NextCaravanId == 21, "new ids continue after restored movement");

        var invalid = new List<CaravanSaveData>
        {
            new CaravanSaveData { caravanId = 30, cargo = new List<CaravanCargoSaveData>
            {
                new CaravanCargoSaveData { goodsId = 0, amount = 2f },
                new CaravanCargoSaveData { goodsId = -1, amount = 99f },
                new CaravanCargoSaveData { goodsId = 0, amount = -4f }
            } },
            new CaravanSaveData { caravanId = 30, cargo = new List<CaravanCargoSaveData>
            { new CaravanCargoSaveData { goodsId = 0, amount = 100f } } }
        };
        restored.RestoreCaravans(invalid, 1);
        List<CaravanSaveData> cleaned = restored.CaptureCaravans();
        Assert(cleaned.Count == 1, "duplicate id does not duplicate a caravan");
        Assert(cleaned[0].cargo.Count == 1, "invalid cargo entries are omitted");
        Near(cleaned[0].cargo[0].amount, 2f, "valid cargo survives invalid-entry filtering");
        Assert(restored.NextCaravanId == 31, "invalid and duplicate entries cannot rewind next id");
    }

    private static string Read(string root, string relative)
    {
        string path = Path.Combine(root, relative);
        Assert(File.Exists(path), "source exists: " + relative);
        return File.ReadAllText(path);
    }

    private static void Wiring()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string simulation = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
        Assert(simulation.Contains("innovationId == CurrencySystem.CoinageInnovationId")
            && simulation.Contains("value.currencySystem.UnlockCoinage()"),
            "real innovation completion event unlocks coinage"); _wiring++;
        string economy = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/EconomyManager.cs");
        Assert(economy.Contains("ProcessCoinage(absoluteDay);")
            && economy.Contains("currency.TryMintCoin(realm, goodsId, amount, def"),
            "economic daily step performs demand-limited real minting"); _wiring++;
        Assert(economy.Contains("public List<CaravanSaveData> CaptureCaravans()")
            && economy.Contains("public void RestoreCaravans(List<CaravanSaveData> saved"),
            "existing EconomyManager owns caravan capture and restore"); _wiring++;
        string schedule = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/EconomySchedule.cs");
        Assert(schedule.Contains("economy.DailyTick(context.deltaDays, absoluteDay)")
            && schedule.Contains("new EconomyDayTickedEvent(absoluteDay)"),
            "economy and event share the actual current day"); _wiring++;
        string saveData = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveData.cs");
        Assert(saveData.Contains("public List<CaravanSaveData> caravans")
            && saveData.Contains("public int nextCaravanId = 1"), "main save schema has optional caravan state"); _wiring++;
        string saveSystem = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveSystem.cs");
        Assert(saveSystem.Contains("data.caravans = economy?.CaptureCaravans()")
            && saveSystem.Contains("data.nextCaravanId = economy?.NextCaravanId")
            && saveSystem.Contains("RestoreCaravans(data.caravans, data.nextCaravanId)"),
            "main SaveSystem captures and restores the live economy queue"); _wiring++;
        string currency = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CurrencySystem.cs");
        Assert(!currency.Contains("amountMinted") && currency.Contains("nationalVault.TrySpend")
            && currency.Contains("RealmTreasury.Add(realm, faceValue)"),
            "no fake amountMinted path; mint consumes vault and credits treasury"); _wiring++;
        string caravan = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Caravan.cs");
        Assert(caravan.Contains("[NonSerialized]") && caravan.Contains("class CaravanSaveData")
            && caravan.Contains("public int stuckDays"), "cargo dictionary has an explicit persistence projection"); _wiring++;
        string tests = Read(root, "MyriadCreation/Assets/Tests/EditMode/CurrencyStageTests.cs");
        Assert(tests.Contains("CoinageInnovation_UnlocksStage_AndMintingConsumesRealVaultMetal")
            && tests.Contains("DebasedCoinage_MintsMoreFaceValueFromSameMetal"),
            "Unity tests cover innovation and mint conservation"); _wiring++;
        Assert(File.Exists(Path.Combine(root, "MyriadCreation/Assets/Tests/EditMode/CurrencyStageTests.cs.meta")),
            "currency Unity test metadata exists"); _wiring++;
        string conservation = Read(root, "MyriadCreation/Assets/Tests/EditMode/EconomyConservationTests.cs");
        string roundTrip = Read(root, "MyriadCreation/Assets/Tests/EditMode/SaveSystemRoundTripTests.cs");
        Assert(conservation.Contains("CaravanPersistence_PreservesCargoRouteProgressAndStuckDays")
            && roundTrip.Contains("loaded.GetEconomyManager().CaptureCaravans()"),
            "Unity tests cover direct and main-save caravan round trips"); _wiring++;
        string[] parallel = Directory.GetFiles(Path.Combine(root, "MyriadCreation/Assets/Scripts"),
            "*TransportQueueSystem*", SearchOption.AllDirectories);
        Assert(parallel.Length == 0, "no parallel transport queue introduced"); _wiring++;
    }

    public static int Main()
    {
        DirectMinting();
        ScheduledCoinage();
        CaravanRoundTrip();
        ResumeMovementAndInvalidEntries();
        Wiring();
        Console.WriteLine($"COINAGE_CARAVAN_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
        return 0;
    }
}
