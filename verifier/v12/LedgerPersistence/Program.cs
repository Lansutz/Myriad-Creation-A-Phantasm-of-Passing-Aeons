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
using MyriadCreation.World.Settlement;
using UnityEngine;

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
        Dictionary<int, TradeCenter> centers = null, Dictionary<int, GoodsDef> goods = null,
        Dictionary<int, SettlementData> settlements = null)
        => new EconomyManager(new TileData[64], centers ?? new Dictionary<int, TradeCenter>(),
            goods ?? new Dictionary<int, GoodsDef> { [0] = Food(), [53] = Metal() },
            new CurrencySystem(), new TaxSystem(), realms, settlements: settlements);

    private static GoodsDef Perishable(int id = 0, float shelfLifeDays = 10f, float fallbackRate = 0f)
        => new GoodsDef
        {
            goodsId = id, goodsName = "易腐粮", category = GameEnums.GoodsCategory.Food,
            baseValue = 1f, weight = 0.1f, edible = true, hasShelfLife = true,
            shelfLifeDays = shelfLifeDays, spoilagePerDay = fallbackRate
        };

    private static TradeCenter[] RouteCenters(float destinationCapacity = 1000f)
    {
        TradeCenter origin = new TradeCenter { regionId = 0, inventoryCapacity = 1000f };
        TradeCenter destination = new TradeCenter { regionId = 1, inventoryCapacity = destinationCapacity };
        origin.tradeRoutes.Add(new TradeRoute
        {
            fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f,
            nodeTileIndices = new List<int> { 0, 1, 2, 3 }
        });
        return new[] { origin, destination };
    }

    private static Dictionary<int, GoodsDef> ShelfGoods(float shelfLifeDays = 10f)
        => new Dictionary<int, GoodsDef>
        {
            [0] = Perishable(0, shelfLifeDays),
            [1] = Perishable(1, 0f, 0.25f),
            [53] = Metal(),
            [55] = new GoodsDef
            {
                goodsId = 55, goodsName = "耐储口粮", category = GameEnums.GoodsCategory.Food,
                baseValue = 1f, weight = 0.1f, edible = true, hasShelfLife = false
            }
        };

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

    private static void ShelfLifeDirectAndLegacyRestore()
    {
        EconomyManager source = Economy(goods: ShelfGoods());
        Caravan caravan = new Caravan { caravanId = 80, fromRegionId = 0, toRegionId = 1 };
        caravan.cargo[0] = 100f;
        caravan.cargo[1] = 80f;
        caravan.cargo[53] = 7f;
        source.RegisterCaravan(caravan);
        string json = JsonSerializer.Serialize(source.CaptureCaravans(),
            new JsonSerializerOptions { IncludeFields = true });
        Assert(!json.Contains("shelfLife") && !json.Contains("spoilage"),
            "legacy caravan DTO needs no per-cargo shelf-life fields");
        EconomyManager restored = Economy(goods: ShelfGoods());
        restored.RestoreCaravans(JsonSerializer.Deserialize<List<CaravanSaveData>>(json,
            new JsonSerializerOptions { IncludeFields = true }), source.NextCaravanId);
        Near(restored.ProcessCaravanShelfLife(0f), 0f, "zero-day tick causes no loss");
        Near(restored.ProcessCaravanShelfLife(-5f), 0f, "negative direct span causes no loss");
        Near(restored.GetActiveCaravans()[0].cargo[0], 100f, "zero and negative spans preserve food");
        float lost = restored.ProcessCaravanShelfLife(2f);
        Caravan loaded = restored.GetActiveCaravans()[0];
        Near(loaded.cargo[0], 81f, "shelfLifeDays uses one divided by shelf life and actual days");
        Near(loaded.cargo[1], 45f, "fallback spoilagePerDay uses the same exponential formula");
        Near(loaded.cargo[53], 7f, "goods without shelf life do not decay");
        Near(lost, 54f, "reported loss equals original minus remaining cargo");
        Near(loaded.cargo[0] + loaded.cargo[1] + loaded.cargo[53] + lost, 187f,
            "all cargo categories conserve quantity across the decay operation");
        EconomyManager secondRestore = Economy(goods: ShelfGoods());
        secondRestore.RestoreCaravans(restored.CaptureCaravans(), restored.NextCaravanId);
        float secondLoss = secondRestore.ProcessCaravanShelfLife(32f);
        Caravan continued = secondRestore.GetActiveCaravans()[0];
        Near(continued.cargo[0], 81f * Mathf.Pow(0.9f, 32f),
            "capture and restore continue decay without resetting elapsed shelf life");
        Assert(!continued.cargo.ContainsKey(1),
            $"sub-cent fallback cargo is removed after further decay; actual={continued.cargo.GetValueOrDefault(1, -1f)}, loss={secondLoss}");
        Near(secondLoss, 81f - continued.cargo[0] + 45f,
            "fully removed cargo contributes its entire remaining amount to loss");
        Near(continued.cargo[53], 7f, "non-perishable cargo still survives a second restore");
    }

    private static void ShelfLifeRejectsInvalidAmounts()
    {
        EconomyManager economy = Economy(goods: ShelfGoods());
        Caravan caravan = new Caravan { caravanId = 81 };
        caravan.cargo[0] = 10f;
        caravan.cargo[1] = float.NaN;
        caravan.cargo[53] = float.PositiveInfinity;
        caravan.cargo[54] = -5f;
        economy.RegisterCaravan(caravan);
        float lost = economy.ProcessCaravanShelfLife(1f);
        Assert(!float.IsNaN(lost) && !float.IsInfinity(lost), "invalid cargo cannot poison reported loss");
        Near(lost, 1f, "only the valid perishable stack contributes loss");
        Near(caravan.cargo[0], 9f, "valid stack still decays beside invalid entries");
        Assert(!caravan.cargo.ContainsKey(1) && !caravan.cargo.ContainsKey(53)
            && !caravan.cargo.ContainsKey(54), "NaN, infinity and negative stacks are sanitized");
    }

    private static void ShelfLifeDailyTickSingleApplication()
    {
        TradeCenter[] deliveredCenters = RouteCenters();
        var deliveredByRegion = new Dictionary<int, TradeCenter>
        { [0] = deliveredCenters[0], [1] = deliveredCenters[1] };
        SettlementData settlement = new SettlementData { tileIndex = 16, population = 100f };
        EconomyManager deliveredEconomy = Economy(centers: deliveredByRegion, goods: ShelfGoods(),
            settlements: new Dictionary<int, SettlementData> { [1] = settlement });
        Caravan arrived = new Caravan
        {
            caravanId = 90, fromRegionId = 0, toRegionId = 1,
            currentNodeIndex = 3, isMoving = false
        };
        arrived.cargo[0] = 100f;
        deliveredEconomy.RegisterCaravan(arrived);
        deliveredEconomy.DailyTick(2, 200);
        Assert(deliveredEconomy.GetActiveCaravans().Count == 0, "arrived caravan retires after real delivery");
        Near(deliveredCenters[1].inventory.GetValueOrDefault(0, 0f), 81f,
            "delivered cargo receives regional decay once, not both caravan and regional decay");
        Near(deliveredCenters[0].inventory.GetValueOrDefault(0, 0f), 0f,
            "delivery does not duplicate cargo at origin");
        Near(settlement.wealth, 5f, "only actually delivered pre-decay value creates trade wealth");
        Near(settlement.tradePower, 1f, "only actually delivered value creates trade power");
        Assert(settlement.market != null, "real delivered food reaches the destination market host");

        TradeCenter[] movingCenters = RouteCenters();
        EconomyManager movingEconomy = Economy(centers: new Dictionary<int, TradeCenter>
        { [0] = movingCenters[0], [1] = movingCenters[1] }, goods: ShelfGoods());
        Caravan moving = new Caravan
        {
            caravanId = 91, fromRegionId = 0, toRegionId = 1,
            currentNodeIndex = 0, isMoving = true, speed = 1f
        };
        moving.cargo[0] = 100f;
        movingEconomy.RegisterCaravan(moving);
        movingEconomy.DailyTick(2, 201);
        Assert(movingEconomy.GetActiveCaravans().Count == 1, "intermediate route node remains in transit");
        Near(moving.cargo[0], 81f, "in-transit cargo decays once by the actual two-day tick");
        Near(movingCenters[1].inventory.GetValueOrDefault(0, 0f), 0f,
            "in-transit decay does not create an early delivery");

        TradeCenter[] stuckCenters = RouteCenters(destinationCapacity: 0f);
        EconomyManager stuckEconomy = Economy(centers: new Dictionary<int, TradeCenter>
        { [0] = stuckCenters[0], [1] = stuckCenters[1] }, goods: ShelfGoods());
        // 实体分类仓储的基础食物容量为 1000；用真实耐储口粮占满，日步重建容量后仍无到货余量。
        stuckCenters[1].useFacilityStorage = true;
        stuckCenters[1].inventory[55] = 1000f;
        Caravan stuck = new Caravan
        {
            caravanId = 92, fromRegionId = 0, toRegionId = 1,
            currentNodeIndex = 3, isMoving = false
        };
        stuck.cargo[0] = 100f;
        stuckEconomy.RegisterCaravan(stuck);
        stuckEconomy.DailyTick(2, 202);
        Assert(stuckEconomy.GetActiveCaravans().Count == 1, "full destination leaves the caravan stranded");
        Near(stuck.cargo[0], 81f, "stranded undelivered cargo also decays once");
        Near(stuckCenters[1].inventory.GetValueOrDefault(0, 0f), 0f,
            "full destination receives no phantom cargo");
    }

    private static void ShelfLifeCompleteRotCreatesNoTrade()
    {
        TradeCenter[] centers = RouteCenters();
        SettlementData settlement = new SettlementData { tileIndex = 16, population = 100f };
        EconomyManager economy = Economy(centers: new Dictionary<int, TradeCenter>
        { [0] = centers[0], [1] = centers[1] }, goods: ShelfGoods(shelfLifeDays: 1f),
            settlements: new Dictionary<int, SettlementData> { [1] = settlement });
        Caravan caravan = new Caravan
        {
            caravanId = 93, fromRegionId = 0, toRegionId = 1,
            currentNodeIndex = 3, isMoving = false
        };
        caravan.cargo[0] = 100f;
        economy.RegisterCaravan(caravan);
        Near(economy.ProcessCaravanShelfLife(1f), 100f, "one-day shelf life removes and reports the whole stack");
        Assert(caravan.cargo.Count == 0, "fully rotten cargo is removed from the live caravan");
        economy.MoveCaravans();
        Assert(economy.GetActiveCaravans().Count == 0, "empty rotten caravan is removed without route delivery");
        Near(centers[0].inventory.GetValueOrDefault(0, 0f), 0f, "rotten cargo is not returned to origin");
        Near(centers[1].inventory.GetValueOrDefault(0, 0f), 0f, "rotten cargo is not delivered");
        Near(settlement.wealth, 0f, "rotten cargo creates no settlement wealth");
        Near(settlement.tradePower, 0f, "rotten cargo creates no trade power");
        Assert(settlement.market == null, "rotten cargo cannot create a destination market host");
    }

    private static void LedgerRoundTripAndLegacyRestore()
    {
        TreasuryLedger.ClearHistory();
        TaxReceiptLedger.Clear();
        RealmData realm = new RealmData { realmId = 2, treasury = 500f };
        TreasuryVault vault = TreasuryLedger.NationalVault(realm);
        vault.Add(53, 10f);
        TreasuryLedger.Record(2, 100, 25f, "tax");
        TreasuryLedger.Record(2, 101, -5f, "construction");
        TreasuryLedger.Record(1, 99, 7f, "coinage");
        TaxReceiptLedger.Record(2, 100, 3, 53, 2.5f);
        TaxReceiptLedger.Record(1, 98, 1, 0, 4f);
        List<TreasuryTransactionSaveData> treasurySaved = TreasuryLedger.CaptureHistory();
        List<TaxReceiptSaveData> taxSaved = TaxReceiptLedger.CaptureHistory();
        Assert(treasurySaved.Count == 3 && taxSaved.Count == 2, "both ledger capture all realm entries");
        Assert(treasurySaved[0].realmId == 1 && treasurySaved[1].realmId == 2
            && treasurySaved[2].realmId == 2, "treasury capture has stable realm ordering");
        Assert(treasurySaved[1].absoluteDay == 100 && treasurySaved[2].absoluteDay == 101,
            "same-realm treasury order preserves occurrence order");
        Assert(taxSaved[0].realmId == 1 && taxSaved[1].realmId == 2,
            "tax capture has stable realm ordering");
        Near(realm.treasury, 500f, "capture does not change the treasury balance");
        Near(vault.Get(53), 10f, "capture does not consume the physical vault");

        var options = new JsonSerializerOptions { IncludeFields = true };
        string treasuryJson = JsonSerializer.Serialize(treasurySaved, options);
        string taxJson = JsonSerializer.Serialize(taxSaved, options);
        Assert(treasuryJson.Contains("realmId") && treasuryJson.Contains("absoluteDay")
            && treasuryJson.Contains("amount") && treasuryJson.Contains("reason"),
            "treasury DTO serializes every required field");
        Assert(taxJson.Contains("regionId") && taxJson.Contains("goodsId") && taxJson.Contains("delivered"),
            "tax DTO serializes source and delivered goods fields");
        treasurySaved = JsonSerializer.Deserialize<List<TreasuryTransactionSaveData>>(treasuryJson, options);
        taxSaved = JsonSerializer.Deserialize<List<TaxReceiptSaveData>>(taxJson, options);
        TreasuryLedger.Record(9, 999, 999f, "other_world");
        TaxReceiptLedger.Record(9, 999, 9, 99, 99f);
        TreasuryLedger.RestoreHistory(treasurySaved);
        TaxReceiptLedger.RestoreHistory(taxSaved);
        List<TreasuryTransaction> treasury = TreasuryLedger.GetHistory(2, 0);
        List<TaxReceipt> receipts = TaxReceiptLedger.GetHistory(2, 0);
        Assert(treasury.Count == 2 && receipts.Count == 1, "saved realm evidence restores completely");
        Near(treasury[0].amount, 25f, "tax income amount survives JSON and restore");
        Near(treasury[1].amount, -5f, "expense sign survives restore");
        Assert(treasury[0].reason == "tax" && treasury[1].reason == "construction",
            "treasury reasons survive restore");
        Assert(receipts[0].regionId == 3 && receipts[0].goodsId == 53,
            "tax source region and goods survive restore");
        Near(receipts[0].delivered, 2.5f, "actual delivered tax survives restore");
        Assert(TreasuryLedger.GetHistory(9, 0).Count == 0 && TaxReceiptLedger.GetHistory(9, 0).Count == 0,
            "restore clears previous-world static evidence");
        Near(realm.treasury, 500f, "restore does not settle the treasury again");
        Near(vault.Get(53), 10f, "restore does not deposit tax goods again");

        TreasuryLedger.RestoreHistory(treasurySaved);
        TaxReceiptLedger.RestoreHistory(taxSaved);
        Assert(TreasuryLedger.GetHistory(2, 0).Count == 2 && TaxReceiptLedger.GetHistory(2, 0).Count == 1,
            "repeated restore replaces rather than duplicates evidence");
        TreasuryLedger.RestoreHistory(null);
        TaxReceiptLedger.RestoreHistory(null);
        Assert(TreasuryLedger.GetHistory(2, 0).Count == 0 && TaxReceiptLedger.GetHistory(2, 0).Count == 0,
            "legacy null ledger segments restore empty histories");
    }

    private static void LedgerLimitsAndInvalidRecords()
    {
        TreasuryLedger.ClearHistory();
        TaxReceiptLedger.Clear();
        TreasuryLedger.Record(-1, 0, 10f, "bad_realm");
        TreasuryLedger.Record(3, 0, float.NaN, "nan");
        TreasuryLedger.Record(3, 0, float.PositiveInfinity, "infinity");
        TreasuryLedger.Record(3, 0, 0f, "zero");
        TreasuryLedger.Record(3, 0, 0.00005f, "epsilon");
        TaxReceiptLedger.Record(-1, 0, 0, 0, 1f);
        TaxReceiptLedger.Record(3, 0, -1, 0, 1f);
        TaxReceiptLedger.Record(3, 0, 0, -1, 1f);
        TaxReceiptLedger.Record(3, 0, 0, 0, float.NaN);
        TaxReceiptLedger.Record(3, 0, 0, 0, float.PositiveInfinity);
        TaxReceiptLedger.Record(3, 0, 0, 0, 0f);
        TaxReceiptLedger.Record(3, 0, 0, 0, -1f);
        Assert(TreasuryLedger.GetHistory(3, 0).Count == 0 && TaxReceiptLedger.GetHistory(3, 0).Count == 0,
            "invalid ids, non-finite amounts and zero records never enter ledgers");
        for (int i = 0; i < 2005; i++) TreasuryLedger.Record(3, i, 1f, "tax");
        for (int i = 0; i < 4005; i++) TaxReceiptLedger.Record(3, i, 2, 0, 1f);
        List<TreasuryTransaction> treasury = TreasuryLedger.GetHistory(3, 0);
        List<TaxReceipt> receipts = TaxReceiptLedger.GetHistory(3, 0);
        Assert(treasury.Count == 2000, "treasury keeps exactly the latest 2000 entries per realm");
        Assert(receipts.Count == 4000, "tax ledger keeps exactly the latest 4000 entries per realm");
        Assert(treasury[0].absoluteDay == 5 && treasury[1999].absoluteDay == 2004,
            "treasury trimming preserves chronological newest window");
        Assert(receipts[0].absoluteDay == 5 && receipts[3999].absoluteDay == 4004,
            "tax trimming preserves chronological newest window");
        List<TreasuryTransactionSaveData> treasurySaved = TreasuryLedger.CaptureHistory();
        List<TaxReceiptSaveData> taxSaved = TaxReceiptLedger.CaptureHistory();
        TreasuryLedger.RestoreHistory(treasurySaved);
        TaxReceiptLedger.RestoreHistory(taxSaved);
        Assert(TreasuryLedger.GetHistory(3, 0).Count == 2000
            && TaxReceiptLedger.GetHistory(3, 0).Count == 4000,
            "restore preserves per-realm history limits without duplication");
        Assert(TreasuryLedger.GetHistory(3, 0)[0].absoluteDay == 5
            && TaxReceiptLedger.GetHistory(3, 0)[0].absoluteDay == 5,
            "restored windows keep the same oldest retained entry");
        TreasuryLedger.ClearHistory();
        TaxReceiptLedger.Clear();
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
        Assert(conservation.Contains("CaravanShelfLife_LegacyRestoreConservesLossAndUsesActualDays")
            && conservation.Contains("CaravanShelfLife_DailyTickDoesNotDecayDeliveredCargoTwice"),
            "Unity EditMode source covers legacy restoration and single daily decay"); _wiring++;
        string[] parallel = Directory.GetFiles(Path.Combine(root, "MyriadCreation/Assets/Scripts"),
            "*TransportQueueSystem*", SearchOption.AllDirectories);
        Assert(parallel.Length == 0, "no parallel transport queue introduced"); _wiring++;
        Assert(economy.Contains("MoveCaravans();")
            && economy.Contains("ProcessCaravanShelfLife(span);")
            && economy.IndexOf("MoveCaravans();") < economy.IndexOf("ProcessCaravanShelfLife(span);")
            && economy.IndexOf("ProcessCaravanShelfLife(span);") < economy.LastIndexOf("ProcessShelfLife(span);"),
            "daily step separates delivered regional stock from remaining in-transit cargo"); _wiring++;
        Assert(economy.Contains("public float ProcessCaravanShelfLife(float days = 1f)")
            && economy.Contains("1f / def.shelfLifeDays")
            && economy.Contains("Mathf.Clamp01(lossPerDay)"),
            "real caravan decay shares shelf-life and fallback-rate semantics"); _wiring++;
        string treasury = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Units/TreasuryLedger.cs");
        Assert(treasury.Contains("List<TreasuryTransactionSaveData> CaptureHistory()")
            && treasury.Contains("void RestoreHistory(List<TreasuryTransactionSaveData> saved)")
            && treasury.Contains("realmIds.Sort()"),
            "real treasury ledger owns stable capture and non-settling restore"); _wiring++;
        string tax = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/TaxReceiptLedger.cs");
        Assert(tax.Contains("List<TaxReceiptSaveData> CaptureHistory()")
            && tax.Contains("void RestoreHistory(List<TaxReceiptSaveData> saved)")
            && tax.Contains("HistoryLimit = 4000"),
            "real tax receipt ledger owns stable bounded persistence"); _wiring++;
        Assert(saveData.Contains("List<TreasuryTransactionSaveData> treasuryTransactions")
            && saveData.Contains("List<TaxReceiptSaveData> taxReceipts"),
            "main v19 save schema has optional monetary and in-kind receipt segments"); _wiring++;
        Assert(saveSystem.Contains("data.treasuryTransactions = TreasuryLedger.CaptureHistory()")
            && saveSystem.Contains("data.taxReceipts = TaxReceiptLedger.CaptureHistory()")
            && saveSystem.Contains("TreasuryLedger.RestoreHistory(data.treasuryTransactions)")
            && saveSystem.Contains("TaxReceiptLedger.RestoreHistory(data.taxReceipts)"),
            "main SaveSystem captures and restores both read-only ledgers"); _wiring++;
        string worldCore = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Assert(worldCore.Contains("TreasuryLedger.ClearHistory()")
            && worldCore.Contains("TaxReceiptLedger.Clear()"),
            "new world clears both static ledgers to prevent cross-world evidence leaks"); _wiring++;
        string budgetTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/BudgetReportTests.cs");
        Assert(budgetTests.Contains("LedgerPersistence_RestoresEvidenceWithoutSettlingAgain")
            && roundTrip.Contains("TreasuryTransaction loadedTransaction")
            && roundTrip.Contains("TaxReceipt loadedReceipt"),
            "Unity tests cover direct and main-save ledger round trips"); _wiring++;
    }

    public static int Main()
    {
        DirectMinting();
        ScheduledCoinage();
        CaravanRoundTrip();
        ResumeMovementAndInvalidEntries();
        ShelfLifeDirectAndLegacyRestore();
        ShelfLifeRejectsInvalidAmounts();
        ShelfLifeDailyTickSingleApplication();
        ShelfLifeCompleteRotCreatesNoTrade();
        LedgerRoundTripAndLegacyRestore();
        LedgerLimitsAndInvalidRecords();
        Wiring();
        Console.WriteLine($"LEDGER_PERSISTENCE_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
        return 0;
    }
}
