using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>D253 角色状态输入（只取判定需要的字段，避免核心规则依赖完整 CharacterData）。</summary>
    [Serializable]
    public sealed class CharacterConditionRollSourceInput
    {
        public float health = 100f;
        public float stress = 0f;
    }

    /// <summary>
    /// D253 角色状态 → 优/劣势来源。阈值与适用属性显式可配置，纯函数、无隐藏修正：
    /// - 低健康（health ≤ lowHealthThreshold）只影响身体性检定（Prowess/Command），来源 id "condition_low_health"；
    /// - 高压力（stress ≥ highStressThreshold）只影响心智/社交性检定（Social/Charm/Management/Conspiracy/Scholarship），来源 id "condition_high_stress"；
    /// - Overall/Rule 等综合检定不自动追加（它们已平均各项属性，避免双重惩罚）；本批只产出劣势来源，不自动给优势。
    /// 参考 D&amp;D 5e 力竭“属性检定劣势”的单向惩罚思路，但按 Myriad 的属性语义拆成身体/心智两类，而非全体起罚；D254 起新检定用 12 项基本能力分组（Physique 受低健康、Mind+Diplomacy 受高压力），旧 TabletopAttribute 入口仅作兼容回退。
    /// </summary>
    [Serializable]
    public sealed class CharacterConditionRollSourcePolicy
    {
        public float lowHealthThreshold = 30f;
        public float highStressThreshold = 60f;

        public static CharacterConditionRollSourcePolicy CreateDefault()
        {
            return new CharacterConditionRollSourcePolicy();
        }

        public bool IsPhysicalAttribute(TabletopAttribute attribute)
        {
            return attribute == TabletopAttribute.Prowess || attribute == TabletopAttribute.Command;
        }

        /// <summary>D254：细化后的 12 项基本能力——Physique 组受低健康影响。</summary>
        public bool IsPhysicalBasicAbility(TabletopBasicAbility ability)
        {
            return TabletopBasicAbilityRules.GetGroup(ability) == TabletopAbilityGroup.Physique;
        }

        /// <summary>D254：Mind 与 Diplomacy 组受高压力影响；Perception 组不自动追加。</summary>
        public bool IsStrainedBasicAbility(TabletopBasicAbility ability)
        {
            TabletopAbilityGroup group = TabletopBasicAbilityRules.GetGroup(ability);
            return group == TabletopAbilityGroup.Mind || group == TabletopAbilityGroup.Diplomacy;
        }

        public bool IsStrainedAttribute(TabletopAttribute attribute)
        {
            return attribute == TabletopAttribute.Social || attribute == TabletopAttribute.Charm
                || attribute == TabletopAttribute.Management || attribute == TabletopAttribute.Conspiracy
                || attribute == TabletopAttribute.Scholarship;
        }
    }

    public static class CharacterConditionRollSources
    {
        public static List<TabletopRollModeSource> BuildSources(TabletopAttribute attribute, CharacterConditionRollSourceInput input,
            CharacterConditionRollSourcePolicy policy = null)
        {
            var sources = new List<TabletopRollModeSource>();
            if (input == null) return sources;
            policy = policy ?? CharacterConditionRollSourcePolicy.CreateDefault();
            if (policy.IsPhysicalAttribute(attribute) && input.health <= policy.lowHealthThreshold)
            {
                sources.Add(new TabletopRollModeSource { sourceId = "condition_low_health", mode = TabletopRollMode.Disadvantage });
            }
            if (policy.IsStrainedAttribute(attribute) && input.stress >= policy.highStressThreshold)
            {
                sources.Add(new TabletopRollModeSource { sourceId = "condition_high_stress", mode = TabletopRollMode.Disadvantage });
            }
            return sources;
        }

        /// <summary>D254：细化基本能力版本——低健康影响 Physique 组（力量/协调/耐力），高压力影响 Mind+Diplomacy 组（记忆/逻辑/灵感、辩才/洞察/魅力）。</summary>
        public static List<TabletopRollModeSource> BuildSources(TabletopBasicAbility ability, CharacterConditionRollSourceInput input,
            CharacterConditionRollSourcePolicy policy = null)
        {
            var sources = new List<TabletopRollModeSource>();
            if (input == null) return sources;
            policy = policy ?? CharacterConditionRollSourcePolicy.CreateDefault();
            if (policy.IsPhysicalBasicAbility(ability) && input.health <= policy.lowHealthThreshold)
            {
                sources.Add(new TabletopRollModeSource { sourceId = "condition_low_health", mode = TabletopRollMode.Disadvantage });
            }
            if (policy.IsStrainedBasicAbility(ability) && input.stress >= policy.highStressThreshold)
            {
                sources.Add(new TabletopRollModeSource { sourceId = "condition_high_stress", mode = TabletopRollMode.Disadvantage });
            }
            return sources;
        }

        public static TabletopRollModeResolution Resolve(TabletopBasicAbility ability, CharacterConditionRollSourceInput input,
            CharacterConditionRollSourcePolicy policy = null)
        {
            return TabletopRollModeRules.Resolve(BuildSources(ability, input, policy));
        }

        /// <summary>直接返回合并结论：同一次检定可同时有“低健康+高压力”多条劣势，经 D251 规则仍只算一条劣势。</summary>
        public static TabletopRollModeResolution Resolve(TabletopAttribute attribute, CharacterConditionRollSourceInput input,
            CharacterConditionRollSourcePolicy policy = null)
        {
            return TabletopRollModeRules.Resolve(BuildSources(attribute, input, policy));
        }
    }
}
