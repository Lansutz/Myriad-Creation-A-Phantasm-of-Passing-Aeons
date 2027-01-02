using System;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.State;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>
    /// 旧兼容层：把旧 TabletopAttribute（0..9）与通用技能翻译成 TRPG 检定画像；
    /// 新检定走 PlanCheckSystem.BuildProfile(CharacterData, TabletopBasicAbility, SpecialtyType?, skillId)（12 项基本能力 + 专长派生值 + 通用技能），旧入口只服务旧存档/旧 Mod 回退。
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

        /// <summary>D256：专长派生有效值（含特质修正），与快照中的 specialtyValues 同源。</summary>
        public static float GetSpecialtyValue(CharacterData character, SpecialtyType specialty)
        {
            if (character == null) return 0f;
            character.GetEffectiveStats(out float prowess, out float social, out float military,
                out float management, out float conspiracy, out float scholarship, out _);
            switch (specialty)
            {
                case SpecialtyType.Prowess: return prowess;
                case SpecialtyType.Social: return social;
                case SpecialtyType.Military: return military;
                case SpecialtyType.Management: return management;
                case SpecialtyType.Conspiracy: return conspiracy;
                case SpecialtyType.Scholarship: return scholarship;
                default: return 0f;
            }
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