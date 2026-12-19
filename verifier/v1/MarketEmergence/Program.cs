using System;
using System.IO;
using MyriadCreation.World.Settlement;

internal static class Program
{
    private static int _assertions;

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new InvalidOperationException($"ASSERT {_assertions}: {message}");
    }

    private static SettlementData Settlement(float population)
    {
        return new SettlementData { population = population };
    }

    public static int Main()
    {
        SettlementData small = Settlement(SettlementMarketEmergence.FormationPopulation - 0.01f);
        Assert(!SettlementMarketEmergence.TryForm(small, 100f), "below population threshold cannot form a market");
        Assert(!small.hasMarket && small.market == null, "failed formation has no state side effect");

        SettlementData noTrade = Settlement(100f);
        Assert(!SettlementMarketEmergence.TryForm(noTrade, 0f), "population alone cannot form a market");
        Assert(!noTrade.hasMarket && noTrade.market == null, "zero delivery leaves no market object");

        SettlementData ruined = Settlement(100f);
        ruined.IsRuined = true;
        Assert(!SettlementMarketEmergence.TryForm(ruined, 100f), "ruins cannot form markets");

        SettlementData emerged = Settlement(SettlementMarketEmergence.FormationPopulation);
        Assert(SettlementMarketEmergence.TryForm(emerged, 0.01f), "minimum population and real accepted value form a market");
        Assert(emerged.hasMarket && emerged.market != null, "formation sets both public flag and inventory object");
        SettlementMarket same = emerged.market;
        Assert(same.AddStock(0, 5f), "created market accepts stock within capacity");
        Assert(!SettlementMarketEmergence.TryForm(emerged, 100f), "existing complete market is not reported as newly created");
        Assert(ReferenceEquals(same, emerged.market), "subsequent trade does not replace the market");
        Assert(Math.Abs(same.GetStock(0) - 5f) <= 0.0001f, "subsequent trade preserves existing inventory");

        SettlementData repair = Settlement(100f);
        repair.hasMarket = true;
        Assert(SettlementMarketEmergence.TryForm(repair, 100f), "legacy flag without object is repaired on real exchange");
        Assert(repair.market != null, "repair creates the missing market object");

        string economyPath = Environment.GetEnvironmentVariable("ECONOMY_SRC");
        Assert(!string.IsNullOrEmpty(economyPath) && File.Exists(economyPath), "EconomyManager source path supplied");
        string economy = File.ReadAllText(economyPath);
        Assert(economy.Contains("SettlementMarketEmergence.TryForm(settlement, deliveredValue, ResolveSettlementStorageCapacity);"),
            "actual accepted-delivery settlement calls the market formation rule with real storage definitions");
        Assert(economy.Contains("if (_settlements == null || caravan == null || destination == null || deliveredValue <= 0f) return;"),
            "zero accepted delivery is rejected before wealth or market formation");

        Console.WriteLine($"MARKET_EMERGENCE_CORE_CHECK_OK assertions={_assertions} wiring=1");
        return 0;
    }
}
