using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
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
        float[] vals = { 80f, 60f, 40f, 70f, 50f, 30f, 90f, 50f, 70f, 20f, 40f, 60f };
        for (int i = 0; i < 12; i++) s.SetBasicAbility((TabletopBasicAbility)i, vals[i]);
        s.SetSpecialtyValue(SpecialtyType.Social, 60f);
        s.SetSpecialtyValue(SpecialtyType.Conspiracy, 65f);
        s.SetSpecialtyValue(SpecialtyType.Military, 45f);
        s.SetSpecialtyValue(SpecialtyType.Management, 55f);
        s.SetSpecialtyValue(SpecialtyType.Scholarship, 35f);
        s.SetSpecialtyValue(SpecialtyType.Prowess, 40f);
        s.SetSpecialtyPracticeValue(SpecialtyType.Management, 200f);
        return s;
    }

    private static int Main()
    {
        var all = SpecialtySkillTypeExtensions.All;
        Check(all.Length == 19, "19 skill trees registered");
        var tokens = new HashSet<string>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.Ordinal);
        bool validTokens = true, validNames = true;
        for (int i = 0; i < all.Length; i++)
        {
            string token = all[i].GetToken();
            string name = all[i].GetDisplayName();
            if (string.IsNullOrWhiteSpace(token) || !tokens.Add(token)) validTokens = false;
            if (string.IsNullOrWhiteSpace(name) || !names.Add(name)) validNames = false;
        }
        Check(validTokens && validNames, "tree tokens and display names unique");
        Check(SpecialtySkillTypeExtensions.CountForSpecialty(SpecialtyType.Social) == 3, "social has 3 trees");
        Check(SpecialtySkillTypeExtensions.CountForSpecialty(SpecialtyType.Conspiracy) == 4, "conspiracy has 4 trees");
        Check(SpecialtySkillTypeExtensions.CountForSpecialty(SpecialtyType.Military) == 3, "military has 3 trees");
        Check(SpecialtySkillTypeExtensions.CountForSpecialty(SpecialtyType.Management) == 3, "management has 3 trees");
        Check(SpecialtySkillTypeExtensions.CountForSpecialty(SpecialtyType.Scholarship) == 4, "scholarship has 4 trees");
        Check(SpecialtySkillTypeExtensions.CountForSpecialty(SpecialtyType.Prowess) == 2, "prowess has 2 trees");
        Check(SpecialtySkillType.Combat.GetSpecialty() == SpecialtyType.Prowess
            && SpecialtySkillType.Strategy.GetSpecialty() == SpecialtyType.Military
            && SpecialtySkillType.ForeignAffairs.GetSpecialty() == SpecialtyType.Social
            && SpecialtySkillType.Finance.GetSpecialty() == SpecialtyType.Management
            && SpecialtySkillType.Medicine.GetSpecialty() == SpecialtyType.Scholarship
            && SpecialtySkillType.Incitement.GetSpecialty() == SpecialtyType.Conspiracy, "tree parent mappings");

        bool parseOk = true;
        for (int i = 0; i < all.Length; i++)
        {
            if (!SpecialtySkillTypeExtensions.TryParse(all[i].GetToken(), out SpecialtySkillType parsed) || parsed != all[i]) parseOk = false;
            if (!TabletopAbilitySelectionRules.IsValidSelection("", "", all[i].GetToken(), out _)) parseOk = false;
        }
        Check(parseOk, "all 19 tokens parse and pass selection validation");
        Check(TabletopAbilitySelectionRules.IsValidSelection("", "", "military", out _) && !TabletopAbilitySelectionRules.IsValidSelection("", "", "luck", out _), "parent accepted, unknown rejected");

        TabletopAbilitySelection sel = TabletopAbilitySelectionRules.Resolve("", "", TabletopAttribute.Overall, "logistics");
        Check(sel.hasSpecialty && sel.hasSpecialtyTree && sel.specialty == SpecialtyType.Military && sel.specialtyTree == SpecialtySkillType.Logistics, "logistics resolves to military tree");
        Check(!TabletopAbilitySelectionRules.Resolve("", "", TabletopAttribute.Overall, "luck").hasSpecialty, "invalid token leaves specialty unset");
        TabletopAbilitySelection parentSel = TabletopAbilitySelectionRules.Resolve("", "", TabletopAttribute.Overall, "military");
        Check(parentSel.hasSpecialty && !parentSel.hasSpecialtyTree, "parent specialty not marked as tree");
        TabletopAbilitySelection legacyTree = TabletopAbilitySelectionRules.MapLegacy(TabletopAttribute.Scholarship, "medicine");
        Check(legacyTree.hasSpecialty && legacyTree.hasSpecialtyTree && legacyTree.specialty == SpecialtyType.Scholarship && legacyTree.specialtyTree == SpecialtySkillType.Medicine, "legacy attribute with tree override");

        TabletopChoiceActorSnapshot actor = RichSnapshot();
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        var option = new TabletopChoiceOption
        {
            optionId = "logi", resolution = TabletopChoiceResolution.SingleCheck,
            basicAttribute = "logic", specialtySkill = "logistics", difficulty = 15
        };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, actor, null, rules);
        Check(preview.actorProfile.attributeValue == 50f && preview.actorProfile.skillValue == 45f, "logistics uses military specialty value");
        Check(preview.actorProfile.modifier == rules.AttributeModifier(50f) + rules.SkillModifier(45f), "logistics modifier composes");
        Check(preview.actorSpecialtySkill == "logistics", "preview records tree token");
        Check(actor.GetSpecialtyTreeValue(SpecialtySkillType.Strategy) == 45f && actor.GetSpecialtyTreeValue(SpecialtySkillType.Finance) == 55f, "snapshot tree value reads parent");

        var reqPass = new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyAtLeast, specialtySkill = "finance", threshold = 55f };
        var reqFail = new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyAtLeast, specialtySkill = "finance", threshold = 56f };
        Check(reqPass.IsSatisfied(actor) && !reqFail.IsSatisfied(actor), "specialty requirement accepts tree token");
        var practiceReq = new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast, specialtySkill = "administration", threshold = 200f };
        Check(practiceReq.IsSatisfied(actor), "practice requirement resolves tree to parent practice");

        bool validateAll = true;
        for (int i = 0; i < all.Length; i++)
        {
            var def = new EventDefinition
            {
                id = "tree-" + i, weight = 1,
                conditions = new List<EventConditionDefinition> { new EventConditionDefinition { kind = EventConditionKind.SpecialtyAtLeast, specialtySkill = all[i].GetToken(), threshold = 1f } },
                options = new List<EventOptionDefinition> { new EventOptionDefinition { optionId = "o", label = "o", specialtySkill = all[i].GetToken() } }
            };
            if (!def.Validate(out _)) validateAll = false;
        }
        Check(validateAll, "all 19 tree tokens accepted by event validation");
        var badDef = new EventDefinition
        {
            id = "bad", weight = 1,
            options = new List<EventOptionDefinition> { new EventOptionDefinition { optionId = "o", label = "o", specialtySkill = "luck" } }
        };
        Check(!badDef.Validate(out _), "invalid tree token rejected");

        var facts = new EventActorFacts { characterId = 3 };
        facts.specialties[(int)SpecialtyType.Military] = 45f;
        facts.specialties[(int)SpecialtyType.Management] = 55f;
        facts.hasBasicAbilities = true;
        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.SpecialtyAtLeast, specialtySkill = "strategy", threshold = 45f }, facts, null, null), "event condition tree strategy");
        Check(!EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.SpecialtyAtLeast, specialtySkill = "strategy", threshold = 46f }, facts, null, null), "event condition tree threshold");
        Check(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.SpecialtyAtLeast, specialtySkill = "finance", threshold = 55f }, facts, null, null), "event condition tree finance");
        Check(facts.GetSpecialtyTree(SpecialtySkillType.Logistics) == 45f, "event fact tree value reads parent");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string json = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/StreamingAssets/Base/Specialty/SpecialtyPerks.json"));
        bool perksValid = true;
        int perkCount = 0;
        using (JsonDocument doc = JsonDocument.Parse(json))
        {
            foreach (JsonElement perk in doc.RootElement.GetProperty("perks").EnumerateArray())
            {
                perkCount++;
                string tree = perk.TryGetProperty("specialtySkill", out JsonElement t) ? t.GetString() : "";
                int specialty = perk.GetProperty("specialty").GetInt32();
                if (!SpecialtySkillTypeExtensions.TryParse(tree, out SpecialtySkillType parsed) || (int)parsed.GetSpecialty() != specialty) perksValid = false;
            }
        }
        Check(perkCount == 8 && perksValid, "all 8 perk nodes assigned to matching skill tree");

        string eventSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs"));
        string perkDefSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Content/MyriadCreation.Content.Definitions/SpecialtyPerkDef.cs"));
        string perkSysSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/SpecialtyPerkSystem.cs"));
        string choiceSrc = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopChoice.cs"));
        Check(eventSrc.Contains("\"foreign_affairs\"") && eventSrc.Contains("\"survival\"") && eventSrc.Contains("\"logistics\""), "event token whitelist wired");
        Check(perkDefSrc.Contains("ForSpecialtySkill") && perkDefSrc.Contains("specialtySkill"), "perk catalog tree filter wired");
        Check(perkSysSrc.Contains("TryUnlockTree") && perkSysSrc.Contains("ForSpecialtySkill"), "perk unlock tree scan wired");
        Check(choiceSrc.Contains("GetSpecialtyTreeValue") && choiceSrc.Contains("actorSpecialtySkill"), "choice snapshot/preview tree wiring");

        if (_failures > 0) { Console.WriteLine("SPECIALTY_TREE_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("SPECIALTY_TREE_CHECK_OK assertions=" + _assertions + " wiring=4");
        return 0;
    }
}
