using System;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>
    /// TRPG 检定的可配置规则。默认值：1d20、属性以 50 为基准每 10 点 ±1、技能 0–100 每 10 点 +1、
    /// 总修正限制 [-10, 10]、优势差 ≥10 为大成功、差 ≤-5 为部分成功。
    /// 这些是通用检定规则，不绑定文明、头衔或具体兵种；需要改规则时改这里，而不是在各计划执行器里散落魔数。
    /// </summary>
    [Serializable]
    public sealed class TabletopCheckRules
    {
        public string defaultDice = "1d20";
        public int attributeBaseline = 50;
        public int attributeDivisor = 10;
        public int skillDivisor = 10;
        public int minModifier = -10;
        public int maxModifier = 10;
        public int criticalSuccessMargin = 10;
        public int partialSuccessMargin = 5;
        public int defaultContestWinsNeeded = 2;
        /// <summary>D250：被动检定基准值（D&amp;D 取 10 + 全部修正）；可由规则配置覆盖。</summary>
        public int passiveBase = 10;
        /// <summary>D250：优势/劣势对被动检定的固定调整（D&amp;D 为 ±5）。</summary>
        public int passiveAdvantageBonus = 5;

        public static TabletopCheckRules CreateDefault()
        {
            return new TabletopCheckRules();
        }

        public TabletopDiceExpression ResolveDefaultDice()
        {
            if (TabletopDiceExpression.TryParse(defaultDice, out TabletopDiceExpression expression))
            {
                return expression;
            }
            return new TabletopDiceExpression(1, 20, 0);
        }

        public int AttributeModifier(float effectiveAttribute)
        {
            if (attributeDivisor <= 0) return 0;
            double raw = (effectiveAttribute - attributeBaseline) / (double)attributeDivisor;
            int modifier = (int)Math.Floor(raw);
            return ClampModifier(modifier);
        }

        public int SkillModifier(float skillValue)
        {
            if (skillDivisor <= 0) return 0;
            double clamped = skillValue < 0f ? 0f : (skillValue > 100f ? 100f : skillValue);
            int modifier = (int)Math.Floor(clamped / (double)skillDivisor);
            return ClampModifier(modifier);
        }

        public int ClampModifier(int modifier)
        {
            if (modifier < minModifier) return minModifier;
            if (modifier > maxModifier) return maxModifier;
            return modifier;
        }
    }
}