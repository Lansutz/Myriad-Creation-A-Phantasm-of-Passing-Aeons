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
            CheckPolicyAndScoring();
            CheckSelectionDeterminism();
            CheckWiring();
            Console.WriteLine("EVENT_SALIENCE_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("EVENT_SALIENCE_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static EventSaliencePolicy Policy()
    {
        return new EventSaliencePolicy
        {
            repeatWindowDays = 180,
            repeatDampenPercentPerEntry = 20,
            maxRepeatDampenPercent = 60,
            minimumEffectiveWeight = 1
        };
    }

    private static void CheckPolicyAndScoring()
    {
        var p = Policy();
        Assert(EventCandidateSelector.ComputeEffectiveWeight(10, 0, 0, p, out int d0) == 10 && d0 == 0, "无重复不衰减");
        Assert(EventCandidateSelector.ComputeEffectiveWeight(10, 1, 0, p, out int d1) == 8 && d1 == 20, "1 条重复衰减 20%");
        Assert(EventCandidateSelector.ComputeEffectiveWeight(10, 0, 1, p, out int d2) == 8 && d2 == 20, "待决同类也衰减 20%");
        Assert(EventCandidateSelector.ComputeEffectiveWeight(10, 2, 1, p, out int d3) == 4 && d3 == 60, "衰减上限 60%");
        Assert(EventCandidateSelector.ComputeEffectiveWeight(1, 5, 0, p, out _) == 1, "正权重下限 1");
        Assert(EventCandidateSelector.ComputeEffectiveWeight(0, 5, 0, p, out _) == 0, "零权重保持 0");
        Assert(EventCandidateSelector.ComputeEffectiveWeight(10, 1, 0, null, out int dn) == 10 && dn == 0, "空策略不衰减");

        var candidates = new List<EventCandidateInput>
        {
            new EventCandidateInput { eventId = "court.a", category = "court", baseWeight = 10, priority = 5 },
            new EventCandidateInput { eventId = "diplomacy.b", category = "diplomacy", baseWeight = 10, priority = 5 },
            new EventCandidateInput { eventId = "uncategorized.c", category = "", baseWeight = 6, priority = 1 }
        };
        var recency = new List<EventCategoryRecency>
        {
            new EventCategoryRecency { category = "court", recentCount = 2, pendingCount = 1 },
            new EventCategoryRecency { category = "court", recentCount = 0, pendingCount = 0 }
        };
        List<EventCandidateScore> scores = EventCandidateSelector.Score(candidates, recency, p);
        Assert(scores.Count == 3, "每个正/零权重候选均有评分明细");
        Assert(scores[0].effectiveWeight == 4 && scores[0].dampenPercent == 60, "court 候选被压到 40%");
        Assert(scores[0].recentSameCategoryCount == 2 && scores[0].pendingSameCategoryCount == 1, "明细记录近窗口与待决计数");
        Assert(scores[1].effectiveWeight == 10 && scores[1].dampenPercent == 0, "异分类不受影响");
        Assert(scores[2].effectiveWeight == 6 && scores[2].dampenPercent == 0, "无分类不衰减");
        Assert(scores[0].explanation.Contains("近窗口同类=2") && scores[0].explanation.Contains("effective=4"), "解释文本可审计");
        Assert(EventCandidateSelector.TotalWeight(scores) == 20, "总有效权重 4+10+6=20");
    }

    private static void CheckSelectionDeterminism()
    {
        var p = Policy();
        var candidates = new List<EventCandidateInput>
        {
            new EventCandidateInput { eventId = "court.a", category = "court", baseWeight = 10, priority = 5 },
            new EventCandidateInput { eventId = "diplomacy.b", category = "diplomacy", baseWeight = 10, priority = 5 }
        };
        var recency = new List<EventCategoryRecency>
        {
            new EventCategoryRecency { category = "court", recentCount = 3, pendingCount = 0 }
        };
        EventSelectionResult r0 = EventCandidateSelector.Select(candidates, recency, p, 0);
        Assert(r0.hasSelection && r0.selectedIndex == 0 && r0.selectedEventId == "court.a", "roll=0 命中第一候选");
        Assert(r0.scores[0].selected && !r0.scores[1].selected, "selected 标记正确");
        EventSelectionResult r4 = EventCandidateSelector.Select(candidates, recency, p, 4);
        Assert(r4.hasSelection && r4.selectedEventId == "diplomacy.b", "roll=4 进入第二候选区间（第一候选有效权重 4）");
        EventSelectionResult r13 = EventCandidateSelector.Select(candidates, recency, p, 13);
        Assert(r13.hasSelection && r13.selectedEventId == "diplomacy.b", "roll=13 命中第二候选末尾");
        EventSelectionResult r14 = EventCandidateSelector.Select(candidates, recency, p, 14);
        Assert(!r14.hasSelection && r14.selectedIndex == -1, "roll=total 越界不选中");
        EventSelectionResult neg = EventCandidateSelector.Select(candidates, recency, p, -1);
        Assert(!neg.hasSelection, "负 roll 不选中");
        EventSelectionResult a = EventCandidateSelector.Select(candidates, recency, p, 9);
        EventSelectionResult b = EventCandidateSelector.Select(candidates, recency, p, 9);
        Assert(a.selectedEventId == b.selectedEventId && a.totalEffectiveWeight == b.totalEffectiveWeight
            && a.scores[0].effectiveWeight == b.scores[0].effectiveWeight, "同输入同 roll 结果一致");
        Assert(EventCandidateSelector.Select(new List<EventCandidateInput>(), recency, p, 0).hasSelection == false, "空候选不选中");
        var zeroOnly = new List<EventCandidateInput> { new EventCandidateInput { eventId = "z", category = "x", baseWeight = 0 } };
        Assert(!EventCandidateSelector.Select(zeroOnly, null, p, 0).hasSelection, "全零权重不选中");
    }

    private static void CheckWiring()
    {
        string core = Path.Combine(_root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventSalience.cs");
        Assert(File.Exists(core), "EventSalience.cs 存在");
        string world = File.ReadAllText(Path.Combine(_root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs"));
        Assert(world.Contains("EventSaliencePolicy"), "世界层暴露 EventSaliencePolicy"); _wiring++;
        Assert(world.Contains("EventCandidateSelector.Score"), "世界层调用显著性评分"); _wiring++;
        Assert(world.Contains("EventCandidateSelector.Pick"), "世界层调用确定性抽取"); _wiring++;
        Assert(world.Contains("BuildEventCategoryRecency"), "世界层统计同分类近期/待决数量"); _wiring++;
        Assert(world.Contains("rng.Next(totalEffectiveWeight)"), "抽取仍消费确定性 RNG"); _wiring++;

        string tests = File.ReadAllText(Path.Combine(_root, "MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs"));
        Assert(tests.Contains("EventSalience_DampensRepeatedCategoryAndExplainsSelection"), "EditMode 测试已登记");

        string eventsPath = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Events.json");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(eventsPath));
        int count = 0;
        int withCategory = 0;
        foreach (JsonElement e in doc.RootElement.GetProperty("events").EnumerateArray())
        {
            count++;
            string category = e.TryGetProperty("category", out JsonElement c) ? c.GetString() : "";
            if (!string.IsNullOrWhiteSpace(category)) withCategory++;
        }
        Assert(count >= 26 && withCategory == count, "Events.json 全部事件有 category 供显著性分组"); _wiring++;
    }

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new Exception(message);
    }
}
