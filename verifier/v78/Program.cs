using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Simulation.Planning;

internal static class Program
{
    private static int _assertions;
    private static int _failures;

    private static void Check(bool ok, string name)
    {
        _assertions++;
        if (!ok) { _failures++; Console.WriteLine("FAIL " + name); }
    }

    private static TabletopCheckProfile Profile(int modifier, TabletopRollMode mode = TabletopRollMode.Normal, int sides = 20)
    {
        return TabletopCheckProfile.Create(new TabletopDiceExpression(1, sides, 0, mode), modifier);
    }

    private static int Main()
    {
        var rules = TabletopCheckRules.CreateDefault();
        var normal = Profile(4);
        var p1 = TabletopPassiveCheck.Evaluate(normal, 14, rules);
        Check(p1.total == 14 && p1.isSuccess && p1.margin == 0 && p1.rollModeAdjustment == 0, "passive exact");
        var adv = TabletopPassiveCheck.Evaluate(Profile(4, TabletopRollMode.Advantage), 14, rules);
        Check(adv.total == 19 && adv.rollModeAdjustment == 5 && adv.outcome == TabletopOutcome.Success, "passive advantage +5");
        var dis = TabletopPassiveCheck.Evaluate(Profile(4, TabletopRollMode.Disadvantage), 14, rules);
        Check(dis.total == 9 && !dis.isSuccess && dis.outcome == TabletopOutcome.PartialSuccess && dis.margin == -5, "passive disadvantage -5 partial");
        var crit = TabletopPassiveCheck.Evaluate(normal, 4, rules);
        Check(crit.outcome == TabletopOutcome.CriticalSuccess && crit.isCritical, "passive crit band");
        var computed = TabletopCheckEngine.CalculateSuccessProbability(normal, 14, rules);
        Check(Math.Abs(p1.successProbability - computed) < 1e-12, "passive probability equals dice probability");
        var custom = new TabletopCheckRules { passiveBase = 8, passiveAdvantageBonus = 3 };
        Check(TabletopPassiveCheck.Evaluate(Profile(0, TabletopRollMode.Advantage), 11, custom).total == 11, "custom passive rules");

        Check(TabletopGroupCheck.NeededSuccesses(0) == 0 && TabletopGroupCheck.NeededSuccesses(1) == 1 && TabletopGroupCheck.NeededSuccesses(2) == 1
            && TabletopGroupCheck.NeededSuccesses(3) == 2 && TabletopGroupCheck.NeededSuccesses(4) == 2 && TabletopGroupCheck.NeededSuccesses(5) == 3, "needed majority");

        var mk = new Dictionary<int, TabletopCheckProfile>();
        for (int mod = -20; mod <= 20; mod++) mk[mod] = Profile(mod);
        var half = new List<TabletopCheckProfile> { Profile(0), Profile(0) };
        double p2 = TabletopGroupCheck.ComputeSuccessProbability(half, 11, rules);
        Check(Math.Abs(p2 - 0.75) < 1e-9, "2 members half=at least one p=.75 got " + p2);
        double p3 = TabletopGroupCheck.ComputeSuccessProbability(new List<TabletopCheckProfile> { Profile(0), Profile(0), Profile(0) }, 11, rules);
        Check(Math.Abs(p3 - 0.5) < 1e-9, "3 members majority p=.5 got " + p3);
        double pMix = TabletopGroupCheck.ComputeSuccessProbability(new List<TabletopCheckProfile> { Profile(10), Profile(-10) }, 11, rules);
        double pa = TabletopCheckEngine.CalculateSuccessProbability(Profile(10), 11, rules);
        double pb = TabletopCheckEngine.CalculateSuccessProbability(Profile(-10), 11, rules);
        Check(Math.Abs(pMix - (pa + pb - pa * pb)) < 1e-9, "mixed pair independence");
        Check(TabletopGroupCheck.ComputeSuccessProbability(new List<TabletopCheckProfile>(), 11, rules) == 0.0, "zero members zero prob");

        var rng = new Random(12345);
        var res = TabletopGroupCheck.Resolve(new List<TabletopCheckProfile> { Profile(30), Profile(30), Profile(-30) }, new List<string> { "a", "b", "c" }, 11, rng, rules, "g1");
        Check(res.participants.Count == 3 && res.participants[0].participantId == "a" && res.participants[2].participantId == "c", "participants preserved");
        Check(res.successes == 2 && res.neededSuccesses == 2 && res.groupSucceeds && !res.allSucceeded, "group majority succeeds");
        var resFail = TabletopGroupCheck.Resolve(new List<TabletopCheckProfile> { Profile(30), Profile(-30), Profile(-30) }, null, 11, new Random(7), rules);
        Check(resFail.successes == 1 && !resFail.groupSucceeds && resFail.neededSuccesses == 2, "group minority fails");
        var resAll = TabletopGroupCheck.Resolve(new List<TabletopCheckProfile> { Profile(30), Profile(30) }, null, 11, new Random(7), rules);
        Check(resAll.groupSucceeds && resAll.allSucceeded && resAll.neededSuccesses == 1, "all succeed 2 members needs 1");
        var resEmpty = TabletopGroupCheck.Resolve(new List<TabletopCheckProfile>(), null, 11, new Random(7), rules);
        Check(!resEmpty.groupSucceeds && resEmpty.participantCount == 0 && resEmpty.neededSuccesses == 0, "empty group fails");
        var resSingle = TabletopGroupCheck.Resolve(new List<TabletopCheckProfile> { Profile(0) }, null, 11, new Random(7), rules);
        Check(resSingle.neededSuccesses == 1 && resSingle.groupSucceeds == resSingle.participants[0].check.isSuccess, "single member equals single check");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string checkSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopCheck.cs"));
        string rulesSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopCheckRules.cs"));
        string groupSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopGroupCheck.cs"));
        Check(rulesSrc.Contains("public int passiveBase = 10;") && rulesSrc.Contains("public int passiveAdvantageBonus = 5;"), "rules fields");
        Check(checkSrc.Contains("class TabletopPassiveCheck") && checkSrc.Contains("TabletopCheckEngine.ResolveOutcome"), "passive reuses outcome rules");
        Check(groupSrc.Contains("NeededSuccesses") && groupSrc.Contains("ComputeSuccessProbability"), "group api");

        if (_failures > 0) { Console.WriteLine("GROUP_PASSIVE_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("GROUP_PASSIVE_CHECK_OK assertions=" + _assertions + " wiring=3");
        return 0;
    }
}
