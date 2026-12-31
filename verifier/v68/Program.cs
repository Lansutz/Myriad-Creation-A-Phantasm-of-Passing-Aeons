using System;
using System.Collections.Generic;
using System.IO;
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
            CheckDefinitionValidation();
            CheckStartAndTugOfWar();
            CheckStageOnceAndResolved();
            CheckDailyDriftAndTickMonotonic();
            CheckFailureBoundary();
            CheckDeterminismAndCaptureRestore();
            CheckWiring();
            Console.WriteLine("EVENT_SITUATION_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("EVENT_SITUATION_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static SituationDefinition Def(string id = "test.crisis")
    {
        return new SituationDefinition
        {
            id = id,
            minProgress = 0f,
            maxProgress = 8f,
            startProgress = 4f,
            dailyDrift = 0f,
            stages = new List<SituationStageDefinition>
            {
                new SituationStageDefinition { threshold = 3, eventId = "evt.stage3" },
                new SituationStageDefinition { threshold = 6, eventId = "evt.stage6" }
            }
        };
    }

    private static void CheckDefinitionValidation()
    {
        var director = new EventSituationDirector();
        SituationDefinition def = Def();
        Assert(director.Register(def, out _), "合法事态定义可以注册");
        Assert(!director.Register(def, out string dup) && dup.Contains("duplicate"), "重复 id 被拒绝");

        var bad = Def("bad");
        bad.maxProgress = bad.minProgress;
        Assert(!bad.Validate(out _), "max<=min 被拒绝");

        bad = Def("bad2");
        bad.stages[0].threshold = 0;
        Assert(!bad.Validate(out _), "阶段阈值不得等于 min");

        bad = Def("bad3");
        bad.stages[1].threshold = 3;
        Assert(!bad.Validate(out _), "阶段阈值必须严格递增");

        bad = Def("bad4");
        bad.startProgress = 9;
        Assert(!bad.Validate(out _), "起始进度必须位于区间内");

        bad = Def("bad5");
        bad.dailyDrift = float.NaN;
        Assert(!bad.Validate(out _), "非有限漂移被拒绝");

        Assert(director.Start("missing", 1, 0) == null, "未知定义无法启动");
    }

    private static void CheckStartAndTugOfWar()
    {
        var director = new EventSituationDirector();
        director.Register(Def(), out _);
        SituationState state = director.Start("test.crisis", 7, 10);
        Assert(state != null && state.isActive && state.progress == 4f, "按起始进度启动");
        Assert(state.lastTickDay == 10 && state.startedDay == 10, "起始日与上次推进日记录");
        Assert(state.lastTriggeredStage == 0, "起始已越过 3 时只记录不补发历史阶段");
        Assert(director.Start("test.crisis", 7, 10) == null, "同一政权同一事态不能重复启动");
        Assert(director.Start("test.crisis", 8, 10) != null, "不同政权可各自启动");

        SituationDefinition tug = Def("test.tug");
        tug.startProgress = 1f;
        director.Register(tug, out _);
        SituationState tugState = director.Start("test.tug", 7, 10);
        var tx = director.Adjust("test.tug", 7, 1f);
        Assert(tx.Count == 0 && Math.Abs(tugState.progress - 2f) < 0.001f, "未到阈值不触发阶段");
        tx = director.Adjust("test.tug", 7, 1.5f);
        Assert(tx.Count == 1 && tx[0].kind == SituationTransitionKind.Stage && tx[0].stageIndex == 0
            && tx[0].eventId == "evt.stage3", "向上穿越 3 触发阶段事件");
        tx = director.Adjust("test.tug", 7, -1.5f);
        tx = director.Adjust("test.tug", 7, 1.5f);
        Assert(tx.Count == 0 && tugState.lastTriggeredStage == 0, "同一阶段只触发一次");
        Assert(director.Adjust("test.tug", 7, float.NaN).Count == 0, "NaN 调整被忽略");
        Assert(Math.Abs(tugState.progress - 3.5f) < 0.001f, "NaN 不改变进度");
    }

    private static void CheckStageOnceAndResolved()
    {
        var director = new EventSituationDirector();
        director.Register(Def(), out _);
        SituationState state = director.Start("test.crisis", 1, 0);
        var tx = director.Adjust("test.crisis", 1, 4f);
        Assert(tx.Count == 2 && tx[0].stageIndex == 1 && tx[0].kind == SituationTransitionKind.Stage
            && tx[1].kind == SituationTransitionKind.Resolved,
            "到达 max 时先发出未触发阶段再发出解决转变");
        Assert(state.progress == 8f && !state.isActive, "到达 max 标记为结束");
        Assert(director.Adjust("test.crisis", 1, -1f).Count == 0, "已解决事态不再接受调整");
    }

    private static void CheckDailyDriftAndTickMonotonic()
    {
        var director = new EventSituationDirector();
        SituationDefinition def = Def("drift.crisis");
        def.startProgress = 4f;
        def.dailyDrift = -0.5f;
        director.Register(def, out _);
        SituationState state = director.Start("drift.crisis", 3, 0);
        Assert(director.Tick(0).Count == 0 && state.progress == 4f, "同日 Tick 不推进");
        Assert(director.Tick(-1).Count == 0 && state.progress == 4f, "倒退日期不推进");
        var tx = director.Tick(2);
        Assert(tx.Count == 0 && Math.Abs(state.progress - 3f) < 0.001f, "按日漂移并到达 3");
        Assert(state.lastTickDay == 2, "推进日更新");
        tx = director.Tick(8);
        Assert(tx.Count == 1 && tx[0].kind == SituationTransitionKind.Failed && tx[0].day == 8,
            "漂移到 min 失败并返回失败转变");
        Assert(Math.Abs(state.progress) < 0.001f && !state.isActive, "失败后进度贴边并停用");
    }

    private static void CheckFailureBoundary()
    {
        var director = new EventSituationDirector();
        SituationDefinition def = Def("startmin.crisis");
        def.startProgress = 0f;
        def.minProgress = 0f;
        director.Register(def, out _);
        SituationState state = director.Start("startmin.crisis", 5, 0);
        Assert(state.isActive, "起始于 min 不立即失败");
        Assert(director.Adjust("startmin.crisis", 5, 0f).Count == 0, "起始于 min 无变动不失败");
        Assert(state.isActive && director.Adjust("startmin.crisis", 5, 0.01f).Count == 0, "向上离开 min 无失败");
    }

    private static void CheckDeterminismAndCaptureRestore()
    {
        string Run()
        {
            var director = new EventSituationDirector();
            director.Register(Def(), out _);
            director.Start("test.crisis", 11, 100);
            var tx = director.Adjust("test.crisis", 11, 1f);
            tx.AddRange(director.Adjust("test.crisis", 11, 1f));
            tx.AddRange(director.Adjust("test.crisis", 11, 100f));
            var parts = new List<string>();
            for (int i = 0; i < tx.Count; i++)
                parts.Add(tx[i].kind + ":" + tx[i].stageIndex + ":" + tx[i].eventId + ":" + tx[i].progress.ToString("0.##"));
            return string.Join("|", parts);
        }
        Assert(Run() == Run(), "相同输入序列得到相同推进结果");

        var source = new EventSituationDirector();
        source.Register(Def(), out _);
        source.Start("test.crisis", 21, 5);
        source.Adjust("test.crisis", 21, 1f);
        List<SituationState> snapshot = source.Capture();
        var target = new EventSituationDirector();
        target.Register(Def(), out _);
        target.Restore(snapshot);
        SituationState restored = target.GetState("test.crisis", 21);
        Assert(restored != null && restored.isActive && restored.progress == 5f
            && restored.lastTriggeredStage == 0 && restored.startedDay == 5, "快照恢复保留事态状态");
        snapshot[0].progress = 7f;
        Assert(restored.progress == 5f, "快照与恢复状态相互隔离");
        target.Clear();
        Assert(target.StateCount == 0 && source.StateCount == 1, "Clear 只清空目标");
    }

    private static void CheckWiring()
    {
        string core = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventSituation.cs");
        Wire(core.Contains("class EventSituationDirector") && core.Contains("SituationTransitionKind")
            && core.Contains("Capture()") && core.Contains("Restore("),
            "持续事态核心包含定义校验、进度钟、阶段/解决/失败转变与快照");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("EventSituation_")
            && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("EventSituationDirector"),
            "EditMode 测试包含持续事态覆盖");
        Wire(Read("docs/plan-v3/D240_EVENT_SITUATION_DESIGN.md").Contains("持续事态")
            && Read("docs/plan-v3/D240_EVENT_SITUATION_DESIGN.md").Contains("原则11"),
            "设计文档记录持续事态设计与宪章原则对应");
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
