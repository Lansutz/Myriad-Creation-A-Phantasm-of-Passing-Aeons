using System;
using System.Collections.Generic;
using MyriadCreation.Core;
using MyriadCreation.Core.Data;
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
        private EventSituationDirector _eventSituations;
        private bool _situationDefinitionsRegistered;
        private readonly Dictionary<int, int> _choiceEventLastScheduleDay = new Dictionary<int, int>();
        private readonly Dictionary<int, HashSet<int>> _choiceEventNeighborCache = new Dictionary<int, HashSet<int>>();
        private int _choiceEventNeighborCacheDay = int.MinValue;
        private const int ChoiceEventMinDaysBetweenPerRealm = 30;

        /// <summary>D244：候选显著性策略（同分类近期/待决重复衰减），只影响抽取权重，不改变条件与冷却。</summary>
        public EventSaliencePolicy EventSalience { get; } = new EventSaliencePolicy();

        public EventDirector ChoiceEvents => _choiceEvents ?? (_choiceEvents = new EventDirector());

        /// <summary>D241：持续事态运行态（定义来自 SituationCatalog，每日 Tick 推进）。</summary>
        public EventSituationDirector EventSituations => _eventSituations ?? (_eventSituations = new EventSituationDirector());

        public int ChoiceEventPendingCount => ChoiceEvents.PendingCount;

        /// <summary>D248：某政权持续事态的应对方式取舍预览（读取该政权当前国库余额）。</summary>
        public SituationApproachPreview GetSituationApproachPreview(string situationId, int realmId)
        {
            EnsureChoiceEventDefinitions();
            float treasury = 0f;
            if (realms != null && realms.TryGetValue(realmId, out RealmData realm) && realm != null)
            {
                treasury = realm.treasury;
            }
            return EventSituations.GetApproachPreview(situationId, realmId, treasury);
        }

        /// <summary>
        /// UI 待决收件箱视图（按政权过滤；realmId &lt; 0 返回全部）：事件标题/正文 + 每个待决实例的
        /// 选项可见性、禁用原因、选择前概率预览。排序按优先级降序、创建日升序、实例号稳定次序。
        /// </summary>
        public List<ChoiceEventInboxItem> GetPendingChoiceEventInbox(int realmId = -1)
        {
            EnsureChoiceEventDefinitions();
            List<ChoiceEventInboxItem> items = new List<ChoiceEventInboxItem>();
            IReadOnlyList<PendingChoiceEvent> pending = ChoiceEvents.Pending;
            for (int i = 0; i < pending.Count; i++)
            {
                PendingChoiceEvent item = pending[i];
                if (item == null || (realmId >= 0 && item.realmId != realmId)) continue;
                if (!ChoiceEvents.TryGetDefinition(item.eventId, out EventDefinition definition)) continue;
                int currentDay = _diplomacyManager != null ? _diplomacyManager.CurrentDay : -1;
                int daysUntilExpiry = item.expiresDay > 0 && currentDay >= 0 ? item.expiresDay - currentDay : -1;
                EventNotificationPresentation notification = EventNotificationRules.Resolve(definition, daysUntilExpiry);
                items.Add(new ChoiceEventInboxItem
                {
                    instanceId = item.instanceId,
                    eventId = item.eventId,
                    category = definition.category ?? string.Empty,
                    title = definition.title ?? string.Empty,
                    body = definition.body ?? string.Empty,
                    realmId = item.realmId,
                    actorCharacterId = item.actorCharacterId,
                    targetCharacterId = item.targetCharacterId,
                    targetCharacterIds = item.targetCharacterIds != null ? new List<int>(item.targetCharacterIds) : new List<int>(),
                    targetRealmIds = item.targetRealmIds != null ? new List<int>(item.targetRealmIds) : new List<int>(),
                    createdDay = item.createdDay,
                    expiresDay = item.expiresDay,
                    priority = item.priority,
                    messageTier = notification.tier,
                    notificationEscalated = notification.escalated,
                    notificationReason = notification.reason,
                    options = EvaluatePendingChoiceEventOptions(item.instanceId)
                });
            }
            items.Sort((a, b) =>
            {
                int cmp = b.priority.CompareTo(a.priority);
                if (cmp != 0) return cmp;
                cmp = a.createdDay.CompareTo(b.createdDay);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a.instanceId, b.instanceId);
            });
            return items;
        }

        /// <summary>最近已结算事件历史（按政权过滤，倒序、最多 max 条）；用于编年史/UI 复盘。</summary>
        public List<EventHistoryRecord> GetRecentChoiceEventHistory(int realmId = -1, int max = 20)
        {
            List<EventHistoryRecord> list = new List<EventHistoryRecord>();
            if (max <= 0) return list;
            IReadOnlyList<EventHistoryRecord> history = ChoiceEvents.History;
            for (int i = history.Count - 1; i >= 0 && list.Count < max; i--)
            {
                EventHistoryRecord record = history[i];
                if (record == null || (realmId >= 0 && record.realmId != realmId)) continue;
                list.Add(record);
            }
            return list;
        }

        /// <summary>尚未到期的延迟后续事件（只读诊断/UI 展示）。</summary>
        public List<ScheduledChoiceEvent> GetScheduledChoiceEvents(int realmId = -1)
        {
            List<ScheduledChoiceEvent> list = new List<ScheduledChoiceEvent>();
            IReadOnlyList<ScheduledChoiceEvent> scheduled = ChoiceEvents.Scheduled;
            for (int i = 0; i < scheduled.Count; i++)
            {
                ScheduledChoiceEvent item = scheduled[i];
                if (item == null || (realmId >= 0 && item.realmId != realmId)) continue;
                list.Add(item);
            }
            return list;
        }

        /// <summary>把事件目录中的定义装入运行态；已装过不会重复注册。</summary>
        public void EnsureChoiceEventDefinitions()
        {
            EventDirector director = ChoiceEvents;
            if (director.DefinitionCount == 0)
            {
                if (EventCatalog.SaliencePolicy != null) EventSalience.CopyFrom(EventCatalog.SaliencePolicy);
                foreach (EventDefinition definition in EventCatalog.All.Values)
                {
                    if (!director.Register(definition, out string error))
                    {
                        UnityEngine.Debug.LogWarning("[ChoiceEvents] 跳过无效事件定义：" + error);
                    }
                }
            }
            if (!_situationDefinitionsRegistered)
            {
                _situationDefinitionsRegistered = true;
                EventSituationDirector situations = EventSituations;
                foreach (SituationDefinition definition in SituationCatalog.All.Values)
                {
                    if (!situations.Register(definition, out string error))
                    {
                        UnityEngine.Debug.LogWarning("[ChoiceEvents] 跳过无效事态定义：" + error);
                    }
                }
            }
        }

        public void ResetChoiceEventRuntime()
        {
            _choiceEventLastScheduleDay.Clear();
            _choiceEventNeighborCache.Clear();
            _choiceEventNeighborCacheDay = int.MinValue;
            _choiceEvents?.Clear();
            _eventSituations?.Clear();
            _situationDefinitionsRegistered = false;
        }

        private void TickChoiceEvents(int absoluteDay)
        {
            EnsureChoiceEventDefinitions();
            EventDirector director = ChoiceEvents;
            if (director.DefinitionCount == 0) return;
            director.Expire(absoluteDay);
            director.ExpireMemoryFlags(absoluteDay);
            if (_characterManager == null || realms == null) return;
            EnsureChoiceEventNeighbors(absoluteDay);
            TickEventSituations(absoluteDay);

            // 先处理已到期的延迟后续事件（事件链），再考虑新的随机候选。
            List<ScheduledChoiceEvent> dueScheduled = director.CollectDueScheduled(absoluteDay);
            for (int i = 0; i < dueScheduled.Count; i++)
            {
                TryEnqueueScheduledChoiceEvent(dueScheduled[i], absoluteDay);
            }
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
                EventRealmFacts realmFacts = BuildEventRealmFacts(realm);
                System.Random rng = DeterministicRandom.Create(randomSeed, absoluteDay, unchecked(realm.realmId * 31 + 811));

                var candidates = new List<(EventDefinition definition, List<EventActorFacts> targetFactsList,
                    List<EventRealmFacts> targetRealmFactsList, int weight)>();
                var candidateInputs = new List<EventCandidateInput>();
                foreach (EventDefinition definition in director.Definitions)
                {
                    if (definition == null || definition.scope != EventScopeType.Realm || definition.scheduledOnly) continue;
                    List<CharacterData> targets = PickChoiceEventTargets(realm, ruler, definition.targetPolicy, definition.maxTargets, rng);
                    int takeCount = Math.Min(targets != null ? targets.Count : 0, definition.maxTargets < 1 ? 1 : definition.maxTargets);
                    List<EventActorFacts> targetFactsList = new List<EventActorFacts>(takeCount);
                    List<EventRealmFacts> targetRealmFactsList = new List<EventRealmFacts>(takeCount);
                    for (int t = 0; t < takeCount; t++)
                    {
                        CharacterData target = targets[t];
                        RealmData targetRealm = ResolveTargetRealm(realm, target);
                        targetFactsList.Add(BuildEventActorFacts(target, targetRealm));
                        targetRealmFactsList.Add(targetRealm != null && targetRealm.realmId != realm.realmId
                            ? BuildEventRealmFacts(targetRealm, realm)
                            : realmFacts);
                    }
                    EventActorFacts primaryFacts = targetFactsList.Count > 0 ? targetFactsList[0] : null;
                    EventRealmFacts primaryRealmFacts = targetRealmFactsList.Count > 0 ? targetRealmFactsList[0] : realmFacts;
                    int weight = director.EvaluateWeight(definition, actorFacts, primaryFacts, realmFacts, absoluteDay, primaryRealmFacts, targetFactsList);
                    if (weight <= 0) continue;
                    candidates.Add((definition, targetFactsList, targetRealmFactsList, weight));
                    candidateInputs.Add(new EventCandidateInput
                    {
                        eventId = definition.id,
                        category = GetEventSalienceKey(definition),
                        baseWeight = weight,
                        priority = definition.priority
                    });
                }
                if (candidates.Count == 0) continue;

                List<EventCandidateScore> scores = EventCandidateSelector.Score(candidateInputs,
                    BuildEventCategoryRecency(director, realm.realmId, absoluteDay), EventSalience);
                int totalEffectiveWeight = EventCandidateSelector.TotalWeight(scores);
                if (totalEffectiveWeight <= 0) continue;
                int roll = rng.Next(totalEffectiveWeight);
                EventCandidateScore pickedScore = EventCandidateSelector.Pick(scores, roll);
                if (pickedScore == null || pickedScore.candidateIndex < 0 || pickedScore.candidateIndex >= candidates.Count) continue;
                EventDefinition picked = candidates[pickedScore.candidateIndex].definition;
                List<EventActorFacts> pickedTargetFacts = candidates[pickedScore.candidateIndex].targetFactsList;
                List<EventRealmFacts> pickedTargetRealmFacts = candidates[pickedScore.candidateIndex].targetRealmFactsList;
                PendingChoiceEvent queued = director.TryEnqueueMulti(picked, realm.realmId, actorFacts, pickedTargetFacts,
                    realmFacts, absoluteDay, pickedTargetRealmFacts);
                if (queued != null)
                {
                    _choiceEventLastScheduleDay[realm.realmId] = absoluteDay;
                }
            }
        }

        /// <summary>D245：显著性分组键优先用 salienceGroup，缺失时回落到 category。</summary>
        private static string GetEventSalienceKey(EventDefinition definition)
        {
            if (definition == null) return string.Empty;
            return string.IsNullOrWhiteSpace(definition.salienceGroup) ? definition.category : definition.salienceGroup;
        }

        /// <summary>统计某政权在当前回溯窗口内的同分类已结算事件与待决事件数量，供 D244 显著性评分消费。</summary>
        private List<EventCategoryRecency> BuildEventCategoryRecency(EventDirector director, int realmId, int absoluteDay)
        {
            Dictionary<string, EventCategoryRecency> byCategory = new Dictionary<string, EventCategoryRecency>(StringComparer.Ordinal);
            EventCategoryRecency Get(string category)
            {
                if (!byCategory.TryGetValue(category, out EventCategoryRecency entry))
                {
                    entry = new EventCategoryRecency { category = category };
                    byCategory[category] = entry;
                }
                return entry;
            }
            int window = EventSalience != null ? EventSalience.repeatWindowDays : 0;
            if (director.History != null)
            {
                for (int i = 0; i < director.History.Count; i++)
                {
                    EventHistoryRecord record = director.History[i];
                    if (record == null || string.IsNullOrWhiteSpace(record.eventId)) continue;
                    if (window > 0 && (absoluteDay < record.resolvedDay || absoluteDay - record.resolvedDay > window)) continue;
                    if (window <= 0) continue;
                    if (!director.TryGetDefinition(record.eventId, out EventDefinition definition) || definition == null) continue;
                    string key = GetEventSalienceKey(definition);
                    if (string.IsNullOrWhiteSpace(key)) continue;
                    Get(key).recentCount++;
                }
            }
            if (director.Pending != null)
            {
                for (int i = 0; i < director.Pending.Count; i++)
                {
                    PendingChoiceEvent pending = director.Pending[i];
                    if (pending == null || pending.realmId != realmId) continue;
                    if (!director.TryGetDefinition(pending.eventId, out EventDefinition definition) || definition == null) continue;
                    string key = GetEventSalienceKey(definition);
                    if (string.IsNullOrWhiteSpace(key)) continue;
                    Get(key).pendingCount++;
                }
            }
            return new List<EventCategoryRecency>(byCategory.Values);
        }

        private EventRealmFacts BuildEventRealmFacts(RealmData realm, RealmData actorRealm = null)
        {
            EventRealmFacts facts = new EventRealmFacts
            {
                realmId = realm.realmId,
                treasury = realm.treasury,
                stability = realm.stability
            };
            if (_choiceEvents != null)
            {
                List<string> flags = _choiceEvents.GetMemoryFlags(realm.realmId, -1);
                for (int i = 0; i < flags.Count; i++) facts.memoryFlags.Add(flags[i]);
            }
            if (_organizations != null)
            {
                List<DiplomaticOrganization> realmOrganizations = _organizations.GetOrganizationsOfRealm(realm.realmId);
                for (int i = 0; i < realmOrganizations.Count; i++)
                {
                    DiplomaticOrganization organization = realmOrganizations[i];
                    if (organization == null) continue;
                    facts.organizationIds.Add(organization.organizationId);
                    string roleKey = _organizations.GetMemberRole(organization.organizationId, realm.realmId);
                    if (!string.IsNullOrEmpty(roleKey))
                    {
                        if (!facts.organizationRoles.TryGetValue(organization.organizationId, out HashSet<string> roles))
                        {
                            roles = new HashSet<string>();
                            facts.organizationRoles[organization.organizationId] = roles;
                        }
                        roles.Add(roleKey.Trim());
                    }
                }
            }
            if (actorRealm != null && actorRealm.realmId != realm.realmId)
            {
                if (_diplomacyManager != null)
                {
                    MyriadCreation.Simulation.State.DiplomaticRelation relation = _diplomacyManager.GetRelation(actorRealm.realmId, realm.realmId);
                    facts.relationToActor = relation != null ? relation.relation : 0f;
                    facts.hasDiplomaticRelations = relation != null && relation.hasDiplomaticRelations;
                    facts.isAtWar = _diplomacyManager.AreAtWar(actorRealm.realmId, realm.realmId);
                    facts.isTruceActive = relation != null && relation.truceUntilDay >= 0
                        && _diplomacyManager.CurrentDay < relation.truceUntilDay;
                    List<Alliance> actorAlliances = _diplomacyManager.GetAlliancesOfRealm(actorRealm.realmId);
                    if (actorAlliances != null)
                    {
                        for (int i = 0; i < actorAlliances.Count; i++)
                        {
                            Alliance alliance = actorAlliances[i];
                            if (alliance == null || !alliance.isActive || alliance.IsExpired(_diplomacyManager.CurrentDay)) continue;
                            int otherRealmId = alliance.realmAId == actorRealm.realmId ? alliance.realmBId
                                : alliance.realmBId == actorRealm.realmId ? alliance.realmAId : -1;
                            if (otherRealmId == realm.realmId)
                            {
                                facts.isAlliedWithActor = true;
                                facts.activeAllianceTypes.Add(AllianceTypeKeys.ToKey(alliance.type));
                            }
                        }
                    }
                }
                facts.isNeighbor = IsNeighborRealm(actorRealm.realmId, realm.realmId);
            }
            return facts;
        }

        /// <summary>当日按地块四邻接计算一次政权邻接表；地块/归属变化在次日重算，避免每个事件重复扫全图。</summary>
        private void EnsureChoiceEventNeighbors(int absoluteDay)
        {
            if (_choiceEventNeighborCacheDay == absoluteDay) return;
            _choiceEventNeighborCache.Clear();
            _choiceEventNeighborCacheDay = absoluteDay;
            if (tiles == null || mapWidth <= 0 || mapHeight <= 0) return;
            int width = mapWidth;
            int height = mapHeight;
            int limit = Math.Min(tiles.Length, width * height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    if (index >= limit) break;
                    TileData tile = tiles[index];
                    if (!tile.exists || !tile.isLand || tile.ownerRealmId < 0) continue;
                    if (x + 1 < width) AddNeighborPair(index, index + 1, limit, tile.ownerRealmId);
                    if (y + 1 < height) AddNeighborPair(index, index + width, limit, tile.ownerRealmId);
                }
            }
        }

        private void AddNeighborPair(int index, int otherIndex, int limit, int owner)
        {
            if (otherIndex < 0 || otherIndex >= limit || tiles == null) return;
            TileData other = tiles[otherIndex];
            if (!other.exists || !other.isLand || other.ownerRealmId < 0 || other.ownerRealmId == owner) return;
            if (!_choiceEventNeighborCache.TryGetValue(owner, out HashSet<int> set))
            {
                set = new HashSet<int>();
                _choiceEventNeighborCache[owner] = set;
            }
            set.Add(other.ownerRealmId);
            if (!_choiceEventNeighborCache.TryGetValue(other.ownerRealmId, out HashSet<int> reverse))
            {
                reverse = new HashSet<int>();
                _choiceEventNeighborCache[other.ownerRealmId] = reverse;
            }
            reverse.Add(owner);
        }

        private bool IsNeighborRealm(int realmA, int realmB)
        {
            if (realmA < 0 || realmB < 0 || realmA == realmB) return false;
            return _choiceEventNeighborCache.TryGetValue(realmA, out HashSet<int> set) && set.Contains(realmB);
        }

        /// <summary>D241：推进持续事态；阶段转变按 eventId 排入延迟事件队列（当日到期即入待决收件箱）。</summary>
        private void TickEventSituations(int absoluteDay)
        {
            // 1) 扣除当前应对方式的逐日物质成本；付不起则自动退回基础应对方式（不静默负国库）。
            if (realms != null && _eventSituations != null)
            {
                List<SituationState> activeStates = EventSituations.GetActiveStates();
                for (int i = 0; i < activeStates.Count; i++)
                {
                    SituationState state = activeStates[i];
                    if (state == null || string.IsNullOrEmpty(state.approachKey)) continue;
                    if (!EventSituations.TryGetApproach(state.definitionId, state.approachKey, out SituationApproachDefinition approach)
                        || approach.treasuryPerDay <= 0f) continue;
                    if (!realms.TryGetValue(state.realmId, out RealmData costRealm) || costRealm == null) continue;
                    if (costRealm.treasury >= approach.treasuryPerDay)
                    {
                        costRealm.treasury -= approach.treasuryPerDay;
                    }
                    else
                    {
                        EventSituations.SetApproach(state.definitionId, state.realmId, string.Empty);
                    }
                }
            }

            List<SituationTransition> transitions = EventSituations.Tick(absoluteDay);
            for (int i = 0; i < transitions.Count; i++)
            {
                SituationTransition transition = transitions[i];
                if (transition == null) continue;
                if (transition.kind == SituationTransitionKind.Resolved || transition.kind == SituationTransitionKind.Failed)
                {
                    string suffix = transition.kind == SituationTransitionKind.Resolved ? ".resolved" : ".failed";
                    GetChronicle()?.Add("situation." + transition.definitionId + suffix,
                        transition.definitionId, true, transition.realmId);
                    continue;
                }
                if (transition.kind != SituationTransitionKind.Stage
                    || string.IsNullOrEmpty(transition.eventId)) continue;
                if (!ChoiceEvents.TryGetDefinition(transition.eventId, out EventDefinition definition)) continue;
                if (realms == null || !realms.TryGetValue(transition.realmId, out RealmData realm) || realm == null) continue;
                CharacterData ruler = _characterManager.GetCharacter(realm.GetSupremeRulerId());
                if (ruler == null || !ruler.isAlive) continue;
                ChoiceEvents.Schedule(definition, transition.realmId, ruler.characterId, ruler.characterId,
                    absoluteDay, definition.priority);
            }
        }

        private void TryEnqueueScheduledChoiceEvent(ScheduledChoiceEvent scheduled, int absoluteDay)
        {
            if (scheduled == null || _characterManager == null || realms == null) return;
            if (!realms.TryGetValue(scheduled.realmId, out RealmData realm) || realm == null) return;
            if (!ChoiceEvents.TryGetDefinition(scheduled.eventId, out EventDefinition definition)) return;
            if (ChoiceEvents.PendingCount >= ChoiceEvents.MaxPendingTotal
                || ChoiceEvents.PendingCountForRealm(realm.realmId) >= ChoiceEvents.MaxPendingPerRealm)
            {
                // 队列满时只顺延后续事件，不让它因容量静默丢失；条件不满足（如目标死亡）则仍按规则丢弃。
                ChoiceEvents.Reschedule(scheduled, absoluteDay + 1);
                return;
            }
            CharacterData actor = _characterManager.GetCharacter(scheduled.actorCharacterId);
            if (actor == null || !actor.isAlive) return;
            List<int> scheduledCharacters = scheduled.targetCharacterIds != null && scheduled.targetCharacterIds.Count > 0
                ? scheduled.targetCharacterIds
                : (scheduled.targetCharacterId >= 0 ? new List<int> { scheduled.targetCharacterId } : new List<int>());
            List<int> scheduledRealms = scheduled.targetRealmIds != null && scheduled.targetRealmIds.Count > 0
                ? scheduled.targetRealmIds
                : (scheduled.targetRealmId >= 0 ? new List<int> { scheduled.targetRealmId } : new List<int>());
            EventActorFacts actorFacts = BuildEventActorFacts(actor, realm);
            EventRealmFacts realmFacts = BuildEventRealmFacts(realm);
            List<EventActorFacts> targetFactsList = new List<EventActorFacts>();
            List<EventRealmFacts> targetRealmFactsList = new List<EventRealmFacts>();
            if (definition.targetPolicy != EventTargetPolicy.None)
            {
                int limit = definition.maxTargets < 1 ? 1 : Math.Min(definition.maxTargets, 8);
                for (int i = 0; i < scheduledCharacters.Count && targetFactsList.Count < limit; i++)
                {
                    int targetCharacterId = scheduledCharacters[i];
                    if (targetCharacterId < 0) continue;
                    CharacterData target = _characterManager.GetCharacter(targetCharacterId);
                    if (target == null || !target.isAlive) continue;
                    int storedRealmId = i < scheduledRealms.Count ? scheduledRealms[i] : -1;
                    RealmData targetRealm = null;
                    if (storedRealmId >= 0) realms.TryGetValue(storedRealmId, out targetRealm);
                    if (targetRealm == null) targetRealm = ResolveTargetRealm(realm, target);
                    targetFactsList.Add(BuildEventActorFacts(target, targetRealm ?? realm));
                    targetRealmFactsList.Add(targetRealm != null && targetRealm.realmId != realm.realmId
                        ? BuildEventRealmFacts(targetRealm, realm)
                        : realmFacts);
                }
            }
            ChoiceEvents.TryEnqueueMulti(definition, realm.realmId, actorFacts, targetFactsList, realmFacts, absoluteDay, targetRealmFactsList);
        }

        private RealmData ResolveTargetRealm(RealmData actorRealm, CharacterData target)
        {
            if (actorRealm == null || target == null || target.realmId == actorRealm.realmId || realms == null) return actorRealm;
            return realms.TryGetValue(target.realmId, out RealmData targetRealm) && targetRealm != null ? targetRealm : actorRealm;
        }

        private CharacterData PickChoiceEventTarget(RealmData realm, CharacterData ruler, EventTargetPolicy policy, System.Random rng = null)
        {
            List<CharacterData> picked = PickChoiceEventTargets(realm, ruler, policy, 1, rng);
            return picked != null && picked.Count > 0 ? picked[0] : null;
        }

        /// <summary>按策略枚举全部合法候选，确定性排序；返回值不含重复人物。</summary>
        private List<CharacterData> CollectChoiceEventTargets(RealmData realm, CharacterData ruler, EventTargetPolicy policy)
        {
            List<CharacterData> result = new List<CharacterData>();
            if (policy == EventTargetPolicy.None || ruler == null || _characterManager == null || realm == null) return result;
            HashSet<int> seen = new HashSet<int>();
            switch (policy)
            {
                case EventTargetPolicy.Spouse:
                    if (ruler.spouseId > 0)
                    {
                        CharacterData spouse = _characterManager.GetCharacter(ruler.spouseId);
                        if (spouse != null && spouse.isAlive && spouse.characterId != ruler.characterId) result.Add(spouse);
                    }
                    break;
                case EventTargetPolicy.Acquainted:
                {
                    if (ruler.acquaintances == null) break;
                    List<int> ids = new List<int>(ruler.acquaintances.Keys);
                    ids.Sort();
                    for (int i = 0; i < ids.Count; i++)
                    {
                        CharacterData candidate = _characterManager.GetCharacter(ids[i]);
                        if (candidate != null && candidate.isAlive && candidate.characterId != ruler.characterId
                            && seen.Add(candidate.characterId)) result.Add(candidate);
                    }
                    break;
                }
                case EventTargetPolicy.OfficeHolder:
                {
                    if (realm.officeHolders == null) break;
                    List<int> slots = new List<int>(realm.officeHolders.Keys);
                    slots.Sort();
                    for (int i = 0; i < slots.Count; i++)
                    {
                        CharacterData candidate = _characterManager.GetCharacter(realm.officeHolders[slots[i]]);
                        if (candidate != null && candidate.isAlive && candidate.characterId != ruler.characterId
                            && seen.Add(candidate.characterId)) result.Add(candidate);
                    }
                    result.Sort((a, b) => a.characterId.CompareTo(b.characterId));
                    break;
                }
                case EventTargetPolicy.AdminDivisionHolder:
                {
                    if (realm.adminDivisions == null) break;
                    for (int i = 0; i < realm.adminDivisions.Count; i++)
                    {
                        AdminDivision division = realm.adminDivisions[i];
                        if (division == null || division.holderCharacterId <= 0 || division.holderCharacterId == ruler.characterId) continue;
                        CharacterData candidate = _characterManager.GetCharacter(division.holderCharacterId);
                        if (candidate != null && candidate.isAlive && seen.Add(candidate.characterId)) result.Add(candidate);
                    }
                    result.Sort((a, b) => a.characterId.CompareTo(b.characterId));
                    break;
                }
                case EventTargetPolicy.Courtier:
                case EventTargetPolicy.AnyAdult:
                {
                    List<CharacterData> pool = _characterManager.GetCharactersByRealm(realm.realmId);
                    if (pool == null) break;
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
                        if (seen.Add(candidate.characterId)) result.Add(candidate);
                    }
                    result.Sort((a, b) => a.characterId.CompareTo(b.characterId));
                    break;
                }
                case EventTargetPolicy.ForeignRuler:
                case EventTargetPolicy.NeighborRuler:
                case EventTargetPolicy.HostileRuler:
                case EventTargetPolicy.AllyRuler:
                case EventTargetPolicy.OrganizationMemberRuler:
                {
                    if (realms == null) break;
                    List<int> realmIds = new List<int>();
                    if (policy == EventTargetPolicy.ForeignRuler)
                    {
                        foreach (RealmData other in realms.Values)
                        {
                            if (other != null && other.realmId != realm.realmId) realmIds.Add(other.realmId);
                        }
                    }
                    else if (policy == EventTargetPolicy.NeighborRuler)
                    {
                        if (_choiceEventNeighborCache.TryGetValue(realm.realmId, out HashSet<int> neighborSet)) realmIds.AddRange(neighborSet);
                    }
                    else if (policy == EventTargetPolicy.AllyRuler)
                    {
                        if (_diplomacyManager != null)
                        {
                            List<Alliance> alliances = _diplomacyManager.GetAlliancesOfRealm(realm.realmId);
                            if (alliances != null)
                            {
                                for (int i = 0; i < alliances.Count; i++)
                                {
                                    Alliance alliance = alliances[i];
                                    if (alliance == null || !alliance.isActive || alliance.IsExpired(_diplomacyManager.CurrentDay)) continue;
                                    int otherRealmId = alliance.realmAId == realm.realmId ? alliance.realmBId
                                        : alliance.realmBId == realm.realmId ? alliance.realmAId : -1;
                                    if (otherRealmId >= 0 && otherRealmId != realm.realmId && !realmIds.Contains(otherRealmId))
                                    {
                                        realmIds.Add(otherRealmId);
                                    }
                                }
                            }
                        }
                    }
                    else if (policy == EventTargetPolicy.OrganizationMemberRuler)
                    {
                        if (_organizations != null)
                        {
                            List<MyriadCreation.Simulation.State.DiplomaticOrganization> organizations =
                                _organizations.GetOrganizationsOfRealm(realm.realmId);
                            for (int i = 0; i < organizations.Count; i++)
                            {
                                List<int> memberRealmIds = _organizations.GetMemberRealmIds(organizations[i].organizationId);
                                for (int j = 0; j < memberRealmIds.Count; j++)
                                {
                                    int memberRealmId = memberRealmIds[j];
                                    if (memberRealmId >= 0 && memberRealmId != realm.realmId && !realmIds.Contains(memberRealmId))
                                    {
                                        realmIds.Add(memberRealmId);
                                    }
                                }
                            }
                        }
                    }
                    else if (_diplomacyManager != null)
                    {
                        foreach (RealmData other in realms.Values)
                        {
                            if (other != null && other.realmId != realm.realmId
                                && _diplomacyManager.AreAtWar(realm.realmId, other.realmId)) realmIds.Add(other.realmId);
                        }
                    }
                    result = CollectForeignRulers(realmIds, ruler);
                    break;
                }
                default:
                    break;
            }
            return result;
        }

        /// <summary>按 maxTargets 从候选池无放回抽样（当日确定性 RNG）；无 RNG 时取排序后的前 N 个。</summary>
        private List<CharacterData> PickChoiceEventTargets(RealmData realm, CharacterData ruler, EventTargetPolicy policy,
            int maxTargets, System.Random rng = null)
        {
            List<CharacterData> candidates = CollectChoiceEventTargets(realm, ruler, policy);
            int count = maxTargets < 1 ? 1 : Math.Min(maxTargets, 8);
            if (candidates.Count > 1 && rng != null)
            {
                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    CharacterData swap = candidates[i];
                    candidates[i] = candidates[j];
                    candidates[j] = swap;
                }
            }
            if (candidates.Count > count) candidates.RemoveRange(count, candidates.Count - count);
            return candidates;
        }

        private CharacterData PickForeignRuler(List<int> realmIds, CharacterData ruler, System.Random rng)
        {
            List<CharacterData> candidates = CollectForeignRulers(realmIds, ruler);
            if (candidates.Count == 0) return null;
            int index = rng != null ? rng.Next(candidates.Count) : 0;
            return candidates[index];
        }

        private List<CharacterData> CollectForeignRulers(List<int> realmIds, CharacterData ruler)
        {
            List<CharacterData> result = new List<CharacterData>();
            if (realmIds == null || realmIds.Count == 0 || realms == null || _characterManager == null) return result;
            realmIds.Sort();
            HashSet<int> seen = new HashSet<int>();
            for (int i = 0; i < realmIds.Count; i++)
            {
                if (!realms.TryGetValue(realmIds[i], out RealmData other) || other == null) continue;
                CharacterData otherRuler = _characterManager.GetCharacter(other.GetSupremeRulerId());
                if (otherRuler != null && otherRuler.isAlive && (ruler == null || otherRuler.characterId != ruler.characterId)
                    && seen.Add(otherRuler.characterId))
                {
                    result.Add(otherRuler);
                }
            }
            result.Sort((a, b) => a.characterId.CompareTo(b.characterId));
            return result;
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
            // D255：新体系快照——12 项基本能力与 6 项专长派生值（专长取含特质修正后的有效值）。
            if (character.basicAbilities != null)
            {
                facts.basicAbilities[(int)TabletopBasicAbility.Strength] = character.basicAbilities.strength;
                facts.basicAbilities[(int)TabletopBasicAbility.Coordination] = character.basicAbilities.coordination;
                facts.basicAbilities[(int)TabletopBasicAbility.Endurance] = character.basicAbilities.endurance;
                facts.basicAbilities[(int)TabletopBasicAbility.Memory] = character.basicAbilities.memory;
                facts.basicAbilities[(int)TabletopBasicAbility.Logic] = character.basicAbilities.logic;
                facts.basicAbilities[(int)TabletopBasicAbility.Inspiration] = character.basicAbilities.inspiration;
                facts.basicAbilities[(int)TabletopBasicAbility.Eloquence] = character.basicAbilities.eloquence;
                facts.basicAbilities[(int)TabletopBasicAbility.Insight] = character.basicAbilities.insight;
                facts.basicAbilities[(int)TabletopBasicAbility.Charisma] = character.basicAbilities.charisma;
                facts.basicAbilities[(int)TabletopBasicAbility.Observation] = character.basicAbilities.observation;
                facts.basicAbilities[(int)TabletopBasicAbility.Intuition] = character.basicAbilities.intuition;
                facts.basicAbilities[(int)TabletopBasicAbility.Reaction] = character.basicAbilities.reaction;
                facts.hasBasicAbilities = true;
            }
            character.GetEffectiveStats(out float effProwess, out float effSocial, out float effMilitary,
                out float effManagement, out float effConspiracy, out float effScholarship, out _);
            facts.specialties[(int)SpecialtyType.Prowess] = effProwess;
            facts.specialties[(int)SpecialtyType.Social] = effSocial;
            facts.specialties[(int)SpecialtyType.Military] = effMilitary;
            facts.specialties[(int)SpecialtyType.Management] = effManagement;
            facts.specialties[(int)SpecialtyType.Conspiracy] = effConspiracy;
            facts.specialties[(int)SpecialtyType.Scholarship] = effScholarship;
            // D256：专长细化——真实实践累计与已解锁专精节点（动词/战术）一并进入事件事实快照。
            for (int i = 0; i < 6; i++)
            {
                facts.specialtyPractice[i] = character.GetSpecialtyExperience((SpecialtyType)i);
            }
            if (character.unlockedPerks != null)
            {
                for (int i = 0; i < character.unlockedPerks.Count; i++) facts.unlockedPerks.Add(character.unlockedPerks[i]);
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
            if (_choiceEvents != null && realm != null)
            {
                List<string> flags = _choiceEvents.GetMemoryFlags(realm.realmId, character.characterId);
                for (int i = 0; i < flags.Count; i++) facts.memoryFlags.Add(flags[i]);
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
            List<TabletopChoiceEvaluation> evaluations = PlanChecks.EvaluateChoices(pending.actorCharacterId, pending.targetCharacterId, options);
            if (!ChoiceEvents.TryGetDefinition(pending.eventId, out EventDefinition definition)) return evaluations;
            List<int> targetCharacters = pending.targetCharacterIds != null && pending.targetCharacterIds.Count > 0
                ? new List<int>(pending.targetCharacterIds)
                : new List<int> { pending.targetCharacterId };
            List<int> targetRealms = pending.targetRealmIds != null && pending.targetRealmIds.Count > 0
                ? new List<int>(pending.targetRealmIds)
                : new List<int> { pending.targetRealmId };
            for (int i = 0; i < definition.options.Count; i++)
            {
                EventOptionDefinition option = definition.options[i];
                if (option == null) continue;
                TabletopChoiceEvaluation evaluation = null;
                for (int e = 0; e < evaluations.Count; e++)
                {
                    if (evaluations[e] != null && evaluations[e].optionId == option.optionId)
                    {
                        evaluation = evaluations[e];
                        break;
                    }
                }
                if (evaluation == null) continue;
                evaluation.perTargetResolution = option.perTargetResolution;
                if (option.perTargetResolution)
                {
                    // 顶层 preview 仍按主目标展示，兼容旧 UI；逐目标选项额外为每个目标单独评估概率与可用性。
                    evaluation.targetPreviews = PlanChecks.EvaluateChoiceForTargets(pending.actorCharacterId, targetCharacters,
                        targetRealms, options, option.optionId);
                }
                ApplyDiplomaticActionOptionAvailability(pending, option, evaluation, targetCharacters, targetRealms);
                ApplySituationOptionAvailability(pending, option, evaluation);
            }
            return evaluations;
        }

        /// <summary>D242：持续事态选项预检（启动须定义存在且未活跃；调整须事态活跃）。</summary>
        private void ApplySituationOptionAvailability(PendingChoiceEvent pending, EventOptionDefinition option,
            TabletopChoiceEvaluation evaluation)
        {
            if (pending == null || option == null || evaluation == null || !evaluation.isEnabled
                || option.effects == null || option.effects.Count == 0) return;
            for (int i = 0; i < option.effects.Count; i++)
            {
                EventEffectDefinition effect = option.effects[i];
                if (effect == null) continue;
                if (effect.kind != EventEffectKind.SituationStart && effect.kind != EventEffectKind.SituationAdjust
                    && effect.kind != EventEffectKind.SituationSetApproach) continue;
                string situationId = (effect.detail ?? string.Empty).Trim();
                string approachKey = string.Empty;
                if (effect.kind == EventEffectKind.SituationSetApproach)
                {
                    ParseSituationApproachDetail(effect.detail, out situationId, out approachKey);
                }
                if (situationId.Length == 0)
                {
                    evaluation.isEnabled = false;
                    evaluation.disabledReason = "missing_situation_id";
                    return;
                }
                if (!EventSituations.TryGetDefinition(situationId, out _))
                {
                    evaluation.isEnabled = false;
                    evaluation.disabledReason = "unknown_situation";
                    return;
                }
                SituationState state = EventSituations.GetState(situationId, pending.realmId);
                bool active = state != null && state.isActive;
                if (effect.kind == EventEffectKind.SituationStart && active)
                {
                    evaluation.isEnabled = false;
                    evaluation.disabledReason = "situation_already_active";
                    return;
                }
                if ((effect.kind == EventEffectKind.SituationAdjust || effect.kind == EventEffectKind.SituationSetApproach) && !active)
                {
                    evaluation.isEnabled = false;
                    evaluation.disabledReason = "situation_not_active";
                    return;
                }
                if (effect.kind == EventEffectKind.SituationSetApproach && approachKey.Length > 0
                    && !EventSituations.TryGetApproach(situationId, approachKey, out _))
                {
                    evaluation.isEnabled = false;
                    evaluation.disabledReason = "unknown_approach";
                    return;
                }
            }
        }

        /// <summary>解析 SituationSetApproach 的 detail："situationId|approachKey"。</summary>
        private static void ParseSituationApproachDetail(string detail, out string situationId, out string approachKey)
        {
            string text = detail ?? string.Empty;
            int separator = text.IndexOf('|');
            if (separator < 0)
            {
                situationId = text.Trim();
                approachKey = string.Empty;
                return;
            }
            situationId = text.Substring(0, separator).Trim();
            approachKey = text.Substring(separator + 1).Trim();
        }

        /// <summary>
        /// 外交动作选项（建立使馆/缔结同盟/解除同盟）的运行时门槛预检：外交管理器的真实前置条件若无法满足，
        /// 在选项预览与收件箱中直接禁用并给出稳定原因码，而不是让玩家选后静默失败（AI 的 ChooseWeighted 也会跳过）。
        /// </summary>
        private void ApplyDiplomaticActionOptionAvailability(PendingChoiceEvent pending, EventOptionDefinition option,
            TabletopChoiceEvaluation evaluation, List<int> targetCharacters, List<int> targetRealmIds)
        {
            if (pending == null || option == null || evaluation == null || option.effects == null || option.effects.Count == 0) return;
            bool hasDiplomaticAction = false;
            for (int i = 0; i < option.effects.Count; i++)
            {
                EventEffectKind kind = option.effects[i].kind;
                if (kind == EventEffectKind.DiplomacyEmbassy || kind == EventEffectKind.DiplomacyAlliance
                    || kind == EventEffectKind.DiplomacyBreakAlliance || kind == EventEffectKind.DiplomacyWar)
                {
                    hasDiplomaticAction = true;
                    break;
                }
            }
            if (!hasDiplomaticAction) return;

            RealmData actorRealm = null;
            if (realms != null) realms.TryGetValue(pending.realmId, out actorRealm);
            List<string> reasons = new List<string>();
            HashSet<int> actorOrganizationIds = _organizations != null
                ? _organizations.GetOrganizationIdsOfRealm(pending.realmId) : new HashSet<int>();
            int count = targetCharacters != null ? targetCharacters.Count : 0;
            for (int t = 0; t < count; t++)
            {
                int targetRealmId = targetRealmIds != null && t < targetRealmIds.Count ? targetRealmIds[t] : pending.targetRealmId;
                EventRealmFacts targetFacts = BuildEventTargetRealmFacts(actorRealm, pending.realmId, targetRealmId);
                reasons.Add(EvaluateDiplomaticActionEffects(option, pending.realmId, targetRealmId, targetFacts, actorOrganizationIds));
            }
            if (count == 0)
            {
                EventRealmFacts targetFacts = BuildEventTargetRealmFacts(actorRealm, pending.realmId, pending.targetRealmId);
                reasons.Add(EvaluateDiplomaticActionEffects(option, pending.realmId, pending.targetRealmId, targetFacts, actorOrganizationIds));
            }

            string primaryReason = reasons.Count > 0 ? reasons[0] : string.Empty;
            if (evaluation.isEnabled && !string.IsNullOrEmpty(primaryReason))
            {
                evaluation.isEnabled = false;
                evaluation.disabledReason = primaryReason;
            }
            if (option.perTargetResolution)
            {
                // 逐目标选项对整个目标清单只选一次：任一目标不满足门槛即禁用整个选项，并在各目标预览中标注各自原因。
                for (int t = 0; t < reasons.Count; t++)
                {
                    if (string.IsNullOrEmpty(reasons[t])) continue;
                    if (evaluation.isEnabled)
                    {
                        evaluation.isEnabled = false;
                        evaluation.disabledReason = reasons[t];
                    }
                    if (evaluation.targetPreviews != null && t < evaluation.targetPreviews.Count
                        && evaluation.targetPreviews[t] != null && evaluation.targetPreviews[t].isEnabled)
                    {
                        evaluation.targetPreviews[t].isEnabled = false;
                        evaluation.targetPreviews[t].disabledReason = reasons[t];
                    }
                }
            }
        }

        private EventRealmFacts BuildEventTargetRealmFacts(RealmData actorRealm, int actorRealmId, int targetRealmId)
        {
            if (realms == null || targetRealmId < 0 || targetRealmId == actorRealmId) return null;
            if (!realms.TryGetValue(targetRealmId, out RealmData targetRealm) || targetRealm == null) return null;
            return BuildEventRealmFacts(targetRealm, actorRealm);
        }

        /// <summary>检查一个选项内全部外交动作效果；返回首个不满足的前置条件原因码，全部可执行返回空串。</summary>
        private string EvaluateDiplomaticActionEffects(EventOptionDefinition option, int actorRealmId, int targetRealmId,
            EventRealmFacts targetFacts, HashSet<int> actorOrganizationIds)
        {
            if (option == null || option.effects == null) return string.Empty;
            for (int i = 0; i < option.effects.Count; i++)
            {
                EventEffectDefinition effect = option.effects[i];
                if (effect == null) continue;
                string reason = EvaluateDiplomaticActionEffect(effect, actorRealmId, targetRealmId, targetFacts, actorOrganizationIds);
                if (!string.IsNullOrEmpty(reason)) return reason;
            }
            return string.Empty;
        }

        private string EvaluateDiplomaticActionEffect(EventEffectDefinition effect, int actorRealmId, int targetRealmId,
            EventRealmFacts targetFacts, HashSet<int> actorOrganizationIds)
        {
            if (effect.kind != EventEffectKind.DiplomacyEmbassy && effect.kind != EventEffectKind.DiplomacyAlliance
                && effect.kind != EventEffectKind.DiplomacyBreakAlliance && effect.kind != EventEffectKind.DiplomacyWar
                && effect.kind != EventEffectKind.OrganizationFound && effect.kind != EventEffectKind.OrganizationLeave
                && effect.kind != EventEffectKind.OrganizationDissolve
                && effect.kind != EventEffectKind.OrganizationTransferLeadership
                && effect.kind != EventEffectKind.OrganizationSeizeLeadership
                && effect.kind != EventEffectKind.OrganizationAppointRole
                && effect.kind != EventEffectKind.OrganizationSetVotingWeight)
                return string.Empty;
            if (actorRealmId < 0 || targetRealmId < 0 || targetRealmId == actorRealmId || targetFacts == null)
                return "invalid_target_realm";
            if (effect.kind == EventEffectKind.OrganizationSetVotingWeight)
            {
                ParseOrganizationWeightDetail(effect.detail, out string weightKindFilter, out float votingWeight);
                if (!IsValidOrganizationWeight(votingWeight)) return "invalid_voting_weight";
                List<int> weightSharedIds = FindSharedOrganizations(actorRealmId, targetRealmId, weightKindFilter);
                for (int i = 0; i < weightSharedIds.Count; i++)
                {
                    if (_organizations != null && _organizations.GetLeaderRealm(weightSharedIds[i]) == actorRealmId)
                        return string.Empty;
                }
                return "not_organization_leader";
            }
            if (effect.kind == EventEffectKind.OrganizationAppointRole)
            {
                ParseOrganizationRoleDetail(effect.detail, out string roleKindFilter, out string roleKey);
                if (roleKey.Length == 0) return "missing_role_key";
                List<int> roleSharedIds = FindSharedOrganizations(actorRealmId, targetRealmId, roleKindFilter);
                for (int i = 0; i < roleSharedIds.Count; i++)
                {
                    if (_organizations != null && _organizations.GetLeaderRealm(roleSharedIds[i]) == actorRealmId)
                        return string.Empty;
                }
                return "not_organization_leader";
            }
            if (effect.kind == EventEffectKind.OrganizationLeave || effect.kind == EventEffectKind.OrganizationDissolve
                || effect.kind == EventEffectKind.OrganizationTransferLeadership
                || effect.kind == EventEffectKind.OrganizationSeizeLeadership)
            {
                List<int> sharedIds = FindSharedOrganizations(actorRealmId, targetRealmId, effect.detail);
                if (effect.kind == EventEffectKind.OrganizationLeave)
                    return sharedIds.Count > 0 ? string.Empty : "no_shared_organization";
                for (int i = 0; i < sharedIds.Count; i++)
                {
                    if (_organizations == null) continue;
                    int leaderRealmId = _organizations.GetLeaderRealm(sharedIds[i]);
                    if (effect.kind == EventEffectKind.OrganizationSeizeLeadership)
                    {
                        if (leaderRealmId == targetRealmId) return string.Empty;
                    }
                    else if (leaderRealmId == actorRealmId) return string.Empty;
                }
                return effect.kind == EventEffectKind.OrganizationSeizeLeadership
                    ? "target_not_organization_leader" : "not_organization_leader";
            }
            if (effect.kind == EventEffectKind.OrganizationFound)
            {
                if (actorOrganizationIds != null && targetFacts.organizationIds != null)
                {
                    foreach (int organizationId in targetFacts.organizationIds)
                    {
                        if (actorOrganizationIds.Contains(organizationId)) return "organization_exists";
                    }
                }
                return string.Empty;
            }
            if (effect.kind == EventEffectKind.DiplomacyEmbassy)
            {
                return targetFacts.hasDiplomaticRelations ? "already_has_diplomacy" : string.Empty;
            }
            if (effect.kind == EventEffectKind.DiplomacyWar)
            {
                if (targetFacts.isAtWar) return "already_at_war";
                if (targetFacts.isTruceActive) return "truce_active";
                return string.Empty;
            }
            string detail = (effect.detail ?? string.Empty).Trim();
            if (effect.kind == EventEffectKind.DiplomacyBreakAlliance)
            {
                if (string.Equals(detail, AllianceTypeKeys.All, StringComparison.OrdinalIgnoreCase))
                {
                    return targetFacts.activeAllianceTypes == null || targetFacts.activeAllianceTypes.Count == 0
                        ? "no_such_alliance" : string.Empty;
                }
                string breakKey = AllianceTypeKeys.ToKey(AllianceTypeKeys.ParseOrDefault(detail));
                return targetFacts.activeAllianceTypes != null && targetFacts.activeAllianceTypes.Contains(breakKey)
                    ? string.Empty : "no_such_alliance";
            }
            AllianceType type = AllianceTypeKeys.ParseOrDefault(detail);
            if (targetFacts.isAtWar) return "at_war";
            if (targetFacts.relationToActor < DiplomacyManager.GetAllianceRelationRequirement(type))
                return "relation_too_low";
            if (targetFacts.activeAllianceTypes != null && targetFacts.activeAllianceTypes.Contains(AllianceTypeKeys.ToKey(type)))
                return "alliance_exists";
            return string.Empty;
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
            EventOptionDefinition optionDefinition = definition.FindOption(optionId);
            if (optionDefinition != null && optionDefinition.perTargetResolution)
            {
                List<int> targetCharacters = pending.targetCharacterIds != null && pending.targetCharacterIds.Count > 0
                    ? new List<int>(pending.targetCharacterIds)
                    : new List<int> { pending.targetCharacterId };
                List<TabletopChoiceResolutionResult> choices = new List<TabletopChoiceResolutionResult>(targetCharacters.Count);
                for (int t = 0; t < targetCharacters.Count; t++)
                {
                    // 每个目标使用独立 choiceId（t 后缀）派生独立 RNG，保证同一事件内各目标检定互相独立且可复现。
                    choices.Add(PlanChecks.ResolveChoice(pending.actorCharacterId, targetCharacters[t], options, optionId,
                        "event." + pending.instanceId + ".t" + t, choiceIndex));
                }
                return FinalizePerTargetChoiceEvent(pending, choices);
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
            if (choice != null && choice.isResolved)
            {
                EventOptionDefinition chosenOption = definition.FindOption(choice.optionId);
                if (chosenOption != null && chosenOption.perTargetResolution)
                {
                    // AI 已按可见/可用与权重选出选项；逐目标选项再对每个目标独立结算一次（复用玩家同一路径）。
                    return ResolvePendingChoiceEvent(instanceId, choice.optionId, choiceIndex);
                }
            }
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

        private EventResolutionOutcome FinalizePerTargetChoiceEvent(PendingChoiceEvent pending, List<TabletopChoiceResolutionResult> choices)
        {
            int absoluteDay = OfficeSystem.AbsoluteDay(currentYear, currentDay);
            EventResolutionOutcome outcome = ChoiceEvents.ResolvePerTarget(pending.instanceId, choices, absoluteDay);
            if (outcome.isResolved)
            {
                ApplyPerTargetChoiceEventEffects(outcome);
            }
            return outcome;
        }

        /// <summary>
        /// 逐目标独立检定的效果执行：顶层 outcome.effects（Actor/Realm/Chronicle/ScheduleEvent 等全局效果）只执行一次，
        /// 每个目标结果中收集的 Target/TargetRealm/AllTargets 效果只作用于该目标（其人物与其政权）。
        /// </summary>
        private void ApplyPerTargetChoiceEventEffects(EventResolutionOutcome outcome)
        {
            if (outcome == null) return;
            CharacterData actor = _characterManager?.GetCharacter(outcome.actorCharacterId);
            if (outcome.effects != null)
            {
                for (int i = 0; i < outcome.effects.Count; i++)
                {
                    EventEffectDefinition effect = outcome.effects[i];
                    if (effect == null) continue;
                    CharacterData primaryTarget = outcome.targetCharacterId >= 0 ? _characterManager?.GetCharacter(outcome.targetCharacterId) : null;
                    ApplySingleChoiceEventEffect(outcome, effect, actor, primaryTarget, outcome.targetRealmId, effect.subject);
                }
            }
            if (outcome.targetOutcomes == null) return;
            for (int t = 0; t < outcome.targetOutcomes.Count; t++)
            {
                EventTargetResolutionOutcome targetOutcome = outcome.targetOutcomes[t];
                if (targetOutcome == null || targetOutcome.effects == null) continue;
                CharacterData target = targetOutcome.targetCharacterId >= 0 ? _characterManager?.GetCharacter(targetOutcome.targetCharacterId) : null;
                for (int i = 0; i < targetOutcome.effects.Count; i++)
                {
                    EventEffectDefinition effect = targetOutcome.effects[i];
                    if (effect == null) continue;
                    EventEffectSubject subjectKind = effect.subject == EventEffectSubject.AllTargets
                        ? (IsRealmScopedChoiceEffect(effect.kind) ? EventEffectSubject.TargetRealm : EventEffectSubject.Target)
                        : effect.subject;
                    ApplySingleChoiceEventEffect(outcome, effect, actor, target, targetOutcome.targetRealmId, subjectKind);
                }
            }
        }

        private void ApplyChoiceEventEffects(EventResolutionOutcome outcome)
        {
            if (outcome == null || outcome.effects == null) return;
            CharacterData actor = _characterManager?.GetCharacter(outcome.actorCharacterId);
            List<int> targetCharacters = outcome.targetCharacterIds != null && outcome.targetCharacterIds.Count > 0
                ? outcome.targetCharacterIds
                : (outcome.targetCharacterId >= 0 ? new List<int> { outcome.targetCharacterId } : new List<int>());
            List<int> targetRealms = outcome.targetRealmIds != null && outcome.targetRealmIds.Count > 0
                ? outcome.targetRealmIds
                : (outcome.targetRealmId >= 0 ? new List<int> { outcome.targetRealmId } : new List<int>());
            for (int i = 0; i < outcome.effects.Count; i++)
            {
                EventEffectDefinition effect = outcome.effects[i];
                if (effect == null) continue;
                if (effect.subject != EventEffectSubject.AllTargets)
                {
                    CharacterData singleTarget = outcome.targetCharacterId >= 0 ? _characterManager?.GetCharacter(outcome.targetCharacterId) : null;
                    ApplySingleChoiceEventEffect(outcome, effect, actor, singleTarget, outcome.targetRealmId, effect.subject);
                    continue;
                }
                if (effect.kind == EventEffectKind.Chronicle || effect.kind == EventEffectKind.ScheduleEvent)
                {
                    CharacterData primaryTarget = outcome.targetCharacterId >= 0 ? _characterManager?.GetCharacter(outcome.targetCharacterId) : null;
                    ApplySingleChoiceEventEffect(outcome, effect, actor, primaryTarget, outcome.targetRealmId, EventEffectSubject.TargetRealm);
                    continue;
                }
                if (IsRealmScopedChoiceEffect(effect.kind))
                {
                    HashSet<int> appliedRealms = new HashSet<int>();
                    for (int t = 0; t < targetRealms.Count; t++)
                    {
                        int targetRealmId = targetRealms[t];
                        if (targetRealmId < 0 || !appliedRealms.Add(targetRealmId)) continue;
                        ApplySingleChoiceEventEffect(outcome, effect, actor, null, targetRealmId, EventEffectSubject.TargetRealm);
                    }
                }
                else
                {
                    HashSet<int> appliedCharacters = new HashSet<int>();
                    for (int t = 0; t < targetCharacters.Count; t++)
                    {
                        int targetCharacterId = targetCharacters[t];
                        if (targetCharacterId < 0 || !appliedCharacters.Add(targetCharacterId)) continue;
                        CharacterData target = _characterManager?.GetCharacter(targetCharacterId);
                        int targetRealmId = t < targetRealms.Count ? targetRealms[t] : outcome.targetRealmId;
                        ApplySingleChoiceEventEffect(outcome, effect, actor, target, targetRealmId, EventEffectSubject.Target);
                    }
                }
            }
        }

        private List<int> FindSharedOrganizations(int actorRealmId, int targetRealmId, string kindFilter)
        {
            var result = new List<int>();
            if (_organizations == null) return result;
            string filter = (kindFilter ?? string.Empty).Trim();
            List<int> sharedIds = _organizations.GetSharedOrganizationIds(actorRealmId, targetRealmId);
            for (int i = 0; i < sharedIds.Count; i++)
            {
                if (filter.Length > 0)
                {
                    DiplomaticOrganization organization = _organizations.GetOrganization(sharedIds[i]);
                    if (organization == null || !string.Equals((organization.kindKey ?? string.Empty).Trim(), filter, StringComparison.OrdinalIgnoreCase))
                        continue;
                }
                result.Add(sharedIds[i]);
            }
            return result;
        }

        private static void ParseOrganizationWeightDetail(string detail, out string kindFilter, out float weight)
        {
            string text = (detail ?? string.Empty).Trim();
            int separator = text.IndexOf('|');
            string weightText;
            if (separator < 0)
            {
                kindFilter = string.Empty;
                weightText = text;
            }
            else
            {
                kindFilter = text.Substring(0, separator).Trim();
                weightText = text.Substring(separator + 1).Trim();
            }
            if (!float.TryParse(weightText, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out weight)) weight = float.NaN;
        }

        private static bool IsValidOrganizationWeight(float weight)
        {
            return !float.IsNaN(weight) && !float.IsInfinity(weight) && weight >= 0f;
        }

        private static void ParseOrganizationRoleDetail(string detail, out string kindFilter, out string roleKey)
        {
            string text = (detail ?? string.Empty).Trim();
            int separator = text.IndexOf('|');
            if (separator < 0)
            {
                kindFilter = string.Empty;
                roleKey = text;
            }
            else
            {
                kindFilter = text.Substring(0, separator).Trim();
                roleKey = text.Substring(separator + 1).Trim();
            }
        }

        private static void ParseOrganizationEffectDetail(string detail, out string kindKey, out string nameKey)
        {
            string text = (detail ?? string.Empty).Trim();
            int separator = text.IndexOf('|');
            if (separator < 0)
            {
                kindKey = text.Length > 0 ? text : "organization";
                nameKey = string.Empty;
            }
            else
            {
                kindKey = text.Substring(0, separator).Trim();
                nameKey = text.Substring(separator + 1).Trim();
                if (kindKey.Length == 0) kindKey = "organization";
            }
        }

        private static bool IsRealmScopedChoiceEffect(EventEffectKind kind)
        {
            return kind == EventEffectKind.RealmKnowledge || kind == EventEffectKind.RealmTreasury
                || kind == EventEffectKind.RealmStability || kind == EventEffectKind.DiplomacyRelation
                || kind == EventEffectKind.DiplomacyTrust || kind == EventEffectKind.DiplomacyEmbassy
                || kind == EventEffectKind.DiplomacyAlliance || kind == EventEffectKind.DiplomacyBreakAlliance
                || kind == EventEffectKind.DiplomacyWar || kind == EventEffectKind.OrganizationFound
                || kind == EventEffectKind.OrganizationLeave || kind == EventEffectKind.OrganizationDissolve
                || kind == EventEffectKind.OrganizationTransferLeadership
                || kind == EventEffectKind.OrganizationSeizeLeadership
                || kind == EventEffectKind.OrganizationAppointRole
                || kind == EventEffectKind.OrganizationSetVotingWeight
                || kind == EventEffectKind.SituationStart
                || kind == EventEffectKind.SituationAdjust
                || kind == EventEffectKind.SituationSetApproach;
        }

        /// <summary>把事件效果 detail 中的同盟类型键解析为 AllianceType（空/未知回落防御同盟，映射规则见 AllianceTypeKeys）。</summary>
        private static AllianceType ResolveAllianceEventType(string detail)
        {
            return AllianceTypeKeys.ParseOrDefault(detail);
        }

        private void ApplySingleChoiceEventEffect(EventResolutionOutcome outcome, EventEffectDefinition effect, CharacterData actor,
            CharacterData target, int targetRealmId, EventEffectSubject subjectKind)
        {
            int absoluteDay = OfficeSystem.AbsoluteDay(currentYear, currentDay);
            CharacterData subject = subjectKind == EventEffectSubject.Target ? target
                : subjectKind == EventEffectSubject.Actor ? actor : null;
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
                    if (subjectKind == EventEffectSubject.TargetRealm)
                    {
                        // 目标政权通过事件/交往得知发起者（viaTitle 空，与头衔挂接区分）。
                        if (actor != null && targetRealmId >= 0)
                        {
                            CharacterKnowledgeRegistry.Learn(targetRealmId, actor, absoluteDay, "event:" + outcome.eventId, "");
                        }
                    }
                    else if (target != null && outcome.realmId >= 0)
                    {
                        // 事件/传闻渠道得知的人物：不带头衔挂接来源（viaTitle 空），与“官职/头衔挂接”区分。
                        CharacterKnowledgeRegistry.Learn(outcome.realmId, target, absoluteDay, "event:" + outcome.eventId, "");
                    }
                    break;
                case EventEffectKind.RealmTreasury:
                {
                    int treasuryRealmId = subjectKind == EventEffectSubject.TargetRealm ? targetRealmId : outcome.realmId;
                    if (realms != null && treasuryRealmId >= 0 && realms.TryGetValue(treasuryRealmId, out RealmData treasuryRealm))
                    {
                        treasuryRealm.treasury = UnityEngine.Mathf.Max(0f, treasuryRealm.treasury + effect.amount);
                    }
                    break;
                }
                case EventEffectKind.RealmStability:
                {
                    int stabilityRealmId = subjectKind == EventEffectSubject.TargetRealm ? targetRealmId : outcome.realmId;
                    if (realms != null && stabilityRealmId >= 0 && realms.TryGetValue(stabilityRealmId, out RealmData stabilityRealm))
                    {
                        stabilityRealm.stability = UnityEngine.Mathf.Clamp(stabilityRealm.stability + effect.amount, 0f, 100f);
                    }
                    break;
                }
                case EventEffectKind.Chronicle:
                    if (outcome.realmId >= 0)
                    {
                        string text = string.IsNullOrEmpty(effect.detail) ? outcome.eventId : effect.detail;
                        GetChronicle()?.Add("choice_event." + outcome.eventId, text, true, outcome.realmId);
                    }
                    break;
                case EventEffectKind.DiplomacyRelation:
                    if (_diplomacyManager != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        string reason = string.IsNullOrEmpty(effect.detail) ? "event:" + outcome.eventId : effect.detail;
                        _diplomacyManager.ModifyRelation(outcome.realmId, targetRealmId, effect.amount, reason);
                    }
                    break;
                case EventEffectKind.DiplomacyTrust:
                    if (_diplomacyManager != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        _diplomacyManager.ModifyTrust(outcome.realmId, targetRealmId, effect.amount);
                    }
                    break;
                case EventEffectKind.DiplomacyEmbassy:
                    if (_diplomacyManager != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        _diplomacyManager.EstablishEmbassy(outcome.realmId, targetRealmId);
                    }
                    break;
                case EventEffectKind.DiplomacyAlliance:
                    if (_diplomacyManager != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        _diplomacyManager.ProposeAlliance(outcome.realmId, targetRealmId, ResolveAllianceEventType(effect.detail));
                    }
                    break;
                case EventEffectKind.OrganizationLeave:
                    if (_organizations != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        List<int> sharedIds = FindSharedOrganizations(outcome.realmId, targetRealmId, effect.detail);
                        for (int i = 0; i < sharedIds.Count; i++)
                        {
                            _organizations.RemoveMember(sharedIds[i], outcome.realmId);
                        }
                    }
                    break;
                case EventEffectKind.SituationSetApproach:
                    if (outcome.realmId >= 0)
                    {
                        ParseSituationApproachDetail(effect.detail, out string approachSituationId, out string approachKey);
                        if (approachSituationId.Length > 0)
                        {
                            EventSituations.SetApproach(approachSituationId, outcome.realmId, approachKey);
                        }
                    }
                    break;
                case EventEffectKind.SituationStart:
                    if (outcome.realmId >= 0)
                    {
                        string startId = (effect.detail ?? string.Empty).Trim();
                        if (startId.Length > 0) EventSituations.Start(startId, outcome.realmId, absoluteDay);
                    }
                    break;
                case EventEffectKind.SituationAdjust:
                    if (outcome.realmId >= 0)
                    {
                        string adjustId = (effect.detail ?? string.Empty).Trim();
                        if (adjustId.Length > 0) EventSituations.Adjust(adjustId, outcome.realmId, effect.amount);
                    }
                    break;
                case EventEffectKind.OrganizationSetVotingWeight:
                    if (_organizations != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        ParseOrganizationWeightDetail(effect.detail, out string weightKindFilter, out float votingWeight);
                        if (IsValidOrganizationWeight(votingWeight))
                        {
                            List<int> sharedIds = FindSharedOrganizations(outcome.realmId, targetRealmId, weightKindFilter);
                            for (int i = 0; i < sharedIds.Count; i++)
                            {
                                if (_organizations.GetLeaderRealm(sharedIds[i]) == outcome.realmId)
                                {
                                    _organizations.SetMemberVotingWeight(sharedIds[i], targetRealmId, votingWeight);
                                }
                            }
                        }
                    }
                    break;
                case EventEffectKind.OrganizationAppointRole:
                    if (_organizations != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        ParseOrganizationRoleDetail(effect.detail, out string roleKindFilter, out string roleKey);
                        if (roleKey.Length > 0)
                        {
                            List<int> sharedIds = FindSharedOrganizations(outcome.realmId, targetRealmId, roleKindFilter);
                            for (int i = 0; i < sharedIds.Count; i++)
                            {
                                if (_organizations.GetLeaderRealm(sharedIds[i]) == outcome.realmId)
                                {
                                    _organizations.SetMemberRole(sharedIds[i], targetRealmId, roleKey);
                                }
                            }
                        }
                    }
                    break;
                case EventEffectKind.OrganizationSeizeLeadership:
                    if (_organizations != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        List<int> sharedIds = FindSharedOrganizations(outcome.realmId, targetRealmId, effect.detail);
                        for (int i = 0; i < sharedIds.Count; i++)
                        {
                            if (_organizations.GetLeaderRealm(sharedIds[i]) == targetRealmId)
                            {
                                _organizations.SetLeaderRealm(sharedIds[i], outcome.realmId);
                            }
                        }
                    }
                    break;
                case EventEffectKind.OrganizationTransferLeadership:
                    if (_organizations != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        List<int> sharedIds = FindSharedOrganizations(outcome.realmId, targetRealmId, effect.detail);
                        for (int i = 0; i < sharedIds.Count; i++)
                        {
                            if (_organizations.GetLeaderRealm(sharedIds[i]) == outcome.realmId)
                            {
                                _organizations.SetLeaderRealm(sharedIds[i], targetRealmId);
                            }
                        }
                    }
                    break;
                case EventEffectKind.OrganizationDissolve:
                    if (_organizations != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        List<int> sharedIds = FindSharedOrganizations(outcome.realmId, targetRealmId, effect.detail);
                        for (int i = 0; i < sharedIds.Count; i++)
                        {
                            if (_organizations.GetLeaderRealm(sharedIds[i]) == outcome.realmId)
                            {
                                _organizations.DissolveOrganization(sharedIds[i]);
                            }
                        }
                    }
                    break;
                case EventEffectKind.OrganizationFound:
                    if (_organizations != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        ParseOrganizationEffectDetail(effect.detail, out string organizationKind, out string organizationName);
                        DiplomaticOrganization organization = _organizations.CreateOrganization(
                            organizationKind, organizationName, outcome.realmId, outcome.realmId, absoluteDay);
                        if (organization != null) _organizations.AddMember(organization.organizationId, targetRealmId, absoluteDay);
                    }
                    break;
                case EventEffectKind.DiplomacyWar:
                    if (_diplomacyManager != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        string warReason = string.IsNullOrEmpty(effect.detail) ? "event:" + outcome.eventId : effect.detail;
                        _diplomacyManager.DeclareWar(outcome.realmId, targetRealmId, warReason);
                    }
                    break;
                case EventEffectKind.DiplomacyBreakAlliance:
                    if (_diplomacyManager != null && outcome.realmId >= 0 && targetRealmId >= 0
                        && targetRealmId != outcome.realmId)
                    {
                        if (string.Equals((effect.detail ?? string.Empty).Trim(), AllianceTypeKeys.All, StringComparison.OrdinalIgnoreCase))
                        {
                            _diplomacyManager.BreakAlliance(outcome.realmId, targetRealmId, AllianceType.NonAggressionPact);
                            _diplomacyManager.BreakAlliance(outcome.realmId, targetRealmId, AllianceType.DefensiveAlliance);
                            _diplomacyManager.BreakAlliance(outcome.realmId, targetRealmId, AllianceType.OffensiveAlliance);
                            _diplomacyManager.BreakAlliance(outcome.realmId, targetRealmId, AllianceType.TotalAlliance);
                            _diplomacyManager.BreakAlliance(outcome.realmId, targetRealmId, AllianceType.Faction);
                        }
                        else
                        {
                            _diplomacyManager.BreakAlliance(outcome.realmId, targetRealmId, ResolveAllianceEventType(effect.detail));
                        }
                    }
                    break;
                case EventEffectKind.SetMemoryFlag:
                    if (!string.IsNullOrEmpty(effect.detail))
                    {
                        bool targetRealmScope = subjectKind == EventEffectSubject.TargetRealm;
                        int flagRealm = targetRealmScope ? targetRealmId : outcome.realmId;
                        int flagOwner = subjectKind == EventEffectSubject.Realm || targetRealmScope ? -1
                            : subject != null ? subject.characterId : -1;
                        // amount 对 SetMemoryFlag 表示持续天数（>0 限时，0/负为永久）；到期后由每日 ExpireMemoryFlags 清理。
                        int durationDays = effect.amount > 0f ? (int)Math.Round(effect.amount) : 0;
                        int expiresDay = durationDays > 0 ? absoluteDay + durationDays : 0;
                        if (flagRealm >= 0) ChoiceEvents.SetMemoryFlag(flagRealm, flagOwner, effect.detail, expiresDay);
                    }
                    break;
                case EventEffectKind.ScheduleEvent:
                    if (outcome.realmId >= 0 && !string.IsNullOrEmpty(effect.detail)
                        && ChoiceEvents.TryGetDefinition(effect.detail, out EventDefinition followUp))
                    {
                        int delayDays = effect.amount > 0f ? (int)Math.Round(effect.amount) : 0;
                        List<int> followCharacters = new List<int>();
                        List<int> followRealms = new List<int>();
                        if (followUp.targetPolicy != EventTargetPolicy.None)
                        {
                            if (outcome.targetCharacterIds != null && outcome.targetCharacterIds.Count > 0)
                            {
                                followCharacters.AddRange(outcome.targetCharacterIds);
                                if (outcome.targetRealmIds != null) followRealms.AddRange(outcome.targetRealmIds);
                            }
                            else if (outcome.targetCharacterId >= 0)
                            {
                                followCharacters.Add(outcome.targetCharacterId);
                                if (outcome.targetRealmId >= 0) followRealms.Add(outcome.targetRealmId);
                            }
                        }
                        ChoiceEvents.ScheduleMulti(followUp, outcome.realmId, outcome.actorCharacterId,
                            followCharacters, followRealms, absoluteDay + delayDays, followUp.priority);
                    }
                    break;
            }
        }
    }
}