using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Events
{
    /// <summary>
    /// D244 事件候选显著性策略：只调节“同类事件短时间重复出现”的抽取权重，不改变事件条件、冷却或历史因果。
    /// 重复来自已结算历史（窗口内）与当前待决队列中的同分类事件；无分类事件不参与衰减。
    /// </summary>
    [Serializable]
    public sealed class EventSaliencePolicy
    {
        /// <summary>同分类历史回溯窗口（天）；0 表示不按历史衰减。</summary>
        public int repeatWindowDays = 180;
        /// <summary>每一条同分类历史/待决记录降低的权重百分比。</summary>
        public int repeatDampenPercentPerEntry = 20;
        /// <summary>同类衰减上限，避免候选被压到 0 后永远无法再出现。</summary>
        public int maxRepeatDampenPercent = 60;
        /// <summary>生效权重下限：基础权重为正的候选至少保留 1。</summary>
        public int minimumEffectiveWeight = 1;

        public EventSaliencePolicy Clone()
        {
            return new EventSaliencePolicy
            {
                repeatWindowDays = repeatWindowDays,
                repeatDampenPercentPerEntry = repeatDampenPercentPerEntry,
                maxRepeatDampenPercent = maxRepeatDampenPercent,
                minimumEffectiveWeight = minimumEffectiveWeight
            };
        }

        public void CopyFrom(EventSaliencePolicy other)
        {
            if (other == null) return;
            repeatWindowDays = other.repeatWindowDays;
            repeatDampenPercentPerEntry = other.repeatDampenPercentPerEntry;
            maxRepeatDampenPercent = other.maxRepeatDampenPercent;
            minimumEffectiveWeight = other.minimumEffectiveWeight;
        }

        /// <summary>校验策略字段范围；用于目录加载坏配置告警并保留默认策略。</summary>
        public bool Validate(out string error)
        {
            error = string.Empty;
            if (repeatWindowDays < 0) { error = "repeatWindowDays 不能为负"; return false; }
            if (repeatDampenPercentPerEntry < 0) { error = "repeatDampenPercentPerEntry 不能为负"; return false; }
            if (maxRepeatDampenPercent < 0 || maxRepeatDampenPercent > 90)
            {
                error = "maxRepeatDampenPercent 必须在 0..90";
                return false;
            }
            if (minimumEffectiveWeight < 0) { error = "minimumEffectiveWeight 不能为负"; return false; }
            return true;
        }
    }

    /// <summary>候选事件的输入（只含抽取需要的字段，便于世界层与验证器独立使用）。</summary>
    public sealed class EventCandidateInput
    {
        public string eventId = string.Empty;
        public string category = string.Empty;
        public int baseWeight;
        public int priority;
    }

    /// <summary>某分类的事件近期与待决数量。</summary>
    public sealed class EventCategoryRecency
    {
        public string category = string.Empty;
        public int recentCount;
        public int pendingCount;
    }

    /// <summary>单个候选的显著性评分明细，用于解释“为什么抽中它/为什么权重变低”。</summary>
    public sealed class EventCandidateScore
    {
        public int candidateIndex;
        public string eventId = string.Empty;
        public string category = string.Empty;
        public int baseWeight;
        public int priority;
        public int recentSameCategoryCount;
        public int pendingSameCategoryCount;
        public int dampenPercent;
        public int effectiveWeight;
        public bool selected;
        public string explanation = string.Empty;
    }

    public sealed class EventSelectionResult
    {
        public bool hasSelection;
        public int selectedIndex = -1;
        public string selectedEventId = string.Empty;
        public int totalEffectiveWeight;
        public int roll;
        public List<EventCandidateScore> scores = new List<EventCandidateScore>();
    }

    /// <summary>
    /// 确定性加权抽取：先按最近同分类历史与待决同分类数量计算有效率，再用外部传入的 roll（[0,total)）选取。
    /// 同输入同 roll 必得同结果；roll 越界时不选中任何候选。
    /// </summary>
    public static class EventCandidateSelector
    {
        public static int ComputeEffectiveWeight(int baseWeight, int recentSameCategoryCount, int pendingSameCategoryCount,
            EventSaliencePolicy policy, out int dampenPercent)
        {
            if (baseWeight <= 0)
            {
                dampenPercent = 0;
                return 0;
            }
            int perEntry = policy != null ? Math.Max(0, policy.repeatDampenPercentPerEntry) : 0;
            int maxDampen = policy != null ? Math.Max(0, Math.Min(90, policy.maxRepeatDampenPercent)) : 0;
            int minWeight = policy != null ? Math.Max(0, policy.minimumEffectiveWeight) : 0;
            long entries = Math.Max(0, recentSameCategoryCount) + (long)Math.Max(0, pendingSameCategoryCount);
            long raw = entries * perEntry;
            dampenPercent = (int)Math.Min(maxDampen, raw);
            long scaled = baseWeight * (long)(100 - dampenPercent);
            long effective = scaled / 100;
            if (effective < minWeight) effective = minWeight;
            return effective > int.MaxValue ? int.MaxValue : (int)effective;
        }

        public static List<EventCandidateScore> Score(IList<EventCandidateInput> candidates, IList<EventCategoryRecency> recency,
            EventSaliencePolicy policy)
        {
            List<EventCandidateScore> scores = new List<EventCandidateScore>();
            if (candidates == null) return scores;
            Dictionary<string, EventCategoryRecency> byCategory = new Dictionary<string, EventCategoryRecency>(StringComparer.Ordinal);
            if (recency != null)
            {
                for (int i = 0; i < recency.Count; i++)
                {
                    EventCategoryRecency entry = recency[i];
                    if (entry == null || string.IsNullOrWhiteSpace(entry.category)) continue;
                    if (!byCategory.TryGetValue(entry.category, out EventCategoryRecency merged))
                    {
                        merged = new EventCategoryRecency { category = entry.category };
                        byCategory[entry.category] = merged;
                    }
                    merged.recentCount += Math.Max(0, entry.recentCount);
                    merged.pendingCount += Math.Max(0, entry.pendingCount);
                }
            }
            for (int i = 0; i < candidates.Count; i++)
            {
                EventCandidateInput candidate = candidates[i];
                if (candidate == null) continue;
                bool hasCategory = !string.IsNullOrWhiteSpace(candidate.category);
                int recentCount = 0;
                int pendingCount = 0;
                if (hasCategory && byCategory.TryGetValue(candidate.category, out EventCategoryRecency counts))
                {
                    recentCount = counts.recentCount;
                    pendingCount = counts.pendingCount;
                }
                int dampen;
                int effective = ComputeEffectiveWeight(candidate.baseWeight, recentCount, pendingCount, policy, out dampen);
                if (!hasCategory) dampen = 0;
                string explanation;
                if (candidate.baseWeight <= 0)
                    explanation = "baseWeight<=0，不进入抽取";
                else if (!hasCategory)
                    explanation = "无分类，不做同类衰减；effective=" + effective;
                else
                    explanation = "base=" + candidate.baseWeight + "，近窗口同类=" + recentCount + "，待决同类=" + pendingCount
                        + "，衰减=" + dampen + "%，effective=" + effective;
                scores.Add(new EventCandidateScore
                {
                    candidateIndex = i,
                    eventId = candidate.eventId ?? string.Empty,
                    category = candidate.category ?? string.Empty,
                    baseWeight = candidate.baseWeight,
                    priority = candidate.priority,
                    recentSameCategoryCount = recentCount,
                    pendingSameCategoryCount = pendingCount,
                    dampenPercent = dampen,
                    effectiveWeight = effective,
                    selected = false,
                    explanation = explanation
                });
            }
            return scores;
        }

        public static int TotalWeight(IList<EventCandidateScore> scores)
        {
            if (scores == null) return 0;
            long total = 0;
            for (int i = 0; i < scores.Count; i++)
            {
                EventCandidateScore score = scores[i];
                if (score != null && score.effectiveWeight > 0) total += score.effectiveWeight;
                if (total > int.MaxValue) return int.MaxValue;
            }
            return (int)total;
        }

        public static EventCandidateScore Pick(IList<EventCandidateScore> scores, int roll)
        {
            if (scores == null) return null;
            for (int i = 0; i < scores.Count; i++)
            {
                if (scores[i] != null) scores[i].selected = false;
            }
            int total = TotalWeight(scores);
            if (total <= 0 || roll < 0 || roll >= total) return null;
            int cursor = 0;
            for (int i = 0; i < scores.Count; i++)
            {
                EventCandidateScore score = scores[i];
                if (score == null || score.effectiveWeight <= 0) continue;
                cursor += score.effectiveWeight;
                if (roll < cursor)
                {
                    score.selected = true;
                    return score;
                }
            }
            return null;
        }

        public static EventSelectionResult Select(IList<EventCandidateInput> candidates, IList<EventCategoryRecency> recency,
            EventSaliencePolicy policy, int roll)
        {
            EventSelectionResult result = new EventSelectionResult
            {
                roll = roll,
                scores = Score(candidates, recency, policy)
            };
            result.totalEffectiveWeight = TotalWeight(result.scores);
            EventCandidateScore picked = Pick(result.scores, roll);
            if (picked != null)
            {
                result.hasSelection = true;
                result.selectedIndex = picked.candidateIndex;
                result.selectedEventId = picked.eventId;
            }
            return result;
        }
    }
}
