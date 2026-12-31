using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>D250 团体检定中单个参与者的结果。</summary>
    [Serializable]
    public sealed class TabletopGroupCheckParticipantResult
    {
        public string participantId = string.Empty;
        public TabletopCheckResult check;
        public bool countsAsSuccess;
    }

    /// <summary>D250 团体检定结果：逐人独立掷骰并记录，按“至少半数成功”判定团体成败。</summary>
    [Serializable]
    public sealed class TabletopGroupCheckResult
    {
        public string checkId = string.Empty;
        public int difficulty;
        public int participantCount;
        public int successes;
        public int neededSuccesses;
        public double successProbability;
        public bool groupSucceeds;
        public bool allSucceeded;
        public List<TabletopGroupCheckParticipantResult> participants = new List<TabletopGroupCheckParticipantResult>();
    }

    /// <summary>
    /// D250 团体检定（参考 D&amp;D 团体检定：全队各掷一次、至少半数成功即团体成功）。
    /// 与 BG3 式“高魅力角色一人代过全队对话”不同，Myriad 保留每个成员的真实弱势；
    /// 但每个成员结果与判定阈值都公开可审计（参与者 id、逐人 outcome、neededSuccesses），
    /// 且失败不是简单清零：调用方可读取 successes/neededSuccesses 做部分后果。
    /// </summary>
    public static class TabletopGroupCheck
    {
        /// <summary>D&amp;D 规则：至少半数（向上取整）成功；单人团等同一次单项检定。</summary>
        public static int NeededSuccesses(int participantCount)
        {
            if (participantCount <= 0) return 0;
            return (participantCount + 1) / 2;
        }

        /// <summary>计算团体成功的精确概率：假设各成员骰点独立，按二项分布卷积逐人成功率（顺序无关）。</summary>
        public static double ComputeSuccessProbability(IList<TabletopCheckProfile> profiles, int difficulty, TabletopCheckRules rules)
        {
            if (profiles == null || profiles.Count == 0) return 0.0;
            rules = rules ?? TabletopCheckRules.CreateDefault();
            int n = profiles.Count;
            int needed = NeededSuccesses(n);
            double[] passed = new double[n + 1];
            passed[0] = 1.0;
            for (int i = 0; i < n; i++)
            {
                double p = profiles[i] != null
                    ? TabletopCheckEngine.CalculateSuccessProbability(profiles[i], difficulty, rules) : 0.0;
                for (int k = i + 1; k >= 1; k--)
                {
                    passed[k] = passed[k] * (1.0 - p) + passed[k - 1] * p;
                }
                passed[0] = passed[0] * (1.0 - p);
            }
            double total = 0.0;
            for (int k = needed; k <= n; k++) total += passed[k];
            return total;
        }

        public static TabletopGroupCheckResult Resolve(IList<TabletopCheckProfile> profiles, IList<string> participantIds,
            int difficulty, Random rng, TabletopCheckRules rules, string checkId = "")
        {
            if (profiles == null) throw new ArgumentNullException(nameof(profiles));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            rules = rules ?? TabletopCheckRules.CreateDefault();
            int n = profiles.Count;
            var result = new TabletopGroupCheckResult
            {
                checkId = checkId ?? string.Empty,
                difficulty = difficulty,
                participantCount = n,
                neededSuccesses = NeededSuccesses(n),
                successProbability = ComputeSuccessProbability(profiles, difficulty, rules)
            };
            int successes = 0;
            for (int i = 0; i < n; i++)
            {
                TabletopCheckProfile profile = profiles[i];
                if (profile == null) throw new ArgumentException("group check participant profile is null", nameof(profiles));
                string pid = participantIds != null && i < participantIds.Count ? participantIds[i] : i.ToString();
                TabletopCheckResult check = TabletopCheckEngine.Resolve(profile, difficulty, rng, rules, pid);
                bool counts = check.isSuccess;
                if (counts) successes++;
                result.participants.Add(new TabletopGroupCheckParticipantResult
                {
                    participantId = pid ?? string.Empty,
                    check = check,
                    countsAsSuccess = counts
                });
            }
            result.successes = successes;
            result.groupSucceeds = n > 0 && successes >= result.neededSuccesses;
            result.allSucceeded = n > 0 && successes == n;
            return result;
        }
    }
}
