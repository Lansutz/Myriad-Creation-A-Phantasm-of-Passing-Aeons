using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.Events;
using MyriadCreation.Simulation.Planning;

internal static class Program
{
    private static int _assertions, _failures;
    private static void Check(bool ok, string name) { _assertions++; if (!ok) { _failures++; Console.WriteLine("FAIL " + name); } }

    private static TabletopChoiceActorSnapshot RichSnapshot()
    {
        var s = new TabletopChoiceActorSnapshot { actorId = "rich" };
        var vals = new float[] { 80f, 60f, 40f, 70f, 50f, 30f, 90f, 50f, 70f, 20f, 40f, 60f };
        for (int i = 0; i < 12; i++) s.SetBasicAbility((TabletopBasicAbility)i, vals[i]);
        s.SetSpecialtyValue(SpecialtyType.Social, 60f);
        s.SetSpecialtyValue(SpecialtyType.Prowess, 40f);
        s.SetSpecialtyValue(SpecialtyType.Management, 55f);
        s.SetSpecialtyValue(SpecialtyType.Military, 45f);
        s.SetSpecialtyValue(SpecialtyType.Conspiracy, 65f);
        s.SetSpecialtyValue(SpecialtyType.Scholarship, 35f);
        return s;
    }

    private static int Main()
    {
        var rules = TabletopCheckRules.CreateDefault();
        var actor = RichSnapshot();
        Check(actor.hasBasicAbilityValues && actor.GetBasicAbility(TabletopBasicAbility.Strength) == 80f, "snapshot basic values");

        // Legacy Social → Eloquence(90,+4) + Social specialty(60,+6) = +10
        var socialOpt = new TabletopChoiceOption { optionId = "s", resolution = TabletopChoiceResolution.SingleCheck, attribute = TabletopAttribute.Social, difficulty = 15 };
        TabletopChoicePreview socialPreview = TabletopChoiceEngine.BuildPreview(socialOpt, actor, null, rules);
        Check(socialPreview.actorProfile.attributeValue == 90f && socialPreview.actorProfile.attributeModifier == 4, "legacy social maps to eloquence");
        Check(socialPreview.actorProfile.skillValue == 60f && socialPreview.actorProfile.skillModifier == 6 && socialPreview.actorProfile.modifier == 10, "legacy social maps to social specialty skill");

        var explicitOpt = new TabletopChoiceOption { optionId = "e", resolution = TabletopChoiceResolution.SingleCheck, basicAttribute = "strength", difficulty = 15 };
        TabletopChoicePreview explicitPreview = TabletopChoiceEngine.BuildPreview(explicitOpt, actor, null, rules);
        Check(explicitPreview.actorProfile.attributeValue == 80f && explicitPreview.actorProfile.skillValue == 0f && explicitPreview.actorProfile.modifier == 3, "explicit basic attribute overrides legacy");

        var explicitSpec = new TabletopChoiceOption { optionId = "es", resolution = TabletopChoiceResolution.SingleCheck, basicAttribute = "coordination", specialtySkill = "prowess", difficulty = 15 };
        TabletopChoicePreview specPreview = TabletopChoiceEngine.BuildPreview(explicitSpec, actor, null, rules);
        Check(specPreview.actorProfile.attributeValue == 60f && specPreview.actorProfile.skillValue == 40f && specPreview.actorProfile.modifier == 5, "explicit specialty skill");

        var groupOpt = new TabletopChoiceOption { optionId = "g", resolution = TabletopChoiceResolution.SingleCheck, abilityGroup = "physique", difficulty = 15 };
        TabletopChoicePreview groupPreview = TabletopChoiceEngine.BuildPreview(groupOpt, actor, null, rules);
        Check(Math.Abs(groupPreview.actorProfile.attributeValue - 60f) < 1e-4f && groupPreview.actorProfile.modifier == 1, "group physique average 60");

        var overallOpt = new TabletopChoiceOption { optionId = "o", resolution = TabletopChoiceResolution.SingleCheck, basicAttribute = "overall", difficulty = 15 };
        TabletopChoicePreview overallPreview = TabletopChoiceEngine.BuildPreview(overallOpt, actor, null, rules);
        float avg = (80 + 60 + 40 + 70 + 50 + 30 + 90 + 50 + 70 + 20 + 40 + 60) / 12f;
        Check(Math.Abs(overallPreview.actorProfile.attributeValue - avg) < 1e-3f, "overall average of 12");

        var legacyActor = new TabletopChoiceActorSnapshot { actorId = "legacy" };
        legacyActor.SetAttribute(TabletopAttribute.Social, 70f);
        legacyActor.SetSkill("court", 50f);
        var legacyOpt = new TabletopChoiceOption { optionId = "s", resolution = TabletopChoiceResolution.SingleCheck, attribute = TabletopAttribute.Social, skillId = "court", difficulty = 15 };
        TabletopChoicePreview fallback = TabletopChoiceEngine.BuildPreview(legacyOpt, legacyActor, null, rules);
        Check(!legacyActor.hasBasicAbilityValues && fallback.actorProfile.attributeValue == 70f && fallback.actorProfile.skillValue == 50f, "legacy snapshot fallback preserved");

        var def = new EventOptionDefinition { optionId = "ev", label = "ev", basicAttribute = "insight", abilityGroup = "mind", specialtySkill = "conspiracy" };
        TabletopChoiceOption conv = def.ToChoiceOption();
        Check(conv.basicAttribute == "insight" && conv.abilityGroup == "mind" && conv.specialtySkill == "conspiracy", "event option copies new fields");
        var goodEvent = new EventDefinition { id = "ok", weight = 1, options = new List<EventOptionDefinition> { def } };
        Check(goodEvent.Validate(out _), "valid new fields accepted");
        var badEvent = new EventDefinition { id = "bad", weight = 1, options = new List<EventOptionDefinition> { new EventOptionDefinition { optionId = "b", label = "b", basicAttribute = "luck" } } };
        Check(!badEvent.Validate(out string err) && err.Contains("basicAttribute"), "invalid basicAttribute rejected");
        var badGroup = new EventDefinition { id = "bad2", weight = 1, options = new List<EventOptionDefinition> { new EventOptionDefinition { optionId = "b", label = "b", abilityGroup = "body" } } };
        Check(!badGroup.Validate(out _), "invalid group rejected");

        var facts = new EventActorFacts { characterId = 9 };
        facts.basicAbilities[(int)TabletopBasicAbility.Strength] = 77f;
        facts.hasBasicAbilities = true;
        facts.specialties[(int)SpecialtyType.Social] = 66f;
        var snap = facts.ToChoiceSnapshot();
        Check(snap.hasBasicAbilityValues && snap.GetBasicAbility(TabletopBasicAbility.Strength) == 77f && snap.GetSpecialtyValue(SpecialtyType.Social) == 66f, "facts snapshot copies basic/specialty");

        var sel = TabletopAbilitySelectionRules.Resolve("", "", TabletopAttribute.Scholarship, null);
        Check(sel.kind == TabletopAbilitySelectionKind.BasicAbility && sel.basicAbility == TabletopBasicAbility.Memory && sel.hasSpecialty && sel.specialty == SpecialtyType.Scholarship, "legacy scholarship mapping");
        var ruleSel = TabletopAbilitySelectionRules.Resolve("", "", TabletopAttribute.Rule, null);
        Check(ruleSel.basicAbility == TabletopBasicAbility.Logic && ruleSel.specialty == SpecialtyType.Management, "legacy rule mapping");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string json = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Events.json"));
        var optBlocks = Regex.Matches(json, "\"optionId\"[\\s\\S]*?\"basicAttribute\": \"([a-z]+)\"");
        Check(optBlocks.Count >= 20, "events json has migrated basicAttribute options: " + optBlocks.Count);
        bool allValid = true;
        foreach (Match m in optBlocks) if (!TabletopAbilitySelectionRules.IsValidSelection(m.Groups[1].Value, "", "", out _)) allValid = false;
        Check(allValid, "events json basicAttribute names valid");
        string choice = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopChoice.cs"));
        string world = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs"));
        Check(choice.Contains("TabletopAbilitySelectionRules.Resolve(") && choice.Contains("actor.hasBasicAbilityValues"), "choice engine new path wiring");
        Check(world.Contains("facts.hasBasicAbilities = true") && world.Contains("facts.specialties[(int)SpecialtyType.Prowess]"), "world facts wiring");

        if (_failures > 0) { Console.WriteLine("BASIC_ATTRIBUTE_MIGRATION_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("BASIC_ATTRIBUTE_MIGRATION_CHECK_OK assertions=" + _assertions + " wiring=2");
        return 0;
    }
}
