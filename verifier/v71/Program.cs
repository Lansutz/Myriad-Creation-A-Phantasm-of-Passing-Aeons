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
            CheckCoreApproaches();
            CheckContent();
            CheckWiring();
            Console.WriteLine("SITUATION_APPROACHES_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("SITUATION_APPROACHES_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static SituationDefinition Def()
    {
        return new SituationDefinition
        {
            id = "check.approach", minProgress = 0f, maxProgress = 8f, startProgress = 4f, dailyDrift = -0.25f,
            stages = new List<SituationStageDefinition>(),
            approaches = new List<SituationApproachDefinition>
            {
                new SituationApproachDefinition { key = "compromise", name = "调停", driftDelta = -0.2f, treasuryPerDay = 0.05f },
                new SituationApproachDefinition { key = "pressure", name = "施压", driftDelta = 0.25f, treasuryPerDay = 0.05f }
            }
        };
    }

    private static void CheckCoreApproaches()
    {
        var d = new EventSituationDirector();
        Assert(d.Register(Def(), out _), "合法 approach 定义注册成功");

        SituationDefinition badDup = Def();
        badDup.approaches.Add(new SituationApproachDefinition { key = "compromise", driftDelta = 0f });
        Assert(!badDup.Validate(out _), "重复 approach key 被拒绝");

        SituationDefinition badCost = Def();
        badCost.approaches[0].treasuryPerDay = -0.1f;
        Assert(!badCost.Validate(out _), "负 treasuryPerDay 被拒绝");

        SituationDefinition badDrift = Def();
        badDrift.approaches[0].driftDelta = float.NaN;
        Assert(!badDrift.Validate(out _), "NaN driftDelta 被拒绝");

        SituationState state = d.Start("check.approach", 1, 0);
        Assert(state != null && state.approachKey == "", "默认空 approach");
        Assert(!d.SetApproach("check.approach", 1, "unknown"), "未知 approach 拒绝");
        Assert(!d.SetApproach("check.approach", 2, "compromise"), "未启动政权拒绝");
        Assert(d.SetApproach("check.approach", 1, "pressure"), "设置 pressure 成功");
        Assert(d.GetActiveDrift("check.approach", 1) == 0f, "base -0.25 + pressure 0.25 = 0");
        List<SituationDriftContribution> breakdown = d.GetDriftBreakdown("check.approach", 1);
        Assert(breakdown.Count == 2 && breakdown[0].sourceKey == "base" && breakdown[0].amount == -0.25f
            && breakdown[1].sourceKey == "approach:pressure" && breakdown[1].label == "施压",
            "漂移分解列出基础与应对方式");
        Assert(d.Tick(1).Count == 0 && Math.Abs(state.progress - 4f) < 0.001f, "有效漂移为 0 不推进");
        Assert(d.SetApproach("check.approach", 1, "compromise"), "切换 compromise");
        Assert(Math.Abs(d.GetActiveDrift("check.approach", 1) + 0.45f) < 0.001f, "有效漂移 = -0.45");
        d.Tick(2);
        Assert(Math.Abs(state.progress - 3.55f) < 0.001f, "按有效漂移推进 1 天");
        Assert(d.SetApproach("check.approach", 1, ""), "空串清空 approach");
        Assert(Math.Abs(d.GetActiveDrift("check.approach", 1) + 0.25f) < 0.001f, "清空后回到基础漂移");
        d.Adjust("check.approach", 1, 100f);
        Assert(!d.SetApproach("check.approach", 1, "pressure"), "已解决事态禁止切换 approach");
        Assert(d.TryGetApproach("check.approach", "compromise", out var ap) && ap.treasuryPerDay == 0.05f, "TryGetApproach 可查成本");
        List<SituationState> snap = d.Capture();
        var restored = new EventSituationDirector();
        Assert(restored.Register(Def(), out _), "restore 定义注册");
        restored.Restore(snap);
        Assert(restored.GetState("check.approach", 1) != null, "快照恢复含 approach 字段");
    }

    private static void CheckContent()
    {
        string sp = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Situations.json");
        using JsonDocument sd = JsonDocument.Parse(File.ReadAllText(sp));
        foreach (JsonElement s in sd.RootElement.GetProperty("situations").EnumerateArray())
        {
            string id = s.GetProperty("id").GetString();
            Assert(s.TryGetProperty("approaches", out JsonElement approaches) && approaches.GetArrayLength() >= 2,
                "事态有应对方式: " + id);
            foreach (JsonElement a in approaches.EnumerateArray())
            {
                Assert(!string.IsNullOrWhiteSpace(a.GetProperty("key").GetString()), "approach key 非空");
                Assert(a.GetProperty("treasuryPerDay").GetDouble() >= 0, "approach 成本非负");
            }
        }
        string ep = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Events.json");
        using JsonDocument ed = JsonDocument.Parse(File.ReadAllText(ep));
        bool foundApproachEffect = false;
        foreach (JsonElement e in ed.RootElement.GetProperty("events").EnumerateArray())
        {
            if (e.GetProperty("id").GetString() != "court.faction_compromise") continue;
            foreach (JsonElement o in e.GetProperty("options").EnumerateArray())
            {
                foreach (JsonElement ef in o.GetProperty("effects").EnumerateArray())
                {
                    if (ef.GetProperty("kind").GetInt32() == 27
                        && ef.GetProperty("detail").GetString().Contains("court.faction_dispute|")) foundApproachEffect = true;
                }
            }
        }
        Assert(foundApproachEffect, "派系斡旋事件含 SituationSetApproach 效果");
    }

    private static void CheckWiring()
    {
        string def = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs");
        Wire(def.Contains("SituationSetApproach = 27") && def.Contains("SituationSetApproach)"), "枚举与校验含 SituationSetApproach");
        string core = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventSituation.cs");
        Wire(core.Contains("class SituationApproachDefinition") && core.Contains("class SituationDriftContribution")
            && core.Contains("SetApproach(") && core.Contains("GetActiveDrift(")
            && core.Contains("GetDriftBreakdown(") && core.Contains("GetActiveStates()"),
            "核心包含 Approach、有效漂移与漂移分解");
        string world = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs");
        Wire(world.Contains("SituationSetApproach") && world.Contains("ParseSituationApproachDetail")
            && world.Contains("unknown_approach") && world.Contains("EventSituations.SetApproach(approachSituationId")
            && world.Contains("approach.treasuryPerDay") && world.Contains("costRealm.treasury -=")
            && world.Contains("GetChronicle()?.Add(\"situation.\""),
            "世界层预检、应用、逐日成本与解决/失败编年史接线");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("SituationApproaches_DriftBreakdownCostAndValidation"),
            "EditMode 含 Approach 测试");
        Wire(Read("docs/plan-v3/D243_SITUATION_APPROACHES.md").Contains("SituationSetApproach")
            && Read("docs/plan-v3/RESEARCH_NOTES_SYSTEM_DESIGN.md").Contains("D243 补充资料"),
            "D243 文档与资料笔记更新");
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
