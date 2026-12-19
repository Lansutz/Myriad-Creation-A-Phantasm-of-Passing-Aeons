using System;
using MyriadCreation.Core.Enums;
using MyriadCreation.World.Settlement;

internal static class Program
{
    private static int _assertions;

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new InvalidOperationException($"ASSERT {_assertions}: {message}");
    }

    private static void Near(float expected, float actual, string message)
    {
        Assert(Math.Abs(expected - actual) <= 0.0001f, $"{message}; expected={expected}, actual={actual}");
    }

    private static SettlementData Ready(float wealth, float population = 1000f)
    {
        return new SettlementData
        {
            population = population,
            wealth = wealth,
            settlementLevel = SettlementLevel.LevelI,
            settlementForm = SettlementForm.City,
            upgradePath = UpgradePath.NaturalGrowth,
            constructionProgress = 100f,
            constructionTier = 5
        };
    }

    public static int Main()
    {
        SettlementData poor = Ready(0f);
        float cost = SettlementTypologySystem.GetLevelUpWealthCost(poor);
        Near(50f, cost, "level-II construction cost derives from its population-scale requirement");
        Assert(!SettlementTypologySystem.CanLevelUp(poor, out string reason), "zero wealth cannot upgrade");
        Assert(reason.Contains("营建财富不足"), "failure explains the missing construction wealth");
        SettlementTypologySystem.PerformLevelUp(poor);
        Assert(poor.settlementLevel == SettlementLevel.LevelI, "direct call cannot bypass the wealth gate");
        Near(100f, poor.constructionProgress, "completed construction remains available while waiting for income");
        Near(0f, poor.wealth, "failed upgrade does not create negative wealth");

        SettlementData funded = Ready(125f);
        Assert(SettlementTypologySystem.CanLevelUp(funded, out _), "funded settlement can upgrade");
        SettlementTypologySystem.PerformLevelUp(funded);
        Assert(funded.settlementLevel == SettlementLevel.LevelII, "funded settlement advances exactly one level");
        Near(75f, funded.wealth, "upgrade consumes the quoted cost exactly once");
        Near(0f, funded.constructionProgress, "successful upgrade resets construction progress");
        Assert(funded.constructionTier == 1, "successful upgrade resets construction tier");

        SettlementData exact = Ready(cost);
        SettlementTypologySystem.PerformLevelUp(exact);
        Assert(exact.settlementLevel == SettlementLevel.LevelII, "exact funds are sufficient");
        Near(0f, exact.wealth, "exact funds leave zero rather than a negative balance");

        SettlementData underpopulated = Ready(1000f, population: 100f);
        Assert(!SettlementTypologySystem.CanLevelUp(underpopulated, out string populationReason), "wealth does not replace population requirement");
        Assert(populationReason.Contains("人口不足"), "population failure remains the first relevant reason");

        SettlementData maximum = Ready(10000f);
        maximum.settlementLevel = SettlementLevel.LevelV;
        Near(0f, SettlementTypologySystem.GetLevelUpWealthCost(maximum), "maximum level has no next-level cost");
        SettlementTypologySystem.PerformLevelUp(maximum);
        Assert(maximum.settlementLevel == SettlementLevel.LevelV, "maximum level cannot be exceeded");
        Near(10000f, maximum.wealth, "maximum-level call does not consume wealth");

        Console.WriteLine($"SETTLEMENT_WEALTH_CORE_CHECK_OK assertions={_assertions}");
        return 0;
    }
}
