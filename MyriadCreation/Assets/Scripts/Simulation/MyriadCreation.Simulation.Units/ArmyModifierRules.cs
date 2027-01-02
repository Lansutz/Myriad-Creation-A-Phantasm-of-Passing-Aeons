using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Simulation.Units
{
    /// <summary>D262：临时军况的运行时状态（剩余天数，逐日递减，到期移除）。</summary>
    [Serializable]
    public sealed class ArmyModifierState
    {
        public string modifierId = "";

        public int remainingDays;
    }

    /// <summary>
    /// D263 军务修正纯规则（在 D262 基础上修正地形概念）：
    /// - 地形类别只来自 TerrainCategory（92 群系→9 类别的映射 + 河流/水域水文覆盖），不再有 Fortress 地形；
    /// - 设防/攻城是独立的 ArmyModifierContext.Fortified 作战情境（buildingLevels[3]&gt;0），
    ///   攻坚专精/攻坚准备只在设防情境生效，野外零效果（没有“离开要塞的惩罚”）；
    /// - 常设教范：槽 3（≤1 地形专精 + ≤1 攻坚专精 + 通用教范）；临时军况：槽 8（≤1 地形适应；
    ///   攻坚准备不占地形适应槽，但受总槽约束），同 id 刷新取 max，不叠层，逐日到期；
    /// - 三项加算后逐项钳制 ±40%（乘区 0.60..1.40），与 D259 文化层、D260 质量层正交相乘；
    /// - 不细化到团/营：仍挂整支军队的人口块编制。
    /// </summary>
    public static class ArmyModifierRules
    {
        /// <summary>常设教范槽上限（含地形专精与攻坚专精）。</summary>
        public const int MaxDoctrines = 3;

        /// <summary>地形专精槽上限（IsTerrainSpecialization）。</summary>
        public const int MaxSpecializations = 1;

        /// <summary>攻坚专精槽上限（IsFortificationSpecialization；与地形专精分槽，但都占 3 个教范槽之一）。</summary>
        public const int MaxFortificationSpecializations = 1;

        /// <summary>同时生效的临时军况上限（刷新已有项不占新槽）。</summary>
        public const int MaxConditions = 8;

        /// <summary>临时地形适应槽上限（IsTerrainAdaptation）；攻坚准备不是地形适应，不占该槽。</summary>
        public const int MaxTerrainAdaptations = 1;

        /// <summary>战力加算合计的钳制上限（±40%，乘区 0.60..1.40）。</summary>
        public const float PowerBonusCap = 0.40f;

        /// <summary>行军速度加算合计的钳制上限（±40%，乘区 0.60..1.40）。</summary>
        public const float SpeedBonusCap = 0.40f;

        /// <summary>补给消耗变化的钳制上限（±40%，乘区 0.60..1.40）。</summary>
        public const float SupplyDeltaCap = 0.40f;

        /// <summary>查找指定地形类别的常设地形专精 id；没有则返回空串。</summary>
        public static string GetTerrainSpecializationId(GameEnums.TerrainCategory terrain)
        {
            foreach (KeyValuePair<string, ArmyModifierDef> pair in ArmyModifierCatalog.All)
            {
                if (pair.Value.IsTerrainSpecialization && pair.Value.Terrain == (int)terrain)
                {
                    return pair.Key;
                }
            }
            return "";
        }

        /// <summary>查找指定地形类别的临时地形适应 id；没有则返回空串。</summary>
        public static string GetTerrainAdaptationId(GameEnums.TerrainCategory terrain)
        {
            foreach (KeyValuePair<string, ArmyModifierDef> pair in ArmyModifierCatalog.All)
            {
                if (pair.Value.IsTerrainAdaptation && pair.Value.Terrain == (int)terrain)
                {
                    return pair.Key;
                }
            }
            return "";
        }

        /// <summary>查找设防/攻城情境的常设攻坚专精 id（当前为 siege_specialist）。</summary>
        public static string GetFortificationSpecializationId()
        {
            foreach (KeyValuePair<string, ArmyModifierDef> pair in ArmyModifierCatalog.All)
            {
                if (pair.Value.IsFortificationSpecialization)
                {
                    return pair.Key;
                }
            }
            return "";
        }

        /// <summary>槽位级检查：能否写入常设教范（不检查训练门槛/国库；事件可直接授予）。</summary>
        public static bool CanAddDoctrine(IList<string> doctrineIds, string modifierId, out string reason)
        {
            reason = "";
            if (doctrineIds == null)
            {
                reason = "教范列表为空";
                return false;
            }
            if (!ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def) || !def.Permanent)
            {
                reason = "不是常设教范";
                return false;
            }
            for (int i = 0; i < doctrineIds.Count; i++)
            {
                if (string.Equals(doctrineIds[i], modifierId, StringComparison.Ordinal))
                {
                    reason = "已拥有该教范";
                    return false;
                }
            }
            if (doctrineIds.Count >= MaxDoctrines)
            {
                reason = "教范槽已满";
                return false;
            }
            if (def.IsTerrainSpecialization)
            {
                int count = 0;
                for (int i = 0; i < doctrineIds.Count; i++)
                {
                    if (ArmyModifierCatalog.TryGet(doctrineIds[i], out ArmyModifierDef existing) && existing.IsTerrainSpecialization)
                    {
                        count++;
                    }
                }
                if (count >= MaxSpecializations)
                {
                    reason = "地形专精槽已满";
                    return false;
                }
            }
            if (def.IsFortificationSpecialization)
            {
                int count = 0;
                for (int i = 0; i < doctrineIds.Count; i++)
                {
                    if (ArmyModifierCatalog.TryGet(doctrineIds[i], out ArmyModifierDef existing) && existing.IsFortificationSpecialization)
                    {
                        count++;
                    }
                }
                if (count >= MaxFortificationSpecializations)
                {
                    reason = "攻坚专精槽已满";
                    return false;
                }
            }
            return true;
        }

        /// <summary>主动采用检查：槽位 + 军队训练度达到 MinTraining。</summary>
        public static bool CanAcquireDoctrine(IList<string> doctrineIds, float training, string modifierId, out string reason)
        {
            if (!CanAddDoctrine(doctrineIds, modifierId, out reason))
            {
                return false;
            }
            ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def);
            if (training + 0.0001f < def.MinTraining)
            {
                reason = "军队训练不足（需 " + Math.Ceiling(def.MinTraining).ToString("0") + "）";
                return false;
            }
            return true;
        }

        public static bool AddDoctrine(IList<string> doctrineIds, string modifierId, out string reason)
        {
            if (!CanAddDoctrine(doctrineIds, modifierId, out reason))
            {
                return false;
            }
            doctrineIds.Add(modifierId);
            return true;
        }

        public static bool RemoveDoctrine(IList<string> doctrineIds, string modifierId)
        {
            if (doctrineIds == null || string.IsNullOrEmpty(modifierId))
            {
                return false;
            }
            for (int i = 0; i < doctrineIds.Count; i++)
            {
                if (string.Equals(doctrineIds[i], modifierId, StringComparison.Ordinal))
                {
                    doctrineIds.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 检查能否施加临时军况：同一 id 已存在时允许“刷新/延长”，不占新槽；
        /// 新 id 受 MaxConditions 与 MaxTerrainAdaptations（仅地形适应）限制。
        /// </summary>
        public static bool CanAddCondition(IList<ArmyModifierState> active, string modifierId, out string reason)
        {
            reason = "";
            if (active == null)
            {
                reason = "军况列表为空";
                return false;
            }
            if (!ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def) || def.Permanent)
            {
                reason = "不是临时军况";
                return false;
            }
            for (int i = 0; i < active.Count; i++)
            {
                ArmyModifierState state = active[i];
                if (state != null && state.remainingDays > 0 && string.Equals(state.modifierId, modifierId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            int activeCount = 0;
            int adaptationCount = 0;
            for (int i = 0; i < active.Count; i++)
            {
                ArmyModifierState state = active[i];
                if (state == null || state.remainingDays <= 0)
                {
                    continue;
                }
                activeCount++;
                if (ArmyModifierCatalog.TryGet(state.modifierId, out ArmyModifierDef existing) && existing.IsTerrainAdaptation)
                {
                    adaptationCount++;
                }
            }
            if (activeCount >= MaxConditions)
            {
                reason = "军况槽已满";
                return false;
            }
            if (def.IsTerrainAdaptation && adaptationCount >= MaxTerrainAdaptations)
            {
                reason = "地形适应槽已满";
                return false;
            }
            return true;
        }

        /// <summary>
        /// 施加或刷新临时军况；durationDays ≤ 0 时用定义中的 defaultDurationDays。
        /// 刷新规则：已有同 id 时取 max(剩余天数, 新持续时间)，不叠加多层（避免无限叠乘）。
        /// </summary>
        public static bool ApplyCondition(IList<ArmyModifierState> active, string modifierId, int durationDays, out string reason)
        {
            if (!CanAddCondition(active, modifierId, out reason))
            {
                return false;
            }
            ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def);
            int duration = durationDays > 0 ? durationDays : def.DefaultDurationDays;
            if (duration <= 0)
            {
                reason = "缺少有效的持续时间";
                return false;
            }
            for (int i = 0; i < active.Count; i++)
            {
                ArmyModifierState state = active[i];
                if (state != null && string.Equals(state.modifierId, modifierId, StringComparison.Ordinal))
                {
                    state.remainingDays = Math.Max(state.remainingDays, duration);
                    return true;
                }
            }
            active.Add(new ArmyModifierState { modifierId = modifierId, remainingDays = duration });
            return true;
        }

        /// <summary>主动采购检查：可采购（TreasuryCost &gt; 0）+ 国库足够 + 槽位/刷新合法。</summary>
        public static bool CanAcquireCondition(IList<ArmyModifierState> active, float treasury, string modifierId, out string reason)
        {
            reason = "";
            if (!ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def))
            {
                reason = "未知军务修正";
                return false;
            }
            if (def.Permanent)
            {
                reason = "不是临时军况";
                return false;
            }
            if (def.TreasuryCost <= 0f)
            {
                reason = "该军况不可主动采购";
                return false;
            }
            if (treasury + 0.0001f < def.TreasuryCost)
            {
                reason = "国库不足";
                return false;
            }
            return CanAddCondition(active, modifierId, out reason);
        }

        public static bool RemoveCondition(IList<ArmyModifierState> active, string modifierId)
        {
            if (active == null || string.IsNullOrEmpty(modifierId))
            {
                return false;
            }
            bool removed = false;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i] != null && string.Equals(active[i].modifierId, modifierId, StringComparison.Ordinal))
                {
                    active.RemoveAt(i);
                    removed = true;
                }
            }
            return removed;
        }

        /// <summary>每日结算：所有临时军况 remainingDays-1，≤0 的移除；返回本日到期数量。</summary>
        public static int TickConditions(IList<ArmyModifierState> active)
        {
            return TickDay(active);
        }

        /// <summary>兼容别名：与 TickConditions 相同。</summary>
        public static int TickDay(IList<ArmyModifierState> active)
        {
            if (active == null)
            {
                return 0;
            }
            int expired = 0;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                ArmyModifierState state = active[i];
                if (state == null)
                {
                    active.RemoveAt(i);
                    continue;
                }
                state.remainingDays--;
                if (state.remainingDays <= 0)
                {
                    active.RemoveAt(i);
                    expired++;
                }
            }
            return expired;
        }

        /// <summary>野战情境汇总（兼容旧调用；攻坚类修正不生效）。</summary>
        public static void ResolveBonuses(IList<string> doctrineIds, IList<ArmyModifierState> active, GameEnums.TerrainCategory terrain,
            out float powerBonus, out float speedBonus, out float supplyConsumptionDelta)
        {
            ResolveBonuses(doctrineIds, active, terrain, GameEnums.ArmyModifierContext.Field,
                out powerBonus, out speedBonus, out supplyConsumptionDelta);
        }

        /// <summary>按地形类别 + 作战情境汇总本层三项加算并逐项钳制；未知/空 id 安全跳过。</summary>
        public static void ResolveBonuses(IList<string> doctrineIds, IList<ArmyModifierState> active, GameEnums.TerrainCategory terrain,
            GameEnums.ArmyModifierContext context, out float powerBonus, out float speedBonus, out float supplyConsumptionDelta)
        {
            float power = 0f;
            float speed = 0f;
            float supply = 0f;
            if (doctrineIds != null)
            {
                for (int i = 0; i < doctrineIds.Count; i++)
                {
                    if (ArmyModifierCatalog.TryGet(doctrineIds[i], out ArmyModifierDef def) && def.Permanent)
                    {
                        def.Resolve(terrain, context, out float p, out float s, out float c);
                        power += p;
                        speed += s;
                        supply += c;
                    }
                }
            }
            if (active != null)
            {
                for (int i = 0; i < active.Count; i++)
                {
                    ArmyModifierState state = active[i];
                    if (state == null || state.remainingDays <= 0)
                    {
                        continue;
                    }
                    if (ArmyModifierCatalog.TryGet(state.modifierId, out ArmyModifierDef def) && !def.Permanent)
                    {
                        def.Resolve(terrain, context, out float p, out float s, out float c);
                        power += p;
                        speed += s;
                        supply += c;
                    }
                }
            }
            powerBonus = Clamp(power, -PowerBonusCap, PowerBonusCap);
            speedBonus = Clamp(speed, -SpeedBonusCap, SpeedBonusCap);
            supplyConsumptionDelta = Clamp(supply, -SupplyDeltaCap, SupplyDeltaCap);
        }

        public static float GetPowerMultiplier(IList<string> doctrineIds, IList<ArmyModifierState> active, GameEnums.TerrainCategory terrain)
        {
            return GetPowerMultiplier(doctrineIds, active, terrain, GameEnums.ArmyModifierContext.Field);
        }

        public static float GetPowerMultiplier(IList<string> doctrineIds, IList<ArmyModifierState> active, GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context)
        {
            ResolveBonuses(doctrineIds, active, terrain, context, out float power, out _, out _);
            return 1f + power;
        }

        public static float GetSpeedMultiplier(IList<string> doctrineIds, IList<ArmyModifierState> active, GameEnums.TerrainCategory terrain)
        {
            return GetSpeedMultiplier(doctrineIds, active, terrain, GameEnums.ArmyModifierContext.Field);
        }

        public static float GetSpeedMultiplier(IList<string> doctrineIds, IList<ArmyModifierState> active, GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context)
        {
            ResolveBonuses(doctrineIds, active, terrain, context, out _, out float speed, out _);
            return 1f + speed;
        }

        public static float GetSupplyMultiplier(IList<string> doctrineIds, IList<ArmyModifierState> active, GameEnums.TerrainCategory terrain)
        {
            return GetSupplyMultiplier(doctrineIds, active, terrain, GameEnums.ArmyModifierContext.Field);
        }

        public static float GetSupplyMultiplier(IList<string> doctrineIds, IList<ArmyModifierState> active, GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context)
        {
            ResolveBonuses(doctrineIds, active, terrain, context, out _, out _, out float supply);
            return 1f + supply;
        }

        /// <summary>
        /// 确定性 AI/UI 评分（仅供按当前地形/情境给建议/排序；不是玩家强制规则）：
        /// 战力权重 1.0、速度 0.5、补给消耗变化按负 0.5 计（越省补给越好）。
        /// </summary>
        public static float ScoreModifier(ArmyModifierDef def, GameEnums.TerrainCategory terrain)
        {
            return ScoreModifier(def, terrain, GameEnums.ArmyModifierContext.Field);
        }

        public static float ScoreModifier(ArmyModifierDef def, GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context)
        {
            if (def == null)
            {
                return 0f;
            }
            def.Resolve(terrain, context, out float power, out float speed, out float supply);
            return power + speed * 0.5f - supply * 0.5f;
        }

        /// <summary>按地形/情境/训练度推荐一个未拥有的常设教范；无合格项返回空串。同分按 id 序数稳定决胜。</summary>
        public static string RecommendDoctrine(GameEnums.TerrainCategory terrain, float training, IList<string> ownedDoctrineIds)
        {
            return RecommendDoctrine(terrain, training, ownedDoctrineIds, GameEnums.ArmyModifierContext.Field);
        }

        public static string RecommendDoctrine(GameEnums.TerrainCategory terrain, float training, IList<string> ownedDoctrineIds, GameEnums.ArmyModifierContext context)
        {
            string bestId = "";
            float bestScore = 0f;
            foreach (KeyValuePair<string, ArmyModifierDef> pair in ArmyModifierCatalog.All)
            {
                ArmyModifierDef def = pair.Value;
                if (!def.Permanent || def.MinTraining > training + 0.0001f)
                {
                    continue;
                }
                if (def.IsContextSpecific && def.Context != (int)context)
                {
                    continue;
                }
                if (ownedDoctrineIds != null && Contains(ownedDoctrineIds, pair.Key))
                {
                    continue;
                }
                float score = ScoreModifier(def, terrain, context);
                if (bestId == "" || score > bestScore + 0.0001f || (Math.Abs(score - bestScore) <= 0.0001f && string.CompareOrdinal(pair.Key, bestId) < 0))
                {
                    bestId = pair.Key;
                    bestScore = score;
                }
            }
            return bestId;
        }

        /// <summary>按地形/情境/现有军况/国库推荐一个可主动采购的临时军况；无可选项返回空串。</summary>
        public static string RecommendCondition(GameEnums.TerrainCategory terrain, IList<ArmyModifierState> active, float treasury)
        {
            return RecommendCondition(terrain, active, treasury, GameEnums.ArmyModifierContext.Field);
        }

        public static string RecommendCondition(GameEnums.TerrainCategory terrain, IList<ArmyModifierState> active, float treasury, GameEnums.ArmyModifierContext context)
        {
            string bestId = "";
            float bestScore = 0f;
            foreach (KeyValuePair<string, ArmyModifierDef> pair in ArmyModifierCatalog.All)
            {
                ArmyModifierDef def = pair.Value;
                if (def.Permanent || def.TreasuryCost <= 0f)
                {
                    continue;
                }
                if (def.IsContextSpecific && def.Context != (int)context)
                {
                    continue;
                }
                if (!CanAcquireCondition(active, treasury, pair.Key, out _))
                {
                    continue;
                }
                float score = ScoreModifier(def, terrain, context);
                if (bestId == "" || score > bestScore + 0.0001f || (Math.Abs(score - bestScore) <= 0.0001f && string.CompareOrdinal(pair.Key, bestId) < 0))
                {
                    bestId = pair.Key;
                    bestScore = score;
                }
            }
            return bestId;
        }

        /// <summary>生成稳定的中文说明（短/长 tooltip 共用数据，避免界面文案与规则脱节）。</summary>
        public static string Describe(ArmyModifierDef def, GameEnums.TerrainCategory terrain)
        {
            return Describe(def, terrain, GameEnums.ArmyModifierContext.Field);
        }

        public static string Describe(ArmyModifierDef def, GameEnums.TerrainCategory terrain, GameEnums.ArmyModifierContext context)
        {
            if (def == null)
            {
                return "";
            }
            def.Resolve(terrain, context, out float power, out float speed, out float supply);
            string kind;
            if (def.Permanent)
            {
                if (def.IsTerrainSpecialization) kind = "常设教范·地形专精";
                else if (def.IsFortificationSpecialization) kind = "常设教范·攻坚专精";
                else kind = "常设教范";
            }
            else
            {
                if (def.IsTerrainAdaptation) kind = "临时军况·地形适应";
                else if (def.IsContextAdaptation) kind = "临时军况·攻坚准备";
                else kind = "临时军况";
            }
            string suffix = def.IsContextSpecific ? "（仅设防/攻城情境生效）" : "";
            return def.DisplayName + "（" + kind + "）" + suffix + " 战力" + SignedPercent(power) + " 速度" + SignedPercent(speed) + " 补给消耗" + SignedPercent(supply);
        }

        private static string SignedPercent(float value)
        {
            int pct = (int)Math.Round(value * 100f);
            return (pct >= 0 ? "+" : "") + pct.ToString() + "%";
        }

        private static bool Contains(IList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (string.Equals(ids[i], id, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }
    }
}
