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
        private readonly Dictionary<int, int> _choiceEventLastScheduleDay = new Dictionary<int, int>();
        private readonly Dictionary<int, HashSet<int>> _choiceEventNeighborCache = new Dictionary<int, HashSet<int>>();
        private int _choiceEventNeighborCacheDay = int.MinValue;
        private const int ChoiceEventMinDaysBetweenPerRealm = 30;

        public EventDirector ChoiceEvents => _choiceEvents ?? (_choiceEvents = new EventDirector());

        public int ChoiceEventPendingCount => ChoiceEvents.PendingCount;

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
                    createdDay = item.createdDay,
                    expiresDay = item.expiresDay,
                    priority = item.priority,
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
            _choiceEventNeighborCache.Clear();
            _choiceEventNeighborCacheDay = int.MinValue;
            _choiceEvents?.Clear();
        }

        private void TickChoiceEvents(int absoluteDay)
        {
            EnsureChoiceEventDefinitions();
            EventDirector director = ChoiceEvents;
            if (director.DefinitionCount == 0) return;
            director.Expire(absoluteDay);
            if (_characterManager == null || realms == null) return;
            EnsureChoiceEventNeighbors(absoluteDay);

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

                var candidates = new List<(EventDefinition definition, CharacterData target, EventActorFacts targetFacts,
                    RealmData targetRealm, EventRealmFacts targetRealmFacts, int weight)>();
                int totalWeight = 0;
                foreach (EventDefinition definition in director.Definitions)
                {
                    if (definition == null || definition.scope != EventScopeType.Realm || definition.scheduledOnly) continue;
                    CharacterData target = PickChoiceEventTarget(realm, ruler, definition.targetPolicy, rng);
                    RealmData targetRealm = ResolveTargetRealm(realm, target);
                    EventActorFacts targetFacts = target != null ? BuildEventActorFacts(target, targetRealm) : null;
                    EventRealmFacts targetRealmFacts = targetRealm != null && targetRealm.realmId != realm.realmId
                        ? BuildEventRealmFacts(targetRealm, realm)
                        : realmFacts;
                    int weight = director.EvaluateWeight(definition, actorFacts, targetFacts, realmFacts, absoluteDay, targetRealmFacts);
                    if (weight <= 0) continue;
                    candidates.Add((definition, target, targetFacts, targetRealm, targetRealmFacts, weight));
                    totalWeight += weight;
                }
                if (candidates.Count == 0 || totalWeight <= 0) continue;

                int roll = rng.Next(totalWeight);
                int cursor = 0;
                EventDefinition picked = candidates[0].definition;
                CharacterData pickedTarget = candidates[0].target;
                EventActorFacts pickedTargetFacts = candidates[0].targetFacts;
                EventRealmFacts pickedTargetRealmFacts = candidates[0].targetRealmFacts;
                for (int i = 0; i < candidates.Count; i++)
                {
                    cursor += candidates[i].weight;
                    if (roll < cursor)
                    {
                        picked = candidates[i].definition;
                        pickedTarget = candidates[i].target;
                        pickedTargetFacts = candidates[i].targetFacts;
                        pickedTargetRealmFacts = candidates[i].targetRealmFacts;
                        break;
                    }
                }
                PendingChoiceEvent queued = director.TryEnqueue(picked, realm.realmId, actorFacts, pickedTargetFacts,
                    realmFacts, absoluteDay, pickedTargetRealmFacts);
                if (queued != null)
                {
                    _choiceEventLastScheduleDay[realm.realmId] = absoluteDay;
                }
            }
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
            if (actorRealm != null && actorRealm.realmId != realm.realmId)
            {
                if (_diplomacyManager != null)
                {
                    MyriadCreation.Simulation.State.DiplomaticRelation relation = _diplomacyManager.GetRelation(actorRealm.realmId, realm.realmId);
                    facts.relationToActor = relation != null ? relation.relation : 0f;
                    facts.hasDiplomaticRelations = relation != null && relation.hasDiplomaticRelations;
                    facts.isAtWar = _diplomacyManager.AreAtWar(actorRealm.realmId, realm.realmId);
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
            CharacterData target = definition.targetPolicy == EventTargetPolicy.None || scheduled.targetCharacterId < 0
                ? null
                : _characterManager.GetCharacter(scheduled.targetCharacterId);
            RealmData targetRealm = null;
            if (target != null)
            {
                if (scheduled.targetRealmId >= 0) realms.TryGetValue(scheduled.targetRealmId, out targetRealm);
                if (targetRealm == null) targetRealm = ResolveTargetRealm(realm, target);
            }
            else if (scheduled.targetRealmId >= 0)
            {
                realms.TryGetValue(scheduled.targetRealmId, out targetRealm);
            }
            EventActorFacts actorFacts = BuildEventActorFacts(actor, realm);
            EventActorFacts targetFacts = target != null ? BuildEventActorFacts(target, targetRealm ?? realm) : null;
            EventRealmFacts realmFacts = BuildEventRealmFacts(realm);
            EventRealmFacts targetRealmFacts = targetRealm != null && targetRealm.realmId != realm.realmId
                ? BuildEventRealmFacts(targetRealm, realm)
                : realmFacts;
            ChoiceEvents.TryEnqueue(definition, realm.realmId, actorFacts, targetFacts, realmFacts, absoluteDay, targetRealmFacts);
        }

        private RealmData ResolveTargetRealm(RealmData actorRealm, CharacterData target)
        {
            if (actorRealm == null || target == null || target.realmId == actorRealm.realmId || realms == null) return actorRealm;
            return realms.TryGetValue(target.realmId, out RealmData targetRealm) && targetRealm != null ? targetRealm : actorRealm;
        }

        private CharacterData PickChoiceEventTarget(RealmData realm, CharacterData ruler, EventTargetPolicy policy, System.Random rng = null)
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
                case EventTargetPolicy.ForeignRuler:
                {
                    if (realms == null) return null;
                    List<int> realmIds = new List<int>();
                    foreach (RealmData other in realms.Values)
                    {
                        if (other == null || other.realmId == realm.realmId) continue;
                        realmIds.Add(other.realmId);
                    }
                    return PickForeignRuler(realmIds, ruler, rng);
                }
                case EventTargetPolicy.NeighborRuler:
                {
                    if (realms == null || !_choiceEventNeighborCache.TryGetValue(realm.realmId, out HashSet<int> neighborSet)) return null;
                    return PickForeignRuler(new List<int>(neighborSet), ruler, rng);
                }
                case EventTargetPolicy.HostileRuler:
                {
                    if (realms == null || _diplomacyManager == null) return null;
                    List<int> realmIds = new List<int>();
                    foreach (RealmData other in realms.Values)
                    {
                        if (other == null || other.realmId == realm.realmId) continue;
                        if (_diplomacyManager.AreAtWar(realm.realmId, other.realmId)) realmIds.Add(other.realmId);
                    }
                    return PickForeignRuler(realmIds, ruler, rng);
                }
                default:
                    return null;
            }
        }

        private CharacterData PickForeignRuler(List<int> realmIds, CharacterData ruler, System.Random rng)
        {
            if (realmIds == null || realmIds.Count == 0 || realms == null || _characterManager == null) return null;
            realmIds.Sort();
            List<int> valid = new List<int>();
            for (int i = 0; i < realmIds.Count; i++)
            {
                if (!realms.TryGetValue(realmIds[i], out RealmData other) || other == null) continue;
                CharacterData otherRuler = _characterManager.GetCharacter(other.GetSupremeRulerId());
                if (otherRuler != null && otherRuler.isAlive && (ruler == null || otherRuler.characterId != ruler.characterId))
                {
                    valid.Add(otherRuler.characterId);
                }
            }
            if (valid.Count == 0) return null;
            int index = rng != null ? rng.Next(valid.Count) : 0;
            return _characterManager.GetCharacter(valid[index]);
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
                        if (effect.subject == EventEffectSubject.TargetRealm)
                        {
                            // 目标政权通过事件/交往得知发起者（viaTitle 空，与头衔挂接区分）。
                            if (actor != null && outcome.targetRealmId >= 0)
                            {
                                CharacterKnowledgeRegistry.Learn(outcome.targetRealmId, actor, absoluteDay, "event:" + outcome.eventId, "");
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
                        int treasuryRealmId = effect.subject == EventEffectSubject.TargetRealm ? outcome.targetRealmId : outcome.realmId;
                        if (realms != null && treasuryRealmId >= 0 && realms.TryGetValue(treasuryRealmId, out RealmData treasuryRealm))
                        {
                            treasuryRealm.treasury = UnityEngine.Mathf.Max(0f, treasuryRealm.treasury + effect.amount);
                        }
                        break;
                    }
                    case EventEffectKind.RealmStability:
                    {
                        int stabilityRealmId = effect.subject == EventEffectSubject.TargetRealm ? outcome.targetRealmId : outcome.realmId;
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
                        if (_diplomacyManager != null && outcome.realmId >= 0 && outcome.targetRealmId >= 0
                            && outcome.targetRealmId != outcome.realmId)
                        {
                            string reason = string.IsNullOrEmpty(effect.detail) ? "event:" + outcome.eventId : effect.detail;
                            _diplomacyManager.ModifyRelation(outcome.realmId, outcome.targetRealmId, effect.amount, reason);
                        }
                        break;
                    case EventEffectKind.DiplomacyTrust:
                        if (_diplomacyManager != null && outcome.realmId >= 0 && outcome.targetRealmId >= 0
                            && outcome.targetRealmId != outcome.realmId)
                        {
                            _diplomacyManager.ModifyTrust(outcome.realmId, outcome.targetRealmId, effect.amount);
                        }
                        break;
                    case EventEffectKind.SetMemoryFlag:
                        if (!string.IsNullOrEmpty(effect.detail))
                        {
                            bool targetRealmScope = effect.subject == EventEffectSubject.TargetRealm;
                            int flagRealm = targetRealmScope ? outcome.targetRealmId : outcome.realmId;
                            int flagOwner = effect.subject == EventEffectSubject.Realm || targetRealmScope ? -1
                                : subject != null ? subject.characterId : -1;
                            if (flagRealm >= 0) ChoiceEvents.SetMemoryFlag(flagRealm, flagOwner, effect.detail);
                        }
                        break;
                    case EventEffectKind.ScheduleEvent:
                        if (outcome.realmId >= 0 && !string.IsNullOrEmpty(effect.detail)
                            && ChoiceEvents.TryGetDefinition(effect.detail, out EventDefinition followUp))
                        {
                            int delayDays = effect.amount > 0f ? (int)Math.Round(effect.amount) : 0;
                            int followTarget = followUp.targetPolicy == EventTargetPolicy.None ? -1 : outcome.targetCharacterId;
                            int followTargetRealm = followTarget >= 0 ? outcome.targetRealmId : -1;
                            ChoiceEvents.Schedule(followUp, outcome.realmId, outcome.actorCharacterId, followTarget,
                                absoluteDay + delayDays, followUp.priority, followTargetRealm);
                        }
                        break;
                }
            }
        }
    }
}