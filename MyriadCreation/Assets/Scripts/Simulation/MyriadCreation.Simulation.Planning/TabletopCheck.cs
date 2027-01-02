using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>
    /// D255/D256 旧兼容枚举（0..9 不可重排）：旧存档、旧 Mod 与旧验证器仍按数字引用；
    /// 新检定用 <see cref="TabletopBasicAbility"/>（12 项基本能力）与 <see cref="MyriadCreation.Content.Definitions.SpecialtyType"/>（6 项专长派生值/专精节点），
    /// 旧属性经 TabletopAbilitySelectionRules.MapLegacy 映射为新体系，不再作为检定数值。
    /// </summary>
    public enum TabletopAttribute
    {
        Prowess,
        Social,
        Military,
        Management,
        Conspiracy,
        Scholarship,
        Charm,
        Overall,
        Rule,
        Command
    }

    /// <summary>规划大系统内已接线的技能 id（仍允许调用方传入任意自定义 skillId）。</summary>
    public static class PlanCheckSkills
    {
        public const string Research = "research";
        public const string Study = "study";
        public const string Intrigue = "intrigue";
        public const string CounterIntrigue = "counter_intrigue";
        public const string Construction = "construction";
        public const string Exploration = "exploration";
    }

    public enum TabletopOutcome
    {
        Failure = 0,
        PartialSuccess = 1,
        Success = 2,
        CriticalSuccess = 3
    }

    /// <summary>一个结果区间及其精确概率；区间按当前骰点分布的可达范围裁剪。</summary>
    [Serializable]
    public sealed class TabletopOutcomeBand
    {
        public string bandId = string.Empty;
        public int minTotal;
        public int maxTotal;
        public double probability;
        public TabletopOutcome outcome;
        public bool isFullSuccess;
    }

    /// <summary>
    /// 一次角色检定的输入画像：骰子、属性/技能/情境修正、最终点数分布。
    /// 属性与技能既决定修正，也决定最终点数的抽取区间与逐点/区间概率。
    /// </summary>
    [Serializable]
    public sealed class TabletopCheckProfile
    {
        public TabletopDiceExpression dice;
        public int modifier;
        public float attributeValue;
        public float skillValue;
        public int attributeModifier;
        public int skillModifier;
        public int situationalModifier;
        public TabletopDistribution distribution;

        public int MinTotal => distribution != null ? distribution.minTotal + modifier : modifier;
        public int MaxTotal => distribution != null ? distribution.maxTotal + modifier : modifier;
        public double MeanTotal => distribution != null ? distribution.mean + modifier : modifier;
        public TabletopDiceExpression EffectiveDice => new TabletopDiceExpression(dice.count, dice.sides, dice.bonus + modifier, dice.rollMode);

        public static TabletopCheckProfile Create(TabletopDiceExpression dice, int modifier)
        {
            return new TabletopCheckProfile
            {
                dice = dice,
                modifier = modifier,
                distribution = dice.BuildDistribution()
            };
        }
    }

    [Serializable]
    public sealed class TabletopCheckResult
    {
        public string checkId = string.Empty;
        public TabletopDiceExpression dice;
        public int roll;
        public int modifier;
        public int total;
        public int difficulty;
        public int margin;
        public TabletopOutcome outcome;
        public string bandId = string.Empty;
        public bool isSuccess;
        public bool isCritical;
        public double successProbability;
        public List<TabletopOutcomeBand> bands = new List<TabletopOutcomeBand>();
    }

    /// <summary>
    /// 通用单项检定：1d20（或指定骰） + 修正 vs 难度。
    /// 结果保留精确的区间概率，方便 UI/规划系统展示“这一掷为何成功/失败、各区间占多少”。
    /// </summary>
    public static class TabletopCheckEngine
    {
        public static List<TabletopOutcomeBand> BuildBands(TabletopCheckProfile profile, int difficulty, TabletopCheckRules rules)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (profile.distribution == null) profile.distribution = profile.dice.BuildDistribution();
            rules = rules ?? TabletopCheckRules.CreateDefault();
            int minPossible = profile.distribution.minTotal + profile.modifier;
            int maxPossible = profile.distribution.maxTotal + profile.modifier;
            int critMargin = Math.Max(1, rules.criticalSuccessMargin);
            int partialMargin = Math.Max(0, rules.partialSuccessMargin);

            var bands = new List<TabletopOutcomeBand>(4);
            AddBand(bands, "critical_success", difficulty + critMargin, int.MaxValue, TabletopOutcome.CriticalSuccess, true, profile, minPossible, maxPossible);
            AddBand(bands, "success", difficulty, difficulty + critMargin - 1, TabletopOutcome.Success, true, profile, minPossible, maxPossible);
            AddBand(bands, "partial_success", difficulty - partialMargin, difficulty - 1, TabletopOutcome.PartialSuccess, false, profile, minPossible, maxPossible);
            AddBand(bands, "failure", int.MinValue, difficulty - partialMargin - 1, TabletopOutcome.Failure, false, profile, minPossible, maxPossible);
            return bands;
        }

        private static void AddBand(List<TabletopOutcomeBand> bands, string bandId, int rawMin, int rawMax,
            TabletopOutcome outcome, bool fullSuccess, TabletopCheckProfile profile, int minPossible, int maxPossible)
        {
            int lo = Math.Max(rawMin, minPossible);
            int hi = Math.Min(rawMax, maxPossible);
            double probability = lo <= hi
                ? profile.distribution.ProbabilityBetween(lo - profile.modifier, hi - profile.modifier)
                : 0.0;
            bands.Add(new TabletopOutcomeBand
            {
                bandId = bandId,
                minTotal = lo,
                maxTotal = lo <= hi ? hi : lo - 1,
                probability = probability,
                outcome = outcome,
                isFullSuccess = fullSuccess
            });
        }

        public static TabletopOutcome ResolveOutcome(int margin, TabletopCheckRules rules)
        {
            rules = rules ?? TabletopCheckRules.CreateDefault();
            if (margin >= Math.Max(1, rules.criticalSuccessMargin)) return TabletopOutcome.CriticalSuccess;
            if (margin >= 0) return TabletopOutcome.Success;
            if (margin >= -Math.Max(0, rules.partialSuccessMargin)) return TabletopOutcome.PartialSuccess;
            return TabletopOutcome.Failure;
        }

        public static double CalculateSuccessProbability(TabletopCheckProfile profile, int difficulty, TabletopCheckRules rules)
        {
            rules = rules ?? TabletopCheckRules.CreateDefault();
            double total = 0.0;
            List<TabletopOutcomeBand> bands = BuildBands(profile, difficulty, rules);
            for (int i = 0; i < bands.Count; i++)
            {
                if (bands[i].isFullSuccess) total += bands[i].probability;
            }
            return total;
        }

        public static TabletopCheckResult Resolve(TabletopCheckProfile profile, int difficulty, Random rng,
            TabletopCheckRules rules, string checkId = "")
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            rules = rules ?? TabletopCheckRules.CreateDefault();
            if (profile.distribution == null) profile.distribution = profile.dice.BuildDistribution();
            int roll = profile.dice.Roll(rng);
            int total = roll + profile.modifier;
            int margin = total - difficulty;
            TabletopOutcome outcome = ResolveOutcome(margin, rules);
            List<TabletopOutcomeBand> bands = BuildBands(profile, difficulty, rules);
            string bandId = "failure";
            double successProbability = 0.0;
            for (int i = 0; i < bands.Count; i++)
            {
                if (bands[i].outcome == outcome)
                {
                    bandId = bands[i].bandId;
                }
                if (bands[i].isFullSuccess) successProbability += bands[i].probability;
            }
            return new TabletopCheckResult
            {
                checkId = checkId ?? string.Empty,
                dice = profile.dice,
                roll = roll,
                modifier = profile.modifier,
                total = total,
                difficulty = difficulty,
                margin = margin,
                outcome = outcome,
                bandId = bandId,
                isSuccess = outcome == TabletopOutcome.Success || outcome == TabletopOutcome.CriticalSuccess,
                isCritical = outcome == TabletopOutcome.CriticalSuccess,
                successProbability = successProbability,
                bands = bands
            };
        }
    }
    /// <summary>D250 被动检定结果：不掷骰，按 10 + 修正（+ 优势/劣势调整）与难度求差，复用同一套档位规则。</summary>
    [Serializable]
    public sealed class TabletopPassiveCheckResult
    {
        public string checkId = string.Empty;
        public int baseValue;
        public int modifier;
        public int rollModeAdjustment;
        public int total;
        public int difficulty;
        public int margin;
        public TabletopOutcome outcome;
        public bool isSuccess;
        public bool isCritical;
        public double successProbability;
    }

    public static class TabletopPassiveCheck
    {
        public static int RollModeAdjustment(TabletopRollMode mode, TabletopCheckRules rules)
        {
            rules = rules ?? TabletopCheckRules.CreateDefault();
            int bonus = Math.Max(0, rules.passiveAdvantageBonus);
            if (mode == TabletopRollMode.Advantage) return bonus;
            if (mode == TabletopRollMode.Disadvantage) return -bonus;
            return 0;
        }

        public static TabletopPassiveCheckResult Evaluate(TabletopCheckProfile profile, int difficulty,
            TabletopCheckRules rules, string checkId = "")
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            rules = rules ?? TabletopCheckRules.CreateDefault();
            TabletopRollMode mode = profile.dice.rollMode;
            int adjustment = RollModeAdjustment(mode, rules);
            int total = rules.passiveBase + profile.modifier + adjustment;
            int margin = total - difficulty;
            TabletopOutcome outcome = TabletopCheckEngine.ResolveOutcome(margin, rules);
            return new TabletopPassiveCheckResult
            {
                checkId = checkId ?? string.Empty,
                baseValue = rules.passiveBase,
                modifier = profile.modifier,
                rollModeAdjustment = adjustment,
                total = total,
                difficulty = difficulty,
                margin = margin,
                outcome = outcome,
                isSuccess = outcome == TabletopOutcome.Success || outcome == TabletopOutcome.CriticalSuccess,
                isCritical = outcome == TabletopOutcome.CriticalSuccess,
                successProbability = TabletopCheckEngine.CalculateSuccessProbability(profile, difficulty, rules)
            };
        }
    }

}