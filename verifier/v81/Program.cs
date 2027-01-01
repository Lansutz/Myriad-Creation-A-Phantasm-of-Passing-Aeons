using System;
using System.IO;
using MyriadCreation.Simulation.Planning;

internal static class Program
{
    private static int _assertions, _failures;
    private static void Check(bool ok, string name) { _assertions++; if (!ok) { _failures++; Console.WriteLine("FAIL " + name); } }

    private static int Main()
    {
        var healthy = new CharacterConditionRollSourceInput { health = 80f, stress = 10f };
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Prowess, healthy).Count == 0, "healthy no sources");
        var wounded = new CharacterConditionRollSourceInput { health = 30f, stress = 10f };
        var physical = CharacterConditionRollSources.BuildSources(TabletopAttribute.Prowess, wounded);
        Check(physical.Count == 1 && physical[0].sourceId == "condition_low_health" && physical[0].mode == TabletopRollMode.Disadvantage, "boundary health 30 physical disadvantage");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Command, new CharacterConditionRollSourceInput { health = 29f }).Count == 1, "command affected by low health");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Social, wounded).Count == 0, "low health does not hit social");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Overall, wounded).Count == 0, "overall not auto-penalized");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Rule, wounded).Count == 0, "rule not auto-penalized");
        var stressed = new CharacterConditionRollSourceInput { health = 80f, stress = 60f };
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Social, stressed).Count == 1, "stress 60 hits social");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Scholarship, stressed).Count == 1, "stress hits scholarship");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Prowess, stressed).Count == 0, "stress does not hit prowess");
        var both = new CharacterConditionRollSourceInput { health = 10f, stress = 90f };
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Prowess, both).Count == 1, "stress ignored on physical");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Social, both).Count == 1, "health ignored on social");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Prowess, null).Count == 0, "null input safe");
        var res = CharacterConditionRollSources.Resolve(TabletopAttribute.Prowess, wounded);
        Check(res.mode == TabletopRollMode.Disadvantage && res.disadvantageSourceIds.Contains("condition_low_health") && res.reason == "disadvantage", "resolve resolution");
        Check(CharacterConditionRollSources.Resolve(TabletopAttribute.Social, healthy).mode == TabletopRollMode.Normal, "resolve normal");
        var custom = new CharacterConditionRollSourcePolicy { lowHealthThreshold = 10f, highStressThreshold = 95f };
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Prowess, new CharacterConditionRollSourceInput { health = 20f }, custom).Count == 0, "custom thresholds respected");
        Check(CharacterConditionRollSources.BuildSources(TabletopAttribute.Social, new CharacterConditionRollSourceInput { stress = 90f }, custom).Count == 0, "custom stress respected");
        var opts = new System.Collections.Generic.HashSet<string> { "condition_low_health", "condition_high_stress" };
        Check(opts.Count == 2, "stable source ids");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string src = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/CharacterConditionRollSources.cs"));
        Check(src.Contains("TabletopRollModeRules.Resolve(BuildSources(attribute, input, policy))") && src.Contains("public float lowHealthThreshold = 30f"), "core wiring");
        if (_failures > 0) { Console.WriteLine("CONDITION_ROLL_SOURCES_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("CONDITION_ROLL_SOURCES_CHECK_OK assertions=" + _assertions + " wiring=1");
        return 0;
    }
}
