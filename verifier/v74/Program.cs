using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Simulation.Planning;

internal static class Program
{
    private static int _assertions;
    private static int _wiring;

    private static int Main()
    {
        try
        {
            CheckSingleCheckPreview();
            CheckFallbackBranches();
            CheckDeterministicPreview();
            CheckContestPreview();
            CheckWiring();
            Console.WriteLine("OUTCOME_PREVIEW_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("OUTCOME_PREVIEW_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static TabletopChoiceActorSnapshot Actor(float attr, float skill)
    {
        var a = new TabletopChoiceActorSnapshot { actorId = "1" };
        a.SetAttribute(TabletopAttribute.Social, attr);
        a.SetSkill("diplomacy", skill);
        return a;
    }

    private static TabletopChoiceOption BranchOption()
    {
        return new TabletopChoiceOption
        {
            optionId = "opt", label = "Test", resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Social, skillId = "diplomacy", difficulty = 15,
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { branchId = "fail", outcome = TabletopOutcome.Failure, resultCode = "bad", resultSummary = "祸事", effectId = "e_fail", effectAmount = 3 },
                new TabletopChoiceBranch { branchId = "ok", outcome = TabletopOutcome.Success, resultCode = "good", resultSummary = "成事", effectId = "e_ok", effectAmount = 5 }
            }
        };
    }

    private static void CheckSingleCheckPreview()
    {
        var rules = TabletopCheckRules.CreateDefault();
        var option = BranchOption();
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, Actor(50f, 50f), null, rules);
        Assert(preview.outcomePreviews.Count == preview.bands.Count && preview.outcomePreviews.Count == 4,
            "单检预览为 4 个结果档各生成一条后果预览");
        double sum = 0;
        for (int i = 0; i < preview.outcomePreviews.Count; i++)
        {
            TabletopChoiceOutcomePreview item = preview.outcomePreviews[i];
            TabletopOutcomeBand band = preview.bands[i];
            Assert(item.bandId == band.bandId && item.outcome == band.outcome, "预览档位与 band 对齐: " + item.bandId);
            Assert(Math.Abs(item.probability - band.probability) < 1e-12, "概率与 band 一致");
            Assert(item.minTotal == band.minTotal && item.maxTotal == band.maxTotal, "区间与 band 一致");
            sum += item.probability;
        }
        Assert(Math.Abs(sum - 1.0) < 1e-9, "四档概率合计 1");
        TabletopChoiceOutcomePreview crit = Find(preview, "critical_success");
        Assert(crit.outcome == TabletopOutcome.CriticalSuccess && crit.resultCode == "good" && crit.resultSummary == "成事",
            "大成功回落成功分支，与 FindBranch 一致");
        Assert(crit.effectId == "e_ok" && crit.effectAmount == 5, "带出效果载荷");
        TabletopChoiceOutcomePreview fail = Find(preview, "failure");
        Assert(fail.outcome == TabletopOutcome.Failure && fail.resultCode == "bad" && fail.resultSummary == "祸事",
            "失败显示失败分支后果");
        Assert(fail.effectId == "e_fail" && fail.effectAmount == 3, "失败效果载荷可见");
        Assert(Math.Abs(preview.successProbability - (crit.probability + Find(preview, "success").probability)) < 1e-12,
            "成功率仍为成功+大成功概率");
    }

    private static void CheckFallbackBranches()
    {
        var rules = TabletopCheckRules.CreateDefault();
        var option = new TabletopChoiceOption
        {
            optionId = "nobranch", resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Social, skillId = "diplomacy", difficulty = 15
        };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, Actor(50f, 50f), null, rules);
        Assert(preview.outcomePreviews.Count == 4, "无分支时仍列出 4 档后果预览");
        Assert(Find(preview, "critical_success").resultCode == "success" && Find(preview, "success").resultCode == "success",
            "无分支成功/大成功保底 success");
        Assert(Find(preview, "partial_success").resultCode == "partial_success", "无分支部分成功保底 partial_success");
        Assert(Find(preview, "failure").resultCode == "failure", "无分支失败保底 failure");
    }

    private static void CheckDeterministicPreview()
    {
        var option = new TabletopChoiceOption
        {
            optionId = "det", resolution = TabletopChoiceResolution.Deterministic,
            deterministicResultCode = "det_ok", deterministicResultSummary = "直接生效"
        };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, null, null, TabletopCheckRules.CreateDefault());
        Assert(preview.outcomePreviews.Count == 1 && preview.outcomePreviews[0].bandId == "deterministic",
            "确定选项生成 1 条后果预览");
        Assert(preview.outcomePreviews[0].probability == 1.0 && preview.outcomePreviews[0].resultCode == "det_ok"
            && preview.outcomePreviews[0].resultSummary == "直接生效", "确定选项展示结果码与摘要");

        var branchOption = new TabletopChoiceOption
        {
            optionId = "det2", resolution = TabletopChoiceResolution.Deterministic,
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "branch_ok", resultSummary = "分支生效", effectId = "fx", effectAmount = 7 }
            }
        };
        TabletopChoicePreview bp = TabletopChoiceEngine.BuildPreview(branchOption, null, null, TabletopCheckRules.CreateDefault());
        Assert(bp.outcomePreviews[0].resultCode == "branch_ok" && bp.outcomePreviews[0].effectAmount == 7,
            "确定选项优先展示成功分支");
    }

    private static void CheckContestPreview()
    {
        var rules = TabletopCheckRules.CreateDefault();
        var option = BranchOption();
        option.resolution = TabletopChoiceResolution.Contest;
        option.targetAttribute = TabletopAttribute.Social;
        option.targetSkillId = "diplomacy";
        option.winsNeeded = 1;
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, Actor(50f, 50f), Actor(50f, 50f), rules);
        Assert(preview.outcomePreviews.Count == 2, "拼点生成胜/负 2 条后果预览");
        TabletopChoiceOutcomePreview win = Find(preview, "contest_win");
        TabletopChoiceOutcomePreview loss = Find(preview, "contest_loss");
        Assert(win.outcome == TabletopOutcome.Success && win.resultCode == "good", "胜展示成功分支");
        Assert(loss.outcome == TabletopOutcome.Failure && loss.resultCode == "bad", "负展示失败分支");
        Assert(Math.Abs(win.probability - preview.successProbability) < 1e-12, "胜率与 successProbability 一致");
        Assert(Math.Abs(win.probability + loss.probability - 1.0) < 1e-9, "胜负概率合计 1");
        Assert(win.isFullSuccess && !loss.isFullSuccess, "满成功标记正确");

        var resolved = TabletopChoiceEngine.Resolve(option, Actor(50f, 50f), Actor(50f, 50f), "c1", new Random(7), rules);
        Assert(resolved.isResolved && resolved.preview != null && resolved.preview.outcomePreviews.Count == 2,
            "结算结果保留后果预览");
    }

    private static void CheckWiring()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        if (string.IsNullOrEmpty(root)) root = Directory.GetCurrentDirectory();
        string choice = File.ReadAllText(Path.Combine(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopChoice.cs"));
        Assert(choice.Contains("class TabletopChoiceOutcomePreview"), "新增结果分支预览类型"); _wiring++;
        Assert(choice.Contains("public List<TabletopChoiceOutcomePreview> outcomePreviews"), "预览暴露 outcomePreviews"); _wiring++;
        Assert(choice.Contains("BuildOutcomePreview"), "预览按结果档构建后果摘要"); _wiring++;
        Assert(choice.Contains("FindBranch(option, band.outcome)"), "单检预览复用 FindBranch 结算规则"); _wiring++;
        Assert(choice.Contains("contest_win") && choice.Contains("contest_loss"), "拼点预览区分胜/负分支"); _wiring++;
        string tests = File.ReadAllText(Path.Combine(root,
            "MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs"));
        Assert(tests.Contains("TabletopChoiceOutcomePreviews_ReflectBranchesAndProbabilities"), "EditMode 测试已登记"); _wiring++;
    }

    private static TabletopChoiceOutcomePreview Find(TabletopChoicePreview preview, string bandId)
    {
        for (int i = 0; i < preview.outcomePreviews.Count; i++)
        {
            if (preview.outcomePreviews[i].bandId == bandId) return preview.outcomePreviews[i];
        }
        throw new Exception("missing band " + bandId);
    }

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new Exception(message);
    }
}
