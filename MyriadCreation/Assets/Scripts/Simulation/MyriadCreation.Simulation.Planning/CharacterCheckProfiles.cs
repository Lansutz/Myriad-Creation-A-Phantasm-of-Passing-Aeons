using System;
using MyriadCreation.Simulation.State;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>
    /// 把角色属性/技能翻译成通用 TRPG 检定画像。七维取 CharacterData.GetEffectiveStats（含特质/心疾修正），
    /// 技能取 CharacterData.skills[skillId]；二者只提供点数修正，不改变骰子本身。
    /// </summary>
    public static class CharacterCheckProfiles
    {
        public static float GetAttributeValue(CharacterData character, TabletopAttribute attribute)
        {
            if (character == null) return 0f;
            switch (attribute)
            {
                case TabletopAttribute.Overall:
                    return character.CalculateOverallAbility();
                case TabletopAttribute.Rule:
                    return character.CalculateRuleAbility();
                case TabletopAttribute.Command:
                    return character.CalculateCommandAbility();
                default:
                    character.GetEffectiveStats(out float prowess, out float social, out float military,
                        out float management, out float conspiracy, out float scholarship, out float charm);
                    switch (attribute)
                    {
                        case TabletopAttribute.Prowess: return prowess;
                        case TabletopAttribute.Social: return social;
                        case TabletopAttribute.Military: return military;
                        case TabletopAttribute.Management: return management;
                        case TabletopAttribute.Conspiracy: return conspiracy;
                        case TabletopAttribute.Scholarship: return scholarship;
                        case TabletopAttribute.Charm: return charm;
                        default: return 0f;
                    }
            }
        }

        public static float GetSkillValue(CharacterData character, string skillId)
        {
            if (character == null || character.skills == null || string.IsNullOrEmpty(skillId)) return 0f;
            if (character.skills.TryGetValue(skillId, out float value)) return value;
            return 0f;
        }

        public static TabletopCheckProfile Build(CharacterData character, TabletopAttribute attribute, string skillId,
            TabletopCheckRules rules, int situationalModifier = 0)
        {
            rules = rules ?? TabletopCheckRules.CreateDefault();
            return Build(character, attribute, skillId, rules, situationalModifier, null);
        }

        public static TabletopCheckProfile Build(CharacterData character, TabletopAttribute attribute, string skillId,
            TabletopCheckRules rules, int situationalModifier, TabletopDiceExpression? diceOverride,
            TabletopRollMode rollMode = TabletopRollMode.Normal, System.Collections.Generic.IEnumerable<TabletopRollMode> additionalRollModes = null)
        {
            rules = rules ?? TabletopCheckRules.CreateDefault();
            TabletopDiceExpression dice = diceOverride ?? rules.ResolveDefaultDice();
            rollMode = TabletopRollModeRules.Resolve(rollMode, additionalRollModes).mode;
            if (rollMode != TabletopRollMode.Normal) dice.rollMode = rollMode;
            float attributeValue = GetAttributeValue(character, attribute);
            float skillValue = GetSkillValue(character, skillId);
            int attributeModifier = rules.AttributeModifier(attributeValue);
            int skillModifier = rules.SkillModifier(skillValue);
            int modifier = rules.ClampModifier(attributeModifier + skillModifier + situationalModifier);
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

        /// <summary>只给定点数修正的通用画像（用于非人物参与方或敌方简化值）。</summary>
        public static TabletopCheckProfile BuildFromValues(float attributeValue, float skillValue, TabletopCheckRules rules,
            int situationalModifier = 0, TabletopDiceExpression? diceOverride = null,
            TabletopRollMode rollMode = TabletopRollMode.Normal, System.Collections.Generic.IEnumerable<TabletopRollMode> additionalRollModes = null)
        {
            rules = rules ?? TabletopCheckRules.CreateDefault();
            TabletopDiceExpression dice = diceOverride ?? rules.ResolveDefaultDice();
            rollMode = TabletopRollModeRules.Resolve(rollMode, additionalRollModes).mode;
            if (rollMode != TabletopRollMode.Normal) dice.rollMode = rollMode;
            int attributeModifier = rules.AttributeModifier(attributeValue);
            int skillModifier = rules.SkillModifier(skillValue);
            int modifier = rules.ClampModifier(attributeModifier + skillModifier + situationalModifier);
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