using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;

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
            CheckRequirementsAndPreviews();
            CheckWeightedChoiceAndRequirements();
            CheckSingleOptionResolution();
            CheckContestOptionResolution();
            CheckPlanCheckSystemOptions();
            CheckPerTargetPreview();
            CheckWiring();
            Console.WriteLine("PER_TARGET_PREVIEW_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("OPTION_CHOICE_CORE_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static TabletopChoiceActorSnapshot Actor(int id, float conspiracy, float scholarship, float intrigue)
    {
        var actor = new TabletopChoiceActorSnapshot { actorId = id.ToString() };
        actor.SetAttribute(TabletopAttribute.Conspiracy, conspiracy);
        actor.SetAttribute(TabletopAttribute.Scholarship, scholarship);
        actor.SetSkill(PlanCheckSkills.Intrigue, intrigue);
        actor.SetSkill(PlanCheckSkills.CounterIntrigue, 0f);
        return actor;
    }

    private static TabletopChoiceOption SingleOption()
    {
        return new TabletopChoiceOption
        {
            optionId = "single.test",
            label = "试探",
            resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Conspiracy,
            skillId = PlanCheckSkills.Intrigue,
            difficulty = 15,
            aiWeight = 1,
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { branchId = "ok", outcome = TabletopOutcome.Success, resultCode = "single.success", resultSummary = "成功", effectId = "effect.single.success", effectAmount = 2 },
                new TabletopChoiceBranch { branchId = "bad", outcome = TabletopOutcome.Failure, resultCode = "single.failure", resultSummary = "失败", effectId = "effect.single.failure", effectAmount = 1 }
            }
        };
    }

    private static void CheckRequirementsAndPreviews()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        TabletopChoiceActorSnapshot actor = Actor(7, 70f, 0f, 40f);
        TabletopChoiceActorSnapshot target = Actor(8, 60f, 0f, 10f);
        target.SetSkill(PlanCheckSkills.CounterIntrigue, 10f);

        TabletopChoiceOption single = SingleOption();
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(single, actor, target, rules);
        Assert(preview.actorProfile.modifier == 6, "70 谋略(+2)+40 密谋技能(+4) 应为 +6");
        AssertClose(preview.successProbability, 12.0 / 20.0, 1e-9, "1d20+6 vs 15 成功概率应为 12/20");
        double bandSum = 0.0;
        foreach (TabletopOutcomeBand band in preview.bands) bandSum += band.probability;
        AssertClose(bandSum, 1.0, 1e-9, "单项选项预览区间概率合计为 1");

        TabletopChoiceOption contest = new TabletopChoiceOption
        {
            optionId = "contest.test",
            resolution = TabletopChoiceResolution.Contest,
            attribute = TabletopAttribute.Conspiracy,
            skillId = PlanCheckSkills.Intrigue,
            targetAttribute = TabletopAttribute.Conspiracy,
            targetSkillId = PlanCheckSkills.CounterIntrigue,
            winsNeeded = 2,
            aiWeight = 1
        };
        TabletopChoicePreview contestPreview = TabletopChoiceEngine.BuildPreview(contest, actor, target, rules);
        Assert(contestPreview.actorProfile.modifier == 6 && contestPreview.targetProfile.modifier == 2,
            "拼点选项预览应分别给出双方属性+技能修正");
        Assert(contestPreview.contestProbabilities != null && contestPreview.contestProbabilities.seriesWinProbabilities.Count == 2,
            "拼点选项预览应带系列赛概率");
        AssertClose(contestPreview.contestProbabilities.seriesWinProbabilities[0]
            + contestPreview.contestProbabilities.seriesWinProbabilities[1], 1.0, 1e-9, "拼点选项系列赛概率和为 1");
        AssertClose(contestPreview.successProbability, contestPreview.contestProbabilities.seriesWinProbabilities[0], 1e-9,
            "选项预览成功概率应取发起方系列赛胜率");
        Assert(contestPreview.successProbability > 0.5, "优势方选项成功概率应高于一半");
        Assert(TabletopChoiceEngine.BuildPreview(new TabletopChoiceOption { resolution = TabletopChoiceResolution.Deterministic }, actor, target, rules).successProbability == 1.0,
            "确定性选项成功概率恒为 1");
    }

    private static void CheckWeightedChoiceAndRequirements()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        TabletopChoiceActorSnapshot actor = Actor(1, 70f, 0f, 40f);
        var options = new List<TabletopChoiceOption>
        {
            new TabletopChoiceOption
            {
                optionId = "require.ok",
                aiWeight = 3,
                resolution = TabletopChoiceResolution.Deterministic,
                requirements = new List<TabletopChoiceRequirement>
                {
                    new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Conspiracy, threshold = 60f }
                }
            },
            new TabletopChoiceOption
            {
                optionId = "require.disabled",
                aiWeight = 5,
                resolution = TabletopChoiceResolution.Deterministic,
                requirements = new List<TabletopChoiceRequirement>
                {
                    new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SkillAtLeast, skillId = PlanCheckSkills.Intrigue, threshold = 50f, failureText = "需要密谋技能 50" }
                }
            },
            new TabletopChoiceOption
            {
                optionId = "require.hidden",
                aiWeight = 5,
                resolution = TabletopChoiceResolution.Deterministic,
                requirements = new List<TabletopChoiceRequirement>
                {
                    new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Scholarship, threshold = 90f, hideWhenFailed = true }
                }
            }
        };
        List<TabletopChoiceEvaluation> evaluations = TabletopChoiceEngine.EvaluateOptions(options, actor, null, rules);
        Assert(evaluations.Count == 3, "应评估全部选项");
        Assert(evaluations[0].isVisible && evaluations[0].isEnabled && evaluations[0].effectiveAiWeight == 3,
            "满足条件的选项可见可用且保留 AI 权重");
        Assert(evaluations[1].isVisible && !evaluations[1].isEnabled && evaluations[1].effectiveAiWeight == 0,
            "未满足条件且不隐藏的选项应禁用且 AI 权重为 0");
        Assert(evaluations[1].disabledReason == "需要密谋技能 50", "禁用原因应来自条件文本");
        Assert(!evaluations[2].isVisible && evaluations[2].effectiveAiWeight == 0,
            "hideWhenFailed 条件失败应隐藏选项");
        Assert(evaluations[0].preview != null && evaluations[0].preview.resolution == TabletopChoiceResolution.Deterministic,
            "禁用/隐藏选项也保留预览结构供 UI 显示");

        TabletopChoiceEvaluation picked = TabletopChoiceEngine.ChooseWeighted(evaluations, new Random(3));
        Assert(picked != null && picked.optionId == "require.ok", "AI 只在可见可用选项中按权重选择");

        var zeroOptions = new List<TabletopChoiceEvaluation>
        {
            new TabletopChoiceEvaluation { optionId = "z1", isVisible = true, isEnabled = true, effectiveAiWeight = 0 },
            new TabletopChoiceEvaluation { optionId = "z2", isVisible = true, isEnabled = true, effectiveAiWeight = 0 }
        };
        Assert(TabletopChoiceEngine.ChooseWeighted(zeroOptions, new Random(4)) != null, "全部权重为 0 时应等概率退化而不是返回空");
    }

    private static void CheckSingleOptionResolution()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        TabletopChoiceActorSnapshot actor = Actor(7, 70f, 0f, 40f);
        TabletopChoiceOption single = SingleOption();
        TabletopChoiceResolutionResult result = TabletopChoiceEngine.Resolve(single, actor, null, "choice.single", new Random(9), rules);
        Assert(result.isResolved && result.checkResult != null, "单项选项应走单项检定并给出结果");
        Assert(result.outcome == result.checkResult.outcome, "选项结果档应与单项检定结果一致");
        bool singleSuccess = result.outcome == TabletopOutcome.Success || result.outcome == TabletopOutcome.CriticalSuccess;
        Assert(result.resultCode == (singleSuccess ? "single.success" : "single.failure"),
            "成功/失败应映射到对应结果分支");
        Assert(result.preview != null && result.preview.bands.Count == 4, "结算结果应保留预览区间");
        Assert(result.effectAmount == (singleSuccess ? 2 : 1), "结果分支效果载荷应随结果档传递");

        // 大成功但只定义 Success/Failure 分支时应回落 Success。
        TabletopChoiceActorSnapshot critActor = Actor(7, 100f, 0f, 100f);
        critActor.SetAttribute(TabletopAttribute.Conspiracy, 100f);
        critActor.SetSkill(PlanCheckSkills.Intrigue, 100f);
        var critOption = new TabletopChoiceOption
        {
            optionId = "crit.fallback",
            resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Conspiracy,
            skillId = PlanCheckSkills.Intrigue,
            difficulty = 1,
            diceOverride = new TabletopDiceExpression(1, 2, 0),
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "crit.success" },
                new TabletopChoiceBranch { outcome = TabletopOutcome.Failure, resultCode = "crit.failure" }
            }
        };
        TabletopChoiceResolutionResult critResult = TabletopChoiceEngine.Resolve(critOption, critActor, null, "choice.crit", new Random(11), rules);
        Assert(critResult.checkResult.outcome == TabletopOutcome.CriticalSuccess, "测试前置：该选项必为大成功");
        Assert(critResult.resultCode == "crit.success", "大成功无独立分支时应回落成功分支");

        // 部分成功且只定义 Success/Failure 分支时同样回落 Success；有精确分支则优先精确分支。
        TabletopChoiceActorSnapshot weakActor = Actor(7, 50f, 0f, 0f);
        var partialOption = new TabletopChoiceOption
        {
            optionId = "partial.fallback",
            resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Conspiracy,
            difficulty = 3,
            diceOverride = new TabletopDiceExpression(1, 2, 0),
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.PartialSuccess, resultCode = "partial.exact" },
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "partial.success" }
            }
        };
        TabletopChoiceResolutionResult partialResult = TabletopChoiceEngine.Resolve(partialOption, weakActor, null, "choice.partial", new Random(12), rules);
        Assert(partialResult.checkResult.outcome == TabletopOutcome.PartialSuccess, "测试前置：该选项必为部分成功");
        Assert(partialResult.resultCode == "partial.exact", "部分成功有精确分支时应优先精确分支");

        TabletopChoiceOption disabled = new TabletopChoiceOption
        {
            optionId = "disabled",
            resolution = TabletopChoiceResolution.Deterministic,
            requirements = new List<TabletopChoiceRequirement>
            {
                new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SkillAtLeast, skillId = PlanCheckSkills.Intrigue, threshold = 99f, failureText = "技能不足" }
            }
        };
        TabletopChoiceResolutionResult disabledResult = TabletopChoiceEngine.Resolve(disabled, actor, null, "choice.disabled", new Random(13), rules);
        Assert(!disabledResult.isResolved && disabledResult.errorCode == "option_disabled" && disabledResult.resultSummary == "技能不足",
            "禁用选项应返回 option_disabled 与禁用原因");

        TabletopChoiceOption hidden = new TabletopChoiceOption
        {
            optionId = "hidden",
            resolution = TabletopChoiceResolution.Deterministic,
            requirements = new List<TabletopChoiceRequirement>
            {
                new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Scholarship, threshold = 90f, hideWhenFailed = true }
            }
        };
        TabletopChoiceResolutionResult hiddenResult = TabletopChoiceEngine.Resolve(hidden, actor, null, "choice.hidden", new Random(14), rules);
        Assert(!hiddenResult.isResolved && hiddenResult.errorCode == "option_hidden", "隐藏选项应返回 option_hidden");

        var deterministic = new TabletopChoiceOption
        {
            optionId = "det",
            resolution = TabletopChoiceResolution.Deterministic,
            deterministicResultCode = "fallback.det",
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "det.ok", effectId = "det.effect", effectAmount = 4 }
            }
        };
        TabletopChoiceResolutionResult detResult = TabletopChoiceEngine.Resolve(deterministic, actor, null, "choice.det", new Random(15), rules);
        Assert(detResult.isResolved && detResult.resultCode == "det.ok" && detResult.effectId == "det.effect" && detResult.effectAmount == 4,
            "确定性选项应走 Success 分支并带效果载荷");
    }

    private static void CheckContestOptionResolution()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        TabletopChoiceActorSnapshot actor = Actor(1, 100f, 0f, 100f);
        TabletopChoiceActorSnapshot target = Actor(2, 0f, 0f, 0f);
        target.SetSkill(PlanCheckSkills.CounterIntrigue, 0f);
        var contest = new TabletopChoiceOption
        {
            optionId = "contest.resolve",
            resolution = TabletopChoiceResolution.Contest,
            attribute = TabletopAttribute.Conspiracy,
            skillId = PlanCheckSkills.Intrigue,
            targetAttribute = TabletopAttribute.Conspiracy,
            targetSkillId = PlanCheckSkills.CounterIntrigue,
            winsNeeded = 2,
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "contest.win", effectId = "win" },
                new TabletopChoiceBranch { outcome = TabletopOutcome.Failure, resultCode = "contest.lose", effectId = "lose" }
            }
        };
        TabletopChoiceResolutionResult result = TabletopChoiceEngine.Resolve(contest, actor, target, "choice.contest", new Random(22), rules);
        Assert(result.isResolved && result.contestResult != null, "拼点选项应走角色拼点并返回拼点结果");
        bool actorWon = result.contestResult.winnerContestantId == "1";
        Assert(result.outcome == (actorWon ? TabletopOutcome.Success : TabletopOutcome.Failure),
            "拼点选项结果档应由发起方是否获胜决定");
        Assert(result.resultCode == (actorWon ? "contest.win" : "contest.lose"), "拼点选项应落到对应胜负分支");
        Assert(result.preview != null && result.preview.contestProbabilities != null, "拼点选项结果保留拼点概率预览");

        TabletopChoiceResolutionResult same = TabletopChoiceEngine.Resolve(contest, actor, target, "choice.contest", new Random(22), rules);
        Assert(same.resultCode == result.resultCode && same.contestResult.resolvedRounds == result.contestResult.resolvedRounds,
            "同种子拼点选项结果应可复现");
    }

    private static void CheckPlanCheckSystemOptions()
    {
        var world = new GameWorld { randomSeed = 42, currentDay = 5 };
        var hero = new CharacterData { characterId = 1, fullName = "甲", conspiracy = 70f };
        hero.skills[PlanCheckSkills.Intrigue] = 40f;
        var rival = new CharacterData { characterId = 2, fullName = "乙", conspiracy = 60f };
        world.Characters.Add(hero);
        world.Characters.Add(rival);
        var checks = new PlanCheckSystem(world);
        TabletopChoiceActorSnapshot snapshot = checks.BuildActorSnapshot(1);
        Assert(snapshot.actorId == "1" && snapshot.GetAttribute(TabletopAttribute.Conspiracy) == 70f
            && snapshot.GetSkill(PlanCheckSkills.Intrigue) == 40f, "角色快照应复制属性与技能");
        List<TabletopChoiceEvaluation> evaluations = checks.EvaluateChoices(1, 2, new List<TabletopChoiceOption> { SingleOption() });
        Assert(evaluations.Count == 1 && evaluations[0].preview != null && evaluations[0].preview.successProbability > 0.0,
            "PlanCheckSystem 应能评估角色选项并给出预览");

        TabletopChoiceResolutionResult first = checks.ResolveChoice(1, 2, new List<TabletopChoiceOption> { SingleOption() }, "single.test", "choice.sys", 1);
        TabletopChoiceResolutionResult second = checks.ResolveChoice(1, 2, new List<TabletopChoiceOption> { SingleOption() }, "single.test", "choice.sys", 1);
        Assert(first.isResolved && first.checkResult != null, "PlanCheckSystem 选项结算应走单项检定");
        Assert(first.checkResult.total == second.checkResult.total && first.resultCode == second.resultCode,
            "同 world seed/day/choiceId/index 应复现同一选项检定");
        Assert(checks.LastChoice == second && checks.LastSingleCheck == second.checkResult, "应记录 LastChoice 与 LastSingleCheck");

        TabletopChoiceResolutionResult forced = checks.ResolveChoiceByAi(1, 2, new List<TabletopChoiceOption> { SingleOption() }, "choice.sys2", 1, "single.test");
        Assert(forced.isResolved && !forced.chosenByAi, "强制选择不应标记 chosenByAi");
        TabletopChoiceResolutionResult ai = checks.ResolveChoiceByAi(1, 2, new List<TabletopChoiceOption> { SingleOption() }, "choice.sys3", 1);
        Assert(ai.isResolved && ai.chosenByAi && ai.optionId == "single.test", "AI 选择应标记 chosenByAi");

        TabletopChoiceResolutionResult missing = checks.ResolveChoice(1, 2, new List<TabletopChoiceOption> { SingleOption() }, "missing", "choice.missing", 1);
        Assert(!missing.isResolved && missing.errorCode == "option_not_found", "未知选项应返回 option_not_found");
        var allDisabled = new List<TabletopChoiceOption>
        {
            new TabletopChoiceOption
            {
                optionId = "blocked",
                resolution = TabletopChoiceResolution.Deterministic,
                requirements = new List<TabletopChoiceRequirement>
                {
                    new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Conspiracy, threshold = 99f }
                }
            }
        };
        TabletopChoiceResolutionResult none = checks.ResolveChoiceByAi(1, 2, allDisabled, "choice.none", 1);
        Assert(!none.isResolved && none.errorCode == "no_enabled_option", "没有可见可用选项时应返回 no_enabled_option");

        var plan = new Plan();
        PlanCheckSystem.RecordChoice(plan, first);
        Assert(plan.lastChoiceId == "choice.sys" && plan.lastChoiceOptionId == "single.test"
            && plan.lastChoiceResultCode == first.resultCode, "RecordChoice 应写入选项快照");
        Assert(plan.lastCheckId == first.checkResult.checkId && plan.lastCheckSuccessProbability > 0f,
            "RecordChoice 同时写入底层单项检定快照");

        var contestOption = new TabletopChoiceOption
        {
            optionId = "contest.plan",
            resolution = TabletopChoiceResolution.Contest,
            attribute = TabletopAttribute.Conspiracy,
            skillId = PlanCheckSkills.Intrigue,
            targetAttribute = TabletopAttribute.Conspiracy,
            targetSkillId = PlanCheckSkills.CounterIntrigue,
            winsNeeded = 2,
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "c.win" },
                new TabletopChoiceBranch { outcome = TabletopOutcome.Failure, resultCode = "c.lose" }
            }
        };
        TabletopChoiceResolutionResult contestResult = checks.ResolveChoice(1, 2, new List<TabletopChoiceOption> { contestOption }, "contest.plan", "choice.contest.plan", 1);
        PlanCheckSystem.RecordChoice(plan, contestResult);
        Assert(plan.lastChoiceOptionId == "contest.plan" && plan.lastContestWinnerId == contestResult.contestResult.winnerContestantId,
            "RecordChoice 对拼点选项应同时写入拼点快照");
        Assert(plan.lastContestRounds == contestResult.contestResult.resolvedRounds, "拼点快照应保留已决局数");
    }

    private static void CheckPerTargetPreview()
    {
        var world = new GameWorld { randomSeed = 42, currentDay = 5 };
        var hero = new CharacterData { characterId = 1, fullName = "甲", conspiracy = 60f };
        var weak = new CharacterData { characterId = 2, fullName = "乙", conspiracy = 10f };
        var strong = new CharacterData { characterId = 3, fullName = "丙", conspiracy = 90f };
        world.Characters.Add(hero);
        world.Characters.Add(weak);
        world.Characters.Add(strong);
        var checks = new PlanCheckSystem(world);
        var option = new TabletopChoiceOption
        {
            optionId = "pact",
            label = "立约",
            resolution = TabletopChoiceResolution.Contest,
            attribute = TabletopAttribute.Conspiracy,
            targetAttribute = TabletopAttribute.Conspiracy,
            winsNeeded = 1,
            aiWeight = 2
        };
        var options = new List<TabletopChoiceOption> { option, SingleOption() };
        List<TabletopChoiceTargetEvaluation> previews = checks.EvaluateChoiceForTargets(
            1, new List<int> { 2, 3 }, new List<int> { 12, 13 }, options, "pact");
        Assert(previews.Count == 2, "逐目标预览应为每个目标各生成一项");
        Assert(previews[0].targetCharacterId == 2 && previews[0].targetRealmId == 12
            && previews[1].targetCharacterId == 3 && previews[1].targetRealmId == 13, "逐目标预览保留目标人物与目标政权");
        Assert(previews[0].isVisible && previews[0].isEnabled && previews[1].isVisible && previews[1].isEnabled,
            "逐目标选项在每个目标下可用");
        Assert(previews[0].preview != null && previews[1].preview != null
            && previews[0].preview.successProbability > previews[1].preview.successProbability,
            "弱目标与强目标的逐目标胜率预览不同");
        Assert(previews[0].preview.targetProfile != null && previews[1].preview.targetProfile != null
            && previews[0].preview.targetProfile.modifier != previews[1].preview.targetProfile.modifier,
            "逐目标预览保留各自的目标检定画像修正值");
        Assert(previews[0].effectiveAiWeight == 2 && previews[1].effectiveAiWeight == 2, "逐目标预览保留 AI 权重");
        List<TabletopChoiceTargetEvaluation> missing = checks.EvaluateChoiceForTargets(
            1, new List<int> { 2, 3 }, new List<int> { 12, 13 }, options, "no_such_option");
        Assert(missing.Count == 2 && !missing[0].isVisible && !missing[0].isEnabled
            && missing[0].disabledReason == "option_not_found", "未知选项逐目标预览标记 option_not_found");
        List<TabletopChoiceTargetEvaluation> none = checks.EvaluateChoiceForTargets(
            1, new List<int>(), new List<int>(), options, "pact");
        Assert(none.Count == 0, "空目标列表返回空逐目标预览");
        var evaluation = new TabletopChoiceEvaluation { optionId = "pact", perTargetResolution = true };
        evaluation.targetPreviews.AddRange(previews);
        Assert(evaluation.perTargetResolution && evaluation.targetPreviews.Count == 2, "评估对象承载逐目标标记与列表");
        var plain = new TabletopChoiceEvaluation { optionId = "plain" };
        Assert(!plain.perTargetResolution && plain.targetPreviews.Count == 0, "非逐目标选项默认无逐目标预览");
    }

    private static void CheckWiring()
    {
        string checkSystem = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/PlanCheckSystem.cs");
        Wire(checkSystem.Contains("BuildActorSnapshot") && checkSystem.Contains("EvaluateChoices")
            && checkSystem.Contains("ResolveChoiceByAi") && checkSystem.Contains("RecordChoice"),
            "PlanCheckSystem 暴露角色快照/选项评估/AI 选择/选项快照入口");

        string choice = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopChoice.cs");
        Wire(choice.Contains("TabletopChoiceRequirementKind") && choice.Contains("hideWhenFailed")
            && choice.Contains("effectiveAiWeight") && choice.Contains("BuildPreview")
            && choice.Contains("ChooseWeighted") && choice.Contains("TabletopChoiceResolution"),
            "选项核心支持条件/隐藏/禁用原因/AI 权重/预览/确定性-单检-拼点三种结算");

        string intrigue = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/IntriguePlanSystem.cs");
        Wire(intrigue.Contains("TabletopChoiceOption") && intrigue.Contains("ResolveChoiceByAi")
            && intrigue.Contains("PlanCheckSystem.RecordChoice(plan, choice)") && intrigue.Contains("intrigue_exposed"),
            "密谋作为规划计划走 CK3 风格选项层，而不是战争系统专属");

        Wire(choice.Contains("TabletopChoiceTargetEvaluation") && choice.Contains("targetPreviews")
            && choice.Contains("perTargetResolution"), "选项评估对象承载逐目标标记与目标预览列表");
        Wire(checkSystem.Contains("EvaluateChoiceForTargets") && checkSystem.Contains("targetCharacterId = targetCharacterId")
            && checkSystem.Contains("option_not_found"), "PlanCheckSystem 暴露逐目标评估入口");
        string choiceEvents = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs");
        Wire(choiceEvents.Contains("EvaluateChoiceForTargets") && choiceEvents.Contains("targetPreviews")
            && choiceEvents.Contains("evaluation.perTargetResolution = option.perTargetResolution")
            && choiceEvents.Contains("pending.targetCharacterIds"),
            "事件收件箱逐目标选项按待决目标清单逐目标评估概率并保留主目标预览兼容");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("PerTargetPreview_EvaluatesEachTargetIndependently"),
            "EditMode 覆盖逐目标预览概率差异");

        string plan = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/Plan.cs");
        string save = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/PlanSaveData.cs");
        string planSystem = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/PlanSystem.cs");
        Wire(plan.Contains("lastChoiceOptionId") && save.Contains("lastChoiceOptionId")
            && CountOccurrences(planSystem, "lastChoiceOptionId") >= 2,
            "选项快照字段贯通 Plan -> PlanSaveData -> Capture/Restore");
    }

    private static string Read(string relativePath)
    {
        return File.ReadAllText(Path.Combine(_root, relativePath));
    }

    private static int CountOccurrences(string text, string needle)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += needle.Length;
        }
        return count;
    }

    private static void Wire(bool condition, string message)
    {
        if (!condition) throw new Exception("wiring check failed: " + message);
        _wiring++;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception("assertion failed: " + message);
        _assertions++;
    }

    private static void AssertClose(double actual, double expected, double tolerance, string message)
    {
        if (double.IsNaN(actual) || Math.Abs(actual - expected) > tolerance)
        {
            throw new Exception("assertion failed: " + message + " (actual=" + actual + ", expected=" + expected + ")");
        }
        _assertions++;
    }
}

