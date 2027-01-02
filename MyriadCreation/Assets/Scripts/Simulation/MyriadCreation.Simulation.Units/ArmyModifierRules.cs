using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Enums;

namespace MyriadCreation.Simulation.Units
{
    /// <summary>D261：短期军队修正的运行时状态（剩余天数，逐日递减，到期移除）。</summary>
    [Serializable]
    public sealed class ArmyModifierState
    {
        public string modifierId = "";

        public int remainingDays;
    }

    /// <summary>
    /// D261 军队特质/修正纯规则：
    /// - 长期（永久）特质：`Army.traitIds`，代表军队的常设教范/专门兵种（如山地战专精），不随日流逝。
    /// - 短期修正：`Army.temporaryModifiers`，带 remainingDays，每日 -1，≤0 自动移除（如强行军、士气高涨、疫病）。
    /// - 两者都是“军队编制层”的集中修正，只作用于该军队；文化传统/气质（UnitCultureProfile）是“文化层”的
    ///   小幅全域加成，作用于该文化所有兵种——两层分开结算、不互相替代：
    ///       最终战力 ≈ 兵种/地形/克制（UnitCombatRules） × 文化乘区（UnitCultureProfile） × 军队特质/修正乘区（本类） × 军队状态。
    /// - 与 D260 质量层（UnitQualityRules，连续 training）也不同：质量是训练/经验分档，本类是制度/专门兵种/临时状态；
    ///   三轴互不写入对方字段，但相乘结算。
    /// - 不细化到团/营：`Army.unitCounts` 仍是人口块（100 人/块），特质挂在整支军队上；
    ///   需要“只有一部分是山地兵”时，拆分为不同军队，避免引入 per-regiment 实体与存档复杂度。
    /// </summary>
    public static class ArmyModifierRules
    {
        /// <summary>长期特质槽上限（含专门兵种）。</summary>
        public const int MaxPermanentTraits = 3;

        /// <summary>专门兵种特化槽上限（isSpecialization=true 的长期特质）。</summary>
        public const int MaxSpecializations = 1;

        /// <summary>同时生效的短期修正上限（刷新已有修正不占新槽）。</summary>
        public const int MaxTemporaryModifiers = 8;

        /// <summary>战力加算合计的钳制上限（±40%，乘区 0.60..1.40）。</summary>
        public const float PowerBonusCap = 0.40f;

        /// <summary>行军速度加算合计的钳制上限（±40%，乘区 0.60..1.40）。</summary>
        public const float SpeedBonusCap = 0.40f;

        /// <summary>补给消耗变化的钳制上限（±40%，乘区 0.60..1.40）。</summary>
        public const float SupplyDeltaCap = 0.40f;

        public static bool CanAddPermanent(IList<string> traitIds, string modifierId, out string reason)
        {
            reason = "";
            if (traitIds == null)
            {
                reason = "特质列表为空";
                return false;
            }
            if (!ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def) || !def.Permanent)
            {
                reason = "不是长期特质";
                return false;
            }
            for (int i = 0; i < traitIds.Count; i++)
            {
                if (string.Equals(traitIds[i], modifierId, StringComparison.Ordinal))
                {
                    reason = "已拥有该特质";
                    return false;
                }
            }
            if (traitIds.Count >= MaxPermanentTraits)
            {
                reason = "长期特质槽已满";
                return false;
            }
            if (def.IsSpecialization)
            {
                int specializationCount = 0;
                for (int i = 0; i < traitIds.Count; i++)
                {
                    if (ArmyModifierCatalog.TryGet(traitIds[i], out ArmyModifierDef existing) && existing.IsSpecialization)
                    {
                        specializationCount++;
                    }
                }
                if (specializationCount >= MaxSpecializations)
                {
                    reason = "专门兵种特化槽已满";
                    return false;
                }
            }
            return true;
        }

        public static bool AddPermanent(IList<string> traitIds, string modifierId, out string reason)
        {
            if (!CanAddPermanent(traitIds, modifierId, out reason))
            {
                return false;
            }
            traitIds.Add(modifierId);
            return true;
        }

        public static bool RemovePermanent(IList<string> traitIds, string modifierId)
        {
            if (traitIds == null || string.IsNullOrEmpty(modifierId))
            {
                return false;
            }
            for (int i = 0; i < traitIds.Count; i++)
            {
                if (string.Equals(traitIds[i], modifierId, StringComparison.Ordinal))
                {
                    traitIds.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 检查能否施加短期修正：同一 id 已存在时允许“刷新/延长”，不占新槽；新 id 受 MaxTemporaryModifiers 限制。
        /// </summary>
        public static bool CanAddTemporary(IList<ArmyModifierState> active, string modifierId, out string reason)
        {
            reason = "";
            if (active == null)
            {
                reason = "修正列表为空";
                return false;
            }
            if (!ArmyModifierCatalog.TryGet(modifierId, out ArmyModifierDef def) || def.Permanent)
            {
                reason = "不是短期修正";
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
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != null && active[i].remainingDays > 0)
                {
                    activeCount++;
                }
            }
            if (activeCount >= MaxTemporaryModifiers)
            {
                reason = "短期修正槽已满";
                return false;
            }
            return true;
        }

        /// <summary>
        /// 施加或刷新短期修正；durationDays ≤ 0 时用定义中的 defaultDurationDays。
        /// 刷新规则：已有同 id 时取 max(剩余天数, 新持续时间)，不叠加多层（避免无限叠乘）。
        /// </summary>
        public static bool ApplyTemporary(IList<ArmyModifierState> active, string modifierId, int durationDays, out string reason)
        {
            if (!CanAddTemporary(active, modifierId, out reason))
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

        public static bool RemoveTemporary(IList<ArmyModifierState> active, string modifierId)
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

        /// <summary>每日结算：所有短期修正 remainingDays-1，≤0 的移除；返回本日到期数量。</summary>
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

        /// <summary>
        /// 汇总本层三项加算并逐项钳制；长期特质（traitIds）与生效中的短期修正（remainingDays>0）相加。
        /// 未知/空 id 安全跳过。
        /// </summary>
        public static void ResolveBonuses(IList<string> traitIds, IList<ArmyModifierState> active, GameEnums.TerrainTacticType terrain,
            out float powerBonus, out float speedBonus, out float supplyConsumptionDelta)
        {
            float power = 0f;
            float speed = 0f;
            float supply = 0f;
            if (traitIds != null)
            {
                for (int i = 0; i < traitIds.Count; i++)
                {
                    if (ArmyModifierCatalog.TryGet(traitIds[i], out ArmyModifierDef def) && def.Permanent)
                    {
                        def.Resolve(terrain, out float p, out float s, out float c);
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
                        def.Resolve(terrain, out float p, out float s, out float c);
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

        public static float GetPowerMultiplier(IList<string> traitIds, IList<ArmyModifierState> active, GameEnums.TerrainTacticType terrain)
        {
            ResolveBonuses(traitIds, active, terrain, out float power, out _, out _);
            return 1f + power;
        }

        public static float GetSpeedMultiplier(IList<string> traitIds, IList<ArmyModifierState> active, GameEnums.TerrainTacticType terrain)
        {
            ResolveBonuses(traitIds, active, terrain, out _, out float speed, out _);
            return 1f + speed;
        }

        public static float GetSupplyMultiplier(IList<string> traitIds, IList<ArmyModifierState> active, GameEnums.TerrainTacticType terrain)
        {
            ResolveBonuses(traitIds, active, terrain, out _, out _, out float supply);
            return 1f + supply;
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
