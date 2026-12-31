using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Simulation.Events;
using MyriadCreation.Simulation.Planning;

internal static class Program
{
    private static int _assertions;
    private static int _wiring;

    private static int Main()
    {
        try
        {
            CheckDistributions();
            CheckRolls();
            CheckPreviewAndOptionWiring();
            CheckSourceWiring();
            Console.WriteLine("ROLL_MODE_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ROLL_MODE_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static void CheckDistributions()
    {
        var normal = new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Normal).BuildDistribution();
        var adv = new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage).BuildDistribution();
        var dis = new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Disadvantage).BuildDistribution();
        Assert(Math.Abs(normal.ProbabilityOf(20) - 0.05) < 1e-12, "普通 d20 P(20)=0.05");
        Assert(Math.Abs(adv.ProbabilityOf(20) - 39.0 / 400.0) < 1e-12, "优势 P(20)=39/400");
        Assert(Math.Abs(adv.ProbabilityOf(1) - 1.0 / 400.0) < 1e-12, "优势 P(1)=1/400");
        Assert(Math.Abs(adv.ProbabilityOf(10) - 19.0 / 400.0) < 1e-12, "优势 P(10)=(2k-1)/400");
        Assert(Math.Abs(dis.ProbabilityOf(1) - 39.0 / 400.0) < 1e-12, "劣势 P(1)=39/400");
        Assert(Math.Abs(dis.ProbabilityOf(20) - 1.0 / 400.0) < 1e-12, "劣势 P(20)=1/400");
        Assert(Math.Abs(dis.ProbabilityOf(10) - 21.0 / 400.0) < 1e-12, "劣势 P(10)=(41-2k)/400");
        Assert(Math.Abs(adv.mean - 13.825) < 1e-12, "优势均值 13.825");
        Assert(Math.Abs(dis.mean - 7.175) < 1e-12, "劣势均值 7.175");
        Assert(Math.Abs(Sum(adv) - 1.0) < 1e-9 && Math.Abs(Sum(dis) - 1.0) < 1e-9, "优势/劣势分布归一");
        Assert(adv.minTotal == 1 && adv.maxTotal == 20 && dis.minTotal == 1 && dis.maxTotal == 20, "范围仍 1..20");

        var advBonus = new TabletopDiceExpression(1, 20, 3, TabletopRollMode.Advantage).BuildDistribution();
        Assert(advBonus.minTotal == 4 && advBonus.maxTotal == 23, "优势加值只加一次");
        Assert(Math.Abs(advBonus.mean - 16.825) < 1e-12 && Math.Abs(advBonus.ProbabilityOf(23) - 39.0 / 400.0) < 1e-12,
            "优势+3 分布平移");
        var multi = new TabletopDiceExpression(2, 6, 0, TabletopRollMode.Advantage).BuildDistribution();
        Assert(multi.minTotal == 2 && multi.maxTotal == 12 && Math.Abs(Sum(multi) - 1.0) < 1e-9, "优势泛化到 2d6 分布归一");
        Assert(multi.mean > new TabletopDiceExpression(2, 6, 0).BuildDistribution().mean, "2d6 优势均值提高");
        Assert(new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage).Text.Contains("优势"), "优势 Text 标注");
        Assert(new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Disadvantage).Text.Contains("劣势"), "劣势 Text 标注");
    }

    private static double Sum(TabletopDistribution d)
    {
        double s = 0;
        for (int i = 0; i < d.points.Count; i++) s += d.points[i].probability;
        return s;
    }

    private static void CheckRolls()
    {
        var adv = new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage);
        var dis = new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Disadvantage);
        var advRng = new Random(12345);
        var disRng = new Random(12345);
        bool alwaysOrdered = true;
        for (int i = 0; i < 64; i++)
        {
            int a = adv.Roll(advRng);
            int b = dis.Roll(disRng);
            if (a < b || a < 1 || a > 20 || b < 1 || b > 20) alwaysOrdered = false;
        }
        Assert(alwaysOrdered, "同种子下优势逐次 >= 劣势且范围合法");
        Assert(new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage).Roll(new Random(42))
            == new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage).Roll(new Random(42)), "同种子可复现");
        var advBonus = new TabletopDiceExpression(1, 20, 3, TabletopRollMode.Advantage);
        var rng = new Random(7);
        bool bonusOk = true;
        for (int i = 0; i < 32; i++)
        {
            int v = advBonus.Roll(rng);
            if (v < 4 || v > 23) bonusOk = false;
        }
        Assert(bonusOk, "优势加值掷点范围 4..23");
    }

    private static TabletopChoiceActorSnapshot Actor(float attr, float skill)
    {
        var a = new TabletopChoiceActorSnapshot { actorId = "1" };
        a.SetAttribute(TabletopAttribute.Social, attr);
        a.SetSkill("diplomacy", skill);
        return a;
    }

    private static void CheckPreviewAndOptionWiring()
    {
        var rules = TabletopCheckRules.CreateDefault();
        var actor = Actor(50f, 50f);
        var normal = new TabletopChoiceOption
        {
            optionId = "n", resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Social, skillId = "diplomacy", difficulty = 15
        };
        var adv = new TabletopChoiceOption
        {
            optionId = "a", resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Social, skillId = "diplomacy", difficulty = 15,
            rollMode = TabletopRollMode.Advantage
        };
        var dis = new TabletopChoiceOption
        {
            optionId = "d", resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Social, skillId = "diplomacy", difficulty = 15,
            rollMode = TabletopRollMode.Disadvantage
        };
        TabletopChoicePreview pn = TabletopChoiceEngine.BuildPreview(normal, actor, null, rules);
        TabletopChoicePreview pa = TabletopChoiceEngine.BuildPreview(adv, actor, null, rules);
        TabletopChoicePreview pd = TabletopChoiceEngine.BuildPreview(dis, actor, null, rules);
        Assert(pa.rollMode == TabletopRollMode.Advantage && pa.actorProfile.dice.rollMode == TabletopRollMode.Advantage,
            "预览携带并应用优势模式");
        Assert(pd.actorProfile.dice.rollMode == TabletopRollMode.Disadvantage, "预览应用劣势模式");
        Assert(pa.successProbability > pn.successProbability && pd.successProbability < pn.successProbability,
            "优势提高成功率、劣势降低成功率");
        Assert(pa.actorProfile.EffectiveDice.rollMode == TabletopRollMode.Advantage, "EffectiveDice 保留模式");
        Assert(Math.Abs(pa.outcomePreviews[0].probability - pa.bands[0].probability) < 1e-12, "后果预览与优势分布同源");

        var contest = new TabletopChoiceOption
        {
            optionId = "c", resolution = TabletopChoiceResolution.Contest,
            attribute = TabletopAttribute.Social, skillId = "diplomacy",
            targetAttribute = TabletopAttribute.Social, targetSkillId = "diplomacy",
            rollMode = TabletopRollMode.Advantage, targetRollMode = TabletopRollMode.Disadvantage, winsNeeded = 1
        };
        TabletopChoicePreview pc = TabletopChoiceEngine.BuildPreview(contest, actor, actor, rules);
        Assert(pc.rollMode == TabletopRollMode.Advantage && pc.targetRollMode == TabletopRollMode.Disadvantage,
            "拼点预览记录双方模式");
        Assert(pc.actorProfile.dice.rollMode == TabletopRollMode.Advantage
            && pc.targetProfile.dice.rollMode == TabletopRollMode.Disadvantage, "拼点双方模式应用到各自画像");
        Assert(pc.successProbability > 0.5, "同等属性下行动方优势/对手劣势使胜率高于一半");

        var ev = new EventOptionDefinition
        {
            optionId = "ev", resolution = TabletopChoiceResolution.Contest,
            rollMode = TabletopRollMode.Advantage, targetRollMode = TabletopRollMode.Disadvantage
        };
        TabletopChoiceOption converted = ev.ToChoiceOption();
        Assert(converted.rollMode == TabletopRollMode.Advantage && converted.targetRollMode == TabletopRollMode.Disadvantage,
            "EventOptionDefinition.ToChoiceOption 复制双方模式");
    }

    private static void CheckSourceWiring()
    {
        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        if (string.IsNullOrEmpty(root)) root = Directory.GetCurrentDirectory();
        string dice = File.ReadAllText(Path.Combine(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopDice.cs"));
        Assert(dice.Contains("enum TabletopRollMode") && dice.Contains("TabletopRollMode rollMode"), "骰子表达式含 rollMode"); _wiring++;
        Assert(dice.Contains("Math.Max(first, second)") && dice.Contains("Math.Min(first, second)"), "掷点实现取高/取低"); _wiring++;
        string choice = File.ReadAllText(Path.Combine(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Planning/TabletopChoice.cs"));
        Assert(choice.Contains("public TabletopRollMode rollMode") && choice.Contains("public TabletopRollMode targetRollMode"),
            "选项与预览含双方模式"); _wiring++;
        string ev = File.ReadAllText(Path.Combine(root,
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs"));
        Assert(ev.Contains("public TabletopRollMode rollMode") && ev.Contains("rollMode = rollMode"),
            "EventOptionDefinition 含模式并复制"); _wiring++;
        string tests = File.ReadAllText(Path.Combine(root,
            "MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs"));
        Assert(tests.Contains("RollMode_AdvantageDisadvantageDistributionAndRolls"), "EditMode 测试已登记"); _wiring++;
    }

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new Exception(message);
    }
}
