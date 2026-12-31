using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using MyriadCreation.Simulation.Events;

internal static class Program
{
    private static int _assertions;
    private static int _wiring;
    private static string _root;

    private static int Main()
    {
        _root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        if (string.IsNullOrEmpty(_root)) _root = Directory.GetCurrentDirectory();
        try
        {
            CheckEnumAndValidation();
            CheckContent();
            CheckWiring();
            Console.WriteLine("SITUATION_EFFECTS_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("SITUATION_EFFECTS_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static void CheckEnumAndValidation()
    {
        Assert((int)EventEffectKind.OrganizationSetVotingWeight == 24, "组织表决权重效果枚举值为 24");
        Assert((int)EventEffectKind.SituationStart == 25, "持续事态启动效果枚举值为 25");
        Assert((int)EventEffectKind.SituationAdjust == 26, "持续事态调整效果枚举值为 26");
        var good = new EventDefinition
        {
            id = "check.situation.start", weight = 1,
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "start", deterministicResultCode = "ok",
                    outcomes = new List<MyriadCreation.Simulation.Planning.TabletopChoiceBranch>
                    {
                        new MyriadCreation.Simulation.Planning.TabletopChoiceBranch { outcome = MyriadCreation.Simulation.Planning.TabletopOutcome.Success, resultCode = "ok" }
                    },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "ok", kind = EventEffectKind.SituationStart, detail = "court.faction_dispute" }
                    }
                }
            }
        };
        Assert(good.Validate(out _), "SituationStart 带 detail 合法");
        good.options[0].effects[0].kind = EventEffectKind.SituationAdjust;
        good.options[0].effects[0].detail = " court.faction_dispute ";
        Assert(good.Validate(out _), "SituationAdjust 带 detail 合法");
        good.options[0].effects[0].detail = "   ";
        Assert(!good.Validate(out _), "SituationAdjust 空 detail 被拒绝");
        good.options[0].effects[0].detail = "x";
        good.options[0].effects[0].amount = float.NaN;
        Assert(!good.Validate(out _), "SituationAdjust 非有限 amount 被拒绝");
    }

    private static void CheckContent()
    {
        string path = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Events.json");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement events = doc.RootElement.GetProperty("events");
        Assert(events.GetArrayLength() == 26, "Events.json 共 26 条事件");
        bool foundTension = false;
        bool foundCompromise = false;
        foreach (JsonElement e in events.EnumerateArray())
        {
            string id = e.GetProperty("id").GetString();
            if (id == "court.faction_tension")
            {
                foundTension = true;
                JsonElement opts = e.GetProperty("options");
                Assert(opts.GetArrayLength() == 2, "朝堂派系暗流有 2 个选项");
                Assert(HasEffect(opts, 25, "court.faction_dispute"), "包含 SituationStart 效果");
            }
            else if (id == "court.faction_compromise")
            {
                foundCompromise = true;
                JsonElement opts = e.GetProperty("options");
                Assert(opts.GetArrayLength() == 3, "派系争议的斡旋有 3 个选项");
                Assert(HasEffect(opts, 26, "court.faction_dispute"), "包含 SituationAdjust 效果");
            }
        }
        Assert(foundTension, "新增 court.faction_tension");
        Assert(foundCompromise, "新增 court.faction_compromise");
    }

    private static bool HasEffect(JsonElement options, int kind, string detail)
    {
        foreach (JsonElement o in options.EnumerateArray())
        {
            if (!o.TryGetProperty("effects", out JsonElement effects)) continue;
            foreach (JsonElement ef in effects.EnumerateArray())
            {
                if (ef.GetProperty("kind").GetInt32() == kind
                    && ef.GetProperty("detail").GetString() == detail) return true;
            }
        }
        return false;
    }

    private static void CheckWiring()
    {
        string def = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs");
        Wire(def.Contains("SituationStart = 25") && def.Contains("SituationAdjust = 26")
            && def.Contains("needs detail situationId"),
            "事件效果枚举与校验接线齐全");
        string world = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs");
        Wire(world.Contains("ApplySituationOptionAvailability")
            && world.Contains("missing_situation_id") && world.Contains("unknown_situation")
            && world.Contains("situation_already_active") && world.Contains("situation_not_active")
            && world.Contains("EventSituations.Start(startId, outcome.realmId, absoluteDay)")
            && world.Contains("EventSituations.Adjust(adjustId, outcome.realmId, effect.amount)")
            && world.Contains("EventEffectKind.SituationStart")
            && world.Contains("EventEffectKind.SituationAdjust"),
            "世界层预检原因码与启动/调整效果接线齐全");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("SituationEffects_ValidateAndDriveProgress"),
            "EditMode 持续事态效果测试接线");
        Wire(Read("docs/plan-v3/D242_SITUATION_EVENT_EFFECTS.md").Contains("SituationStart")
            && Read("docs/plan-v3/D242_SITUATION_EVENT_EFFECTS.md").Contains("SituationAdjust"),
            "D242 设计文档记录效果与预检");
    }

    private static string Read(string relativePath)
    {
        return File.ReadAllText(Path.Combine(_root, relativePath));
    }

    private static void Wire(bool condition, string message)
    {
        if (!condition) throw new Exception("wiring failed: " + message);
        _wiring++;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception("assertion failed: " + message);
        _assertions++;
    }
}
