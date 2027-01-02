using System;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>D255：一次检定选择的属性来源类别。</summary>
    public enum TabletopAbilitySelectionKind
    {
        BasicAbility = 0,
        Group = 1,
        Overall = 2
    }

    public struct TabletopAbilitySelection
    {
        public TabletopAbilitySelectionKind kind;
        public TabletopBasicAbility basicAbility;
        public TabletopAbilityGroup group;
        public bool hasSpecialty;
        public SpecialtyType specialty;
        /// <summary>D257：是否由技能树/子专长 token 选中（数值仍取父专精派生值，不另造平铺数值）。</summary>
        public bool hasSpecialtyTree;
        public SpecialtySkillType specialtyTree;
        public string source;

        public float GetAttributeValue(float[] basicAbilityValues)
        {
            if (basicAbilityValues == null || basicAbilityValues.Length < 12) return 0f;
            if (kind == TabletopAbilitySelectionKind.Group)
            {
                int start = (int)group * 3;
                return (basicAbilityValues[start] + basicAbilityValues[start + 1] + basicAbilityValues[start + 2]) / 3f;
            }
            if (kind == TabletopAbilitySelectionKind.Overall)
            {
                float sum = 0f;
                for (int i = 0; i < 12; i++) sum += basicAbilityValues[i];
                return sum / 12f;
            }
            return basicAbilityValues[(int)basicAbility];
        }
    }

    /// <summary>
    /// D255：新体系属性选择的解析与旧枚举兼容映射。
    /// JSON/选项优先读字符串字段 basicAttribute（12 项基本能力名或 "overall"）与 abilityGroup（四组名）；
    /// 均为空时把旧 TabletopAttribute 映射为“基本能力 + 可选专长技能”，旧数值本身不再作为检定属性。
    /// </summary>
    public static class TabletopAbilitySelectionRules
    {
        public static bool TryParseBasicAttribute(string value, out TabletopAbilitySelectionKind kind, out TabletopBasicAbility ability)
        {
            kind = TabletopAbilitySelectionKind.BasicAbility;
            ability = TabletopBasicAbility.Strength;
            if (string.IsNullOrWhiteSpace(value)) return false;
            string v = value.Trim().ToLowerInvariant();
            if (v == "overall") { kind = TabletopAbilitySelectionKind.Overall; return true; }
            switch (v)
            {
                case "strength": ability = TabletopBasicAbility.Strength; return true;
                case "coordination": ability = TabletopBasicAbility.Coordination; return true;
                case "endurance": ability = TabletopBasicAbility.Endurance; return true;
                case "memory": ability = TabletopBasicAbility.Memory; return true;
                case "logic": ability = TabletopBasicAbility.Logic; return true;
                case "inspiration": ability = TabletopBasicAbility.Inspiration; return true;
                case "eloquence": ability = TabletopBasicAbility.Eloquence; return true;
                case "insight": ability = TabletopBasicAbility.Insight; return true;
                case "charisma": ability = TabletopBasicAbility.Charisma; return true;
                case "observation": ability = TabletopBasicAbility.Observation; return true;
                case "intuition": ability = TabletopBasicAbility.Intuition; return true;
                case "reaction": ability = TabletopBasicAbility.Reaction; return true;
                default: return false;
            }
        }

        public static bool TryParseGroup(string value, out TabletopAbilityGroup group)
        {
            group = TabletopAbilityGroup.Physique;
            if (string.IsNullOrWhiteSpace(value)) return false;
            switch (value.Trim().ToLowerInvariant())
            {
                case "physique": group = TabletopAbilityGroup.Physique; return true;
                case "mind": group = TabletopAbilityGroup.Mind; return true;
                case "diplomacy": group = TabletopAbilityGroup.Diplomacy; return true;
                case "perception": group = TabletopAbilityGroup.Perception; return true;
                default: return false;
            }
        }

        public static bool TryParseSpecialty(string value, out SpecialtyType specialty)
        {
            specialty = SpecialtyType.Social;
            if (string.IsNullOrWhiteSpace(value)) return false;
            switch (value.Trim().ToLowerInvariant())
            {
                case "social": specialty = SpecialtyType.Social; return true;
                case "conspiracy": specialty = SpecialtyType.Conspiracy; return true;
                case "military": specialty = SpecialtyType.Military; return true;
                case "management": specialty = SpecialtyType.Management; return true;
                case "scholarship": specialty = SpecialtyType.Scholarship; return true;
                case "prowess": specialty = SpecialtyType.Prowess; return true;
                default: return false;
            }
        }

        /// <summary>D257：解析专长 token——既可是 6 项专精名，也可是 19 棵技能树名（树映射到父专精）。</summary>
        public static bool TryResolveSpecialtySkill(string value, out SpecialtyType specialty, out bool hasTree, out SpecialtySkillType tree)
        {
            hasTree = false;
            tree = SpecialtySkillType.ForeignAffairs;
            if (TryParseSpecialty(value, out specialty)) return true;
            if (SpecialtySkillTypeExtensions.TryParse(value, out SpecialtySkillType parsedTree))
            {
                tree = parsedTree;
                hasTree = true;
                specialty = parsedTree.GetSpecialty();
                return true;
            }
            specialty = SpecialtyType.Social;
            return false;
        }

        private static void ApplySpecialtySkill(ref TabletopAbilitySelection selection, string token)
        {
            if (!TryResolveSpecialtySkill(token, out SpecialtyType specialty, out bool hasTree, out SpecialtySkillType tree)) return;
            selection.hasSpecialty = true;
            selection.specialty = specialty;
            selection.hasSpecialtyTree = hasTree;
            selection.specialtyTree = tree;
        }

        public static TabletopAbilitySelection MapLegacy(TabletopAttribute attribute, string specialtyOverride = null)
        {
            TabletopAbilitySelection s = new TabletopAbilitySelection { source = "legacy:" + attribute };
            bool hasExplicitSpecialty = TryResolveSpecialtySkill(specialtyOverride, out SpecialtyType explicitSpecialty, out bool explicitTree, out SpecialtySkillType explicitSkill);
            s.hasSpecialtyTree = explicitTree;
            s.specialtyTree = explicitSkill;
            switch (attribute)
            {
                case TabletopAttribute.Prowess:
                    s.basicAbility = TabletopBasicAbility.Strength; s.hasSpecialty = true; s.specialty = SpecialtyType.Prowess; break;
                case TabletopAttribute.Social:
                    s.basicAbility = TabletopBasicAbility.Eloquence; s.hasSpecialty = true; s.specialty = SpecialtyType.Social; break;
                case TabletopAttribute.Military:
                    s.basicAbility = TabletopBasicAbility.Logic; s.hasSpecialty = true; s.specialty = SpecialtyType.Military; break;
                case TabletopAttribute.Management:
                    s.basicAbility = TabletopBasicAbility.Logic; s.hasSpecialty = true; s.specialty = SpecialtyType.Management; break;
                case TabletopAttribute.Conspiracy:
                    s.basicAbility = TabletopBasicAbility.Insight; s.hasSpecialty = true; s.specialty = SpecialtyType.Conspiracy; break;
                case TabletopAttribute.Scholarship:
                    s.basicAbility = TabletopBasicAbility.Memory; s.hasSpecialty = true; s.specialty = SpecialtyType.Scholarship; break;
                case TabletopAttribute.Charm:
                    s.basicAbility = TabletopBasicAbility.Charisma; s.hasSpecialty = false; break;
                case TabletopAttribute.Rule:
                    // 旧 Rule = 管理0.4+社交0.3+阴谋0.2+学术0.1，新体系取逻辑+管理专长近似治理判断。
                    s.basicAbility = TabletopBasicAbility.Logic; s.hasSpecialty = true; s.specialty = SpecialtyType.Management; break;
                case TabletopAttribute.Command:
                    // 旧 Command = 军事0.6+武艺0.2+阴谋0.1+学术0.1，新体系取逻辑+军事专长近似统御判断。
                    s.basicAbility = TabletopBasicAbility.Logic; s.hasSpecialty = true; s.specialty = SpecialtyType.Military; break;
                default:
                    s.kind = TabletopAbilitySelectionKind.Overall; s.hasSpecialty = false; break;
            }
            if (hasExplicitSpecialty) { s.hasSpecialty = true; s.specialty = explicitSpecialty; }
            return s;
        }

        public static TabletopAbilitySelection Resolve(string basicAttribute, string abilityGroup, TabletopAttribute legacyAttribute, string specialtySkill = null, string legacySpecialty = null)
        {
            TabletopAbilitySelection s;
            if (TryParseBasicAttribute(basicAttribute, out TabletopAbilitySelectionKind kind, out TabletopBasicAbility ability))
            {
                s = new TabletopAbilitySelection { kind = kind, basicAbility = ability, source = "basic:" + kind };
                ApplySpecialtySkill(ref s, specialtySkill);
                return s;
            }
            if (TryParseGroup(abilityGroup, out TabletopAbilityGroup group))
            {
                s = new TabletopAbilitySelection { kind = TabletopAbilitySelectionKind.Group, group = group, source = "group:" + group };
                ApplySpecialtySkill(ref s, specialtySkill);
                return s;
            }
            return MapLegacy(legacyAttribute, specialtySkill);
        }

        public static bool IsValidSelection(string basicAttribute, string abilityGroup, string specialtySkill, out string error)
        {
            error = string.Empty;
            if (!string.IsNullOrWhiteSpace(basicAttribute) && !TryParseBasicAttribute(basicAttribute, out _, out _))
            {
                error = "invalid basicAttribute '" + basicAttribute + "'"; return false;
            }
            if (!string.IsNullOrWhiteSpace(abilityGroup) && !TryParseGroup(abilityGroup, out _))
            {
                error = "invalid abilityGroup '" + abilityGroup + "'"; return false;
            }
            if (!string.IsNullOrWhiteSpace(specialtySkill) && !TryResolveSpecialtySkill(specialtySkill, out _, out _, out _))
            {
                error = "invalid specialtySkill '" + specialtySkill + "'"; return false;
            }
            return true;
        }
    }
}
