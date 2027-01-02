using System;
using System.IO;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.Events;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;

internal static class Program
{
    private static int _assertions, _failures;
    private static void Check(bool ok, string name) { _assertions++; if (!ok) { _failures++; Console.WriteLine("FAIL " + name); } }

    private static TabletopChoiceActorSnapshot RichSnapshot()
    {
        var s = new TabletopChoiceActorSnapshot { actorId = "rich" };
        float[] vals = { 80f, 60f, 40f, 70f, 50f, 30f, 90f, 50f, 70f, 20f, 40f, 60f };
        for (int i = 0; i < 12; i++) s.SetBasicAbility((TabletopBasicAbility)i, vals[i]);
        s.SetSpecialtyValue(SpecialtyType.Social, 60f);
        s.SetSpecialtyValue(SpecialtyType.Prowess, 40f);
        s.SetSpecialtyValue(SpecialtyType.Management, 55f);
        s.SetSpecialtyValue(SpecialtyType.Military, 45f);
        s.SetSpecialtyValue(SpecialtyType.Conspiracy, 65f);
        s.SetSpecialtyValue(SpecialtyType.Scholarship, 35f);
        s.SetSpecialtyPracticeValue(SpecialtyType.Conspiracy, 320f);
        s.AddPerk("field_survey");
        return s;
    }

    private static bool Satisfied(TabletopChoiceActorSnapshot actor, TabletopChoiceRequirement req)
        => req.IsSatisfied(actor);

    private static int Main()
    {
        TabletopChoiceActorSnapshot actor = RichSnapshot();
        Check(actor.GetSpecialtyPracticeValue(SpecialtyType.Conspiracy) == 320f, "snapshot specialty practice");
        Check(actor.HasPerk("field_survey") && !actor.HasPerk("night_raid"), "snapshot unlocked perks");

        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.BasicAttributeAtLeast, basicAttribute = "logic", threshold = 50f }), "basic at least pass");
        Check(!Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.BasicAttributeAtLeast, basicAttribute = "logic", threshold = 51f }), "basic at least fail");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.BasicAttributeBelow, basicAttribute = "logic", threshold = 51f }), "basic below pass");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AbilityGroupAtLeast, abilityGroup = "mind", threshold = 50f }), "group mind average 50 pass");
        Check(!Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AbilityGroupAtLeast, abilityGroup = "mind", threshold = 51f }), "group mind fail");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AbilityGroupBelow, abilityGroup = "perception", threshold = 41f }), "group perception average 40 below 41");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyAtLeast, specialtySkill = "conspiracy", threshold = 65f }), "specialty at least pass");
        Check(!Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyAtLeast, specialtySkill = "conspiracy", threshold = 66f }), "specialty at least fail");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyBelow, specialtySkill = "conspiracy", threshold = 66f }), "specialty below pass");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast, specialtySkill = "conspiracy", threshold = 320f }), "specialty practice at least pass");
        Check(!Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast, specialtySkill = "conspiracy", threshold = 321f }), "specialty practice at least fail");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyPracticeBelow, specialtySkill = "conspiracy", threshold = 321f }), "specialty practice below pass");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.PerkUnlocked, perkId = "field_survey" }), "perk unlocked pass");
        Check(!Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.PerkUnlocked, perkId = "night_raid" }), "perk locked fail");
        // 旧 AttributeAtLeast 的数值原本就是 0–100 专长派生值：Management 55 门槛按专长管理 55 判定。
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Management, threshold = 55f }), "legacy management maps to specialty value");
        Check(!Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Management, threshold = 56f }), "legacy management threshold fail");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Management, basicAttribute = "logic", specialtySkill = "management", threshold = 55f }), "explicit new fields legacy kind uses specialty");
        Check(Satisfied(actor, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Charm, threshold = 70f }), "legacy charm maps to charisma basic");
        var legacySnapshot = new TabletopChoiceActorSnapshot { actorId = "old" };
        legacySnapshot.SetAttribute(TabletopAttribute.Management, 62f);
        Check(Satisfied(legacySnapshot, new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Management, threshold = 60f }), "old snapshot legacy fallback preserved");
        var skillReq = new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SkillAtLeast, skillId = "court", threshold = 10f };
        actor.SetSkill("court", 12f);
        Check(Satisfied(actor, skillReq), "generic skill requirement preserved");

        // 事件事实快照复制专长实践与专精节点。
        var facts = new EventActorFacts { characterId = 7 };
        facts.basicAbilities[(int)TabletopBasicAbility.Logic] = 50f;
        facts.basicAbilities[(int)TabletopBasicAbility.Memory] = 70f;
        facts.basicAbilities[(int)TabletopBasicAbility.Inspiration] = 30f;
        facts.hasBasicAbilities = true;
        facts.specialties[(int)SpecialtyType.Conspiracy] = 65f;
        facts.specialties[(int)SpecialtyType.Management] = 55f;
        facts.specialtyPractice[(int)SpecialtyType.Conspiracy] = 320f;
        facts.unlockedPerks.Add("field_survey");
        TabletopChoiceActorSnapshot factsSnap = facts.ToChoiceSnapshot();
        Check(factsSnap.GetSpecialtyPracticeValue(SpecialtyType.Conspiracy) == 320f && factsSnap.HasPerk("field_survey"), "facts snapshots copy practice and perks");

        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.BasicAttributeAtLeast, basicAttribute = "logic", threshold = 50f }, facts, null, null), "event basic at least pass");
        Check(!EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.BasicAttributeAtLeast, basicAttribute = "logic", threshold = 51f }, facts, null, null), "event basic at least fail");
        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.AbilityGroupAtLeast, abilityGroup = "mind", threshold = 50f }, facts, null, null), "event group average pass");
        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.SpecialtyAtLeast, specialtySkill = "conspiracy", threshold = 65f }, facts, null, null), "event specialty at least pass");
        Check(!EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.SpecialtyAtLeast, specialtySkill = "conspiracy", threshold = 66f }, facts, null, null), "event specialty at least fail");
        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.SpecialtyPracticeAtLeast, specialtySkill = "conspiracy", threshold = 320f }, facts, null, null), "event specialty practice pass");
        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.PerkUnlocked, perkId = "field_survey" }, facts, null, null), "event perk unlocked pass");
        Check(!EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.PerkUnlocked, perkId = "night_raid" }, facts, null, null), "event perk locked fail");
        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.AttributeAtLeast, attribute = TabletopAttribute.Management, threshold = 55f }, facts, null, null), "event legacy management maps to specialty value");
        var oldFacts = new EventActorFacts { characterId = 8 };
        oldFacts.SetAttribute(TabletopAttribute.Social, 70f);
        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.AttributeAtLeast, attribute = TabletopAttribute.Social, threshold = 65f }, oldFacts, null, null), "event old facts fallback preserved");

        // 选项与条件校验。
        var goodDef = new EventOptionDefinition
        {
            optionId = "ev", label = "ev", basicAttribute = "insight", specialtySkill = "conspiracy",
            targetBasicAttribute = "logic", targetAbilityGroup = "mind", targetSpecialtySkill = "management",
            requirements = new System.Collections.Generic.List<TabletopChoiceRequirement>
            {
                new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.BasicAttributeAtLeast, basicAttribute = "logic", threshold = 50f },
                new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast, specialtySkill = "conspiracy", threshold = 320f },
                new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.PerkUnlocked, perkId = "field_survey" }
            }
        };
        var goodEvent = new EventDefinition
        {
            id = "ok", weight = 1,
            conditions = new System.Collections.Generic.List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.PerkUnlocked, perkId = "field_survey" }
            },
            options = new System.Collections.Generic.List<EventOptionDefinition> { goodDef }
        };
        Check(goodEvent.Validate(out _), "valid requirements/conditions/target tokens accepted");
        TabletopChoiceOption converted = goodDef.ToChoiceOption();
        Check(converted.targetBasicAttribute == "logic" && converted.targetAbilityGroup == "mind" && converted.targetSpecialtySkill == "management", "target fields copied to choice option");
        var noPerkReq = new EventDefinition
        {
            id = "bad-perk", weight = 1,
            options = new System.Collections.Generic.List<EventOptionDefinition>
            {
                new EventOptionDefinition { optionId = "a", label = "a", requirements = new System.Collections.Generic.List<TabletopChoiceRequirement> { new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.PerkUnlocked } } }
            }
        };
        Check(!noPerkReq.Validate(out string perkErr) && perkErr.Contains("perkId"), "PerkUnlocked requirement needs perkId");
        var badReq = new EventDefinition
        {
            id = "bad-req", weight = 1,
            options = new System.Collections.Generic.List<EventOptionDefinition>
            {
                new EventOptionDefinition { optionId = "a", label = "a", requirements = new System.Collections.Generic.List<TabletopChoiceRequirement> { new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyAtLeast, specialtySkill = "luck" } } }
            }
        };
        Check(!badReq.Validate(out string reqErr) && reqErr.Contains("specialtySkill"), "invalid requirement token rejected");
        var badCond = new EventDefinition
        {
            id = "bad-cond", weight = 1,
            conditions = new System.Collections.Generic.List<EventConditionDefinition> { new EventConditionDefinition { kind = EventConditionKind.BasicAttributeAtLeast, basicAttribute = "luck" } },
            options = new System.Collections.Generic.List<EventOptionDefinition> { new EventOptionDefinition { optionId = "a", label = "a" } }
        };
        Check(!badCond.Validate(out string condErr) && condErr.Contains("basicAttribute"), "invalid condition token rejected");

        // 选项预览：对手走显式新体系字段；预览标注实际属性来源。
        var target = new TabletopChoiceActorSnapshot { actorId = "target" };
        target.SetBasicAbility(TabletopBasicAbility.Logic, 60f);
        target.SetBasicAbility(TabletopBasicAbility.Insight, 45f);
        target.SetSpecialtyValue(SpecialtyType.Management, 55f);
        target.SetSpecialtyValue(SpecialtyType.Conspiracy, 30f);
        target.SetSkill("counter_intrigue", 25f);
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        var contestOpt = new TabletopChoiceOption
        {
            optionId = "plot.resolve", resolution = TabletopChoiceResolution.Contest, basicAttribute = "insight", specialtySkill = "conspiracy",
            skillId = "intrigue", targetBasicAttribute = "insight", targetSpecialtySkill = "conspiracy", targetSkillId = "counter_intrigue", winsNeeded = 1
        };
        TabletopChoicePreview contestPreview = TabletopChoiceEngine.BuildPreview(contestOpt, actor, target, rules);
        Check(contestPreview.actorAbilitySource == "basic:BasicAbility" && contestPreview.targetAbilitySource == "basic:BasicAbility", "preview records ability sources");
        Check(contestPreview.targetProfile.attributeValue == 45f && contestPreview.targetProfile.skillValue == 30f, "target explicit new selection");
        Check(contestPreview.actorProfile.attributeValue == 50f && contestPreview.actorProfile.skillValue == 65f, "actor insight + conspiracy specialty");
        var legacyOpt = new TabletopChoiceOption { optionId = "legacy", resolution = TabletopChoiceResolution.SingleCheck, attribute = TabletopAttribute.Conspiracy };
        TabletopChoicePreview legacyPreview = TabletopChoiceEngine.BuildPreview(legacyOpt, actor, null, rules);
        Check(legacyPreview.actorAbilitySource.StartsWith("legacy:", StringComparison.Ordinal), "legacy selection source recorded");

        // PlanCheckSystem 新体系画像、旧入口兼容、快照专长实践/节点。
        var world = new GameWorld();
        var character = new CharacterData { characterId = 11, realmId = 1 };
        character.basicAbilities.memory = 70f;
        character.basicAbilities.logic = 50f;
        character.scholarship = 55f;
        character.conspiracy = 66f;
        character.skills["research"] = 20f;
        character.specialtyExperience[(int)SpecialtyType.Scholarship] = 140f;
        character.unlockedPerks.Add("field_survey");
        world.Characters.Add(character);
        var checks = new PlanCheckSystem(world);
        TabletopCheckProfile basicProfile = checks.BuildProfile(character, TabletopBasicAbility.Memory, SpecialtyType.Scholarship, PlanCheckSkills.Research);
        Check(basicProfile.attributeValue == 70f && basicProfile.skillValue == 55f && basicProfile.attributeModifier == 2, "plan check basic profile memory + scholarship");
        Check(basicProfile.skillModifier == 5 && basicProfile.modifier == 9, "plan check merges specialty and generic skill modifiers");
        TabletopCheckProfile byId = checks.BuildProfile(11, TabletopBasicAbility.Memory, SpecialtyType.Scholarship, PlanCheckSkills.Research);
        Check(byId.attributeValue == 70f && byId.skillValue == 55f, "plan check profile by character id");
        TabletopCheckResult basicResult = checks.ResolveSingle(11, TabletopBasicAbility.Memory, SpecialtyType.Scholarship, PlanCheckSkills.Research, 10, "d256.basic");
        Check(basicResult.checkId == "d256.basic" && basicResult.total == basicResult.roll + basicProfile.modifier, "plan check new basic resolve");
        var request = new CharacterContestRequest(11, TabletopBasicAbility.Logic, SpecialtyType.Conspiracy, PlanCheckSkills.Intrigue);
        var opponent = new CharacterData { characterId = 12, realmId = 1 };
        opponent.basicAbilities.insight = 40f;
        opponent.conspiracy = 50f;
        world.Characters.Add(opponent);
        TabletopContestResult contest = checks.ResolveCharacterContest(new[] { request, new CharacterContestRequest(12, TabletopBasicAbility.Insight, SpecialtyType.Conspiracy, PlanCheckSkills.CounterIntrigue) }, 1, "d256.contest");
        TabletopCheckProfile contestProfile = checks.BuildProfile(11, TabletopBasicAbility.Logic, SpecialtyType.Conspiracy, PlanCheckSkills.Intrigue);
        Check(contest.rounds.Count > 0 && contestProfile.attributeValue == 50f && contestProfile.skillValue == 66f, "plan check new basic contest request");
        TabletopChoiceActorSnapshot built = checks.BuildActorSnapshot(character);
        Check(built.GetSpecialtyPracticeValue(SpecialtyType.Scholarship) == 140f && built.HasPerk("field_survey"), "plan snapshot copies practice and perks");
        Check(built.GetBasicAbility(TabletopBasicAbility.Memory) == 70f && built.GetSpecialtyValue(SpecialtyType.Scholarship) == 55f, "plan snapshot copies basic/specialty values");
        TabletopCheckProfile legacyProfile = checks.BuildProfile(character, TabletopAttribute.Scholarship, PlanCheckSkills.Research);
        Check(legacyProfile.attributeValue == 55f, "legacy plan profile still works");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string choiceSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopChoice.cs"));
        string eventSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs"));
        string directorSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDirector.cs"));
        string worldSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs"));
        string systemsSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/PlanCheckSystem.cs"));
        string researchSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/ResearchPlanSystem.cs"));
        string intrigueSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/IntriguePlanSystem.cs"));
        string checkSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopCheck.cs"));
        Check(choiceSrc.Contains("PerkUnlocked") && choiceSrc.Contains("SpecialtyPracticeAtLeast") && choiceSrc.Contains("specialtyPracticeValues"), "choice requirement wiring");
        Check(eventSrc.Contains("PerkUnlocked = 36") && eventSrc.Contains("SpecialtyPracticeAtLeast = 34"), "event condition enum wiring");
        Check(directorSrc.Contains("GetLegacyAttributeValue") && directorSrc.Contains("SpecialtyPracticeAtLeast"), "event condition evaluation wiring");
        Check(worldSrc.Contains("facts.specialtyPractice[i]") && worldSrc.Contains("facts.unlockedPerks.Add"), "world facts specialty wiring");
        Check(systemsSrc.Contains("BuildBasicProfile") && systemsSrc.Contains("unlockedPerks"), "plan check new path wiring");
        Check(researchSrc.Contains("TabletopBasicAbility.Memory, SpecialtyType.Scholarship") && !researchSrc.Contains("TabletopAttribute.Scholarship"), "research plan migrated");
        Check(intrigueSrc.Contains("basicAttribute = \"insight\"") && intrigueSrc.Contains("targetBasicAttribute = \"insight\"") && intrigueSrc.Contains("specialtySkill = \"conspiracy\""), "intrigue plan migrated");
        Check(!researchSrc.Contains("TabletopAttribute.") && intrigueSrc.Contains("specialtySkill = \"conspiracy\""), "no hard-coded legacy attribute calls remain in research/intrigue execution");
        Check(!checkSrc.Contains("七维"), "legacy seven-dimension wording removed");

        if (_failures > 0) { Console.WriteLine("ATTRIBUTE_COMPLETION_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("ATTRIBUTE_COMPLETION_CHECK_OK assertions=" + _assertions + " wiring=10");
        return 0;
    }
}
