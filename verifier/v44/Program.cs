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
            CheckDiceAndDistribution();
            CheckProfilesAndBands();
            CheckCharacterAdapter();
            CheckContestProbabilities();
            CheckContestResolution();
            CheckPlanCheckSystem();
            CheckWiring();
            Console.WriteLine("TABLETOP_PLAN_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("TABLETOP_PLAN_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static void CheckDiceAndDistribution()
    {
        TabletopDiceExpression expression = TabletopDiceExpression.Parse("2d6+3");
        Assert(expression.count == 2 && expression.sides == 6 && expression.bonus == 3, "解析 2d6+3 失败");
        Assert(expression.Text == "2d6+3", "骰点表达式回写文本应稳定");
        Assert(TabletopDiceExpression.TryParse("d20", out TabletopDiceExpression d20) && d20.count == 1 && d20.sides == 20, "d20 默认 1 枚");
        Assert(!TabletopDiceExpression.TryParse("20", out _), "缺少 d 的表达式应拒绝");
        Assert(!TabletopDiceExpression.TryParse("1d1", out _), "面数 <2 应拒绝");
        Assert(TabletopDiceExpression.TryParse("2d6-1", out TabletopDiceExpression minus) && minus.bonus == -1, "负修正解析");

        TabletopDistribution distribution = expression.BuildDistribution();
        Assert(distribution.minTotal == 5 && distribution.maxTotal == 15, "2d6+3 点数范围应为 5..15");
        AssertClose(distribution.mean, 10.0, 1e-9, "2d6+3 均值应为 10");
        AssertClose(distribution.ProbabilityBetween(5, 15), 1.0, 1e-9, "分布概率和应为 1");
        AssertClose(distribution.ProbabilityOf(7), 3.0 / 36.0, 1e-9, "2d6+3 出 7 的概率应为 3/36");
        AssertClose(distribution.ProbabilityBelow(7), 3.0 / 36.0, 1e-9, "2d6+3 小于 7 的概率应为 3/36");
        AssertClose(TabletopDiceExpression.Parse("1d20").BuildDistribution().ProbabilityOf(1), 0.05, 1e-12, "1d20 每面概率 0.05");
        Assert(TabletopDiceExpression.Parse("1d6").BuildDistribution().ProbabilityOf(7) == 0.0, "不可达点数概率为 0");
        Assert(!TabletopDiceExpression.TryParse("", out _), "空表达式应拒绝");
        Assert(!TabletopDiceExpression.TryParse("abc", out _), "乱码表达式应拒绝");
    }

    private static void CheckProfilesAndBands()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        Assert(rules.AttributeModifier(50f) == 0 && rules.AttributeModifier(60f) == 1 && rules.AttributeModifier(40f) == -1,
            "属性以 50 为基准每 10 点 ±1");
        Assert(rules.AttributeModifier(10f) == -4, "属性 10 应为 -4");
        Assert(rules.SkillModifier(7.25f) == 0 && rules.SkillModifier(12.5f) == 1 && rules.SkillModifier(100f) == 10,
            "技能每 10 点 +1");
        Assert(rules.ClampModifier(15) == 10 && rules.ClampModifier(-15) == -10, "总修正应限制在 [-10,10]");

        var character = new CharacterData
        {
            characterId = 7,
            fullName = "测试者",
            scholarship = 50f,
            learningMod = 20f
        };
        character.skills["study"] = 35f;
        TabletopCheckProfile profile = CharacterCheckProfiles.Build(character, TabletopAttribute.Scholarship,
            PlanCheckSkills.Study, rules, situationalModifier: 1);
        AssertClose(profile.attributeValue, 70f, 1e-5, "有效学识应含特质修正");
        AssertClose(profile.skillValue, 35f, 1e-5, "技能值应来自 skills 字典");
        Assert(profile.attributeModifier == 2 && profile.skillModifier == 3 && profile.modifier == 6,
            "属性 +2、技能 +3、情境 +1 = 总修正 6");
        Assert(profile.MinTotal == 7 && profile.MaxTotal == 26, "1d20+6 可达区间应为 7..26");
        AssertClose(profile.MeanTotal, 16.5, 1e-9, "1d20+6 均值应为 16.5");

        List<TabletopOutcomeBand> bands = TabletopCheckEngine.BuildBands(profile, 10, rules);
        Assert(bands.Count == 4, "应有四段结果区间");
        double bandSum = 0.0;
        int previousLow = int.MaxValue;
        foreach (TabletopOutcomeBand band in bands)
        {
            bandSum += band.probability;
            Assert(band.maxTotal >= band.minTotal - 1, "区间上下界应有序");
            if (band.probability > 0.0)
            {
                Assert(band.maxTotal < previousLow, "非空区间应按高到低互不重叠且连续");
                previousLow = band.minTotal;
            }
        }
        AssertClose(bandSum, 1.0, 1e-9, "区间概率合计应为 1");
        // 1d20+6 vs 10：大成功 20..26(7/20)，成功 10..19(10/20)，部分成功 5..9 裁到 7..9(3/20)，失败 0。
        AssertClose(bands[0].probability, 7.0 / 20.0, 1e-9, "大成功区间概率");
        AssertClose(bands[1].probability, 10.0 / 20.0, 1e-9, "成功区间概率");
        AssertClose(bands[2].probability, 3.0 / 20.0, 1e-9, "部分成功区间概率");
        AssertClose(bands[3].probability, 0.0, 1e-9, "失败区间概率应为 0");
        Assert(bands[0].isFullSuccess && bands[1].isFullSuccess && !bands[2].isFullSuccess && !bands[3].isFullSuccess,
            "仅成功/大成功算作完整成功");
        AssertClose(TabletopCheckEngine.CalculateSuccessProbability(profile, 10, rules), 17.0 / 20.0, 1e-9,
            "成功概率应为 17/20");

        Assert(TabletopCheckEngine.ResolveOutcome(10, rules) == TabletopOutcome.CriticalSuccess, "差值 10 为大成功");
        Assert(TabletopCheckEngine.ResolveOutcome(0, rules) == TabletopOutcome.Success, "差值 0 为成功");
        Assert(TabletopCheckEngine.ResolveOutcome(-1, rules) == TabletopOutcome.PartialSuccess, "差值 -1 为部分成功");
        Assert(TabletopCheckEngine.ResolveOutcome(-5, rules) == TabletopOutcome.PartialSuccess, "差值 -5 为部分成功");
        Assert(TabletopCheckEngine.ResolveOutcome(-6, rules) == TabletopOutcome.Failure, "差值 -6 为失败");

        TabletopCheckResult result = TabletopCheckEngine.Resolve(profile, 10, new Random(9), rules, "unit.single");
        Assert(result.total == result.roll + profile.modifier, "总点数 = 掷骰 + 修正");
        Assert(result.margin == result.total - result.difficulty, "差值应等于总点数 - 难度");
        AssertClose(result.successProbability, 17.0 / 20.0, 1e-9, "单次检定应携带精确成功概率");
        Assert(result.isSuccess == (result.margin >= 0), "成功标记应与差值一致");
        Assert(result.isCritical == (result.margin >= 10), "大成功标记应与差值一致");
        Assert(result.bands.Count == 4, "检定结果应携带区间概率表");
        Assert(result.bandId == (result.isCritical ? "critical_success" : (result.isSuccess ? "success" : (result.margin >= -5 ? "partial_success" : "failure"))),
            "bandId 应与 outcome 对应");
    }

    private static void CheckCharacterAdapter()
    {
        var character = new CharacterData
        {
            characterId = 3,
            prowess = 65f,
            social = 55f,
            military = 60f,
            management = 70f,
            conspiracy = 45f,
            scholarship = 50f,
            charm = 51f,
            learningMod = -10f
        };
        AssertClose(CharacterCheckProfiles.GetAttributeValue(character, TabletopAttribute.Prowess), 65f, 1e-5, "武勇直取");
        AssertClose(CharacterCheckProfiles.GetAttributeValue(character, TabletopAttribute.Scholarship), 40f, 1e-5, "学识含特质修正");
        Assert(CharacterCheckProfiles.GetAttributeValue(character, TabletopAttribute.Overall) > 0f, "综合能力可用");
        Assert(CharacterCheckProfiles.GetAttributeValue(character, TabletopAttribute.Rule) > 0f, "统治能力可用");
        Assert(CharacterCheckProfiles.GetAttributeValue(character, TabletopAttribute.Command) > 0f, "统兵能力可用");
        Assert(CharacterCheckProfiles.GetSkillValue(character, "missing") == 0f, "缺技能按 0");
        Assert(CharacterCheckProfiles.GetSkillValue(character, "") == 0f, "空技能 id 按 0");
        character.skills["research"] = 100f;
        TabletopCheckProfile huge = CharacterCheckProfiles.Build(character, TabletopAttribute.Scholarship, PlanCheckSkills.Research, null, 0);
        Assert(huge.modifier == -1 + 10, "属性 -1、技能 +10，总修正受规则夹取");
        Assert(huge.dice.Text == "1d20", "默认规则使用 1d20");
    }

    private static void CheckContestProbabilities()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        TabletopCheckProfile neutral = CharacterCheckProfiles.BuildFromValues(50f, 0f, rules);
        var symmetric = new List<TabletopContestant>
        {
            new TabletopContestant("a", "甲", neutral),
            new TabletopContestant("b", "乙", neutral)
        };
        TabletopContestProbabilityResult prob = TabletopContestEngine.CalculateProbabilities(symmetric, 2);
        Assert(prob.roundWinProbabilities.Count == 2 && prob.seriesWinProbabilities.Count == 2, "双方拼点应返回两方概率");
        AssertClose(prob.roundWinProbabilities[0], 0.475, 1e-9, "对称 1d20 严格胜率应为 0.475");
        AssertClose(prob.roundWinProbabilities[1], 0.475, 1e-9, "对称 1d20 严格胜率应为 0.475");
        AssertClose(prob.tieProbability, 0.05, 1e-9, "1d20 对 1d20 平局率应为 0.05");
        AssertClose(prob.normalizedRoundWinProbabilities[0], 0.5, 1e-9, "重掷平局后应为 50/50");
        AssertClose(prob.seriesWinProbabilities[0], 0.5, 1e-9, "对称三局两胜仍为 50/50");
        AssertClose(prob.seriesWinProbabilities[0] + prob.seriesWinProbabilities[1], 1.0, 1e-9, "系列赛概率和为 1");

        TabletopCheckProfile strong = CharacterCheckProfiles.BuildFromValues(100f, 100f, rules);
        TabletopCheckProfile weak = CharacterCheckProfiles.BuildFromValues(0f, 0f, rules);
        var uneven = new List<TabletopContestant>
        {
            new TabletopContestant("strong", "强", strong),
            new TabletopContestant("weak", "弱", weak)
        };
        TabletopContestProbabilityResult unevenProb = TabletopContestEngine.CalculateProbabilities(uneven, 2);
        AssertClose(unevenProb.roundWinProbabilities[0] + unevenProb.roundWinProbabilities[1] + unevenProb.tieProbability, 1.0, 1e-9,
            "对抗胜负平概率和为 1");
        Assert(unevenProb.normalizedRoundWinProbabilities[0] > 0.9, "高修正方单轮胜率应明显更高");
        Assert(unevenProb.seriesWinProbabilities[0] > unevenProb.roundWinProbabilities[0] / (1.0 - unevenProb.tieProbability),
            "多局系列赛应放大强方优势");
        AssertClose(unevenProb.seriesWinProbabilities[0] + unevenProb.seriesWinProbabilities[1], 1.0, 1e-9,
            "双人系列赛概率和为 1");

        var three = new List<TabletopContestant>
        {
            new TabletopContestant("a", "甲", neutral),
            new TabletopContestant("b", "乙", neutral),
            new TabletopContestant("c", "丙", neutral)
        };
        TabletopContestProbabilityResult threeProb = TabletopContestEngine.CalculateProbabilities(three, 2);
        Assert(threeProb.roundWinProbabilities.Count == 3 && threeProb.seriesWinProbabilities.Count == 3, "多人拼点应返回各方概率");
        double sumThree = threeProb.tieProbability;
        double sumSeries = 0.0;
        for (int i = 0; i < 3; i++)
        {
            sumThree += threeProb.roundWinProbabilities[i];
            sumSeries += threeProb.seriesWinProbabilities[i];
        }
        AssertClose(sumThree, 1.0, 1e-9, "三方胜负平概率和为 1");
        AssertClose(threeProb.tieProbability, 1.0 - 3.0 * threeProb.roundWinProbabilities[0], 1e-9, "对称三方平局概率一致");
        AssertClose(threeProb.normalizedRoundWinProbabilities[0], 1.0 / 3.0, 1e-9, "三方对称归一胜率应为 1/3");
        AssertClose(sumSeries, 1.0, 1e-9, "三方系列赛概率和为 1");
        AssertClose(threeProb.seriesWinProbabilities[0], 1.0 / 3.0, 1e-9, "三方对称系列赛胜率应为 1/3");
    }

    private static void CheckContestResolution()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        TabletopCheckProfile neutral = CharacterCheckProfiles.BuildFromValues(50f, 0f, rules);
        var contestants = new List<TabletopContestant>
        {
            new TabletopContestant("a", "甲", neutral),
            new TabletopContestant("b", "乙", neutral)
        };
        TabletopContestResult first = TabletopContestEngine.Resolve(contestants, 2, new Random(123), "contest.one");
        TabletopContestResult second = TabletopContestEngine.Resolve(contestants, 2, new Random(123), "contest.one");
        Assert(first.winnerContestantId == second.winnerContestantId && first.resolvedRounds == second.resolvedRounds,
            "同一种子应复现同一拼点结果");
        Assert(first.contestantIds.Count == 2 && first.seriesWinProbabilities.Count == 2, "拼点结果应带参与者与概率");
        Assert(first.winnerContestantId == "a" || first.winnerContestantId == "b", "胜者应来自参与者");
        Assert(first.resolvedRounds >= 2 && first.resolvedRounds <= 3, "三局两胜的已决局数应为 2 或 3");
        Assert(first.winnerContestantIds.Count == 1 && first.winnerContestantIds[0] == first.winnerContestantId, "胜者列表与胜者一致");
        Assert(!string.IsNullOrEmpty(first.summary) && first.summary.Contains(first.winnerContestantId), "摘要应包含胜者");
        int resolved = 0;
        foreach (TabletopContestRound round in first.rounds)
        {
            if (round.resolved) resolved++;
        }
        Assert(resolved == first.resolvedRounds, "已决局数应与轮次记录一致");

        var three = new List<TabletopContestant>
        {
            new TabletopContestant("a", "甲", neutral),
            new TabletopContestant("b", "乙", neutral),
            new TabletopContestant("c", "丙", neutral)
        };
        TabletopContestResult multi = TabletopContestEngine.Resolve(three, 2, new Random(77), "contest.multi");
        Assert(multi.winnerContestantId == "a" || multi.winnerContestantId == "b" || multi.winnerContestantId == "c",
            "多人拼点应有合法胜者");
        Assert(multi.resolvedRounds >= 2, "多人系列赛至少需要两场已决局");
        Assert(multi.roundWinProbabilities.Count == 3 && multi.seriesWinProbabilities.Count == 3, "多人拼点概率维度应为 3");
    }

    private static void CheckPlanCheckSystem()
    {
        var world = new GameWorld { randomSeed = 42, currentDay = 5 };
        var hero = new CharacterData
        {
            characterId = 1,
            fullName = "甲",
            conspiracy = 100f,
            scholarship = 50f
        };
        hero.skills[PlanCheckSkills.Intrigue] = 100f;
        var rival = new CharacterData
        {
            characterId = 2,
            fullName = "乙",
            conspiracy = 0f,
            scholarship = 50f
        };
        world.Characters.Add(hero);
        world.Characters.Add(rival);
        var checks = new PlanCheckSystem(world);
        Assert(checks.Rules != null && checks.Rules.defaultDice == "1d20", "PlanCheckSystem 默认规则应为 1d20");

        TabletopCheckResult one = checks.ResolveSingle(1, TabletopAttribute.Scholarship, PlanCheckSkills.Research, 10,
            "same.id", 3);
        checks = new PlanCheckSystem(world);
        TabletopCheckResult two = checks.ResolveSingle(1, TabletopAttribute.Scholarship, PlanCheckSkills.Research, 10,
            "same.id", 3);
        Assert(one.roll == two.roll && one.total == two.total && one.bandId == two.bandId,
            "相同 world seed/day/checkId/index 应复现同一检定");
        Assert(checks.LastSingleCheck == two, "LastSingleCheck 应记录最近一次检定");

        var requests = new List<CharacterContestRequest>
        {
            new CharacterContestRequest(1, TabletopAttribute.Conspiracy, PlanCheckSkills.Intrigue, 0, "甲"),
            new CharacterContestRequest(2, TabletopAttribute.Conspiracy, PlanCheckSkills.CounterIntrigue, 0, "乙")
        };
        TabletopContestResult contest = checks.ResolveCharacterContest(requests, 2, "intrigue.1", 1);
        Assert(contest.contestantIds.Count == 2 && contest.contestantIds[0] == "1" && contest.contestantIds[1] == "2",
            "角色拼点 contestantId 应为角色 id 字符串");
        Assert(checks.LastContest == contest, "LastContest 应记录最近一次拼点");
        Assert(contest.rounds.Count > 0 && contest.rounds[0].rolls.Count == 2, "拼点应记录双方掷骰");

        var plan = new Plan();
        PlanCheckSystem.RecordSingleCheck(plan, one);
        Assert(plan.lastCheckId == "same.id" && plan.lastCheckTarget == 10 && plan.lastCheckTotal == one.total,
            "单项检定快照应写入计划");
        AssertClose(plan.lastCheckSuccessProbability, (float)one.successProbability, 1e-6, "计划应保存成功概率");

        var contestPlan = new Plan();
        PlanCheckSystem.RecordContest(contestPlan, contest, 1);
        Assert(contestPlan.lastCheckId == "intrigue.1" && contestPlan.lastCheckBand == "contest", "拼点快照应写入计划");
        Assert(contestPlan.lastContestWinnerId == contest.winnerContestantId, "计划应保存拼点胜者");
        Assert(contestPlan.lastContestRounds == contest.resolvedRounds, "计划应保存已决局数");
        AssertClose(contestPlan.lastContestWinProbability, (float)contest.seriesWinProbabilities[0], 1e-6,
            "计划应保存发起方系列赛胜率");

        var missing = checks.BuildProfile(999, TabletopAttribute.Overall, "", 0);
        Assert(missing.modifier == -5, "缺失角色按 0 属性进入规则夹取（0→-5），不抛异常");
    }

    private static void CheckWiring()
    {
        string gameWorld = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs");
        Wire(gameWorld.Contains("public PlanCheckSystem PlanChecks") && gameWorld.Contains("new PlanCheckSystem(this)"),
            "GameWorld 暴露统一 PlanChecks 入口");

        string research = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/ResearchPlanSystem.cs");
        Wire(research.Contains("PlanCheckSkills.Research") && research.Contains("new TabletopDiceExpression(1, 1000, 0)"),
            "科研突破使用 1d1000 单项检定并读取研究技能");
        Wire(research.Contains("PlanCheckSystem.RecordSingleCheck(plan, check)"), "科研突破把检定快照写入研究计划");
        Wire(research.Contains("PlanCheckSkills.Study") && research.Contains("CalculateStudyDifficulty"),
            "学习接入单项检定，难度由创新成本与目标等级决定");
        Wire(!research.Contains("Random.value"), "科研系统不再使用散装 UnityEngine.Random.value");

        string intrigue = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/IntriguePlanSystem.cs");
        Wire(intrigue.Contains("ResolveChoiceByAi") && intrigue.Contains("TabletopChoiceOption")
            && intrigue.Contains("TabletopAttribute.Conspiracy")
            && intrigue.Contains("PlanCheckSkills.Intrigue") && intrigue.Contains("PlanCheckSkills.CounterIntrigue"),
            "密谋结算走规划统一选项层，并在选项内做发起人与目标的反制密谋拼点");
        Wire(intrigue.Contains("PlanCheckSystem.RecordChoice(plan, choice)")
            && intrigue.Contains("intrigue_exposed") && intrigue.Contains("ModifyNotoriety"),
            "密谋选项结果写入计划，识破产生真实恶名后果");

        string plan = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/Plan.cs");
        string save = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/PlanSaveData.cs");
        string planSystem = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/PlanSystem.cs");
        Wire(plan.Contains("lastCheckSuccessProbability") && save.Contains("lastCheckSuccessProbability")
            && CountOccurrences(planSystem, "lastCheckSuccessProbability") >= 2,
            "检定快照字段贯通 Plan -> PlanSaveData -> Capture/Restore");
        Wire(plan.Contains("lastContestWinProbability") && save.Contains("lastContestWinProbability")
            && CountOccurrences(planSystem, "lastContestWinProbability") >= 2,
            "拼点快照字段贯通计划存档往返");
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