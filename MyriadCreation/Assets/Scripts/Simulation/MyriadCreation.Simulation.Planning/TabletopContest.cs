using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>参与拼点的角色/势力侧输入；一个 contestant 可以是一方角色，也可以是同侧多人的合并修正。</summary>
    [Serializable]
    public sealed class TabletopContestant
    {
        public string contestantId = string.Empty;
        public string label = string.Empty;
        public TabletopCheckProfile profile;

        public TabletopContestant()
        {
        }

        public TabletopContestant(string contestantId, string label, TabletopCheckProfile profile)
        {
            this.contestantId = contestantId ?? string.Empty;
            this.label = label ?? string.Empty;
            this.profile = profile;
        }
    }

    [Serializable]
    public sealed class TabletopContestantRoll
    {
        public string contestantId = string.Empty;
        public string label = string.Empty;
        public int roll;
        public int modifier;
        public int total;
    }

    [Serializable]
    public sealed class TabletopContestRound
    {
        public int attemptIndex;
        public List<TabletopContestantRoll> rolls = new List<TabletopContestantRoll>();
        public List<string> tiedContestantIds = new List<string>();
        public string winnerContestantId = string.Empty;
        public bool resolved;
        public bool fallbackTieBreak;
    }

    /// <summary>拼点概率：单轮严格胜率、单轮平局率、平局重掷后的归一胜率、以及多局系列赛胜率。</summary>
    [Serializable]
    public sealed class TabletopContestProbabilityResult
    {
        public List<double> roundWinProbabilities = new List<double>();
        public List<double> normalizedRoundWinProbabilities = new List<double>();
        public double tieProbability;
        public List<double> seriesWinProbabilities = new List<double>();
        public int winsNeeded = 1;
    }

    [Serializable]
    public sealed class TabletopContestResult
    {
        public string contestId = string.Empty;
        public int winsNeeded = 1;
        public int resolvedRounds;
        public bool isTie;
        public string winnerContestantId = string.Empty;
        public List<string> contestantIds = new List<string>();
        public List<string> winnerContestantIds = new List<string>();
        public List<TabletopContestRound> rounds = new List<TabletopContestRound>();
        public double tieProbability;
        public List<double> roundWinProbabilities = new List<double>();
        public List<double> seriesWinProbabilities = new List<double>();
        public string summary = string.Empty;
    }

    /// <summary>
    /// 通用角色拼点：支持 2 人到多人的单轮对抗，以及先赢 N 局获胜的多局系列赛。
    /// 平局按整轮重掷；概率与实战共用同一套点数分布，不引入额外隐藏修正。
    /// </summary>
    public static class TabletopContestEngine
    {
        private const int MaxAttempts = 256;

        public static TabletopContestProbabilityResult CalculateProbabilities(IReadOnlyList<TabletopContestant> contestants, int winsNeeded = 1)
        {
            Validate(contestants);
            int count = contestants.Count;
            var result = new TabletopContestProbabilityResult
            {
                winsNeeded = Math.Max(1, winsNeeded)
            };
            if (count == 0) return result;

            TabletopDistribution[] distributions = new TabletopDistribution[count];
            int[] modifiers = new int[count];
            for (int i = 0; i < count; i++)
            {
                TabletopCheckProfile profile = EnsureProfile(contestants[i]);
                distributions[i] = profile.distribution;
                modifiers[i] = profile.modifier;
            }

            double sumWin = 0.0;
            for (int i = 0; i < count; i++)
            {
                double win = 0.0;
                foreach (TabletopPointProbability point in distributions[i].points)
                {
                    int total = point.value + modifiers[i];
                    double othersBelow = 1.0;
                    for (int j = 0; j < count; j++)
                    {
                        if (j == i) continue;
                        othersBelow *= distributions[j].ProbabilityBelow(total - modifiers[j]);
                    }
                    win += point.probability * othersBelow;
                }
                result.roundWinProbabilities.Add(win);
                sumWin += win;
            }

            double tie = 1.0 - sumWin;
            if (tie < 0.0) tie = 0.0;
            if (tie > 1.0) tie = 1.0;
            result.tieProbability = tie;

            double nonTie = Math.Max(1e-12, 1.0 - tie);
            for (int i = 0; i < count; i++)
            {
                result.normalizedRoundWinProbabilities.Add(result.roundWinProbabilities[i] / nonTie);
            }

            result.seriesWinProbabilities = CalculateSeriesFromRoundProbabilities(result.normalizedRoundWinProbabilities, result.winsNeeded);
            return result;
        }

        private static List<double> CalculateSeriesFromRoundProbabilities(List<double> normalizedWinProbabilities, int winsNeeded)
        {
            int count = normalizedWinProbabilities.Count;
            var result = new List<double>(count);
            for (int i = 0; i < count; i++) result.Add(0.0);
            if (count == 0) return result;
            if (count == 1)
            {
                result[0] = 1.0;
                return result;
            }

            // 精确状态 DP：状态数 = winsNeeded^count；常规 2–4 方、先胜 2–3 局远低于上限。
            long stateCount = 1;
            int radix = Math.Max(1, winsNeeded) + 1;
            bool tooLarge = false;
            for (int i = 0; i < count; i++)
            {
                stateCount *= radix;
                if (stateCount > 200000)
                {
                    tooLarge = true;
                    break;
                }
            }
            if (tooLarge)
            {
                // 防守性回退：仅用于异常多参与者/超长系列赛，不在常规规划流程触发。
                for (int i = 0; i < count; i++) result[i] = normalizedWinProbabilities[i];
                return result;
            }

            var memo = new Dictionary<long, double[]>();
            int[] wins = new int[count];
            double[] solved = SolveSeriesState(0, wins, winsNeeded, normalizedWinProbabilities, memo);
            return new List<double>(solved);
        }

        private static double[] SolveSeriesState(long code, int[] wins, int winsNeeded, List<double> probabilities, Dictionary<long, double[]> memo)
        {
            if (memo.TryGetValue(code, out double[] cached)) return cached;
            int count = wins.Length;
            for (int i = 0; i < count; i++)
            {
                if (wins[i] >= winsNeeded)
                {
                    var terminal = new double[count];
                    terminal[i] = 1.0;
                    memo[code] = terminal;
                    return terminal;
                }
            }
            var acc = new double[count];
            long basePower = 1;
            int radix = winsNeeded + 1;
            for (int i = 0; i < count; i++)
            {
                double p = probabilities[i];
                if (p > 0.0)
                {
                    wins[i]++;
                    double[] child = SolveSeriesState(code + basePower, wins, winsNeeded, probabilities, memo);
                    wins[i]--;
                    for (int k = 0; k < count; k++) acc[k] += p * child[k];
                }
                basePower *= radix;
            }
            memo[code] = acc;
            return acc;
        }

        public static TabletopContestResult Resolve(IReadOnlyList<TabletopContestant> contestants, int winsNeeded,
            Random rng, string contestId = "")
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            Validate(contestants);
            winsNeeded = Math.Max(1, winsNeeded);
            TabletopContestProbabilityResult probabilities = CalculateProbabilities(contestants, winsNeeded);
            var result = new TabletopContestResult
            {
                contestId = contestId ?? string.Empty,
                winsNeeded = winsNeeded,
                tieProbability = probabilities.tieProbability,
                roundWinProbabilities = new List<double>(probabilities.roundWinProbabilities),
                seriesWinProbabilities = new List<double>(probabilities.seriesWinProbabilities)
            };
            int count = contestants.Count;
            for (int i = 0; i < count; i++)
            {
                result.contestantIds.Add(contestants[i].contestantId ?? string.Empty);
            }
            if (count == 0) return result;
            if (count == 1)
            {
                result.winnerContestantId = contestants[0].contestantId ?? string.Empty;
                result.winnerContestantIds.Add(result.winnerContestantId);
                result.summary = result.winnerContestantId + " (only contestant)";
                return result;
            }

            int[] wins = new int[count];
            int resolvedRounds = 0;
            int attempts = 0;
            while (resolvedRounds < int.MaxValue && attempts < MaxAttempts * Math.Max(1, winsNeeded))
            {
                attempts++;
                var round = new TabletopContestRound { attemptIndex = attempts };
                int max = int.MinValue;
                var maxIndices = new List<int>(count);
                for (int i = 0; i < count; i++)
                {
                    TabletopCheckProfile profile = EnsureProfile(contestants[i]);
                    int roll = profile.dice.Roll(rng);
                    int total = roll + profile.modifier;
                    round.rolls.Add(new TabletopContestantRoll
                    {
                        contestantId = contestants[i].contestantId ?? string.Empty,
                        label = contestants[i].label ?? string.Empty,
                        roll = roll,
                        modifier = profile.modifier,
                        total = total
                    });
                    if (total > max)
                    {
                        max = total;
                        maxIndices.Clear();
                        maxIndices.Add(i);
                    }
                    else if (total == max)
                    {
                        maxIndices.Add(i);
                    }
                }

                if (maxIndices.Count > 1)
                {
                    for (int i = 0; i < maxIndices.Count; i++)
                    {
                        round.tiedContestantIds.Add(contestants[maxIndices[i]].contestantId ?? string.Empty);
                    }
                    result.rounds.Add(round);
                    // 平局按整轮重掷，概率计算与实战保持一致。
                    if (attempts >= MaxAttempts * Math.Max(1, winsNeeded))
                    {
                        // 极端情况下避免死循环：用确定性首位破平，并显式标记。
                        round.resolved = true;
                        round.fallbackTieBreak = true;
                        round.winnerContestantId = contestants[maxIndices[0]].contestantId ?? string.Empty;
                        wins[maxIndices[0]]++;
                        resolvedRounds++;
                        if (wins[maxIndices[0]] >= winsNeeded) break;
                    }
                    continue;
                }

                int winnerIndex = maxIndices[0];
                wins[winnerIndex]++;
                resolvedRounds++;
                round.resolved = true;
                round.winnerContestantId = contestants[winnerIndex].contestantId ?? string.Empty;
                result.rounds.Add(round);
                if (wins[winnerIndex] >= winsNeeded) break;
            }

            int champion = 0;
            for (int i = 1; i < count; i++)
            {
                if (wins[i] > wins[champion]) champion = i;
            }
            result.resolvedRounds = resolvedRounds;
            result.winnerContestantId = contestants[champion].contestantId ?? string.Empty;
            result.winnerContestantIds.Add(result.winnerContestantId);
            result.summary = result.winnerContestantId + " wins " + wins[champion] + "/" + winsNeeded
                + " in " + resolvedRounds + " resolved round(s)";
            return result;
        }

        private static void Validate(IReadOnlyList<TabletopContestant> contestants)
        {
            if (contestants == null) throw new ArgumentNullException(nameof(contestants));
            var seen = new HashSet<string>();
            for (int i = 0; i < contestants.Count; i++)
            {
                if (contestants[i] == null) throw new ArgumentException("contestants contains null entry", nameof(contestants));
                if (contestants[i].profile == null) throw new ArgumentException("contestant profile is null", nameof(contestants));
                string id = contestants[i].contestantId ?? string.Empty;
                if (!seen.Add(id)) throw new ArgumentException("duplicate contestantId: " + id, nameof(contestants));
            }
        }

        private static TabletopCheckProfile EnsureProfile(TabletopContestant contestant)
        {
            TabletopCheckProfile profile = contestant.profile;
            if (profile.distribution == null) profile.distribution = profile.dice.BuildDistribution();
            return profile;
        }
    }
}