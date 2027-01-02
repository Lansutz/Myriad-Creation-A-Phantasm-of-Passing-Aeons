using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.WorldState;

namespace MyriadCreation.Simulation.Systems
{
    /// <summary>一次角色拼点的输入描述；D256 起优先用新体系（基本能力 + 专长），旧 attribute 仅供兼容回退。</summary>
    [Serializable]
    public sealed class CharacterContestRequest
    {
        public int characterId;
        /// <summary>D256：true 时按 basicAbility（+ 专长）构建画像；false 时回退旧 attribute。</summary>
        public bool usesBasicAbility;
        public TabletopBasicAbility basicAbility = TabletopBasicAbility.Strength;
        public bool hasSpecialty;
        public SpecialtyType specialty = SpecialtyType.Social;
        public TabletopAttribute attribute = TabletopAttribute.Overall;
        public string skillId = string.Empty;
        public int situationalModifier;
        public string label = string.Empty;

        public CharacterContestRequest()
        {
        }

        /// <summary>D256：新体系拼点请求。</summary>
        public CharacterContestRequest(int characterId, TabletopBasicAbility basicAbility, SpecialtyType? specialty,
            string skillId = "", int situationalModifier = 0, string label = "")
        {
            this.characterId = characterId;
            this.usesBasicAbility = true;
            this.basicAbility = basicAbility;
            this.hasSpecialty = specialty.HasValue;
            this.specialty = specialty ?? SpecialtyType.Social;
            this.skillId = skillId ?? string.Empty;
            this.situationalModifier = situationalModifier;
            this.label = label ?? string.Empty;
        }

        public CharacterContestRequest(int characterId, TabletopAttribute attribute, string skillId = "", int situationalModifier = 0, string label = "")
        {
            this.characterId = characterId;
            this.attribute = attribute;
            this.skillId = skillId ?? string.Empty;
            this.situationalModifier = situationalModifier;
            this.label = label ?? string.Empty;
        }
    }

    /// <summary>
    /// 规划大系统的统一检定入口（D216）：所有计划执行器通过这里做单项检定或角色间拼点。
    /// RNG 由“世界 seed + 当前日 + 稳定 checkId/checkIndex”派生，不依赖共享随机状态，便于复现与读档。
    /// </summary>
    public sealed class PlanCheckSystem
    {
        private readonly GameWorld _world;

        public TabletopCheckRules Rules { get; set; } = TabletopCheckRules.CreateDefault();

        public TabletopCheckResult LastSingleCheck { get; private set; }

        public TabletopContestResult LastContest { get; private set; }

        public TabletopChoiceResolutionResult LastChoice { get; private set; }

        public PlanCheckSystem(GameWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public Random CreateRng(string checkId, int checkIndex = 0)
        {
            int seed = _world != null ? _world.randomSeed : 0;
            int day = _world != null ? _world.currentDay : 0;
            int salt = unchecked(StableHash(checkId ?? string.Empty) * 31 + checkIndex);
            return DeterministicRandom.Create(seed, day, salt);
        }

        /// <summary>旧兼容入口：按旧 TabletopAttribute 构建画像；新代码用基本能力重载。</summary>
        public TabletopCheckProfile BuildProfile(CharacterData character, TabletopAttribute attribute, string skillId = null,
            int situationalModifier = 0, TabletopDiceExpression? diceOverride = null)
        {
            return CharacterCheckProfiles.Build(character, attribute, skillId, Rules, situationalModifier, diceOverride);
        }

        /// <summary>D256：新体系画像入口——基本能力 + 可选专长派生值 + 可选通用技能。</summary>
        public TabletopCheckProfile BuildProfile(CharacterData character, TabletopBasicAbility ability, SpecialtyType? specialty,
            string skillId = null, int situationalModifier = 0, TabletopDiceExpression? diceOverride = null)
        {
            return BuildBasicProfile(character, ability, specialty, skillId, situationalModifier, diceOverride);
        }

        public TabletopCheckProfile BuildProfile(int characterId, TabletopBasicAbility ability, SpecialtyType? specialty,
            string skillId = null, int situationalModifier = 0, TabletopDiceExpression? diceOverride = null)
        {
            CharacterData character = _world?.Characters?.GetCharacter(characterId);
            return BuildBasicProfile(character, ability, specialty, skillId, situationalModifier, diceOverride);
        }

        private TabletopCheckProfile BuildBasicProfile(CharacterData character, TabletopBasicAbility ability,
            SpecialtyType? specialty, string skillId, int situationalModifier, TabletopDiceExpression? diceOverride)
        {
            float attributeValue = character != null ? TabletopBasicAbilityRules.GetValue(character.basicAbilities, ability) : 0f;
            float specialtyValue = character != null && specialty.HasValue
                ? CharacterCheckProfiles.GetSpecialtyValue(character, specialty.Value) : 0f;
            float genericSkill = CharacterCheckProfiles.GetSkillValue(character, skillId);
            return BasicAbilityCheckProfiles.BuildFromValues(attributeValue, specialtyValue, Rules,
                situationalModifier, diceOverride, TabletopRollMode.Normal, null, genericSkill);
        }

        public TabletopCheckProfile BuildProfile(int characterId, TabletopAttribute attribute, string skillId = null,
            int situationalModifier = 0, TabletopDiceExpression? diceOverride = null)
        {
            CharacterData character = _world?.Characters?.GetCharacter(characterId);
            if (character == null)
            {
                return CharacterCheckProfiles.BuildFromValues(0f, 0f, Rules, situationalModifier, diceOverride);
            }
            return CharacterCheckProfiles.Build(character, attribute, skillId, Rules, situationalModifier, diceOverride);
        }

        public TabletopCheckResult ResolveSingle(int characterId, TabletopAttribute attribute, string skillId, int difficulty,
            string checkId, int checkIndex = 0, int situationalModifier = 0, TabletopDiceExpression? diceOverride = null)
        {
            TabletopCheckProfile profile = BuildProfile(characterId, attribute, skillId, situationalModifier, diceOverride);
            return ResolveSingle(profile, difficulty, checkId, checkIndex);
        }

        /// <summary>D256：新体系单项检定入口。</summary>
        public TabletopCheckResult ResolveSingle(int characterId, TabletopBasicAbility ability, SpecialtyType? specialty,
            string skillId, int difficulty, string checkId, int checkIndex = 0, int situationalModifier = 0,
            TabletopDiceExpression? diceOverride = null)
        {
            TabletopCheckProfile profile = BuildProfile(characterId, ability, specialty, skillId, situationalModifier, diceOverride);
            return ResolveSingle(profile, difficulty, checkId, checkIndex);
        }

        public TabletopCheckResult ResolveSingle(TabletopCheckProfile profile, int difficulty, string checkId, int checkIndex = 0)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            TabletopCheckResult result = TabletopCheckEngine.Resolve(profile, difficulty, CreateRng(checkId, checkIndex), Rules, checkId);
            LastSingleCheck = result;
            return result;
        }

        public TabletopContestResult ResolveCharacterContest(IReadOnlyList<CharacterContestRequest> requests, int winsNeeded,
            string checkId, int checkIndex = 0)
        {
            if (requests == null) throw new ArgumentNullException(nameof(requests));
            var contestants = new List<TabletopContestant>(requests.Count);
            for (int i = 0; i < requests.Count; i++)
            {
                CharacterContestRequest request = requests[i];
                if (request == null) throw new ArgumentException("requests contains null entry", nameof(requests));
                CharacterData character = _world?.Characters?.GetCharacter(request.characterId);
                TabletopCheckProfile profile;
                if (request.usesBasicAbility)
                {
                    profile = BuildBasicProfile(character, request.basicAbility,
                        request.hasSpecialty ? request.specialty : (SpecialtyType?)null, request.skillId, request.situationalModifier, null);
                }
                else
                {
                    profile = character != null
                        ? CharacterCheckProfiles.Build(character, request.attribute, request.skillId, Rules, request.situationalModifier)
                        : CharacterCheckProfiles.BuildFromValues(0f, 0f, Rules, request.situationalModifier);
                }
                string label = string.IsNullOrEmpty(request.label)
                    ? (character != null && !string.IsNullOrEmpty(character.fullName) ? character.fullName : "character#" + request.characterId)
                    : request.label;
                contestants.Add(new TabletopContestant(request.characterId.ToString(), label, profile));
            }
            return ResolveContest(contestants, winsNeeded, checkId, checkIndex);
        }

        public TabletopContestResult ResolveContest(IReadOnlyList<TabletopContestant> contestants, int winsNeeded,
            string checkId, int checkIndex = 0)
        {
            TabletopContestResult result = TabletopContestEngine.Resolve(contestants, winsNeeded, CreateRng(checkId, checkIndex), checkId);
            LastContest = result;
            return result;
        }

        public TabletopContestProbabilityResult CalculateProbabilities(IReadOnlyList<TabletopContestant> contestants, int winsNeeded = 1)
        {
            return TabletopContestEngine.CalculateProbabilities(contestants, winsNeeded);
        }

        /// <summary>把角色属性/技能复制成选项条件与预览使用的纯数据快照。</summary>
        public TabletopChoiceActorSnapshot BuildActorSnapshot(CharacterData character)
        {
            if (character == null) return new TabletopChoiceActorSnapshot { actorId = "-1" };
            var snapshot = new TabletopChoiceActorSnapshot { actorId = character.characterId.ToString() };
            for (int i = 0; i < 10; i++)
            {
                TabletopAttribute attribute = (TabletopAttribute)i;
                snapshot.SetAttribute(attribute, CharacterCheckProfiles.GetAttributeValue(character, attribute));
            }
            // D255：新体系快照——12 项基本能力 + 6 项专长派生值（有效值）。
            if (character.basicAbilities != null)
            {
                for (int i = 0; i < 12; i++)
                {
                    snapshot.basicAbilityValues[i] = TabletopBasicAbilityRules.GetValue(character.basicAbilities, (TabletopBasicAbility)i);
                }
                snapshot.hasBasicAbilityValues = true;
            }
            character.GetEffectiveStats(out float effProwess, out float effSocial, out float effMilitary,
                out float effManagement, out float effConspiracy, out float effScholarship, out _);
            snapshot.specialtyValues[(int)MyriadCreation.Content.Definitions.SpecialtyType.Prowess] = effProwess;
            snapshot.specialtyValues[(int)MyriadCreation.Content.Definitions.SpecialtyType.Social] = effSocial;
            snapshot.specialtyValues[(int)MyriadCreation.Content.Definitions.SpecialtyType.Military] = effMilitary;
            snapshot.specialtyValues[(int)MyriadCreation.Content.Definitions.SpecialtyType.Management] = effManagement;
            snapshot.specialtyValues[(int)MyriadCreation.Content.Definitions.SpecialtyType.Conspiracy] = effConspiracy;
            snapshot.specialtyValues[(int)MyriadCreation.Content.Definitions.SpecialtyType.Scholarship] = effScholarship;
            for (int i = 0; i < 6; i++)
            {
                snapshot.specialtyPracticeValues[i] = character.GetSpecialtyExperience((SpecialtyType)i);
            }
            if (character.unlockedPerks != null)
            {
                for (int i = 0; i < character.unlockedPerks.Count; i++) snapshot.AddPerk(character.unlockedPerks[i]);
            }
            if (character.skills != null)
            {
                foreach (KeyValuePair<string, float> pair in character.skills)
                {
                    snapshot.SetSkill(pair.Key, pair.Value);
                }
            }
            return snapshot;
        }

        public TabletopChoiceActorSnapshot BuildActorSnapshot(int characterId)
        {
            CharacterData character = _world?.Characters?.GetCharacter(characterId);
            if (character == null) return new TabletopChoiceActorSnapshot { actorId = characterId.ToString() };
            return BuildActorSnapshot(character);
        }

        /// <summary>CK3 风格选项评估：可见性、可用性、禁用原因、AI 权重与检定/拼点概率预览。</summary>
        public List<TabletopChoiceEvaluation> EvaluateChoices(int actorId, int targetId, IReadOnlyList<TabletopChoiceOption> options)
        {
            TabletopChoiceActorSnapshot actor = BuildActorSnapshot(actorId);
            TabletopChoiceActorSnapshot target = targetId >= 0 ? BuildActorSnapshot(targetId) : null;
            return TabletopChoiceEngine.EvaluateOptions(options, actor, target, Rules);
        }

        /// <summary>
        /// 逐目标选项预览（D226）：对同一选项在每个目标下分别评估可见性/禁用原因/AI 权重与选择前概率。
        /// 世界层只在选项标记 perTargetResolution 时调用；目标列表与目标政权列表按同下标配对（缺省 -1）。
        /// </summary>
        public List<TabletopChoiceTargetEvaluation> EvaluateChoiceForTargets(int actorId, IReadOnlyList<int> targetIds,
            IReadOnlyList<int> targetRealmIds, IReadOnlyList<TabletopChoiceOption> options, string optionId)
        {
            List<TabletopChoiceTargetEvaluation> result = new List<TabletopChoiceTargetEvaluation>();
            if (targetIds == null || targetIds.Count == 0) return result;
            for (int t = 0; t < targetIds.Count; t++)
            {
                int targetCharacterId = targetIds[t];
                int targetRealmId = targetRealmIds != null && t < targetRealmIds.Count ? targetRealmIds[t] : -1;
                var targetEvaluation = new TabletopChoiceTargetEvaluation
                {
                    targetCharacterId = targetCharacterId,
                    targetRealmId = targetRealmId
                };
                List<TabletopChoiceEvaluation> evaluations = EvaluateChoices(actorId, targetCharacterId, options);
                TabletopChoiceEvaluation match = null;
                for (int i = 0; i < evaluations.Count; i++)
                {
                    if (evaluations[i] != null && evaluations[i].optionId == (optionId ?? string.Empty))
                    {
                        match = evaluations[i];
                        break;
                    }
                }
                if (match == null)
                {
                    targetEvaluation.isVisible = false;
                    targetEvaluation.isEnabled = false;
                    targetEvaluation.disabledReason = "option_not_found";
                }
                else
                {
                    targetEvaluation.isVisible = match.isVisible;
                    targetEvaluation.isEnabled = match.isEnabled;
                    targetEvaluation.disabledReason = match.disabledReason ?? string.Empty;
                    targetEvaluation.effectiveAiWeight = match.effectiveAiWeight;
                    targetEvaluation.preview = match.preview;
                }
                result.Add(targetEvaluation);
            }
            return result;
        }

        public TabletopChoiceResolutionResult ResolveChoice(int actorId, int targetId, IReadOnlyList<TabletopChoiceOption> options,
            string optionId, string choiceId, int checkIndex = 0)
        {
            TabletopChoiceOption option = FindOption(options, optionId);
            if (option == null)
            {
                return new TabletopChoiceResolutionResult
                {
                    choiceId = choiceId ?? string.Empty,
                    optionId = optionId ?? string.Empty,
                    actorId = actorId,
                    targetId = targetId,
                    errorCode = "option_not_found"
                };
            }
            TabletopChoiceActorSnapshot actor = BuildActorSnapshot(actorId);
            TabletopChoiceActorSnapshot target = targetId >= 0 ? BuildActorSnapshot(targetId) : null;
            TabletopChoiceResolutionResult result = TabletopChoiceEngine.Resolve(option, actor, target, choiceId,
                CreateRng((choiceId ?? string.Empty) + "." + (optionId ?? string.Empty), checkIndex), Rules);
            if (result.checkResult != null) LastSingleCheck = result.checkResult;
            if (result.contestResult != null) LastContest = result.contestResult;
            LastChoice = result;
            return result;
        }

        /// <summary>由 AI 按权重选一个可见可用选项并结算；forcedOptionId 非空时强制选择该选项（例如玩家点击）。</summary>
        public TabletopChoiceResolutionResult ResolveChoiceByAi(int actorId, int targetId, IReadOnlyList<TabletopChoiceOption> options,
            string choiceId, int checkIndex = 0, string forcedOptionId = null)
        {
            if (!string.IsNullOrEmpty(forcedOptionId))
            {
                return ResolveChoice(actorId, targetId, options, forcedOptionId, choiceId, checkIndex);
            }
            List<TabletopChoiceEvaluation> evaluations = EvaluateChoices(actorId, targetId, options);
            TabletopChoiceEvaluation chosen = TabletopChoiceEngine.ChooseWeighted(evaluations,
                CreateRng((choiceId ?? string.Empty) + ".ai", checkIndex));
            if (chosen == null)
            {
                var unresolved = new TabletopChoiceResolutionResult
                {
                    choiceId = choiceId ?? string.Empty,
                    actorId = actorId,
                    targetId = targetId,
                    errorCode = "no_enabled_option",
                    resultSummary = "no visible enabled option"
                };
                LastChoice = unresolved;
                return unresolved;
            }
            TabletopChoiceResolutionResult result = ResolveChoice(actorId, targetId, options, chosen.optionId, choiceId, checkIndex);
            result.chosenByAi = true;
            LastChoice = result;
            return result;
        }

        private static TabletopChoiceOption FindOption(IReadOnlyList<TabletopChoiceOption> options, string optionId)
        {
            if (options == null) return null;
            for (int i = 0; i < options.Count; i++)
            {
                TabletopChoiceOption option = options[i];
                if (option != null && option.optionId == optionId) return option;
            }
            return null;
        }

        /// <summary>把选项结果写入计划：同时保留选项快照与底层单项/拼点快照。</summary>
        public static void RecordChoice(Plan plan, TabletopChoiceResolutionResult result)
        {
            if (plan == null || result == null) return;
            plan.lastChoiceId = result.choiceId ?? string.Empty;
            plan.lastChoiceOptionId = result.optionId ?? string.Empty;
            plan.lastChoiceResultCode = result.resultCode ?? string.Empty;
            if (result.checkResult != null) RecordSingleCheck(plan, result.checkResult);
            if (result.contestResult != null) RecordContest(plan, result.contestResult, result.actorId);
        }

        /// <summary>把单项检定快照写入计划，供存档/UI/后续计划执行器读取。</summary>
        public static void RecordSingleCheck(Plan plan, TabletopCheckResult result)
        {
            if (plan == null || result == null) return;
            plan.lastCheckId = result.checkId ?? string.Empty;
            plan.lastCheckBand = result.bandId ?? string.Empty;
            plan.lastCheckTotal = result.total;
            plan.lastCheckTarget = result.difficulty;
            plan.lastCheckSuccessProbability = (float)result.successProbability;
        }

        /// <summary>把拼点快照写入计划，并记录发起方视角的系列赛胜率。</summary>
        public static void RecordContest(Plan plan, TabletopContestResult result, int initiatorCharacterId)
        {
            if (plan == null || result == null) return;
            plan.lastCheckId = result.contestId ?? string.Empty;
            plan.lastCheckBand = "contest";
            plan.lastCheckTotal = result.resolvedRounds;
            plan.lastCheckTarget = result.winsNeeded;
            plan.lastContestWinnerId = result.winnerContestantId ?? string.Empty;
            plan.lastContestRounds = result.resolvedRounds;
            plan.lastContestWinProbability = 0f;
            string initiator = initiatorCharacterId.ToString();
            if (result.contestantIds != null && result.seriesWinProbabilities != null)
            {
                for (int i = 0; i < result.contestantIds.Count && i < result.seriesWinProbabilities.Count; i++)
                {
                    if (result.contestantIds[i] == initiator)
                    {
                        plan.lastContestWinProbability = (float)result.seriesWinProbabilities[i];
                        break;
                    }
                }
            }
            plan.lastCheckSuccessProbability = plan.lastContestWinProbability;
        }

        private static int StableHash(string text)
        {
            unchecked
            {
                const int offset = unchecked((int)2166136261u);
                const int prime = 16777619;
                int hash = offset;
                for (int i = 0; i < text.Length; i++)
                {
                    hash ^= text[i];
                    hash *= prime;
                }
                return hash;
            }
        }
    }
}