using System;
using MyriadCreation.Content.Definitions;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.Planning
{
    /// <summary>选项的结算方式：确定性分支、单项检定或相对方拼点。</summary>
    public enum TabletopChoiceResolution
    {
        Deterministic = 0,
        SingleCheck = 1,
        Contest = 2
    }

    public enum TabletopChoiceRequirementKind
    {
        AttributeAtLeast = 0,
        AttributeBelow = 1,
        SkillAtLeast = 2,
        SkillBelow = 3,
        /// <summary>D256：12 项基本能力门槛（basicAttribute 或用旧 attribute 映射）。</summary>
        BasicAttributeAtLeast = 4,
        BasicAttributeBelow = 5,
        /// <summary>D256：四组均值门槛（abilityGroup）。</summary>
        AbilityGroupAtLeast = 6,
        AbilityGroupBelow = 7,
        /// <summary>D256：专长派生值 0–100 门槛（specialtySkill 或旧 attribute 映射）。</summary>
        SpecialtyAtLeast = 8,
        SpecialtyBelow = 9,
        /// <summary>D256：专长真实实践累计门槛（0 起）。</summary>
        SpecialtyPracticeAtLeast = 10,
        SpecialtyPracticeBelow = 11,
        /// <summary>D256：专精节点（动词/战术）是否已解锁；读 perkId。</summary>
        PerkUnlocked = 12
    }

    /// <summary>选项条件读取的角色快照；由 CharacterCheckProfiles 在 PlanCheckSystem 中填充。</summary>
    [Serializable]
    public sealed class TabletopChoiceActorSnapshot
    {
        public string actorId = string.Empty;
        public float[] attributeValues = new float[10];
        public Dictionary<string, float> skillValues = new Dictionary<string, float>();
        /// <summary>D255：12 项基本能力快照（顺序同 TabletopBasicAbility）；hasBasicAbilityValues=false 时保持旧属性回退路径。</summary>
        public float[] basicAbilityValues = new float[12];
        public bool hasBasicAbilityValues;
        /// <summary>D255：6 项专长派生值快照（下标 = SpecialtyType）；仅在 hasBasicAbilityValues 时参与新路径。</summary>
        public float[] specialtyValues = new float[6];
        /// <summary>D256：6 项专长真实实践累计（下标 = SpecialtyType），供实践门槛判定；与专长值分开，不混为一项。</summary>
        public float[] specialtyPracticeValues = new float[6];
        /// <summary>D256：已解锁专精节点 id（动词/战术），供 PerkUnlocked 门槛判定。</summary>
        public List<string> unlockedPerks = new List<string>();

        public float GetBasicAbility(TabletopBasicAbility ability)
        {
            int index = (int)ability;
            if (basicAbilityValues == null || index < 0 || index >= basicAbilityValues.Length) return 0f;
            return basicAbilityValues[index];
        }

        public void SetBasicAbility(TabletopBasicAbility ability, float value)
        {
            if (basicAbilityValues == null || basicAbilityValues.Length < 12) basicAbilityValues = new float[12];
            int index = (int)ability;
            if (index >= 0 && index < basicAbilityValues.Length) basicAbilityValues[index] = value;
            hasBasicAbilityValues = true;
        }

        public float GetSpecialtyValue(SpecialtyType specialty)
        {
            int index = (int)specialty;
            if (specialtyValues == null || index < 0 || index >= specialtyValues.Length) return 0f;
            return specialtyValues[index];
        }

        public void SetSpecialtyValue(SpecialtyType specialty, float value)
        {
            if (specialtyValues == null || specialtyValues.Length < 6) specialtyValues = new float[6];
            int index = (int)specialty;
            if (index >= 0 && index < specialtyValues.Length) specialtyValues[index] = value;
        }

        /// <summary>D257：技能树/子专长数值——沿用父专精派生值（不给每棵树另造平铺数值）。</summary>
        public float GetSpecialtyTreeValue(SpecialtySkillType skill)
        {
            return GetSpecialtyValue(skill.GetSpecialty());
        }

        public float GetSpecialtyPracticeValue(SpecialtyType specialty)
        {
            int index = (int)specialty;
            if (specialtyPracticeValues == null || index < 0 || index >= specialtyPracticeValues.Length) return 0f;
            return specialtyPracticeValues[index];
        }

        public void SetSpecialtyPracticeValue(SpecialtyType specialty, float value)
        {
            if (specialtyPracticeValues == null || specialtyPracticeValues.Length < 6) specialtyPracticeValues = new float[6];
            int index = (int)specialty;
            if (index >= 0 && index < specialtyPracticeValues.Length) specialtyPracticeValues[index] = value;
        }

        public void AddPerk(string perkId)
        {
            if (string.IsNullOrEmpty(perkId)) return;
            if (unlockedPerks == null) unlockedPerks = new List<string>();
            if (!unlockedPerks.Contains(perkId)) unlockedPerks.Add(perkId);
        }

        public bool HasPerk(string perkId)
        {
            return !string.IsNullOrEmpty(perkId) && unlockedPerks != null && unlockedPerks.Contains(perkId);
        }

        public float GetAttribute(TabletopAttribute attribute)
        {
            int index = (int)attribute;
            if (attributeValues == null || index < 0 || index >= attributeValues.Length) return 0f;
            return attributeValues[index];
        }

        public void SetAttribute(TabletopAttribute attribute, float value)
        {
            int index = (int)attribute;
            if (attributeValues == null || attributeValues.Length < 10) attributeValues = new float[10];
            if (index >= 0 && index < attributeValues.Length) attributeValues[index] = value;
        }

        public float GetSkill(string skillId)
        {
            if (skillValues == null || string.IsNullOrEmpty(skillId)) return 0f;
            return skillValues.TryGetValue(skillId, out float value) ? value : 0f;
        }

        public void SetSkill(string skillId, float value)
        {
            if (skillValues == null) skillValues = new Dictionary<string, float>();
            if (!string.IsNullOrEmpty(skillId)) skillValues[skillId] = value;
        }
    }

    /// <summary>
    /// CK3 风格的选项前置条件：既可以让选项直接隐藏（hideWhenFailed=true），也可以展示但禁用并给出原因。
    /// </summary>
    [Serializable]
    public sealed class TabletopChoiceRequirement
    {
        public TabletopChoiceRequirementKind kind = TabletopChoiceRequirementKind.AttributeAtLeast;
        public TabletopAttribute attribute = TabletopAttribute.Overall;
        /// <summary>D256：新体系主属性/组/专长 token；为空时把旧 attribute 映射为新体系。</summary>
        public string basicAttribute = string.Empty;
        public string abilityGroup = string.Empty;
        public string specialtySkill = string.Empty;
        /// <summary>D256：PerkUnlocked 读的专精节点 id（动词/战术解锁，不是平铺数值加成）。</summary>
        public string perkId = string.Empty;
        public string skillId = string.Empty;
        public float threshold;
        public bool hideWhenFailed;
        public string failureText = string.Empty;

        public bool IsSatisfied(TabletopChoiceActorSnapshot actor)
        {
            if (actor == null)
            {
                return kind == TabletopChoiceRequirementKind.PerkUnlocked
                    ? false
                    : (kind == TabletopChoiceRequirementKind.AttributeBelow
                        || kind == TabletopChoiceRequirementKind.SkillBelow
                        || kind == TabletopChoiceRequirementKind.BasicAttributeBelow
                        || kind == TabletopChoiceRequirementKind.AbilityGroupBelow
                        || kind == TabletopChoiceRequirementKind.SpecialtyBelow
                        || kind == TabletopChoiceRequirementKind.SpecialtyPracticeBelow) ? 0f < threshold : 0f >= threshold;
            }
            switch (kind)
            {
                case TabletopChoiceRequirementKind.AttributeAtLeast:
                case TabletopChoiceRequirementKind.AttributeBelow:
                {
                    float value;
                    if (actor.hasBasicAbilityValues)
                    {
                        TabletopAbilitySelection selection = TabletopAbilitySelectionRules.Resolve(
                            basicAttribute, abilityGroup, attribute, specialtySkill);
                        // 旧 AttributeAtLeast 的数值原本就是 0–100 专长派生值（如 Management）；映射后优先比较专长值，
                        // 只有无专长映射（如 Charm→魅力）时才比较基本能力值。新代码请用 BasicAttributeAtLeast/SpecialtyAtLeast。
                        value = selection.hasSpecialty
                            ? actor.GetSpecialtyValue(selection.specialty)
                            : selection.GetAttributeValue(actor.basicAbilityValues);
                    }
                    else
                    {
                        value = actor.GetAttribute(attribute);
                    }
                    return kind == TabletopChoiceRequirementKind.AttributeAtLeast ? value >= threshold : value < threshold;
                }
                case TabletopChoiceRequirementKind.BasicAttributeAtLeast:
                case TabletopChoiceRequirementKind.BasicAttributeBelow:
                {
                    float value = actor.hasBasicAbilityValues
                        ? TabletopAbilitySelectionRules.Resolve(basicAttribute, string.Empty, attribute, string.Empty)
                            .GetAttributeValue(actor.basicAbilityValues)
                        : actor.GetAttribute(attribute);
                    return kind == TabletopChoiceRequirementKind.BasicAttributeAtLeast ? value >= threshold : value < threshold;
                }
                case TabletopChoiceRequirementKind.AbilityGroupAtLeast:
                case TabletopChoiceRequirementKind.AbilityGroupBelow:
                {
                    float value = actor.hasBasicAbilityValues
                        ? TabletopAbilitySelectionRules.Resolve(string.Empty, abilityGroup, attribute, string.Empty)
                            .GetAttributeValue(actor.basicAbilityValues)
                        : actor.GetAttribute(attribute);
                    return kind == TabletopChoiceRequirementKind.AbilityGroupAtLeast ? value >= threshold : value < threshold;
                }
                case TabletopChoiceRequirementKind.SpecialtyAtLeast:
                case TabletopChoiceRequirementKind.SpecialtyBelow:
                {
                    TabletopAbilitySelection selection = TabletopAbilitySelectionRules.Resolve(
                        string.Empty, string.Empty, attribute, specialtySkill);
                    float value = selection.hasSpecialty
                        ? actor.GetSpecialtyValue(selection.specialty)
                        : actor.GetAttribute(attribute);
                    return kind == TabletopChoiceRequirementKind.SpecialtyAtLeast ? value >= threshold : value < threshold;
                }
                case TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast:
                case TabletopChoiceRequirementKind.SpecialtyPracticeBelow:
                {
                    TabletopAbilitySelection selection = TabletopAbilitySelectionRules.Resolve(
                        string.Empty, string.Empty, attribute, specialtySkill);
                    float value = selection.hasSpecialty
                        ? actor.GetSpecialtyPracticeValue(selection.specialty)
                        : 0f;
                    return kind == TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast ? value >= threshold : value < threshold;
                }
                case TabletopChoiceRequirementKind.PerkUnlocked:
                    return actor.HasPerk(perkId);
                case TabletopChoiceRequirementKind.SkillAtLeast:
                    return actor.GetSkill(skillId) >= threshold;
                case TabletopChoiceRequirementKind.SkillBelow:
                    return actor.GetSkill(skillId) < threshold;
                default:
                    return true;
            }
        }
    }

    /// <summary>选项结果分支：按检定/拼点结果档落到一个结果码与可选效果载荷。</summary>
    [Serializable]
    public sealed class TabletopChoiceBranch
    {
        public string branchId = string.Empty;
        public TabletopOutcome outcome = TabletopOutcome.Success;
        public string resultCode = string.Empty;
        public string resultSummary = string.Empty;
        public string effectId = string.Empty;
        public int effectAmount;
    }

    /// <summary>
    /// 一个可选方案（事件选项/谋划选项）。选项自身只描述条件、结算方式、AI 权重与结果分支；
    /// 真正改变世界由调用方读取 resultCode/effectId 后执行，避免核心层硬编码业务效果。
    /// </summary>
    [Serializable]
    public sealed class TabletopChoiceOption
    {
        public string optionId = string.Empty;
        public string label = string.Empty;
        public string description = string.Empty;
        public string tone = string.Empty;
        public int aiWeight = 1;

        public TabletopChoiceResolution resolution = TabletopChoiceResolution.Deterministic;

        /// <summary>D255：新体系主属性——12 项基本能力名或 "overall"；空则回退 abilityGroup，再回退旧 attribute 映射。</summary>
        public string basicAttribute = string.Empty;
        /// <summary>D255：四组均值之一（physique/mind/diplomacy/perception）；basicAttribute 为空时生效。</summary>
        public string abilityGroup = string.Empty;
        /// <summary>D255：可选专长技能名（prowess/social/military/management/conspiracy/scholarship），其派生值作为 0–100 技能修正。</summary>
        public string specialtySkill = string.Empty;
        public TabletopAttribute attribute = TabletopAttribute.Overall;
        public string skillId = string.Empty;
        public int difficulty = 10;
        public int situationalModifier;
        public TabletopDiceExpression? diceOverride;
        /// <summary>D247：行动方优势/劣势；Normal 时保留 diceOverride 自带模式。</summary>
        public TabletopRollMode rollMode = TabletopRollMode.Normal;
        /// <summary>D251/D252：附加优势/劣势来源（如特质/状态），与 rollMode 一并交 TabletopRollModeRules 合并（不叠加、互抵）。</summary>
        public List<TabletopRollMode> additionalRollModes = new List<TabletopRollMode>();

        /// <summary>D256：拼点对手的新体系主属性/组/专长；为空时回退 targetAttribute 映射。</summary>
        public string targetBasicAttribute = string.Empty;
        public string targetAbilityGroup = string.Empty;
        public string targetSpecialtySkill = string.Empty;
        public TabletopAttribute targetAttribute = TabletopAttribute.Overall;
        public string targetSkillId = string.Empty;
        public int targetSituationalModifier;
        /// <summary>D247：拼点对手优势/劣势（仅拼点生效）。</summary>
        public TabletopRollMode targetRollMode = TabletopRollMode.Normal;
        public int winsNeeded = 1;

        public string deterministicResultCode = string.Empty;
        public string deterministicResultSummary = string.Empty;

        public List<TabletopChoiceRequirement> requirements = new List<TabletopChoiceRequirement>();
        public List<TabletopChoiceBranch> outcomes = new List<TabletopChoiceBranch>();
    }

    /// <summary>D246：选择前可见的单个结果分支预览（结果档/胜败 + 概率 + 结果码/摘要/效果载荷）。</summary>
    [Serializable]
    public sealed class TabletopChoiceOutcomePreview
    {
        public TabletopOutcome outcome;
        public string bandId = string.Empty;
        public int minTotal;
        public int maxTotal;
        public double probability;
        public bool isFullSuccess;
        public string resultCode = string.Empty;
        public string resultSummary = string.Empty;
        public string effectId = string.Empty;
        public int effectAmount;
    }

    /// <summary>选择前预览：显示可用性、所属检定画像、各结果档概率、拼点系列赛胜率与逐结果后果摘要。</summary>
    [Serializable]
    public sealed class TabletopChoicePreview
    {
        public TabletopChoiceResolution resolution;
        public TabletopCheckProfile actorProfile;
        public TabletopCheckProfile targetProfile;
        public int difficulty;
        public List<TabletopOutcomeBand> bands = new List<TabletopOutcomeBand>();
        public double successProbability;
        public TabletopContestProbabilityResult contestProbabilities;
        public TabletopRollMode rollMode = TabletopRollMode.Normal;
        public TabletopRollMode targetRollMode = TabletopRollMode.Normal;
        /// <summary>D252：行动方 rollMode 与 additionalRollModes 合并后的结论（含是否抵消与来源 id）。</summary>
        public TabletopRollModeResolution rollModeResolution = new TabletopRollModeResolution();
        /// <summary>与 bands / 拼点胜败对应的结果分支预览；数值与结算共用 FindBranch 规则，不额外隐藏后果。</summary>
        public List<TabletopChoiceOutcomePreview> outcomePreviews = new List<TabletopChoiceOutcomePreview>();
        /// <summary>D256：本次预览实际采用的属性来源（basic:... / group:... / legacy:...），供 UI 与审计解释。</summary>
        public string actorAbilitySource = string.Empty;
        public string targetAbilitySource = string.Empty;
        /// <summary>D257：实际选中的技能树/子专长 token（为空表示只选父专精或未选专长）。</summary>
        public string actorSpecialtySkill = string.Empty;
        public string targetSpecialtySkill = string.Empty;
    }

    /// <summary>逐目标选项的单目标预览（D226）：每个目标各自的可用性、AI 权重与检定/胜率概率。</summary>
    [Serializable]
    public sealed class TabletopChoiceTargetEvaluation
    {
        public int targetCharacterId = -1;
        public int targetRealmId = -1;
        public bool isVisible = true;
        public bool isEnabled = true;
        public string disabledReason = string.Empty;
        public int effectiveAiWeight;
        public TabletopChoicePreview preview;
    }

    [Serializable]
    public sealed class TabletopChoiceEvaluation
    {
        public string optionId = string.Empty;
        public string label = string.Empty;
        public string description = string.Empty;
        public string tone = string.Empty;
        public bool isVisible = true;
        public bool isEnabled = true;
        public string disabledReason = string.Empty;
        public int effectiveAiWeight;
        public TabletopChoicePreview preview;
        /// <summary>true 时选项按逐目标独立检定结算；顶层 preview 仅按主目标展示，每个目标的预览见 targetPreviews。</summary>
        public bool perTargetResolution;
        /// <summary>逐目标选项的每目标评估；非逐目标选项为空列表。</summary>
        public List<TabletopChoiceTargetEvaluation> targetPreviews = new List<TabletopChoiceTargetEvaluation>();
    }

    [Serializable]
    public sealed class TabletopChoiceResolutionResult
    {
        public string choiceId = string.Empty;
        public string optionId = string.Empty;
        public string label = string.Empty;
        public int actorId = -1;
        public int targetId = -1;
        public bool chosenByAi;
        public TabletopChoiceResolution resolution;
        public bool isResolved;
        public string errorCode = string.Empty;
        public TabletopOutcome outcome;
        public string branchId = string.Empty;
        public string resultCode = string.Empty;
        public string resultSummary = string.Empty;
        public string effectId = string.Empty;
        public int effectAmount;
        public TabletopCheckResult checkResult;
        public TabletopContestResult contestResult;
        public TabletopChoicePreview preview;
    }

    /// <summary>CK3 风格的选择引擎：选项过滤/禁用原因/AI 权重/预览概率/按选项结算与结果分支。</summary>
    public static class TabletopChoiceEngine
    {
        public static TabletopChoicePreview BuildPreview(TabletopChoiceOption option, TabletopChoiceActorSnapshot actor,
            TabletopChoiceActorSnapshot target, TabletopCheckRules rules)
        {
            if (option == null) throw new ArgumentNullException(nameof(option));
            rules = rules ?? TabletopCheckRules.CreateDefault();
            TabletopRollModeResolution actorMode = TabletopRollModeRules.Resolve(option.rollMode, option.additionalRollModes);
            var preview = new TabletopChoicePreview
            {
                resolution = option.resolution,
                difficulty = option.difficulty,
                rollMode = actorMode.mode,
                rollModeResolution = actorMode,
                targetRollMode = option.targetRollMode
            };
            if (option.resolution == TabletopChoiceResolution.Deterministic)
            {
                preview.successProbability = 1.0;
                TabletopChoiceBranch deterministicBranch = FindDeterministicBranch(option);
                preview.outcomePreviews.Add(BuildOutcomePreview(option, deterministicBranch, "deterministic",
                    TabletopOutcome.Success, 0, 0, 1.0, true));
                return preview;
            }

            TabletopAbilitySelection actorSelection = TabletopAbilitySelectionRules.Resolve(
                option.basicAttribute, option.abilityGroup, option.attribute, option.specialtySkill);
            preview.actorAbilitySource = actorSelection.source;
            preview.actorSpecialtySkill = actorSelection.hasSpecialtyTree ? actorSelection.specialtyTree.GetToken() : string.Empty;
            if (actor != null && actor.hasBasicAbilityValues)
            {
                float basicAttrValue = actorSelection.GetAttributeValue(actor.basicAbilityValues);
                float specialtyValue = actorSelection.hasSpecialty ? actor.GetSpecialtyValue(actorSelection.specialty) : 0f;
                float genericSkill = actor.GetSkill(option.skillId);
                preview.actorProfile = BasicAbilityCheckProfiles.BuildFromValues(basicAttrValue, specialtyValue, rules,
                    option.situationalModifier, option.diceOverride, preview.rollMode, option.additionalRollModes, genericSkill);
            }
            else
            {
                float actorAttr = actor != null ? actor.GetAttribute(option.attribute) : 0f;
                float actorSkill = actor != null ? actor.GetSkill(option.skillId) : 0f;
                preview.actorProfile = CharacterCheckProfiles.BuildFromValues(actorAttr, actorSkill, rules,
                    option.situationalModifier, option.diceOverride, preview.rollMode);
                // D252：显式来源抵消为 Normal 时，必须清掉 diceOverride 自带的优/劣势，否则分布仍在用旧模式。
                bool hasExplicitModeSources = option.rollMode != TabletopRollMode.Normal
                    || (option.additionalRollModes != null && option.additionalRollModes.Count > 0);
                if (option.diceOverride.HasValue && hasExplicitModeSources
                    && preview.actorProfile.dice.rollMode != preview.rollMode)
                {
                    preview.actorProfile.dice.rollMode = preview.rollMode;
                    preview.actorProfile.distribution = preview.actorProfile.dice.BuildDistribution();
                }
            }
            if (option.resolution == TabletopChoiceResolution.SingleCheck)
            {
                preview.bands = TabletopCheckEngine.BuildBands(preview.actorProfile, option.difficulty, rules);
                preview.successProbability = TabletopCheckEngine.CalculateSuccessProbability(preview.actorProfile, option.difficulty, rules);
                for (int i = 0; i < preview.bands.Count; i++)
                {
                    TabletopOutcomeBand band = preview.bands[i];
                    if (band == null) continue;
                    TabletopChoiceBranch branch = FindBranch(option, band.outcome);
                    preview.outcomePreviews.Add(BuildOutcomePreview(option, branch, band.bandId, band.outcome,
                        band.minTotal, band.maxTotal, band.probability, band.isFullSuccess));
                }
                return preview;
            }

            if (target != null && target.hasBasicAbilityValues)
            {
                TabletopAbilitySelection targetSelection = TabletopAbilitySelectionRules.Resolve(
                    option.targetBasicAttribute, option.targetAbilityGroup, option.targetAttribute, option.targetSpecialtySkill);
                preview.targetAbilitySource = targetSelection.source;
                preview.targetSpecialtySkill = targetSelection.hasSpecialtyTree ? targetSelection.specialtyTree.GetToken() : string.Empty;
                float targetBasicValue = targetSelection.GetAttributeValue(target.basicAbilityValues);
                float targetSpecialty = targetSelection.hasSpecialty ? target.GetSpecialtyValue(targetSelection.specialty) : 0f;
                preview.targetProfile = BasicAbilityCheckProfiles.BuildFromValues(targetBasicValue, targetSpecialty, rules,
                    option.targetSituationalModifier, option.diceOverride, option.targetRollMode, null,
                    target.GetSkill(option.targetSkillId));
            }
            else
            {
                float targetAttr = target != null ? target.GetAttribute(option.targetAttribute) : 0f;
                float targetSkill = target != null ? target.GetSkill(option.targetSkillId) : 0f;
                preview.targetProfile = CharacterCheckProfiles.BuildFromValues(targetAttr, targetSkill, rules,
                    option.targetSituationalModifier, option.diceOverride, option.targetRollMode);
            }
            string actorId = actor != null && !string.IsNullOrEmpty(actor.actorId) ? actor.actorId : "actor";
            string targetId = target != null && !string.IsNullOrEmpty(target.actorId) ? target.actorId : "target";
            if (targetId == actorId) targetId += ".target";
            int winsNeeded = option.winsNeeded > 0 ? option.winsNeeded : rules.defaultContestWinsNeeded;
            var contestants = new List<TabletopContestant>
            {
                new TabletopContestant(actorId, "actor", preview.actorProfile),
                new TabletopContestant(targetId, "target", preview.targetProfile)
            };
            preview.contestProbabilities = TabletopContestEngine.CalculateProbabilities(contestants, winsNeeded);
            preview.successProbability = preview.contestProbabilities.seriesWinProbabilities.Count > 0
                ? preview.contestProbabilities.seriesWinProbabilities[0]
                : 0.0;
            double lossProbability = 1.0 - preview.successProbability;
            if (lossProbability < 0.0) lossProbability = 0.0;
            if (lossProbability > 1.0) lossProbability = 1.0;
            preview.outcomePreviews.Add(BuildOutcomePreview(option, FindBranch(option, TabletopOutcome.Success),
                "contest_win", TabletopOutcome.Success, 0, 0, preview.successProbability, true));
            preview.outcomePreviews.Add(BuildOutcomePreview(option, FindBranch(option, TabletopOutcome.Failure),
                "contest_loss", TabletopOutcome.Failure, 0, 0, lossProbability, false));
            return preview;
        }

        /// <summary>
        /// D246：把实际结算使用的 FindBranch / ApplyFallbackResult 规则映射到预览，保证 UI 看到的结果码与结算一致。
        /// 无匹配分支时使用与 ApplyFallbackResult 相同的保底结果码，不显示空白。
        /// </summary>
        private static TabletopChoiceOutcomePreview BuildOutcomePreview(TabletopChoiceOption option, TabletopChoiceBranch branch,
            string bandId, TabletopOutcome outcome, int minTotal, int maxTotal, double probability, bool isFullSuccess)
        {
            var item = new TabletopChoiceOutcomePreview
            {
                outcome = outcome,
                bandId = bandId ?? string.Empty,
                minTotal = minTotal,
                maxTotal = maxTotal,
                probability = probability,
                isFullSuccess = isFullSuccess
            };
            if (branch != null)
            {
                item.resultCode = branch.resultCode ?? string.Empty;
                item.resultSummary = branch.resultSummary ?? string.Empty;
                item.effectId = branch.effectId ?? string.Empty;
                item.effectAmount = branch.effectAmount;
                return item;
            }
            if (bandId == "deterministic" && option != null)
            {
                item.resultCode = option.deterministicResultCode ?? string.Empty;
                item.resultSummary = option.deterministicResultSummary ?? string.Empty;
                return item;
            }
            switch (outcome)
            {
                case TabletopOutcome.CriticalSuccess:
                case TabletopOutcome.Success:
                    item.resultCode = "success";
                    break;
                case TabletopOutcome.PartialSuccess:
                    item.resultCode = "partial_success";
                    break;
                default:
                    item.resultCode = "failure";
                    break;
            }
            item.resultSummary = item.resultCode;
            return item;
        }

        public static TabletopChoiceEvaluation EvaluateOption(TabletopChoiceOption option, TabletopChoiceActorSnapshot actor,
            TabletopChoiceActorSnapshot target, TabletopCheckRules rules)
        {
            if (option == null) throw new ArgumentNullException(nameof(option));
            var evaluation = new TabletopChoiceEvaluation
            {
                optionId = option.optionId ?? string.Empty,
                label = option.label ?? string.Empty,
                description = option.description ?? string.Empty,
                tone = option.tone ?? string.Empty
            };
            if (option.requirements != null)
            {
                for (int i = 0; i < option.requirements.Count; i++)
                {
                    TabletopChoiceRequirement requirement = option.requirements[i];
                    if (requirement == null || requirement.IsSatisfied(actor)) continue;
                    if (requirement.hideWhenFailed)
                    {
                        evaluation.isVisible = false;
                    }
                    else if (evaluation.isEnabled)
                    {
                        evaluation.isEnabled = false;
                        evaluation.disabledReason = string.IsNullOrEmpty(requirement.failureText)
                            ? "requirement_not_met"
                            : requirement.failureText;
                    }
                }
            }
            evaluation.effectiveAiWeight = evaluation.isVisible && evaluation.isEnabled ? Math.Max(0, option.aiWeight) : 0;
            evaluation.preview = BuildPreview(option, actor, target, rules);
            return evaluation;
        }

        public static List<TabletopChoiceEvaluation> EvaluateOptions(IReadOnlyList<TabletopChoiceOption> options,
            TabletopChoiceActorSnapshot actor, TabletopChoiceActorSnapshot target, TabletopCheckRules rules)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            var list = new List<TabletopChoiceEvaluation>(options.Count);
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] == null) continue;
                list.Add(EvaluateOption(options[i], actor, target, rules));
            }
            return list;
        }

        /// <summary>按 AI 权重选择一个可见且可用的选项；全部权重为 0 时退化为等概率。</summary>
        public static TabletopChoiceEvaluation ChooseWeighted(IReadOnlyList<TabletopChoiceEvaluation> evaluations, Random rng)
        {
            if (evaluations == null) throw new ArgumentNullException(nameof(evaluations));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            double totalWeight = 0.0;
            var zeroWeight = new List<TabletopChoiceEvaluation>();
            for (int i = 0; i < evaluations.Count; i++)
            {
                TabletopChoiceEvaluation evaluation = evaluations[i];
                if (evaluation == null || !evaluation.isVisible || !evaluation.isEnabled) continue;
                if (evaluation.effectiveAiWeight > 0)
                {
                    totalWeight += evaluation.effectiveAiWeight;
                }
                else
                {
                    zeroWeight.Add(evaluation);
                }
            }
            if (totalWeight <= 0.0)
            {
                if (zeroWeight.Count == 0) return null;
                return zeroWeight[rng.Next(zeroWeight.Count)];
            }
            double capsule = rng.NextDouble() * totalWeight;
            double cursor = 0.0;
            TabletopChoiceEvaluation lastPositive = null;
            for (int i = 0; i < evaluations.Count; i++)
            {
                TabletopChoiceEvaluation evaluation = evaluations[i];
                if (evaluation == null || !evaluation.isVisible || !evaluation.isEnabled || evaluation.effectiveAiWeight <= 0) continue;
                lastPositive = evaluation;
                cursor += evaluation.effectiveAiWeight;
                if (capsule < cursor) return evaluation;
            }
            return lastPositive;
        }

        public static TabletopChoiceResolutionResult Resolve(TabletopChoiceOption option, TabletopChoiceActorSnapshot actor,
            TabletopChoiceActorSnapshot target, string choiceId, Random rng, TabletopCheckRules rules)
        {
            if (option == null) throw new ArgumentNullException(nameof(option));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            rules = rules ?? TabletopCheckRules.CreateDefault();
            TabletopChoiceEvaluation evaluation = EvaluateOption(option, actor, target, rules);
            var result = new TabletopChoiceResolutionResult
            {
                choiceId = choiceId ?? string.Empty,
                optionId = option.optionId ?? string.Empty,
                label = option.label ?? string.Empty,
                actorId = actor != null && int.TryParse(actor.actorId, out int actorId) ? actorId : -1,
                targetId = target != null && int.TryParse(target.actorId, out int targetId) ? targetId : -1,
                resolution = option.resolution,
                preview = evaluation.preview
            };
            if (!evaluation.isVisible)
            {
                result.errorCode = "option_hidden";
                return result;
            }
            if (!evaluation.isEnabled)
            {
                result.errorCode = "option_disabled";
                result.resultSummary = evaluation.disabledReason;
                return result;
            }

            result.isResolved = true;
            if (option.resolution == TabletopChoiceResolution.Deterministic)
            {
                result.outcome = TabletopOutcome.Success;
                TabletopChoiceBranch branch = FindDeterministicBranch(option);
                if (branch != null)
                {
                    ApplyBranch(result, branch);
                }
                else
                {
                    result.resultCode = option.deterministicResultCode ?? string.Empty;
                    result.resultSummary = option.deterministicResultSummary ?? string.Empty;
                }
                return result;
            }

            string childCheckId = (choiceId ?? string.Empty) + "." + (option.optionId ?? string.Empty);
            if (option.resolution == TabletopChoiceResolution.SingleCheck)
            {
                result.checkResult = TabletopCheckEngine.Resolve(evaluation.preview.actorProfile, option.difficulty, rng, rules, childCheckId);
                result.outcome = result.checkResult.outcome;
                TabletopChoiceBranch branch = FindBranch(option, result.outcome);
                if (branch != null) ApplyBranch(result, branch);
                else ApplyFallbackResult(result);
                return result;
            }

            int winsNeeded = option.winsNeeded > 0 ? option.winsNeeded : rules.defaultContestWinsNeeded;
            var contestants = new List<TabletopContestant>
            {
                new TabletopContestant(actor != null && !string.IsNullOrEmpty(actor.actorId) ? actor.actorId : "actor", "actor", evaluation.preview.actorProfile),
                new TabletopContestant(target != null && !string.IsNullOrEmpty(target.actorId) ? target.actorId : "target", "target", evaluation.preview.targetProfile)
            };
            if (contestants[1].contestantId == contestants[0].contestantId)
            {
                contestants[1].contestantId += ".target";
            }
            result.contestResult = TabletopContestEngine.Resolve(contestants, winsNeeded, rng, childCheckId);
            bool actorWon = result.contestResult.winnerContestantId == contestants[0].contestantId;
            result.outcome = actorWon ? TabletopOutcome.Success : TabletopOutcome.Failure;
            TabletopChoiceBranch contestBranch = FindBranch(option, result.outcome);
            if (contestBranch != null) ApplyBranch(result, contestBranch);
            else ApplyFallbackResult(result);
            return result;
        }

        private static void ApplyBranch(TabletopChoiceResolutionResult result, TabletopChoiceBranch branch)
        {
            result.branchId = branch.branchId ?? string.Empty;
            result.resultCode = branch.resultCode ?? string.Empty;
            result.resultSummary = branch.resultSummary ?? string.Empty;
            result.effectId = branch.effectId ?? string.Empty;
            result.effectAmount = branch.effectAmount;
        }

        private static void ApplyFallbackResult(TabletopChoiceResolutionResult result)
        {
            result.branchId = "fallback";
            switch (result.outcome)
            {
                case TabletopOutcome.CriticalSuccess:
                case TabletopOutcome.Success:
                    result.resultCode = "success";
                    break;
                case TabletopOutcome.PartialSuccess:
                    result.resultCode = "partial_success";
                    break;
                default:
                    result.resultCode = "failure";
                    break;
            }
            result.resultSummary = result.resultCode;
        }

        private static TabletopChoiceBranch FindDeterministicBranch(TabletopChoiceOption option)
        {
            if (option.outcomes == null) return null;
            for (int i = 0; i < option.outcomes.Count; i++)
            {
                if (option.outcomes[i] != null && option.outcomes[i].outcome == TabletopOutcome.Success) return option.outcomes[i];
            }
            for (int i = 0; i < option.outcomes.Count; i++)
            {
                if (option.outcomes[i] != null && option.outcomes[i].outcome == TabletopOutcome.Failure) return option.outcomes[i];
            }
            return option.outcomes.Count > 0 ? option.outcomes[0] : null;
        }

        private static TabletopChoiceBranch FindBranch(TabletopChoiceOption option, TabletopOutcome outcome)
        {
            if (option.outcomes == null || option.outcomes.Count == 0) return null;
            TabletopChoiceBranch success = null;
            TabletopChoiceBranch failure = null;
            for (int i = 0; i < option.outcomes.Count; i++)
            {
                TabletopChoiceBranch branch = option.outcomes[i];
                if (branch == null) continue;
                if (branch.outcome == outcome) return branch;
                if (branch.outcome == TabletopOutcome.Success) success = branch;
                if (branch.outcome == TabletopOutcome.Failure) failure = branch;
            }
            if (outcome == TabletopOutcome.CriticalSuccess) return success ?? failure;
            if (outcome == TabletopOutcome.PartialSuccess) return success ?? failure;
            if (outcome == TabletopOutcome.Success) return failure;
            return null;
        }
    }
}