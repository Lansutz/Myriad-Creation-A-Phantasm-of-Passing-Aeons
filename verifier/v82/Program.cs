using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.Planning;

internal static class Program
{
    private static int _assertions, _failures;
    private static void Check(bool ok, string name) { _assertions++; if (!ok) { _failures++; Console.WriteLine("FAIL " + name); } }

    private static int Main()
    {
        var a = new BasicAbilities { strength = 80f, coordination = 60f, endurance = 40f, memory = 70f, logic = 50f, inspiration = 30f,
            eloquence = 90f, insight = 50f, charisma = 70f, observation = 20f, intuition = 40f, reaction = 60f };
        Check(TabletopBasicAbilityRules.GetValue(a, TabletopBasicAbility.Strength) == 80f, "strength value");
        Check(TabletopBasicAbilityRules.GetValue(a, TabletopBasicAbility.Reaction) == 60f, "reaction value");
        Check(TabletopBasicAbilityRules.GetValue(null, TabletopBasicAbility.Logic) == 0f, "null abilities zero");
        Check(TabletopBasicAbilityRules.GetGroup(TabletopBasicAbility.Coordination) == TabletopAbilityGroup.Physique, "coordination physique");
        Check(TabletopBasicAbilityRules.GetGroup(TabletopBasicAbility.Inspiration) == TabletopAbilityGroup.Mind, "inspiration mind");
        Check(TabletopBasicAbilityRules.GetGroup(TabletopBasicAbility.Charisma) == TabletopAbilityGroup.Diplomacy, "charisma diplomacy");
        Check(TabletopBasicAbilityRules.GetGroup(TabletopBasicAbility.Observation) == TabletopAbilityGroup.Perception, "observation perception");
        Check(Math.Abs(TabletopBasicAbilityRules.GetGroupValue(a, TabletopAbilityGroup.Physique) - 60f) < 1e-4f, "physique avg 60");
        Check(Math.Abs(TabletopBasicAbilityRules.GetGroupValue(a, TabletopAbilityGroup.Mind) - 50f) < 1e-4f, "mind avg 50");
        Check(Math.Abs(TabletopBasicAbilityRules.GetGroupValue(a, TabletopAbilityGroup.Diplomacy) - 70f) < 1e-4f, "diplomacy avg 70");
        Check(Math.Abs(TabletopBasicAbilityRules.GetGroupValue(a, TabletopAbilityGroup.Perception) - 40f) < 1e-4f, "perception avg 40");

        var rules = TabletopCheckRules.CreateDefault();
        var prof = BasicAbilityCheckProfiles.Build(a, TabletopBasicAbility.Strength, rules, 2);
        Check(prof.attributeValue == 80f && prof.attributeModifier == 3 && prof.situationalModifier == 2 && prof.modifier == 5, "strength build modifiers");
        Check(prof.skillModifier == 0 && prof.dice.rollMode == TabletopRollMode.Normal, "no skill no mode");
        var derived = SpecialtyDerivation.Derive(SpecialtyType.Prowess, a, 0.8f);
        Check(Math.Abs(derived - 100f * (float)Math.Sqrt(0.64f * 0.8f)) < 1e-3f, "specialty derivation uses physique norm 60");
        var withSkill = BasicAbilityCheckProfiles.Build(a, TabletopBasicAbility.Strength, rules, 0, derived);
        Check(withSkill.skillValue == derived && withSkill.skillModifier == rules.SkillModifier(derived), "derived specialty skill modifier");
        var cancelled = BasicAbilityCheckProfiles.Build(a, TabletopBasicAbility.Strength, rules, 0, 0f, null, TabletopRollMode.Advantage, new List<TabletopRollMode> { TabletopRollMode.Disadvantage });
        Check(cancelled.dice.rollMode == TabletopRollMode.Normal, "roll mode sources cancel in basic ability profile");
        var advOverride = BasicAbilityCheckProfiles.Build(a, TabletopBasicAbility.Strength, rules, 0, 0f, new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage), TabletopRollMode.Advantage, new List<TabletopRollMode> { TabletopRollMode.Disadvantage });
        Check(advOverride.dice.rollMode == TabletopRollMode.Normal && Math.Abs(advOverride.distribution.ProbabilityBetween(20, 20) - 0.05) < 1e-9, "cancelled override clears mode distribution");

        var wounded = new CharacterConditionRollSourceInput { health = 20f, stress = 10f };
        Check(CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Strength, wounded).Count == 1, "wounded hits strength");
        Check(CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Endurance, wounded).Count == 1, "wounded hits endurance");
        Check(CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Insight, wounded).Count == 0, "wounded not insight");
        var stressed = new CharacterConditionRollSourceInput { health = 90f, stress = 70f };
        Check(CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Logic, stressed).Count == 1, "stress hits logic");
        Check(CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Charisma, stressed).Count == 1, "stress hits charisma");
        Check(CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Observation, stressed).Count == 0, "stress not perception");
        Check(CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Strength, stressed).Count == 0, "stress not physique");
        Check(CharacterConditionRollSources.Resolve(TabletopBasicAbility.Memory, stressed).mode == TabletopRollMode.Disadvantage, "basic resolve stressed");
        Check(CharacterConditionRollSources.Resolve(TabletopBasicAbility.Reaction, stressed).mode == TabletopRollMode.Normal, "basic resolve perception normal");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string src = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopBasicAbilities.cs"));
        string cond = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/CharacterConditionRollSources.cs"));
        Check(src.Contains("public enum TabletopAbilityGroup") && src.Contains("BasicAbilityCheckProfiles") && src.Contains("TabletopBasicAbilityRules"), "basic layer wiring");
        Check(cond.Contains("BuildSources(TabletopBasicAbility ability") && cond.Contains("IsPhysicalBasicAbility"), "condition overload wiring");

        if (_failures > 0) { Console.WriteLine("BASIC_ABILITY_LAYER_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("BASIC_ABILITY_LAYER_CHECK_OK assertions=" + _assertions + " wiring=2");
        return 0;
    }
}
