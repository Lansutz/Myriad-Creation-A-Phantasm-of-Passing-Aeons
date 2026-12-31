using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;

internal static class Program
{
    private static int _assertions, _failures;
    private static void Check(bool ok, string name) { _assertions++; if (!ok) { _failures++; Console.WriteLine("FAIL " + name); } }

    private static int Main()
    {
        Check(TabletopRollModeRules.Resolve((IEnumerable<TabletopRollMode>)null).mode == TabletopRollMode.Normal, "null normal");
        Check(TabletopRollModeRules.Resolve(new List<TabletopRollMode> { TabletopRollMode.Normal, TabletopRollMode.Advantage }).mode == TabletopRollMode.Advantage, "single advantage");
        Check(TabletopRollModeRules.Resolve(new List<TabletopRollMode> { TabletopRollMode.Disadvantage }).mode == TabletopRollMode.Disadvantage, "single disadvantage");
        var twoAdv = TabletopRollModeRules.Resolve(new List<TabletopRollMode> { TabletopRollMode.Advantage, TabletopRollMode.Advantage });
        Check(twoAdv.mode == TabletopRollMode.Advantage && twoAdv.advantageSourceIds.Count == 2 && !twoAdv.cancelled, "advantages do not stack but stay advantage");
        var cancel = TabletopRollModeRules.Resolve(new List<TabletopRollMode> { TabletopRollMode.Advantage, TabletopRollMode.Disadvantage });
        Check(cancel.mode == TabletopRollMode.Normal && cancel.cancelled && cancel.reason == "cancelled_advantage_and_disadvantage", "adv+dis cancel");
        var majorityDis = TabletopRollModeRules.Resolve(new List<TabletopRollMode> { TabletopRollMode.Disadvantage, TabletopRollMode.Disadvantage, TabletopRollMode.Advantage });
        Check(majorityDis.mode == TabletopRollMode.Normal && majorityDis.cancelled, "any one advantage cancels any number of disadvantages (non-associative)");
        var ids = TabletopRollModeRules.Resolve(new List<TabletopRollModeSource> { null, new TabletopRollModeSource { sourceId = "trait_brave", mode = TabletopRollMode.Advantage }, new TabletopRollModeSource { sourceId = "wound", mode = TabletopRollMode.Disadvantage }, new TabletopRollModeSource { sourceId = "normal", mode = TabletopRollMode.Normal } });
        Check(ids.cancelled && ids.advantageSourceIds.Contains("trait_brave") && ids.disadvantageSourceIds.Contains("wound") && ids.advantageSourceIds.Count == 1, "source ids preserved and null ignored");
        Check(TabletopRollModeRules.Resolve(TabletopRollMode.Advantage, new List<TabletopRollMode> { TabletopRollMode.Disadvantage }).cancelled, "explicit mode participates in cancel");
        Check(TabletopRollModeRules.Resolve(TabletopRollMode.Normal, null).reason == "normal", "explicit normal ignored");

        var rules = TabletopCheckRules.CreateDefault();
        var cancelled = CharacterCheckProfiles.BuildFromValues(60f, 50f, rules, 0, null, TabletopRollMode.Advantage, new List<TabletopRollMode> { TabletopRollMode.Disadvantage });
        Check(cancelled.dice.rollMode == TabletopRollMode.Normal, "profile build cancels explicit advantage with source disadvantage");
        var stay = CharacterCheckProfiles.BuildFromValues(60f, 50f, rules, 0, null, TabletopRollMode.Advantage, new List<TabletopRollMode> { TabletopRollMode.Advantage });
        Check(stay.dice.rollMode == TabletopRollMode.Advantage, "profile build keeps advantage");
        var none = CharacterCheckProfiles.BuildFromValues(60f, 50f, rules);
        Check(none.dice.rollMode == TabletopRollMode.Normal, "profile build default normal");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string src = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopRollModeRules.cs"));
        string prof = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/CharacterCheckProfiles.cs"));
        Check(src.Contains("class TabletopRollModeRules") && src.Contains("cancelled_advantage_and_disadvantage"), "resolver wiring");
        Check(prof.Contains("TabletopRollModeRules.Resolve(rollMode, additionalRollModes).mode") && prof.Split("TabletopRollModeRules.Resolve(rollMode, additionalRollModes).mode").Length == 3, "both profile builders wired");

        if (_failures > 0) { Console.WriteLine("ROLL_MODE_SOURCES_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("ROLL_MODE_SOURCES_CHECK_OK assertions=" + _assertions + " wiring=2");
        return 0;
    }
}
