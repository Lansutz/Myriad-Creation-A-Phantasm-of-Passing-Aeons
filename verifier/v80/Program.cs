using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Simulation.Events;
using MyriadCreation.Simulation.Planning;

internal static class Program
{
    private static int _assertions, _failures;
    private static void Check(bool ok, string name) { _assertions++; if (!ok) { _failures++; Console.WriteLine("FAIL " + name); } }

    private static TabletopChoiceActorSnapshot Actor()
    {
        var a = new TabletopChoiceActorSnapshot { actorId = "actor" };
        a.SetAttribute(TabletopAttribute.Prowess, 60f); a.SetSkill("might", 50f);
        return a;
    }

    private static int Main()
    {
        var rules = TabletopCheckRules.CreateDefault();
        var option = new TabletopChoiceOption
        {
            optionId = "o", resolution = TabletopChoiceResolution.SingleCheck, attribute = TabletopAttribute.Prowess,
            skillId = "might", difficulty = 20, rollMode = TabletopRollMode.Advantage,
            additionalRollModes = new List<TabletopRollMode> { TabletopRollMode.Disadvantage }
        };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, Actor(), null, rules);
        Check(preview.rollMode == TabletopRollMode.Normal, "cancel resolves preview.rollMode normal");
        Check(preview.rollModeResolution != null && preview.rollModeResolution.cancelled && preview.rollModeResolution.reason == "cancelled_advantage_and_disadvantage", "resolution detail kept");
        Check(preview.actorProfile.dice.rollMode == TabletopRollMode.Normal, "actor profile dice normal");
        Check(preview.rollModeResolution.advantageSourceIds.Count == 1 && preview.rollModeResolution.disadvantageSourceIds.Count == 1, "source ids present");

        var onlyAdv = new TabletopChoiceOption
        {
            optionId = "o2", resolution = TabletopChoiceResolution.SingleCheck, attribute = TabletopAttribute.Prowess,
            skillId = "might", difficulty = 20, rollMode = TabletopRollMode.Advantage,
            additionalRollModes = new List<TabletopRollMode> { TabletopRollMode.Normal, TabletopRollMode.Advantage }
        };
        TabletopChoicePreview advPreview = TabletopChoiceEngine.BuildPreview(onlyAdv, Actor(), null, rules);
        Check(advPreview.rollMode == TabletopRollMode.Advantage && !advPreview.rollModeResolution.cancelled && advPreview.actorProfile.dice.rollMode == TabletopRollMode.Advantage, "multi advantage stays advantage");

        var overrideOpt = new TabletopChoiceOption
        {
            optionId = "o3", resolution = TabletopChoiceResolution.SingleCheck, attribute = TabletopAttribute.Prowess,
            skillId = "might", difficulty = 20, rollMode = TabletopRollMode.Advantage,
            diceOverride = new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage),
            additionalRollModes = new List<TabletopRollMode> { TabletopRollMode.Disadvantage }
        };
        TabletopChoicePreview overridePreview = TabletopChoiceEngine.BuildPreview(overrideOpt, Actor(), null, rules);
        Check(overridePreview.rollMode == TabletopRollMode.Normal && overridePreview.actorProfile.dice.rollMode == TabletopRollMode.Normal, "cancel clears diceOverride advantage");
        Check(Math.Abs(overridePreview.actorProfile.distribution.ProbabilityBetween(20, 20) - 0.05) < 1e-9, "distribution rebuilt in normal mode");

        var def = new EventOptionDefinition { optionId = "e", label = "e", resolution = TabletopChoiceResolution.SingleCheck, additionalRollModes = new List<int> { 1, 2 } };
        TabletopChoiceOption converted = def.ToChoiceOption();
        Check(converted.additionalRollModes.Count == 2 && converted.additionalRollModes[0] == TabletopRollMode.Advantage && converted.additionalRollModes[1] == TabletopRollMode.Disadvantage, "event option converts roll modes");
        var bad = new EventOptionDefinition { optionId = "bad", label = "bad", additionalRollModes = new List<int> { 3 } };
        var badEvent = new EventDefinition { id = "bad.event", weight = 1, options = new List<EventOptionDefinition> { bad } };
        Check(!badEvent.Validate(out string err) && err.Contains("additionalRollModes"), "invalid roll mode rejected");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string choice = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopChoice.cs"));
        string defs = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs"));
        Check(choice.Contains("TabletopRollModeRules.Resolve(option.rollMode, option.additionalRollModes)") && choice.Contains("public TabletopRollModeResolution rollModeResolution"), "choice wiring");
        Check(defs.Contains("public List<int> additionalRollModes") && defs.Contains("additionalRollModes = additionalRollModes != null"), "event option wiring");

        if (_failures > 0) { Console.WriteLine("CHOICE_ROLL_MODE_WIRING_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("CHOICE_ROLL_MODE_WIRING_CHECK_OK assertions=" + _assertions + " wiring=2");
        return 0;
    }
}
