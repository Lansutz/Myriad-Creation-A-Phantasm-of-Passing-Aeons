using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>
    /// D254：M3 细化后的 12 项基本能力（顺序与 BasicAbilities 字段一致），是 TRPG 属性检定的最新属性层。
    /// 旧 TabletopAttribute（专长/综合层）保留用于既有事件与规划 JSON 的数值兼容（0..9 不重排）。
    /// </summary>
    public enum TabletopBasicAbility
    {
        Strength = 0,
        Coordination = 1,
        Endurance = 2,
        Memory = 3,
        Logic = 4,
        Inspiration = 5,
        Eloquence = 6,
        Insight = 7,
        Charisma = 8,
        Observation = 9,
        Intuition = 10,
        Reaction = 11
    }

    /// <summary>四组基本能力（与 BasicAbilities 的 Physique/Mind/Diplomacy/Perception 四个合成值一致）。</summary>
    public enum TabletopAbilityGroup
    {
        Physique = 0,
        Mind = 1,
        Diplomacy = 2,
        Perception = 3
    }

    public static class TabletopBasicAbilityRules
    {
        public static float GetValue(BasicAbilities abilities, TabletopBasicAbility ability)
        {
            if (abilities == null) return 0f;
            switch (ability)
            {
                case TabletopBasicAbility.Strength: return abilities.strength;
                case TabletopBasicAbility.Coordination: return abilities.coordination;
                case TabletopBasicAbility.Endurance: return abilities.endurance;
                case TabletopBasicAbility.Memory: return abilities.memory;
                case TabletopBasicAbility.Logic: return abilities.logic;
                case TabletopBasicAbility.Inspiration: return abilities.inspiration;
                case TabletopBasicAbility.Eloquence: return abilities.eloquence;
                case TabletopBasicAbility.Insight: return abilities.insight;
                case TabletopBasicAbility.Charisma: return abilities.charisma;
                case TabletopBasicAbility.Observation: return abilities.observation;
                case TabletopBasicAbility.Intuition: return abilities.intuition;
                case TabletopBasicAbility.Reaction: return abilities.reaction;
                default: return 0f;
            }
        }

        public static TabletopAbilityGroup GetGroup(TabletopBasicAbility ability)
        {
            switch (ability)
            {
                case TabletopBasicAbility.Strength:
                case TabletopBasicAbility.Coordination:
                case TabletopBasicAbility.Endurance: return TabletopAbilityGroup.Physique;
                case TabletopBasicAbility.Memory:
                case TabletopBasicAbility.Logic:
                case TabletopBasicAbility.Inspiration: return TabletopAbilityGroup.Mind;
                case TabletopBasicAbility.Eloquence:
                case TabletopBasicAbility.Insight:
                case TabletopBasicAbility.Charisma: return TabletopAbilityGroup.Diplomacy;
                default: return TabletopAbilityGroup.Perception;
            }
        }

        public static float GetGroupValue(BasicAbilities abilities, TabletopAbilityGroup group)
        {
            if (abilities == null) return 0f;
            switch (group)
            {
                case TabletopAbilityGroup.Physique: return abilities.Physique;
                case TabletopAbilityGroup.Mind: return abilities.Mind;
                case TabletopAbilityGroup.Diplomacy: return abilities.Diplomacy;
                default: return abilities.Perception;
            }
        }
    }

    /// <summary>
    /// D254 基本能力检定画像：基本能力值按与旧属性相同的 50 基准/10 除数换成修正；
    /// 可选专精技能值（SpecialtyDerivation 派生结果 0–100）按 rules.SkillModifier 并入技能修正。
    /// 优势/劣势仍走 D251 多来源合并规则，不另起一套。
    /// </summary>
    public static class BasicAbilityCheckProfiles
    {
        public static TabletopCheckProfile Build(BasicAbilities abilities, TabletopBasicAbility ability,
            TabletopCheckRules rules, int situationalModifier = 0, float skillValue = 0f,
            TabletopDiceExpression? diceOverride = null, TabletopRollMode rollMode = TabletopRollMode.Normal,
            IEnumerable<TabletopRollMode> additionalRollModes = null)
        {
            rules = rules ?? TabletopCheckRules.CreateDefault();
            float attributeValue = TabletopBasicAbilityRules.GetValue(abilities, ability);
            int attributeModifier = rules.AttributeModifier(attributeValue);
            int skillModifier = skillValue != 0f ? rules.SkillModifier(skillValue) : 0;
            int modifier = rules.ClampModifier(attributeModifier + skillModifier + situationalModifier);
            TabletopRollModeResolution mode = TabletopRollModeRules.Resolve(rollMode, additionalRollModes);
            TabletopDiceExpression dice = diceOverride ?? rules.ResolveDefaultDice();
            if (mode.mode != TabletopRollMode.Normal || rollMode != TabletopRollMode.Normal
                || (additionalRollModes != null))
            {
                dice.rollMode = mode.mode;
            }
            return new TabletopCheckProfile
            {
                dice = dice,
                modifier = modifier,
                attributeValue = attributeValue,
                skillValue = skillValue,
                attributeModifier = attributeModifier,
                skillModifier = skillModifier,
                situationalModifier = situationalModifier,
                distribution = dice.BuildDistribution()
            };
        }

        /// <summary>D255：已解析的数值入口（基本能力/组均值/总体均值均可），支持专长与通用技能两个 0–100 技能值合并修正。</summary>
        public static TabletopCheckProfile BuildFromValues(float attributeValue, float skillValue, TabletopCheckRules rules,
            int situationalModifier = 0, TabletopDiceExpression? diceOverride = null,
            TabletopRollMode rollMode = TabletopRollMode.Normal, IEnumerable<TabletopRollMode> additionalRollModes = null,
            float extraSkillValue = 0f)
        {
            rules = rules ?? TabletopCheckRules.CreateDefault();
            int attributeModifier = rules.AttributeModifier(attributeValue);
            int skillModifier = skillValue != 0f ? rules.SkillModifier(skillValue) : 0;
            int extraSkillModifier = extraSkillValue != 0f ? rules.SkillModifier(extraSkillValue) : 0;
            int modifier = rules.ClampModifier(attributeModifier + skillModifier + extraSkillModifier + situationalModifier);
            TabletopRollModeResolution mode = TabletopRollModeRules.Resolve(rollMode, additionalRollModes);
            TabletopDiceExpression dice = diceOverride ?? rules.ResolveDefaultDice();
            bool hasExplicitSources = rollMode != TabletopRollMode.Normal || additionalRollModes != null;
            if (mode.mode != TabletopRollMode.Normal || hasExplicitSources)
            {
                dice.rollMode = mode.mode;
            }
            return new TabletopCheckProfile
            {
                dice = dice,
                modifier = modifier,
                attributeValue = attributeValue,
                skillValue = skillValue,
                attributeModifier = attributeModifier,
                skillModifier = skillModifier,
                situationalModifier = situationalModifier,
                distribution = dice.BuildDistribution()
            };
        }
    }
}
