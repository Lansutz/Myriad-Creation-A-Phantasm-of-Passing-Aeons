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
            CheckPreviewLifecycle();
            CheckEstimateDays();
            CheckWiring();
            Console.WriteLine("SITUATION_APPROACH_PREVIEW_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("SITUATION_APPROACH_PREVIEW_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static SituationDefinition Def()
    {
        return new SituationDefinition
        {
            id = "check.preview", minProgress = 0f, maxProgress = 8f, startProgress = 4f, dailyDrift = -0.25f,
            approaches = new List<SituationApproachDefinition>
            {
                new SituationApproachDefinition { key = "compromise", name = "调停", summary = "缓慢降温", driftDelta = -0.2f, treasuryPerDay = 0.05f },
                new SituationApproachDefinition { key = "pressure", name = "施压", summary = "强硬推动", driftDelta = 0.25f, treasuryPerDay = 0.05f }
            }
        };
    }

    private static SituationApproachOptionPreview Opt(SituationApproachPreview p, string key)
    {
        for (int i = 0; i < p.options.Count; i++) if (p.options[i].key == key) return p.options[i];
        throw new Exception("missing option " + key);
    }

    private static void CheckPreviewLifecycle()
    {
        var d = new EventSituationDirector();
        Assert(d.GetApproachPreview("missing", 1, 10f) == null, "未定义事态返回 null");
        Assert(d.Register(Def(), out _), "注册预览用事态");

        SituationApproachPreview idle = d.GetApproachPreview("check.preview", 1, 10f);
        Assert(idle != null && !idle.isActive && idle.disabledReason == "situation_not_active", "未启动预览标 inactive 与原因");
        Assert(idle.progress == 4f && idle.baseDailyDrift == -0.25f && idle.currentApproachKey == "", "未启动仍展示起始进度/基础漂移");
        Assert(idle.options.Count == 2, "未启动仍列出全部应对方式供预览");
        Assert(!idle.options[0].isAvailable && idle.options[0].disabledReason == "situation_not_active", "未启动选项不可用并给原因");
        Assert(!idle.canClearApproach, "未启动不可清空");

        d.Start("check.preview", 1, 0);
        SituationApproachPreview active = d.GetApproachPreview("check.preview", 1, 0.01f);
        Assert(active.isActive && active.disabledReason == "", "启动后预览 active");
        Assert(active.currentEffectiveDrift == -0.25f && !active.canClearApproach, "默认基础漂移且无 current");
        SituationApproachOptionPreview comp = Opt(active, "compromise");
        Assert(comp.isAvailable && !comp.isCurrent, "活跃时调停可选且非当前");
        Assert(comp.effectiveDrift == -0.45f, "调停有效漂移 -0.45");
        Assert(comp.treasuryPerDay == 0.05f && !comp.isAffordable, "国库 0.01 不够支付 0.05");
        Assert(comp.daysToFail == 9 && comp.daysToResolve == -1, "调停向失败预计 9 天、不会自然解决");
        SituationApproachOptionPreview press = Opt(active, "pressure");
        Assert(press.effectiveDrift == 0f && press.daysToFail == -1 && press.daysToResolve == -1, "施压抵消基础漂移到 0，两端均不到达");
        Assert(press.isAffordable == false, "国库 0.01 不够支付施压");

        SituationApproachPreview enough = d.GetApproachPreview("check.preview", 1, 0.05f);
        Assert(Opt(enough, "compromise").isAffordable && Opt(enough, "pressure").isAffordable, "国库 0.05 刚好可负担");

        Assert(d.SetApproach("check.preview", 1, "pressure"), "切换到施压");
        SituationApproachPreview withPressure = d.GetApproachPreview("check.preview", 1, 0.2f);
        Assert(withPressure.currentApproachKey == "pressure" && withPressure.canClearApproach, "当前应对与可清空标记");
        Assert(withPressure.currentEffectiveDrift == 0f, "当前有效漂移与 GetActiveDrift 一致");
        Assert(Opt(withPressure, "pressure").isCurrent && !Opt(withPressure, "compromise").isCurrent, "isCurrent 正确");

        d.SetApproach("check.preview", 1, "compromise");
        SituationApproachPreview withComp = d.GetApproachPreview("check.preview", 1, 0.2f);
        Assert(withComp.currentEffectiveDrift == -0.45f && withComp.currentApproachKey == "compromise", "切换调停后预览同步");
        Assert(Opt(withComp, "compromise").isCurrent && Opt(withComp, "compromise").daysToFail == 9, "调停项标记当前");

        d.Adjust("check.preview", 1, 100f);
        SituationApproachPreview ended = d.GetApproachPreview("check.preview", 1, 0.2f);
        Assert(!ended.isActive && ended.disabledReason == "situation_ended", "已解决预览标 inactive/ended");
        Assert(!ended.options[0].isAvailable && ended.options[0].disabledReason == "situation_ended", "结束后选项不可用并给原因");
        Assert(!ended.canClearApproach, "结束后不可清空");
    }

    private static void CheckEstimateDays()
    {
        var d = new EventSituationDirector();
        var def = new SituationDefinition
        {
            id = "check.days", minProgress = 0f, maxProgress = 8f, startProgress = 4f, dailyDrift = 0.1f,
            approaches = new List<SituationApproachDefinition>
            {
                new SituationApproachDefinition { key = "push", name = "推进", driftDelta = 0.4f, treasuryPerDay = 0f },
                new SituationApproachDefinition { key = "stall", name = "停滞", driftDelta = -0.1f, treasuryPerDay = 0f }
            }
        };
        d.Register(def, out _);
        d.Start("check.days", 2, 0);
        SituationApproachPreview p = d.GetApproachPreview("check.days", 2, 0f);
        SituationApproachOptionPreview push = Opt(p, "push");
        Assert(push.effectiveDrift == 0.5f && push.daysToResolve == 8 && push.daysToFail == -1,
            "有效漂移 0.5 向解决 ceil(4/0.5)=8 天");
        SituationApproachOptionPreview stall = Opt(p, "stall");
        Assert(stall.effectiveDrift == 0f && stall.daysToResolve == -1 && stall.daysToFail == -1, "零漂移两端 -1");
        Assert(push.isAffordable, "零成本总是可负担");
    }

    private static void CheckWiring()
    {
        string core = Path.Combine(_root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventSituation.cs");
        string coreText = File.ReadAllText(core);
        Assert(coreText.Contains("class SituationApproachOptionPreview"), "核心含选项预览类型"); _wiring++;
        Assert(coreText.Contains("class SituationApproachPreview"), "核心含事态预览类型"); _wiring++;
        Assert(coreText.Contains("GetApproachPreview(string definitionId, int realmId, float realmTreasury)"), "核心暴露 GetApproachPreview"); _wiring++;
        Assert(coreText.Contains("EstimateDays"), "预计天数包含确定性估算"); _wiring++;

        string world = File.ReadAllText(Path.Combine(_root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs"));
        Assert(world.Contains("GetSituationApproachPreview(string situationId, int realmId)"), "世界层包装预览读取国库"); _wiring++;
        Assert(world.Contains("EventSituations.GetApproachPreview(situationId, realmId, treasury)"), "世界层委托核心并使用 realm.treasury"); _wiring++;

        string tests = File.ReadAllText(Path.Combine(_root,
            "MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs"));
        Assert(tests.Contains("SituationApproachPreview_ReportsTradeoffsAffordabilityAndEndStates"), "EditMode 测试已登记"); _wiring++;
    }

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new Exception(message);
    }
}
