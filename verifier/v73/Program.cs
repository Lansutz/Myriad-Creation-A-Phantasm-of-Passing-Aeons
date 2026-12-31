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
            CheckPolicyApi();
            CheckJsonConfigAndGrouping();
            CheckWiring();
            Console.WriteLine("EVENT_SALIENCE_CONFIG_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("EVENT_SALIENCE_CONFIG_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static void CheckPolicyApi()
    {
        var p = new EventSaliencePolicy
        {
            repeatWindowDays = 240, repeatDampenPercentPerEntry = 25,
            maxRepeatDampenPercent = 75, minimumEffectiveWeight = 2
        };
        Assert(p.Validate(out string err), "合法策略通过校验: " + err);
        EventSaliencePolicy clone = p.Clone();
        Assert(clone != null && !ReferenceEquals(clone, p), "Clone 返回新对象");
        clone.repeatWindowDays = 10;
        Assert(p.repeatWindowDays == 240 && clone.repeatWindowDays == 10, "Clone 修改不污染源策略");
        var copy = new EventSaliencePolicy();
        copy.CopyFrom(p);
        Assert(copy.repeatDampenPercentPerEntry == 25 && copy.maxRepeatDampenPercent == 75
            && copy.minimumEffectiveWeight == 2, "CopyFrom 复制全部字段");
        copy.CopyFrom(null);
        Assert(copy.repeatWindowDays == 240, "CopyFrom(null) 保持原值");

        Assert(!new EventSaliencePolicy { repeatWindowDays = -1 }.Validate(out _), "负窗口非法");
        Assert(!new EventSaliencePolicy { repeatDampenPercentPerEntry = -1 }.Validate(out _), "负每条衰减非法");
        Assert(!new EventSaliencePolicy { maxRepeatDampenPercent = -1 }.Validate(out _), "负上限非法");
        Assert(!new EventSaliencePolicy { maxRepeatDampenPercent = 91 }.Validate(out _), "上限超过 90 非法");
        Assert(!new EventSaliencePolicy { minimumEffectiveWeight = -1 }.Validate(out _), "负下限非法");
        Assert(new EventSaliencePolicy { maxRepeatDampenPercent = 90 }.Validate(out _), "上限 90 允许");
        Assert(EventCandidateSelector.ComputeEffectiveWeight(10, 1, 0, p, out int dampen) == 7 && dampen == 25,
            "自定义 25% 衰减生效");
        Assert(EventCandidateSelector.ComputeEffectiveWeight(1, 5, 0, p, out _) == 2, "自定义下限 2 生效");
    }

    private static void CheckJsonConfigAndGrouping()
    {
        string path = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Events.json");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = doc.RootElement;
        Assert(root.TryGetProperty("saliencePolicy", out JsonElement policy), "Events.json 含 saliencePolicy");
        Assert(policy.GetProperty("repeatWindowDays").GetInt32() == 180, "窗口 180");
        Assert(policy.GetProperty("repeatDampenPercentPerEntry").GetInt32() == 20, "每条 20%");
        Assert(policy.GetProperty("maxRepeatDampenPercent").GetInt32() == 60, "上限 60%");
        Assert(policy.GetProperty("minimumEffectiveWeight").GetInt32() == 1, "下限 1");
        int grouped = 0;
        int count = 0;
        foreach (JsonElement e in root.GetProperty("events").EnumerateArray())
        {
            count++;
            if (e.TryGetProperty("salienceGroup", out JsonElement g) && !string.IsNullOrWhiteSpace(g.GetString())) grouped++;
        }
        Assert(count >= 26, "事件总数 >=26");
        Assert(grouped >= 2, "至少 2 个事件配置 salienceGroup 示例");
        bool foundFactionGroup = false;
        foreach (JsonElement e in root.GetProperty("events").EnumerateArray())
        {
            string id = e.GetProperty("id").GetString();
            if (id != "court.faction_tension" && id != "court.faction_compromise") continue;
            if (e.TryGetProperty("salienceGroup", out JsonElement g) && g.GetString() == "court.faction") foundFactionGroup = true;
        }
        Assert(foundFactionGroup, "派系事件链共享 court.faction 分组");
    }

    private static void CheckWiring()
    {
        string events = File.ReadAllText(Path.Combine(_root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs"));
        Assert(events.Contains("public string salienceGroup"), "EventDefinition 增 salienceGroup 字段"); _wiring++;
        string catalog = File.ReadAllText(Path.Combine(_root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventCatalog.cs"));
        Assert(catalog.Contains("EventSaliencePolicy SaliencePolicy"), "EventCatalog 暴露 SaliencePolicy"); _wiring++;
        Assert(catalog.Contains("collection.saliencePolicy") && catalog.Contains("Validate(out string policyError)"),
            "EventCatalog 解析并校验 saliencePolicy"); _wiring++;
        Assert(catalog.Contains("_saliencePolicy = new EventSaliencePolicy()"), "Reset 重置默认策略"); _wiring++;
        string world = File.ReadAllText(Path.Combine(_root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs"));
        Assert(world.Contains("EventSalience.CopyFrom(EventCatalog.SaliencePolicy)"), "世界层从目录同步策略"); _wiring++;
        Assert(world.Contains("GetEventSalienceKey"), "世界层优先 salienceGroup 回落 category"); _wiring++;
        Assert(world.Contains("string.IsNullOrWhiteSpace(definition.salienceGroup) ? definition.category : definition.salienceGroup"),
            "分组回落逻辑明确"); _wiring++;
        string tests = File.ReadAllText(Path.Combine(_root,
            "MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs"));
        Assert(tests.Contains("EventSaliencePolicy_ConfigCloneAndValidation"), "EditMode 新测试已登记");
    }

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new Exception(message);
    }
}
