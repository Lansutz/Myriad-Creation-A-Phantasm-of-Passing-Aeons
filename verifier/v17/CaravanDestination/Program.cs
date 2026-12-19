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

    private static GoodsDef ReserveMetal(int id, float value) => new GoodsDef
    { goodsId = id, goodsName = id == 60 ? "金" : "银", category = GameEnums.GoodsCategory.Metal, baseValue = value, weight = 0.05f };

    private static void PaperUnlockAndRejectedIssue()
    {
        CurrencySystem currency = new CurrencySystem();
        RealmData realm = new RealmData { realmId = 40, treasury = 0f, currencySystem = currency };
        TreasuryVault vault = TreasuryLedger.NationalVault(realm);
        vault.Add(60, 2f);
        Assert(!currency.UnlockPaperMoney(), "paper innovation cannot skip the minted-coin stage");
        Assert(currency.UnlockCoinage(), "paper fixture first unlocks coinage");
        Assert(!currency.TryIssuePaperMoney(realm, 100f, ReserveMetal(60, 100f), ReserveMetal(61, 15f), out float face, out _),
            "minted-coin stage cannot issue paper");
        Near(face, 0f, "locked paper issue returns zero face");
        Near(vault.Get(60), 2f, "locked paper issue leaves gold in vault");
        Assert(currency.UnlockPaperMoney(), "paper innovation advances the existing coinage stage");
        Assert(!currency.UnlockPaperMoney(), "repeated paper unlock is idempotent");
        Near(realm.treasury, 0f, "paper unlock creates no treasury balance");
        Near(vault.Get(60), 2f, "paper unlock moves no reserve metal");
        Near(currency.paperMoneyInCirculation, 0f, "paper unlock creates no circulation record");
        RealmData other = new RealmData { realmId = 41, treasury = 0f };
        Assert(!currency.TryIssuePaperMoney(other, 100f, ReserveMetal(60, 100f), ReserveMetal(61, 15f), out face, out _),
            "paper issue rejects a mismatched realm and currency object");
        Assert(!currency.TryIssuePaperMoney(realm, -1f, ReserveMetal(60, 100f), ReserveMetal(61, 15f), out face, out _),
            "negative paper issue is rejected");
        Assert(!currency.TryIssuePaperMoney(realm, float.NaN, ReserveMetal(60, 100f), ReserveMetal(61, 15f), out face, out _),
            "NaN paper issue is rejected");
        Assert(!currency.TryIssuePaperMoney(realm, float.PositiveInfinity, ReserveMetal(60, 100f), ReserveMetal(61, 15f), out face, out _),
            "infinite paper issue is rejected");
        Assert(!currency.TryIssuePaperMoney(realm, 100f, Metal(), ReserveMetal(61, 15f), out face, out _),
            "copper definition cannot impersonate gold reserve");
        Assert(!currency.TryIssuePaperMoney(realm, 100f, ReserveMetal(60, 100f), Food(), out face, out _),
            "food definition cannot impersonate silver reserve");
        Near(face, 0f, "all rejected issue paths return zero face");
        Near(realm.treasury, 0f, "rejected issues never credit treasury");
        Near(vault.Get(60), 2f, "rejected issues never move real gold");
        Near(currency.paperMoneyInCirculation, 0f, "rejected issues never change circulation");
    }

    private static void PaperReserveIssueAndSchedule()
    {
        TreasuryLedger.ClearHistory();
        CurrencySystem currency = new CurrencySystem();
        RealmData realm = new RealmData { realmId = 42, treasury = 0f, currencySystem = currency };
        currency.UnlockCoinage();
        currency.UnlockPaperMoney();
        TreasuryVault vault = TreasuryLedger.NationalVault(realm);
        vault.Add(60, 1f);
        vault.Add(61, 2f);
        vault.Add(53, 10f);
        var goods = new Dictionary<int, GoodsDef>
        {
            [0] = Food(), [53] = Metal(), [60] = ReserveMetal(60, 100f), [61] = ReserveMetal(61, 15f)
        };
        EconomyManager economy = Economy(new Dictionary<int, RealmData> { [42] = realm }, goods: goods);
        Assert(economy.ProcessPaperMoney(600) == 1, "scheduled paper issue responds to the real treasury shortage");
        Near(realm.treasury, 100f, "scheduled issue credits only the actual shortage");
        Near(currency.paperMoneyInCirculation, 100f, "scheduled issue records the same face value");
        Near(currency.goldReserve, 1f / 3f, "gold moves into the locked reserve");
        Near(vault.Get(60), 2f / 3f, "gold leaves the spendable vault exactly once");
        Near(vault.Get(61), 2f, "gold-first issue does not touch silver unnecessarily");
        Near(currency.paperReserveValue, 100f / 3f, "reserve uses the real gold base value");
        Near(currency.inflationRate, 0.15f, "three-times issue adds the actual excess-ratio inflation");
        Assert(TreasuryLedger.GetHistory(42, 0).Count == 1, "paper issue writes one treasury evidence entry");
        Near(TreasuryLedger.GetHistory(42, 0)[0].amount, 100f, "paper evidence records actual issued value");
        Assert(TreasuryLedger.GetHistory(42, 0)[0].absoluteDay == 600
            && TreasuryLedger.GetHistory(42, 0)[0].reason == "paper_issue", "paper evidence uses the actual day and reason");
        Assert(economy.ProcessPaperMoney(601) == 0, "treasury target prevents automatic reserve draining");
        Near(vault.Get(60), 2f / 3f, "satisfied treasury leaves remaining gold available");

        RealmTreasury.Set(realm, 0f);
        Assert(currency.TryIssuePaperMoney(realm, 1000f, goods[60], goods[61], out float issued, out _),
            "direct issue consumes remaining real reserves up to their support limit");
        Near(issued, 290f, "remaining gold and all silver support exactly 290 additional face");
        Near(realm.treasury, 290f, "direct issue credits only physically supported face");
        Near(currency.paperMoneyInCirculation, 390f, "circulation accumulates both issue episodes");
        Near(currency.paperReserveValue, 130f, "gold and silver reserve values use their own definitions");
        Near(vault.Get(60), 0f, "all available gold is locked once");
        Near(vault.Get(61), 0f, "all available silver is locked once");
        Near(currency.inflationRate, 0.15f, "unchanged reserve ratio does not add inflation merely because issuance was split");
        Near(currency.GetCurrencyValue(), 1f / 3f, "paper value reflects reserve value over outstanding face");
        currency.DailyTick();
        Near(currency.inflationRate, 0.149f, "existing daily inflation decay still consumes the new issue inflation");
        RealmTreasury.Set(realm, 0f);
        Assert(economy.ProcessPaperMoney(602) == 0, "fully used reserves cannot issue without new metal");
        Near(realm.treasury, 0f, "failed scheduled issue creates no balance");
        Assert(economy.ProcessCoinage(603) == 1, "ordinary copper remains available to the existing mint chain");
        Near(realm.treasury, 50f, "copper mint credits its own real face value");
        Near(currency.goldReserve, 1f, "later mint cannot spend locked gold");
        Near(currency.silverReserve, 2f, "later mint cannot spend locked silver");
        Near(vault.Get(53), 0f, "spendable copper is still consumed exactly once");

        var options = new JsonSerializerOptions { IncludeFields = true };
        string json = JsonSerializer.Serialize(currency, options);
        CurrencySystem restored = JsonSerializer.Deserialize<CurrencySystem>(json, options);
        Assert(restored.paperReserveValued, "currency DTO round trip preserves the one-time valuation marker");
        Near(restored.paperReserveValue, 130f, "currency DTO round trip preserves reserve valuation");
        Near(restored.paperMoneyInCirculation, 390f, "currency DTO round trip preserves outstanding paper face");
        Near(restored.GetCurrencyValue(), 1f / 3f, "restored currency value does not revalue or duplicate reserves");
        TreasuryLedger.ClearHistory();
    }

    private static void PaperLegacyHeadroomAndDebasement()
    {
        CurrencySystem currency = new CurrencySystem();
        RealmData realm = new RealmData { realmId = 43, treasury = 0f, currencySystem = currency };
        currency.UnlockCoinage();
        currency.UnlockPaperMoney();
        currency.goldReserve = 1f;
        currency.paperMoneyInCirculation = 100f;
        GoodsDef gold = ReserveMetal(60, 100f);
        GoodsDef silver = ReserveMetal(61, 15f);
        Assert(currency.TryIssuePaperMoney(realm, 500f, gold, silver, out float issued, out _),
            "legacy reserve supports its unallocated headroom");
        Near(issued, 200f, "legacy three-hundred support minus one-hundred outstanding leaves two hundred");
        Near(realm.treasury, 200f, "legacy headroom credits only the remaining supported face");
        Near(currency.paperReserveValue, 100f, "legacy gold is valued once from the actual definition");
        Assert(currency.paperReserveValued, "legacy valuation is explicitly marked");
        Near(TreasuryLedger.NationalVault(realm).Total(), 0f, "legacy headroom does not lock the same metal again");
        Assert(!currency.TryIssuePaperMoney(realm, 10f, gold, silver, out issued, out _),
            "fully allocated legacy reserve rejects further issue");
        Near(currency.paperMoneyInCirculation, 300f, "failed legacy issue does not change outstanding face");
        Near(currency.GetCurrencyValue(), 1f / 3f, "reading value does not repeat legacy valuation");
        Near(currency.paperReserveValue, 100f, "repeated value reads keep reserve value stable");

        CurrencySystem debased = new CurrencySystem();
        Assert(!debased.TryDebaseCoin(0.1f, out float actual), "barter stage cannot debase nonexistent coinage");
        Near(actual, 0f, "locked debasement reports no actual reduction");
        debased.UnlockCoinage();
        Near(debased.GetDebaseAmount(0.1f), 0.1f, "debasement preflight reports the available purity reduction");
        Assert(debased.TryDebaseCoin(0.1f, out actual), "coinage debasement executes once");
        Near(actual, 0.1f, "debasement returns its actual reduction");
        Near(debased.coinPurity, 0.9f, "debasement lowers future mint purity");
        Near(debased.inflationRate, 0.05f, "debasement feeds the existing inflation consumer");
        debased.coinPurity = 0.1f;
        Assert(!debased.TryDebaseCoin(0.1f, out actual), "minimum purity rejects further debasement");
        Near(debased.inflationRate, 0.05f, "rejected debasement adds no inflation");
        Assert(!debased.TryDebaseCoin(float.NaN, out actual), "NaN debasement is rejected");
        Assert(!debased.TryDebaseCoin(-1f, out actual), "negative debasement is rejected");
    }

    private static string Read(string root, string relative)
    {
        string path = Path.Combine(root, relative);
        Assert(File.Exists(path), "source exists: " + relative);
        return File.ReadAllText(path);
    }

    private static bool HasRecipeUnlock(JsonElement innovation, string recipeId)
    {
        if (!innovation.TryGetProperty("unlockRefs", out JsonElement refs)
            || refs.ValueKind != JsonValueKind.Array) return false;
        foreach (JsonElement entry in refs.EnumerateArray())
        {
            if (entry.TryGetProperty("kind", out JsonElement kind) && kind.GetInt32() == 11
                && entry.TryGetProperty("key", out JsonElement key) && key.GetString() == recipeId) return true;
        }
        return false;
    }

    private static SettlementData DestinationSettlement(int tileIndex, float population = 100f)
        => new SettlementData { tileIndex = tileIndex, population = population };

    private static TradeCenter[] DestinationCenters(int endpoint = 30)
    {
        TradeCenter origin = new TradeCenter { regionId = 0, centerTileIndex = 0, inventoryCapacity = 10000f };
        origin.inventory[53] = 1000f;
        origin.localSupply[53] = 1f;
        origin.tradeRoutes.Add(new TradeRoute
        {
            fromRegionId = 0, toRegionId = 1, currentEfficiency = 1f,
            nodeTileIndices = new List<int> { 0, endpoint }
        });
        TradeCenter destination = new TradeCenter
        { regionId = 1, centerTileIndex = endpoint, inventoryCapacity = 10000f };
        return new[] { origin, destination };
    }

    private static EconomyManager DestinationEconomy(TradeCenter[] centers,
        Dictionary<int, SettlementData> settlements, int mapWidth = 8)
        => new EconomyManager(new TileData[0], new Dictionary<int, TradeCenter>
        { [0] = centers[0], [1] = centers[1] },
            new Dictionary<int, GoodsDef> { [0] = Food(), [53] = Metal() },
            new CurrencySystem(), new TaxSystem(), realms: null, mapWidth: mapWidth, settlements: settlements);

    private static void DestinationBindingDispatchAndRoundTrip()
    {
        SettlementData wrongFirst = DestinationSettlement(20);
        SettlementData endpoint = DestinationSettlement(30);
        var settlements = new Dictionary<int, SettlementData> { [40] = wrongFirst, [7] = endpoint };
        TradeCenter[] centers = DestinationCenters();
        EconomyManager source = DestinationEconomy(centers, settlements);

        source.InitiateTrades();

        Assert(source.GetActiveCaravans().Count == 1, "dispatch creates one real caravan");
        Assert(source.GetActiveCaravans()[0].toSettlementId == 7,
            "dispatch binds the settlement at the route's final node rather than dictionary-first settlement");
        CaravanSaveData saved = source.CaptureCaravans()[0];
        Assert(saved.toSettlementId == 7, "bound destination enters the existing caravan save projection");
        var options = new JsonSerializerOptions { IncludeFields = true };
        string json = JsonSerializer.Serialize(saved, options);
        Assert(json.Contains("toSettlementId"), "destination settlement id is explicit JSON state");
        CaravanSaveData deserialized = JsonSerializer.Deserialize<CaravanSaveData>(json, options);
        EconomyManager restored = DestinationEconomy(centers, settlements);
        restored.RestoreCaravans(new List<CaravanSaveData> { deserialized }, source.NextCaravanId);
        Assert(restored.CaptureCaravans()[0].toSettlementId == 7,
            "JSON restore preserves the bound settlement exactly");
        restored.MoveCaravans();
        restored.MoveCaravans();

        Near(centers[1].inventory.GetValueOrDefault(53, 0f), 100f,
            "regional inventory still receives the real dispatched cargo");
        Near(endpoint.wealth, 25f, "bound endpoint receives five percent of actual delivered value");
        Near(endpoint.tradePower, 5f, "bound endpoint receives real exchange evidence");
        Assert(endpoint.hasMarket && endpoint.market != null,
            "population plus actual delivery forms the bound settlement's real market");
        Near(wrongFirst.wealth, 0f, "dictionary-first settlement receives no wealth");
        Near(wrongFirst.tradePower, 0f, "dictionary-first settlement receives no trade evidence");
        Assert(!wrongFirst.hasMarket && wrongFirst.market == null,
            "unbound same-region settlement cannot acquire a market from another settlement's delivery");
    }

    private static void DestinationLegacyTieFailureAndNoDelivery()
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        const string legacyJson = "{\"caravanId\":60,\"fromRegionId\":0,\"toRegionId\":1,\"isMoving\":false}";
        for (int order = 0; order < 2; order++)
        {
            SettlementData lowerId = DestinationSettlement(30);
            SettlementData higherId = DestinationSettlement(20);
            var settlements = order == 0
                ? new Dictionary<int, SettlementData> { [40] = higherId, [7] = lowerId }
                : new Dictionary<int, SettlementData> { [7] = lowerId, [40] = higherId };
            TradeCenter[] centers = DestinationCenters(25);
            EconomyManager legacy = DestinationEconomy(centers, settlements, mapWidth: 128);
            CaravanSaveData old = JsonSerializer.Deserialize<CaravanSaveData>(legacyJson, options);
            Assert(old.toSettlementId == -1, "legacy JSON missing destination defaults to unbound");
            old.cargo = new List<CaravanCargoSaveData>
            { new CaravanCargoSaveData { goodsId = 53, amount = 10f } };
            legacy.RestoreCaravans(new List<CaravanSaveData> { old }, 61);
            Assert(legacy.CaptureCaravans()[0].toSettlementId == 7,
                "equal-distance legacy binding uses stable anchor id independent of dictionary order");
            legacy.MoveCaravans();
            Near(lowerId.wealth, 2.5f, "legacy delivery credits the same bound target after restore");
            Near(higherId.wealth, 0f, "legacy delivery never falls back to dictionary-first target");
        }

        SettlementData other = DestinationSettlement(20);
        SettlementData ruined = DestinationSettlement(30);
        ruined.IsRuined = true;
        TradeCenter[] failedCenters = DestinationCenters();
        EconomyManager failed = DestinationEconomy(failedCenters,
            new Dictionary<int, SettlementData> { [40] = other, [7] = ruined });
        failed.RegisterCaravan(new Caravan
        {
            caravanId = 70, fromRegionId = 0, toRegionId = 1, toSettlementId = 7,
            isMoving = false, cargo = new Dictionary<int, float> { [53] = 10f }
        });
        failed.MoveCaravans();
        Near(failedCenters[1].inventory.GetValueOrDefault(53, 0f), 10f,
            "ruined settlement does not block regional inventory delivery");
        Near(other.wealth, 0f, "ruined bound target never redirects wealth to another settlement");
        Near(other.tradePower, 0f, "ruined bound target never redirects exchange evidence");
        Assert(!other.hasMarket && other.market == null,
            "ruined bound target never redirects market formation");

        other.wealth = 0f;
        other.tradePower = 0f;
        ruined.IsRuined = false;
        ruined.tileIndex = 32;
        failed.RegisterCaravan(new Caravan
        {
            caravanId = 71, fromRegionId = 0, toRegionId = 1, toSettlementId = 7,
            isMoving = false, cargo = new Dictionary<int, float> { [53] = 10f }
        });
        failed.MoveCaravans();
        Near(other.wealth, 0f, "wrong-region bound target never redirects to a same-region fallback");
        Near(ruined.wealth, 0f, "wrong-region bound target receives no delivery evidence");

        TradeCenter[] emptyCenters = DestinationCenters();
        EconomyManager empty = DestinationEconomy(emptyCenters, settlements: null);
        empty.RegisterCaravan(new Caravan
        {
            caravanId = 72, fromRegionId = 0, toRegionId = 1,
            isMoving = false, cargo = new Dictionary<int, float> { [53] = 10f }
        });
        empty.MoveCaravans();
        Near(emptyCenters[1].inventory.GetValueOrDefault(53, 0f), 10f,
            "region-level delivery remains valid without any settlement");

        SettlementData noDelivery = DestinationSettlement(30);
        TradeCenter[] fullCenters = DestinationCenters();
        fullCenters[1].inventoryCapacity = 0f;
        EconomyManager full = DestinationEconomy(fullCenters,
            new Dictionary<int, SettlementData> { [7] = noDelivery });
        full.RegisterCaravan(new Caravan
        {
            caravanId = 73, fromRegionId = 0, toRegionId = 1, toSettlementId = 7,
            isMoving = false, cargo = new Dictionary<int, float> { [53] = 10f }
        });
        full.MoveCaravans();
        Near(noDelivery.wealth, 0f, "zero actual acceptance creates no wealth");
        Near(noDelivery.tradePower, 0f, "zero actual acceptance creates no trade evidence");
        Assert(!noDelivery.hasMarket && noDelivery.market == null,
            "zero actual acceptance creates no market");
        Near(fullCenters[0].inventory.GetValueOrDefault(53, 0f), 1000f,
            "zero-delivery probe does not alter the original regional stock");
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

        Assert(simulation.Contains("innovationId == CurrencySystem.PaperMoneyInnovationId")
            && simulation.Contains("value.currencySystem.UnlockPaperMoney()")
            && simulation.Contains("currency_paper_unlocked"),
            "real innovation completion event unlocks paper money without issuing it"); _wiring++;
        Assert(economy.Contains("public int ProcessPaperMoney(int absoluteDay = 0)")
            && economy.Contains("currency.TryIssuePaperMoney(realm, shortage, goldDef, silverDef")
            && economy.Contains("TreasuryLedger.Record(realm.realmId, absoluteDay, faceValue, \"paper_issue\")"),
            "live economy issues paper only for treasury shortage and records actual face"); _wiring++;
        int paperStep = economy.IndexOf("ProcessPaperMoney(absoluteDay);");
        int coinStep = economy.IndexOf("ProcessCoinage(absoluteDay);", paperStep + 1);
        Assert(paperStep >= 0 && coinStep > paperStep,
            "daily step tries real paper reserves before spending other mint metals"); _wiring++;
        Assert(currency.Contains("public float paperReserveValue")
            && currency.Contains("public bool paperReserveValued")
            && currency.Contains("nationalVault.TrySpend(goodsId, amount)")
            && currency.Contains("paperMoneyInCirculation += faceValue"),
            "paper reserve valuation, locked metal and outstanding face share the real currency state"); _wiring++;
        string realmDto = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/RealmDTO.cs");
        Assert(realmDto.Contains("public CurrencySystem currencySystem")
            && realmDto.Contains("currencySystem = r.currencySystem")
            && realmDto.Contains("currencySystem = currencySystem"),
            "RealmDTO keeps the expanded currency state on the existing main-save path"); _wiring++;
        string lawContracts = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/LawRuntime/LawContracts.cs");
        int preflight = lawContracts.IndexOf("currency.GetDebaseAmount(decree.coinPurityReduction)");
        int enact = lawContracts.IndexOf("LawAndDecreeSystem.EnactDecree(decree", preflight + 1);
        int apply = lawContracts.IndexOf("currency.TryDebaseCoin(decree.coinPurityReduction", enact + 1);
        Assert(preflight >= 0 && enact > preflight && apply > enact,
            "debasement decree preflights purity, completes the generic transaction, then applies once"); _wiring++;
        string decreeDef = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Laws/DecreeDef.cs");
        string defaultLaws = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/LawRuntime/DefaultLawCatalog.cs");
        Assert(decreeDef.Contains("public float coinPurityReduction")
            && defaultLaws.Contains("coinPurityReduction = source.coinPurityReduction")
            && defaultLaws.Contains("decreeId = \"decree_debase_coinage\""),
            "debasement field survives decree cloning and has a fallback catalog entry"); _wiring++;

        using JsonDocument goodsDoc = JsonDocument.Parse(Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Goods/Goods.json"));
        var goodsById = new Dictionary<int, JsonElement>();
        foreach (JsonElement good in goodsDoc.RootElement.GetProperty("goods").EnumerateArray())
            goodsById[good.GetProperty("goodsId").GetInt32()] = good;
        Assert(goodsById[62].GetProperty("isNaturalResource").GetBoolean()
            && goodsById[63].GetProperty("isNaturalResource").GetBoolean()
            && !goodsById[62].GetProperty("renewable").GetBoolean()
            && !goodsById[63].GetProperty("renewable").GetBoolean(),
            "gold ore 62 and silver ore 63 are finite natural resources"); _wiring++;
        Assert(goodsById[60].GetProperty("processedFromId").GetInt32() == 62
            && goodsById[61].GetProperty("processedFromId").GetInt32() == 63
            && goodsById[62].GetProperty("requiredInnovation").GetInt32() == 2086
            && goodsById[63].GetProperty("requiredInnovation").GetInt32() == 802,
            "refined metals point to real ores and extraction keeps innovation gates"); _wiring++;
        using JsonDocument recipesDoc = JsonDocument.Parse(Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Crafting/Recipes.json"));
        var recipesById = new Dictionary<string, JsonElement>();
        foreach (JsonElement recipe in recipesDoc.RootElement.GetProperty("recipes").EnumerateArray())
            recipesById[recipe.GetProperty("recipeId").GetString()] = recipe;
        JsonElement goldRecipe = recipesById["refine_gold"];
        JsonElement silverRecipe = recipesById["smelt_silver"];
        Assert(goldRecipe.GetProperty("outputGoodsId").GetInt32() == 60
            && goldRecipe.GetProperty("inputs")[0].GetProperty("goodsId").GetInt32() == 62
            && goldRecipe.GetProperty("requiredInnovation").GetInt32() == 2086
            && silverRecipe.GetProperty("outputGoodsId").GetInt32() == 61
            && silverRecipe.GetProperty("inputs")[0].GetProperty("goodsId").GetInt32() == 63
            && silverRecipe.GetProperty("requiredInnovation").GetInt32() == 201,
            "real recipes transform ores into refined gold and silver with explicit gates"); _wiring++;
        using JsonDocument biomeDoc = JsonDocument.Parse(Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Biome/BiomeResources.json"));
        int biomeCount = 0;
        bool allBiomesHaveReserves = true;
        foreach (JsonElement biome in biomeDoc.RootElement.GetProperty("biomes").EnumerateArray())
        {
            biomeCount++;
            var ids = new HashSet<int>();
            foreach (JsonElement resource in biome.GetProperty("resources").EnumerateArray())
                ids.Add(resource.GetProperty("goodsId").GetInt32());
            allBiomesHaveReserves &= ids.Contains(62) && ids.Contains(63);
        }
        Assert(biomeCount > 0 && allBiomesHaveReserves,
            "existing biome resource generator receives both rare reserve ores"); _wiring++;
        using JsonDocument innovationDoc = JsonDocument.Parse(Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Innovation/Innovations.json"));
        var innovationsById = new Dictionary<int, JsonElement>();
        foreach (JsonElement innovation in innovationDoc.RootElement.GetProperty("innovations").EnumerateArray())
            innovationsById[innovation.GetProperty("innovationId").GetInt32()] = innovation;
        Assert(innovationsById[703].GetProperty("innovationName").GetString() == "纸币"
            && HasRecipeUnlock(innovationsById[2086], "refine_gold")
            && HasRecipeUnlock(innovationsById[201], "smelt_silver"),
            "paper innovation id and recipe unlock references match the live content ids"); _wiring++;
        using JsonDocument lawsDoc = JsonDocument.Parse(Read(root, "MyriadCreation/Assets/StreamingAssets/Base/Laws/Laws.json"));
        JsonElement debasementDecree = default;
        bool foundDebasement = false;
        foreach (JsonElement decree in lawsDoc.RootElement.GetProperty("decrees").EnumerateArray())
        {
            if (decree.GetProperty("decreeId").GetString() != "decree_debase_coinage") continue;
            debasementDecree = decree;
            foundDebasement = true;
        }
        Assert(foundDebasement
            && Math.Abs(debasementDecree.GetProperty("coinPurityReduction").GetSingle() - 0.1f) < 0.0001f
            && debasementDecree.GetProperty("requirements").GetProperty("requiredInnovationIds")[0].GetInt32() == 701,
            "real law JSON exposes the debasement decree through the existing UI catalog"); _wiring++;
        Assert(tests.Contains("PaperMoneyInnovation_LocksRealReserveAndCreditsOnlyTreasury")
            && tests.Contains("PaperMoney_LegacyReserveIsValuedOnceAndSupportsOnlyOutstandingHeadroom"),
            "Unity EditMode source covers real paper reserves and legacy valuation"); _wiring++;
        string contractTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/SystemContractsTests.cs");
        string lawTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/LawAndDecreeTests.cs");
        Assert(contractTests.Contains("LawContracts_DebasementDecree_AppliesOnceAndRejectsExhaustedPurity")
            && lawTests.Contains("DebasementDecree_RequiresCoinageInnovation"),
            "Unity EditMode source covers decree entry, one-time settlement and innovation gating"); _wiring++;

        Assert(caravan.Split(new[] { "public int toSettlementId = -1;" }, StringSplitOptions.None).Length == 3,
            "runtime caravan and save projection share the same optional legacy-default destination"); _wiring++;
        Assert(economy.Contains("toSettlementId = ResolveTradeDestinationSettlementId(tradeRoute, tradeRoute.toRegionId)")
            && economy.Contains("toSettlementId = caravan.toSettlementId")
            && economy.Contains("toSettlementId = save.toSettlementId"),
            "dispatch, capture and restore all use the real destination settlement field"); _wiring++;
        int creditStart = economy.IndexOf("private void CreditSettlementTrade", StringComparison.Ordinal);
        int creditEnd = economy.IndexOf("public static float DeliverCargo", creditStart + 1, StringComparison.Ordinal);
        Assert(creditStart >= 0 && creditEnd > creditStart, "settlement credit source section found");
        string credit = economy.Substring(creditStart, creditEnd - creditStart);
        Assert(credit.Contains("_settlements.TryGetValue(caravan.toSettlementId")
            && credit.Contains("IsEligibleTradeDestination(settlement, destination.regionId)")
            && !credit.Contains("foreach (SettlementData settlement in _settlements.Values)"),
            "delivery credits only the bound valid target rather than the first dictionary entry"); _wiring++;
        string lifecycleTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/SettlementLifecycleTests.cs");
        Assert(lifecycleTests.Contains("CaravanDestination_PersistsRouteEndpointSettlement")
            && lifecycleTests.Contains("CaravanDestination_LegacyBindsDeterministically_AndRuinedTargetDoesNotFallBack")
            && roundTrip.Contains("loadedCaravan.toSettlementId"),
            "Unity tests cover multi-settlement delivery, legacy binding and main-save destination round trip"); _wiring++;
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
        PaperUnlockAndRejectedIssue();
        PaperReserveIssueAndSchedule();
        PaperLegacyHeadroomAndDebasement();
        DestinationBindingDispatchAndRoundTrip();
        DestinationLegacyTieFailureAndNoDelivery();
        Wiring();
        Console.WriteLine($"CARAVAN_DESTINATION_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
        return 0;
    }
}
