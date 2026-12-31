using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>D247：优势/劣势（掷两次取高/取低）；Multiple advantages do not stack，与 D&D d20 优势同构但泛化到 NdM。</summary>
    public enum TabletopRollMode
    {
        Normal = 0,
        Advantage = 1,
        Disadvantage = 2
    }

    /// <summary>
    /// 通用 TRPG 骰点表达式（NdM+K，可选优势/劣势）。只描述“掷什么骰、加多少固定值”，
    /// 不绑定任何具体文明的规则；独立概率计算见 <see cref="BuildDistribution"/>。
    /// </summary>
    [Serializable]
    public struct TabletopDiceExpression
    {
        public int count;
        public int sides;
        public int bonus;
        public TabletopRollMode rollMode;

        public TabletopDiceExpression(int count, int sides, int bonus = 0, TabletopRollMode rollMode = TabletopRollMode.Normal)
        {
            this.count = count < 1 ? 1 : (count > 100 ? 100 : count);
            this.sides = sides < 2 ? 2 : (sides > 1000 ? 1000 : sides);
            this.bonus = bonus;
            this.rollMode = rollMode;
        }

        public string Text
        {
            get
            {
                string suffix = bonus == 0 ? string.Empty : (bonus > 0 ? "+" + bonus : bonus.ToString());
                string mode = rollMode == TabletopRollMode.Advantage ? " (优势)"
                    : rollMode == TabletopRollMode.Disadvantage ? " (劣势)" : string.Empty;
                return count + "d" + sides + suffix + mode;
            }
        }

        public static TabletopDiceExpression Parse(string text)
        {
            if (!TryParse(text, out TabletopDiceExpression expression))
            {
                throw new FormatException("无效的 TRPG 骰点表达式：" + (text ?? "<null>"));
            }
            return expression;
        }

        public static bool TryParse(string text, out TabletopDiceExpression expression)
        {
            expression = new TabletopDiceExpression(1, 20, 0);
            if (string.IsNullOrWhiteSpace(text)) return false;
            string value = text.Trim().ToLowerInvariant().Replace(" ", string.Empty);
            int dIndex = value.IndexOf('d');
            if (dIndex < 0 || value.IndexOf('d', dIndex + 1) >= 0) return false;
            string countPart = dIndex == 0 ? "1" : value.Substring(0, dIndex);
            string rest = value.Substring(dIndex + 1);
            int signIndex = -1;
            for (int i = 0; i < rest.Length; i++)
            {
                if (rest[i] == '+' || rest[i] == '-')
                {
                    signIndex = i;
                    break;
                }
            }
            string sidesPart = signIndex < 0 ? rest : rest.Substring(0, signIndex);
            string bonusPart = signIndex < 0 ? "0" : rest.Substring(signIndex).Replace("+", string.Empty);
            if (!int.TryParse(countPart, out int count) || !int.TryParse(sidesPart, out int sides) || !int.TryParse(bonusPart, out int bonus))
            {
                return false;
            }
            if (count < 1 || count > 100 || sides < 2 || sides > 1000) return false;
            expression = new TabletopDiceExpression(count, sides, bonus);
            return true;
        }

        public int Roll(Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (rollMode == TabletopRollMode.Normal)
            {
                return RollDiceSum(rng) + bonus;
            }
            int first = RollDiceSum(rng);
            int second = RollDiceSum(rng);
            int kept = rollMode == TabletopRollMode.Advantage ? Math.Max(first, second) : Math.Min(first, second);
            return kept + bonus;
        }

        private int RollDiceSum(Random rng)
        {
            int sum = 0;
            for (int i = 0; i < count; i++)
            {
                sum += rng.Next(1, sides + 1);
            }
            return sum;
        }

        /// <summary>逐点精确分布（double 概率）；点数范围小（最多 100×1000），不做近似。优势/劣势按两次独立掷取高/取低精确合并。</summary>
        public TabletopDistribution BuildDistribution()
        {
            var probabilities = new Dictionary<int, double> { { 0, 1.0 } };
            for (int die = 0; die < count; die++)
            {
                var next = new Dictionary<int, double>();
                foreach (KeyValuePair<int, double> point in probabilities)
                {
                    double share = point.Value / sides;
                    for (int face = 1; face <= sides; face++)
                    {
                        int total = point.Key + face;
                        next.TryGetValue(total, out double existing);
                        next[total] = existing + share;
                    }
                }
                probabilities = next;
            }
            if (rollMode != TabletopRollMode.Normal)
            {
                var combined = new Dictionary<int, double>();
                foreach (KeyValuePair<int, double> first in probabilities)
                {
                    foreach (KeyValuePair<int, double> second in probabilities)
                    {
                        int value = rollMode == TabletopRollMode.Advantage
                            ? Math.Max(first.Key, second.Key)
                            : Math.Min(first.Key, second.Key);
                        combined.TryGetValue(value, out double existing);
                        combined[value] = existing + first.Value * second.Value;
                    }
                }
                probabilities = combined;
            }

            var points = new List<TabletopPointProbability>(probabilities.Count);
            double mean = 0.0;
            int min = int.MaxValue;
            int max = int.MinValue;
            foreach (KeyValuePair<int, double> point in probabilities)
            {
                int shifted = point.Key + bonus;
                points.Add(new TabletopPointProbability(shifted, point.Value));
                mean += shifted * point.Value;
                if (shifted < min) min = shifted;
                if (shifted > max) max = shifted;
            }
            points.Sort((a, b) => a.value.CompareTo(b.value));
            return new TabletopDistribution(this, min, max, mean, points);
        }
    }

    /// <summary>单个点数及其概率。</summary>
    [Serializable]
    public struct TabletopPointProbability
    {
        public int value;
        public double probability;

        public TabletopPointProbability(int value, double probability)
        {
            this.value = value;
            this.probability = probability;
        }
    }

    /// <summary>骰点结果的离散精确分布；提供区间概率与累计概率。</summary>
    [Serializable]
    public sealed class TabletopDistribution
    {
        public TabletopDiceExpression dice;
        public int minTotal;
        public int maxTotal;
        public double mean;
        public List<TabletopPointProbability> points = new List<TabletopPointProbability>();

        public TabletopDistribution()
        {
        }

        public TabletopDistribution(TabletopDiceExpression dice, int minTotal, int maxTotal, double mean, List<TabletopPointProbability> points)
        {
            this.dice = dice;
            this.minTotal = minTotal;
            this.maxTotal = maxTotal;
            this.mean = mean;
            this.points = points ?? new List<TabletopPointProbability>();
        }

        public double ProbabilityOf(int total)
        {
            for (int i = 0; i < points.Count; i++)
            {
                if (points[i].value == total) return points[i].probability;
            }
            return 0.0;
        }

        public double ProbabilityBetween(int min, int max)
        {
            if (min > max) return 0.0;
            double sum = 0.0;
            for (int i = 0; i < points.Count; i++)
            {
                if (points[i].value >= min && points[i].value <= max) sum += points[i].probability;
            }
            return sum;
        }

        /// <summary>严格小于 total 的累计概率（用于拼点时计算对手低于某点数的概率）。</summary>
        public double ProbabilityBelow(int total)
        {
            double sum = 0.0;
            for (int i = 0; i < points.Count; i++)
            {
                if (points[i].value < total) sum += points[i].probability;
            }
            return sum;
        }
    }
}