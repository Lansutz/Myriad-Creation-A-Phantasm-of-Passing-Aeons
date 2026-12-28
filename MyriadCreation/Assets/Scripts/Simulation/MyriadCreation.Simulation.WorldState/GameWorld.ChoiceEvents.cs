using System;
using System.Collections.Generic;
using MyriadCreation.Core;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.Events;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;

namespace MyriadCreation.Simulation.WorldState
{
    /// <summary>
    /// D217 事件系统世界接线：把 EventDirector 的纯规则接到人物/政权/内容目录与效果执行上。
    /// 采用“待决收件箱”模式：每日最多为每政权评估一个事件，入队后等待玩家或 AI 选择处理；
    /// 不强制暂停、不刷屏，不把事件当作核心操作的唯一入口。
    /// </summary>
    public partial class GameWorld
    {
        private EventDirector _choiceEvents;
        private readonly Dictionary<int, int> _choiceEventLastScheduleDay = new Dictionary<int, int>();
        private const int ChoiceEventMinDaysBetweenPerRealm = 30;

        public EventDirector ChoiceEvents => _choiceEvents ?? (_choiceEvents = new EventDirector());

        public int ChoiceEventPendingCount => ChoiceEvents.PendingCount;

        /// <summary>把事件目录中的定义装入运行态；已装过不会重复注册。</summary>
        public void EnsureChoiceEventDefinitions()
        {
            EventDirector director = ChoiceEvents;
            if (director.DefinitionCount > 0) return;
            foreach (EventDefinition definition in EventCatalog.All.Values)
            {
                if (!director.Register(definition, out string error))
                {
                    UnityEngine.Debug.LogWarning("[ChoiceEvents] 跳过无效事件定义：" + error);
                }
            }
        }

        public void ResetChoiceEventRuntime()
        {
            _choiceEventLastScheduleDay.Clear();
            _choiceEvents?.Clear();
        }

        private void TickChoiceEvents(int absoluteDay)
        {
            EnsureChoiceEventDefinitions();
            EventDirector director = ChoiceEvents;
            if (director.DefinitionCount == 0) return;
            director.Expire(absoluteDay);
            if (_characterManager == null || realms == null) return;
            if (director.PendingCount >= director.MaxPendingTotal) return;

            foreach (RealmData realm in realms.Values)
            {
                if (realm == null || director.PendingCount >= director.MaxPendingTotal) continue;
                if (_choiceEventLastScheduleDay.TryGetValue(realm.realmId, out int lastDay)
                    && absoluteDay - lastDay < ChoiceEventMinDaysBetweenPerRealm)
                {
                    continue;
                }
                CharacterData ruler = _characterManager.GetCharacter(realm.GetSupremeRulerId());
                if (ruler == null || !ruler.isAlive) continue;
                EventActorFacts actorFacts = BuildEventActorFacts(ruler, realm);
                EventRealmFacts realmFacts = new EventRealmFacts { realmId = realm.realmId, treasury = realm.treasury, stability = realm.stability };

                var candidates = new List<(EventDefinition definition, CharacterData target, EventActorFacts targetFacts, int weight)>();
                int totalWeight = 0;
                foreach (EventDefinition definition in director.Definitions)
                {
                    if (definition == null || definition.scope != EventScopeType.Realm) continue;
                    CharacterData target = PickChoiceEventTarget(realm, ruler, definition.targetPolicy);
                    EventActorFacts targetFacts = target != null ? BuildEventActorFacts(target, realm) : null;
                    int weight = director.EvaluateWeight(definition, actorFacts, targetFacts, realmFacts, absoluteDay);
                    if (weight <= 0) continue;
                    candidates.Add((definition, target, targetFacts, weight));
                    totalWeight += weight;
                }
                if (candidates.Count == 0 || totalWeight <= 0) continue;

                System.Random rng = DeterministicRandom.Create(randomSeed, absoluteDay, unchecked(realm.realmId * 31 + 811));
                int roll = rng.Next(totalWeight);
                int cursor = 0;
                EventDefinition picked = candidates[0].definition;
                CharacterData pickedTarget = candidates[0].target;
                for (int i = 0; i < candidates.Count; i++)
                {
                    cursor += candidates[i].weight;
                    if (roll < cursor)
                    {
                        picked = candidates[i].definition;
                        pickedTarget = candidates[i].target;
                        break;
                    }
                }
                EventActorFacts pickedTargetFacts = pickedTarget != null ? BuildEventActorFacts(pickedTarget, realm) : null;
                PendingChoiceEvent queued = director.TryEnqueue(picked, realm.realmId, actorFacts, pickedTargetFacts, realmFacts, absoluteDay);
                if (queued != null)
                {
                    _choiceEventLastScheduleDay[realm.realmId] = absoluteDay;
                }
            }
        }

        private CharacterData PickChoiceEventTarget(RealmData realm, CharacterData ruler, EventTargetPolicy policy)
        {
            if (policy == EventTargetPolicy.None || ruler == null || _characterManager == null) return null;
            switch (policy)
            {
                case EventTargetPolicy.Spouse:
                    return ruler.spouseId > 0 ? _characterManager.GetCharacter(ruler.spouseId) : null;
                case EventTargetPolicy.Acquainted:
                {
                    if (ruler.acquaintances == null || ruler.acquaintances.Count == 0) return null;
                    List<int> ids = new List<int>(ruler.acquaintances.Keys);
                    ids.Sort();
                    for (int i = 0; i < ids.Count; i++)
                    {
                        CharacterData candidate = _characterManager.GetCharacter(ids[i]);
                        if (candidate != null && candidate.isAlive && candidate.characterId != ruler.characterId) return candidate;
                    }
                    return null;
                }
                case EventTargetPolicy.OfficeHolder:
                {
                    if (realm.officeHolders == null) return null;
                    List<int> slots = new List<int>(realm.officeHolders.Keys);
                    slots.Sort();
                    for (int i = 0; i < slots.Count; i++)
                    {
                        CharacterData candidate = _characterManager.GetCharacter(realm.officeHolders[slots[i]]);
                        if (candidate != null && candidate.isAlive && candidate.characterId != ruler.characterId) return candidate;
                    }
                    return null;
                }
                case EventTargetPolicy.AdminDivisionHolder:
                {
                    if (realm.adminDivisions == null) return null;
                    for (int i = 0; i < realm.adminDivisions.Count; i++)
                    {
                        AdminDivision division = realm.adminDivisions[i];
                        if (division == null || division.holderCharacterId <= 0 || division.holderCharacterId == ruler.characterId) continue;
                        CharacterData candidate = _characterManager.GetCharacter(division.holderCharacterId);
                        if (candidate != null && candidate.isAlive) return candidate;
                    }
                    return null;
                }
                case EventTargetPolicy.Courtier:
                case EventTargetPolicy.AnyAdult:
                {
                    List<CharacterData> pool = _characterManager.GetCharactersByRealm(realm.realmId);
                    if (pool == null) return null;
                    for (int i = 0; i < pool.Count; i++)
                    {
                        CharacterData candidate = pool[i];
                        if (candidate == null || !candidate.isAlive || candidate.characterId == ruler.characterId) continue;
                        if (policy == EventTargetPolicy.AnyAdult && candidate.age < 16) continue;
                        if (policy == EventTargetPolicy.Courtier
                            && (candidate.role == CharacterRole.Ruler || candidate.role == CharacterRole.Heir || candidate.role == CharacterRole.Spouse))
                        {
                            continue;
                        }
                        return candidate;
                    }
                    return null;
                }
                default:
                    return null;
            }
        }

        private EventActorFacts BuildEventActorFacts(CharacterData character, RealmData realm)
        {
            EventActorFacts facts = new EventActorFacts
            {
                characterId = character.characterId,
                realmId = character.realmId,
                isAlive = character.isAlive,
                isRuler = realm != null && realm.GetSupremeRulerId() == character.characterId,
                stress = character.stress,
                notoriety = character.notoriety,
                prestige = character.prestige,
                gold = character.gold
            };
            for (int i = 0; i < 10; i++)
            {
                TabletopAttribute attribute = (TabletopAttribute)i;
                facts.SetAttribute(attribute, CharacterCheckProfiles.GetAttributeValue(character, attribute));
            }
            if (character.skills != null)
            {
                foreach (KeyValuePair<string, float> pair in character.skills) facts.SetSkill(pair.Key, pair.Value);
            }
            if (character.traits != null)
            {
                for (int i = 0; i < character.traits.Count; i++)
                {
                    PersonalityTrait trait = character.traits[i];
                    if (trait != null && !string.IsNullOrEmpty(trait.traitId)) facts.traits.Add(trait.traitId);
                }
            }
            if (facts.isRuler && realm != null)
            {
                facts.officeKeys.Add("monarch");
                string primary = RealmCharacterKnowledge.PrimaryTitleKey(realm);
                if (!string.IsNullOrEmpty(primary)) facts.officeKeys.Add(primary);
            }
            if (realm != null && realm.officeHolders != null)
            {
                foreach (KeyValuePair<int, int> holder in realm.officeHolders)
                {
                    if (holder.Value == character.characterId)
                    {
                        facts.officeKeys.Add("office:" + holder.Key);
                        facts.officeKeys.Add(holder.Key.ToString());
                    }
                }
            }
            if (realm != null && realm.adminDivisions != null)
            {
                for (int i = 0; i < realm.adminDivisions.Count; i++)
                {
                    AdminDivision division = realm.adminDivisions[i];
                    if (division != null && division.holderCharacterId == character.characterId)
                    {
                        string key = RealmCharacterKnowledge.AdminTitleKey(realm, division);
                        if (!string.IsNullOrEmpty(key))
                        {
                            facts.officeKeys.Add(key);
                            facts.officeKeys.Add("admin:" + key);
                        }
                        facts.officeKeys.Add("division:" + division.divisionId);
                    }
                }
            }
            if (character.acquaintances != null)
            {
                foreach (int otherId in character.acquaintances.Keys) facts.acquaintanceIds.Add(otherId);
            }
            if (character.relations != null)
            {
                foreach (int otherId in character.relations.Keys) facts.acquaintanceIds.Add(otherId);
            }
            return facts;
        }

        public List<TabletopChoiceOption> GetPendingChoiceOptions(string instanceId)
        {
            EnsureChoiceEventDefinitions();
            PendingChoiceEvent pending = ChoiceEvents.FindPending(instanceId);
            List<TabletopChoiceOption> options = new List<TabletopChoiceOption>();
            if (pending == null || !ChoiceEvents.TryGetDefinition(pending.eventId, out EventDefinition definition)) return options;
            for (int i = 0; i < definition.options.Count; i++)
            {
                if (definition.options[i] != null) options.Add(definition.options[i].ToChoiceOption());
            }
            return options;
        }

        /// <summary>玩家界面用：当前待决事件各选项的可见/禁用原因与选择前概率预览（与结算同一套 D216b 规则）。</summary>
        public List<TabletopChoiceEvaluation> EvaluatePendingChoiceEventOptions(string instanceId)
        {
            PendingChoiceEvent pending = ChoiceEvents.FindPending(instanceId);
            if (pending == null) return new List<TabletopChoiceEvaluation>();
            List<TabletopChoiceOption> options = GetPendingChoiceOptions(instanceId);
            return PlanChecks.EvaluateChoices(pending.actorCharacterId, pending.targetCharacterId, options);
        }

        public EventResolutionOutcome ResolvePendingChoiceEvent(string instanceId, string optionId, int choiceIndex = 0)
        {
            EnsureChoiceEventDefinitions();
            PendingChoiceEvent pending = ChoiceEvents.FindPending(instanceId);
            if (pending == null) return new EventResolutionOutcome { errorCode = "instance_not_found", instanceId = instanceId ?? string.Empty };
            if (!ChoiceEvents.TryGetDefinition(pending.eventId, out EventDefinition definition))
            {
                return new EventResolutionOutcome { errorCode = "event_definition_missing", instanceId = pending.instanceId };
            }
            List<TabletopChoiceOption> options = new List<TabletopChoiceOption>();
            for (int i = 0; i < definition.options.Count; i++)
            {
                if (definition.options[i] != null) options.Add(definition.options[i].ToChoiceOption());
            }
            TabletopChoiceResolutionResult choice = PlanChecks.ResolveChoice(
                pending.actorCharacterId, pending.targetCharacterId, options, optionId, "event." + pending.instanceId, choiceIndex);
            return FinalizeChoiceEvent(pending, choice);
        }

        /// <summary>AI 处理待决事件：与玩家共用可见/可用选项与权重规则，不存在隐藏选项作弊。</summary>
        public EventResolutionOutcome ResolvePendingChoiceEventByAi(string instanceId, int choiceIndex = 0)
        {
            EnsureChoiceEventDefinitions();
            PendingChoiceEvent pending = ChoiceEvents.FindPending(instanceId);
            if (pending == null) return new EventResolutionOutcome { errorCode = "instance_not_found", instanceId = instanceId ?? string.Empty };
            if (!ChoiceEvents.TryGetDefinition(pending.eventId, out EventDefinition definition))
            {
                return new EventResolutionOutcome { errorCode = "event_definition_missing", instanceId = pending.instanceId };
            }
            List<TabletopChoiceOption> options = new List<TabletopChoiceOption>();
            for (int i = 0; i < definition.options.Count; i++)
            {
                if (definition.options[i] != null) options.Add(definition.options[i].ToChoiceOption());
            }
            TabletopChoiceResolutionResult choice = PlanChecks.ResolveChoiceByAi(
                pending.actorCharacterId, pending.targetCharacterId, options, "event." + pending.instanceId, choiceIndex);
            return FinalizeChoiceEvent(pending, choice);
        }

        private EventResolutionOutcome FinalizeChoiceEvent(PendingChoiceEvent pending, TabletopChoiceResolutionResult choice)
        {
            int absoluteDay = OfficeSystem.AbsoluteDay(currentYear, currentDay);
            EventResolutionOutcome outcome = ChoiceEvents.Resolve(pending.instanceId, choice, absoluteDay);
            if (outcome.isResolved)
            {
                ApplyChoiceEventEffects(outcome);
            }
            return outcome;
        }

        private void ApplyChoiceEventEffects(EventResolutionOutcome outcome)
        {
            if (outcome == null || outcome.effects == null) return;
            CharacterData actor = _characterManager?.GetCharacter(outcome.actorCharacterId);
            CharacterData target = outcome.targetCharacterId >= 0 ? _characterManager?.GetCharacter(outcome.targetCharacterId) : null;
            int absoluteDay = OfficeSystem.AbsoluteDay(currentYear, currentDay);
            for (int i = 0; i < outcome.effects.Count; i++)
            {
                EventEffectDefinition effect = outcome.effects[i];
                if (effect == null) continue;
                CharacterData subject = effect.subject == EventEffectSubject.Target ? target : effect.subject == EventEffectSubject.Actor ? actor : null;
                switch (effect.kind)
                {
                    case EventEffectKind.Notoriety:
                        subject?.ModifyNotoriety(effect.amount);
                        break;
                    case EventEffectKind.Stress:
                        if (subject != null) subject.stress = UnityEngine.Mathf.Clamp(subject.stress + effect.amount, 0f, 100f);
                        break;
                    case EventEffectKind.Prestige:
                        if (subject != null) subject.prestige += effect.amount;
                        break;
                    case EventEffectKind.Gold:
                        if (subject != null) subject.gold = UnityEngine.Mathf.Max(0f, subject.gold + effect.amount);
                        break;
                    case EventEffectKind.OpinionActorToTarget:
                        if (actor != null && target != null && target.isAlive)
                        {
                            actor.ModifyRelation(target.characterId, effect.amount, "event:" + outcome.eventId);
                        }
                        break;
                    case EventEffectKind.Acquaintance:
                        if (actor != null && target != null)
                        {
                            CharacterAcquaintanceSystem.Meet(actor, target, absoluteDay, "event:" + outcome.eventId);
                        }
                        break;
                    case EventEffectKind.RealmKnowledge:
                        if (target != null && outcome.realmId >= 0)
                        {
                            // 事件/传闻渠道得知的人物：不带头衔挂接来源（viaTitle 空），与“官职/头衔挂接”区分。
                            CharacterKnowledgeRegistry.Learn(outcome.realmId, target, absoluteDay, "event:" + outcome.eventId, "");
                        }
                        break;
                    case EventEffectKind.RealmTreasury:
                        if (realms != null && realms.TryGetValue(outcome.realmId, out RealmData treasuryRealm))
                        {
                            treasuryRealm.treasury = UnityEngine.Mathf.Max(0f, treasuryRealm.treasury + effect.amount);
                        }
                        break;
                    case EventEffectKind.RealmStability:
                        if (realms != null && realms.TryGetValue(outcome.realmId, out RealmData stabilityRealm))
                        {
                            stabilityRealm.stability = UnityEngine.Mathf.Clamp(stabilityRealm.stability + effect.amount, 0f, 100f);
                        }
                        break;
                    case EventEffectKind.Chronicle:
                        if (outcome.realmId >= 0)
                        {
                            string text = string.IsNullOrEmpty(effect.detail) ? outcome.eventId : effect.detail;
                            GetChronicle()?.Add("choice_event." + outcome.eventId, text, true, outcome.realmId);
                        }
                        break;
                }
            }
        }
    }
}