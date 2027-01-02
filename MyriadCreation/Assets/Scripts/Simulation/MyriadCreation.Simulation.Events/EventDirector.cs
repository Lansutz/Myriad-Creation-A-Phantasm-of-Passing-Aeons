using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.Planning;

namespace MyriadCreation.Simulation.Events
{
    /// <summary>事件判定所需的人物事实快照（纯数据，不反向依赖 Unity）。</summary>
    public sealed class EventActorFacts
    {
        public int characterId = -1;
        public int realmId = -1;
        public bool isAlive = true;
        public bool isRuler;
        public float[] attributes = new float[10];
        /// <summary>D255：12 项基本能力快照（顺序同 TabletopBasicAbility）；hasBasicAbilities 为 true 时选项走新体系。</summary>
        public float[] basicAbilities = new float[12];
        public bool hasBasicAbilities;
        /// <summary>D255：6 项专长派生值快照（下标 = SpecialtyType）。</summary>
        public float[] specialties = new float[6];
        /// <summary>D256：6 项专长真实实践累计（下标 = SpecialtyType），专长值之外的独立成长维度。</summary>
        public float[] specialtyPractice = new float[6];
        /// <summary>D256：已解锁专精节点 id（动词/战术），用于 PerkUnlocked 条件。</summary>
        public HashSet<string> unlockedPerks = new HashSet<string>();
        public Dictionary<string, float> skills = new Dictionary<string, float>();
        public HashSet<string> traits = new HashSet<string>();
        public HashSet<string> officeKeys = new HashSet<string>();
        public HashSet<int> acquaintanceIds = new HashSet<int>();
        /// <summary>由 EventDirector 持久化记忆旗标填充；仅用于事件条件判断，不进入人物存档字段。</summary>
        public HashSet<string> memoryFlags = new HashSet<string>();
        public float stress;
        public float notoriety;
        public float prestige;
        public float gold;

        public float GetAttribute(TabletopAttribute attribute)
        {
            int index = (int)attribute;
            return attributes != null && index >= 0 && index < attributes.Length ? attributes[index] : 0f;
        }

        public void SetAttribute(TabletopAttribute attribute, float value)
        {
            int index = (int)attribute;
            if (attributes == null || attributes.Length <= index) Array.Resize(ref attributes, index + 1);
            attributes[index] = value;
        }

        public float GetSpecialty(SpecialtyType specialty)
        {
            int index = (int)specialty;
            return specialties != null && index >= 0 && index < specialties.Length ? specialties[index] : 0f;
        }

        /// <summary>D257：技能树/子专长数值——沿用父专精派生值。</summary>
        public float GetSpecialtyTree(SpecialtySkillType skill)
        {
            return GetSpecialty(skill.GetSpecialty());
        }

        public float GetSpecialtyPractice(SpecialtyType specialty)
        {
            int index = (int)specialty;
            return specialtyPractice != null && index >= 0 && index < specialtyPractice.Length ? specialtyPractice[index] : 0f;
        }

        public bool HasPerk(string perkId)
        {
            return !string.IsNullOrEmpty(perkId) && unlockedPerks != null && unlockedPerks.Contains(perkId);
        }

        public float GetSkill(string skillId)
        {
            if (skills != null && !string.IsNullOrEmpty(skillId) && skills.TryGetValue(skillId, out float value)) return value;
            return 0f;
        }

        public void SetSkill(string skillId, float value)
        {
            if (skills == null) skills = new Dictionary<string, float>();
            skills[skillId ?? string.Empty] = value;
        }

        public TabletopChoiceActorSnapshot ToChoiceSnapshot()
        {
            TabletopChoiceActorSnapshot snapshot = new TabletopChoiceActorSnapshot { actorId = characterId.ToString() };
            for (int i = 0; i < 10; i++)
            {
                snapshot.SetAttribute((TabletopAttribute)i, GetAttribute((TabletopAttribute)i));
            }
            if (hasBasicAbilities && basicAbilities != null)
            {
                for (int i = 0; i < 12 && i < basicAbilities.Length; i++)
                {
                    snapshot.basicAbilityValues[i] = basicAbilities[i];
                }
                snapshot.hasBasicAbilityValues = true;
            }
            if (specialties != null)
            {
                for (int i = 0; i < 6 && i < specialties.Length; i++)
                {
                    snapshot.specialtyValues[i] = specialties[i];
                }
            }
            if (specialtyPractice != null)
            {
                for (int i = 0; i < 6 && i < specialtyPractice.Length; i++)
                {
                    snapshot.specialtyPracticeValues[i] = specialtyPractice[i];
                }
            }
            if (unlockedPerks != null)
            {
                foreach (string perkId in unlockedPerks) snapshot.AddPerk(perkId);
            }
            if (skills != null)
            {
                foreach (KeyValuePair<string, float> pair in skills)
                {
                    snapshot.SetSkill(pair.Key, pair.Value);
                }
            }
            return snapshot;
        }
    }

    public sealed class EventRealmFacts
    {
        public int realmId = -1;
        public float treasury;
        public float stability = 50f;
        /// <summary>政权级事件记忆旗标（如某城饥荒后进入赈济链）。</summary>
        public HashSet<string> memoryFlags = new HashSet<string>();
        /// <summary>以下为跨政权关系事实（TargetRealm 视角相对 Actor 政权）；同政权/未填充时为 0/false。</summary>
        public float relationToActor;
        public bool hasDiplomaticRelations;
        public bool isAtWar;
        public bool isNeighbor;
        /// <summary>TargetRealm 与 Actor 政权存在有效（活跃且未过期）同盟/阵营关系。</summary>
        public bool isAlliedWithActor;
        /// <summary>TargetRealm 与 Actor 政权之间有效同盟的类型键集合（non_aggression/defensive/offensive/total/faction）。</summary>
        public HashSet<string> activeAllianceTypes = new HashSet<string>();
        /// <summary>TargetRealm 与 Actor 政权处于停战期（当前日早于 truceUntilDay）。</summary>
        public bool isTruceActive;
        /// <summary>该政权所属活跃多国组织 id 集合（由世界层根据 DiplomaticOrganizationManager 填充）。</summary>
        public HashSet<int> organizationIds = new HashSet<int>();
        /// <summary>该政权在各活跃多国组织中的角色键（组织 id → 角色键集合；由世界层填充）。</summary>
        public Dictionary<int, HashSet<string>> organizationRoles = new Dictionary<int, HashSet<string>>();
    }

    public static class EventConditionEvaluator
    {
        public static bool EvaluateAll(IList<EventConditionDefinition> conditions, EventActorFacts actor,
            EventActorFacts target, EventRealmFacts realm, EventRealmFacts targetRealm = null,
            IList<EventActorFacts> allTargets = null)
        {
            if (conditions == null || conditions.Count == 0) return true;
            for (int i = 0; i < conditions.Count; i++)
            {
                if (!Evaluate(conditions[i], actor, target, realm, targetRealm, allTargets)) return false;
            }
            return true;
        }

        /// <summary>旧 AttributeAtLeast/Below 的数值原本即 0–100 专长派生值；映射到新体系时优先比较专长值。</summary>
        private static float GetLegacyAttributeValue(EventActorFacts subject, EventConditionDefinition condition)
        {
            if (subject == null) return 0f;
            if (!subject.hasBasicAbilities) return subject.GetAttribute(condition.attribute);
            TabletopAbilitySelection selection = TabletopAbilitySelectionRules.Resolve(
                condition.basicAttribute, condition.abilityGroup, condition.attribute, condition.specialtySkill);
            return selection.hasSpecialty
                ? subject.GetSpecialty(selection.specialty)
                : selection.GetAttributeValue(subject.basicAbilities);
        }

        private static float GetMappedAttribute(EventActorFacts subject, EventConditionDefinition condition)
        {
            if (subject == null) return 0f;
            if (!subject.hasBasicAbilities) return subject.GetAttribute(condition.attribute);
            TabletopAbilitySelection selection = TabletopAbilitySelectionRules.Resolve(
                condition.basicAttribute, condition.abilityGroup, condition.attribute, condition.specialtySkill);
            return selection.GetAttributeValue(subject.basicAbilities);
        }

        private static float GetSpecialtyValue(EventActorFacts subject, EventConditionDefinition condition, bool practice = false)
        {
            if (subject == null) return 0f;
            TabletopAbilitySelection selection = TabletopAbilitySelectionRules.Resolve(
                string.Empty, string.Empty, condition.attribute, condition.specialtySkill);
            if (!selection.hasSpecialty) return 0f;
            return practice ? subject.GetSpecialtyPractice(selection.specialty) : subject.GetSpecialty(selection.specialty);
        }

        public static bool Evaluate(EventConditionDefinition condition, EventActorFacts actor,
            EventActorFacts target, EventRealmFacts realm, EventRealmFacts targetRealm = null,
            IList<EventActorFacts> allTargets = null)
        {
            if (condition == null) return true;
            bool result = EvaluateRaw(condition, actor, target, realm, targetRealm, allTargets);
            return condition.negate ? !result : result;
        }

        private static bool EvaluateRaw(EventConditionDefinition condition, EventActorFacts actor,
            EventActorFacts target, EventRealmFacts realm, EventRealmFacts targetRealm,
            IList<EventActorFacts> allTargets = null)
        {
            EventActorFacts subject = condition.subject == EventConditionSubject.Target ? target
                : condition.subject == EventConditionSubject.Actor ? actor : null;
            EventRealmFacts selectedRealm = condition.subject == EventConditionSubject.TargetRealm ? targetRealm : realm;
            switch (condition.kind)
            {
                case EventConditionKind.TraitPresent:
                    return subject != null && subject.traits != null && subject.traits.Contains(condition.id ?? string.Empty);
                case EventConditionKind.TraitAbsent:
                    return subject != null && (subject.traits == null || !subject.traits.Contains(condition.id ?? string.Empty));
                case EventConditionKind.AttributeAtLeast:
                    return subject != null && GetLegacyAttributeValue(subject, condition) >= condition.threshold;
                case EventConditionKind.AttributeBelow:
                    return subject != null && GetLegacyAttributeValue(subject, condition) < condition.threshold;
                case EventConditionKind.SkillAtLeast:
                    return subject != null && subject.GetSkill(condition.skillId) >= condition.threshold;
                case EventConditionKind.SkillBelow:
                    return subject != null && subject.GetSkill(condition.skillId) < condition.threshold;
                case EventConditionKind.BasicAttributeAtLeast:
                    return subject != null && GetMappedAttribute(subject, condition) >= condition.threshold;
                case EventConditionKind.BasicAttributeBelow:
                    return subject != null && GetMappedAttribute(subject, condition) < condition.threshold;
                case EventConditionKind.AbilityGroupAtLeast:
                    return subject != null && GetMappedAttribute(subject, condition) >= condition.threshold;
                case EventConditionKind.AbilityGroupBelow:
                    return subject != null && GetMappedAttribute(subject, condition) < condition.threshold;
                case EventConditionKind.SpecialtyAtLeast:
                    return subject != null && GetSpecialtyValue(subject, condition) >= condition.threshold;
                case EventConditionKind.SpecialtyBelow:
                    return subject != null && GetSpecialtyValue(subject, condition) < condition.threshold;
                case EventConditionKind.SpecialtyPracticeAtLeast:
                    return subject != null && GetSpecialtyValue(subject, condition, true) >= condition.threshold;
                case EventConditionKind.SpecialtyPracticeBelow:
                    return subject != null && GetSpecialtyValue(subject, condition, true) < condition.threshold;
                case EventConditionKind.PerkUnlocked:
                    return subject != null && subject.HasPerk(condition.perkId);
                case EventConditionKind.StressAtLeast:
                    return subject != null && subject.stress >= condition.threshold;
                case EventConditionKind.NotorietyAtLeast:
                    return subject != null && subject.notoriety >= condition.threshold;
                case EventConditionKind.PrestigeAtLeast:
                    return subject != null && subject.prestige >= condition.threshold;
                case EventConditionKind.GoldAtLeast:
                    return subject != null && subject.gold >= condition.threshold;
                case EventConditionKind.OfficeHeld:
                    return subject != null && subject.officeKeys != null && subject.officeKeys.Contains(condition.id ?? string.Empty);
                case EventConditionKind.IsRuler:
                    return actor != null && actor.isRuler;
                case EventConditionKind.IsAlive:
                    return subject != null && subject.isAlive;
                case EventConditionKind.IsAcquaintedWithTarget:
                    return actor != null && target != null && actor.acquaintanceIds != null
                        && actor.acquaintanceIds.Contains(target.characterId);
                case EventConditionKind.RealmTreasuryAtLeast:
                    return selectedRealm != null && selectedRealm.treasury >= condition.threshold;
                case EventConditionKind.TargetExists:
                    return target != null && target.isAlive;
                case EventConditionKind.MemoryFlagPresent:
                {
                    string flag = condition.id ?? string.Empty;
                    if (condition.subject == EventConditionSubject.Realm || condition.subject == EventConditionSubject.TargetRealm)
                        return selectedRealm != null && selectedRealm.memoryFlags != null && selectedRealm.memoryFlags.Contains(flag);
                    return subject != null && subject.memoryFlags != null && subject.memoryFlags.Contains(flag);
                }
                case EventConditionKind.MemoryFlagAbsent:
                {
                    string flag = condition.id ?? string.Empty;
                    if (condition.subject == EventConditionSubject.Realm || condition.subject == EventConditionSubject.TargetRealm)
                        return selectedRealm != null && (selectedRealm.memoryFlags == null || !selectedRealm.memoryFlags.Contains(flag));
                    return subject != null && (subject.memoryFlags == null || !subject.memoryFlags.Contains(flag));
                }
                case EventConditionKind.TargetRealmRelationAtLeast:
                    return selectedRealm != null && selectedRealm.relationToActor >= condition.threshold;
                case EventConditionKind.TargetRealmRelationBelow:
                    return selectedRealm != null && selectedRealm.relationToActor < condition.threshold;
                case EventConditionKind.TargetRealmAtWar:
                    return selectedRealm != null && selectedRealm.isAtWar;
                case EventConditionKind.TargetRealmHasDiplomacy:
                    return selectedRealm != null && selectedRealm.hasDiplomaticRelations;
                case EventConditionKind.TargetRealmIsNeighbor:
                    return selectedRealm != null && selectedRealm.isNeighbor;
                case EventConditionKind.TargetRealmAllied:
                    return selectedRealm != null && selectedRealm.isAlliedWithActor;
                case EventConditionKind.TargetRealmHasTruce:
                    return selectedRealm != null && selectedRealm.isTruceActive;
                case EventConditionKind.TargetRealmSharesOrganization:
                    if (targetRealm == null || realm == null || targetRealm.organizationIds == null
                        || realm.organizationIds == null || targetRealm.organizationIds.Count == 0
                        || realm.organizationIds.Count == 0) return false;
                    foreach (int organizationId in targetRealm.organizationIds)
                    {
                        if (realm.organizationIds.Contains(organizationId)) return true;
                    }
                    return false;
                case EventConditionKind.TargetRealmHasOrganizationRole:
                {
                    if (targetRealm == null || realm == null || targetRealm.organizationRoles == null
                        || realm.organizationIds == null || string.IsNullOrEmpty(condition.id)) return false;
                    string roleKey = condition.id.Trim();
                    if (roleKey.Length == 0) return false;
                    foreach (var pair in targetRealm.organizationRoles)
                    {
                        if (!realm.organizationIds.Contains(pair.Key) || pair.Value == null) continue;
                        foreach (string role in pair.Value)
                        {
                            if (string.Equals((role ?? string.Empty).Trim(), roleKey, StringComparison.OrdinalIgnoreCase))
                                return true;
                        }
                    }
                    return false;
                }
                case EventConditionKind.TargetCountAtLeast:
                {
                    int count = allTargets != null ? allTargets.Count : (target != null && target.isAlive ? 1 : 0);
                    return count >= condition.threshold;
                }
                default:
                    return false;
            }
        }
    }

    [Serializable]
    public sealed class PendingChoiceEvent
    {
        public string instanceId = string.Empty;
        public string eventId = string.Empty;
        public int realmId = -1;
        public int actorCharacterId = -1;
        public int targetCharacterId = -1;
        /// <summary>目标人物所属政权；-1 表示无目标或与 actor 同政权。跨政权事件用于目标政权事实/效果。</summary>
        public int targetRealmId = -1;
        /// <summary>多目标事件的完整目标人物/目标政权清单（首项与 targetCharacterId/targetRealmId 一致）。</summary>
        public List<int> targetCharacterIds = new List<int>();
        public List<int> targetRealmIds = new List<int>();
        public int createdDay;
        public int expiresDay;
        public int priority;
    }

    [Serializable]
    public sealed class EventCooldownRecord
    {
        public string eventId = string.Empty;
        public int realmId = -1;
        public int actorCharacterId = -1;
        public int resolvedDay;
    }

    [Serializable]
    public sealed class EventHistoryRecord
    {
        public string instanceId = string.Empty;
        public string eventId = string.Empty;
        public int realmId = -1;
        public int actorCharacterId = -1;
        public int targetCharacterId = -1;
        public string optionId = string.Empty;
        public string resultCode = string.Empty;
        public int resolvedDay;
    }

    /// <summary>由效果延迟安排、尚未到期的后续事件（事件链用）。只存身份，到期时由世界层重建事实并入队。</summary>
    [Serializable]
    public sealed class ScheduledChoiceEvent
    {
        public string eventId = string.Empty;
        public int realmId = -1;
        public int actorCharacterId = -1;
        public int targetCharacterId = -1;
        public int targetRealmId = -1;
        /// <summary>多目标后续事件的完整目标清单（首项与 targetCharacterId/targetRealmId 一致）。</summary>
        public List<int> targetCharacterIds = new List<int>();
        public List<int> targetRealmIds = new List<int>();
        public int dueDay;
        public int priority;
    }

    /// <summary>限时记忆旗标的到期日记录；key 与 memoryFlags 中的 realmId|characterId|flag 一致。</summary>
    [Serializable]
    public sealed class EventMemoryFlagExpiryRecord
    {
        public string key = string.Empty;
        public int expiresDay;
    }

    [Serializable]
    public sealed class EventSystemSaveData
    {
        public int nextInstanceNumber = 1;
        public List<PendingChoiceEvent> pending = new List<PendingChoiceEvent>();
        public List<ScheduledChoiceEvent> scheduled = new List<ScheduledChoiceEvent>();
        /// <summary>全部记忆旗标键（含限时旗标），保持旧档/旧验证兼容。</summary>
        public List<string> memoryFlags = new List<string>();
        /// <summary>限时旗标的到期日（0/缺省为永久；旧档无此列表时按永久恢复）。</summary>
        public List<EventMemoryFlagExpiryRecord> memoryFlagExpiries = new List<EventMemoryFlagExpiryRecord>();
        public List<EventCooldownRecord> cooldowns = new List<EventCooldownRecord>();
        public List<string> onceRealmKeys = new List<string>();
        public List<string> onceCharacterKeys = new List<string>();
        public List<EventHistoryRecord> history = new List<EventHistoryRecord>();
        /// <summary>D241：持续事态运行态快照（定义来自 SituationCatalog，不随档存）。</summary>
        public List<SituationState> situations = new List<SituationState>();
    }

    /// <summary>逐目标独立检定结果：每个目标拥有自己的结果码/结果档位与目标类效果清单。</summary>
    [Serializable]
    public sealed class EventTargetResolutionOutcome
    {
        public int targetCharacterId = -1;
        public int targetRealmId = -1;
        public string resultCode = string.Empty;
        public TabletopOutcome outcome;
        public List<EventEffectDefinition> effects = new List<EventEffectDefinition>();
    }

    public sealed class EventResolutionOutcome
    {
        public bool isResolved;
        public string errorCode = string.Empty;
        public string instanceId = string.Empty;
        public string eventId = string.Empty;
        public string optionId = string.Empty;
        public string resultCode = string.Empty;
        public TabletopOutcome outcome;
        public int realmId = -1;
        public int actorCharacterId = -1;
        public int targetCharacterId = -1;
        public int targetRealmId = -1;
        public List<int> targetCharacterIds = new List<int>();
        public List<int> targetRealmIds = new List<int>();
        /// <summary>true 时表示选项按逐目标独立检定结算（每个目标的结果见 targetOutcomes）。</summary>
        public bool perTargetResolution;
        /// <summary>逐目标独立检定的每目标结果；顶层 resultCode/outcome 镜像首个目标，effects 仅含全局效果（Actor/Realm/Chronicle/ScheduleEvent）。</summary>
        public List<EventTargetResolutionOutcome> targetOutcomes = new List<EventTargetResolutionOutcome>();
        public List<EventEffectDefinition> effects = new List<EventEffectDefinition>();
    }

    /// <summary>
    /// 事件运行态核心（D217）：管理待决事件队列、条件/冷却/一次标记、选项评估与结果解析。
    /// 世界集成层负责提供事实与执行效果；本类只处理可验证的规则，可直接在无 Unity 验证器中测试。
    /// 设计上采用“待决收件箱”而非 CK3 式强制暂停弹窗：事件留给玩家处理，同时有上限与冷却避免刷屏。
    /// </summary>
    public sealed class EventDirector
    {
        private readonly Dictionary<string, EventDefinition> _definitions = new Dictionary<string, EventDefinition>(StringComparer.Ordinal);
        private readonly List<PendingChoiceEvent> _pending = new List<PendingChoiceEvent>();
        private readonly Dictionary<string, EventCooldownRecord> _cooldowns = new Dictionary<string, EventCooldownRecord>(StringComparer.Ordinal);
        private readonly HashSet<string> _onceRealm = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _onceCharacter = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<EventHistoryRecord> _history = new List<EventHistoryRecord>();
        private readonly List<ScheduledChoiceEvent> _scheduled = new List<ScheduledChoiceEvent>();
        /// <summary>记忆旗标键 -> 到期日（0 表示永久；限时旗标 day > expiresDay 后清理）。</summary>
        private readonly Dictionary<string, int> _memoryFlags = new Dictionary<string, int>(StringComparer.Ordinal);
        private int _nextInstanceNumber = 1;

        public int MaxPendingTotal { get; set; } = 12;
        public int MaxPendingPerRealm { get; set; } = 3;
        public int MaxScheduled { get; set; } = 64;
        public int MaxHistory { get; set; } = 64;

        public int DefinitionCount => _definitions.Count;
        public int PendingCount => _pending.Count;
        public int ScheduledCount => _scheduled.Count;
        public IReadOnlyList<PendingChoiceEvent> Pending => _pending;
        public IReadOnlyList<ScheduledChoiceEvent> Scheduled => _scheduled;
        public IReadOnlyList<EventHistoryRecord> History => _history;
        public IEnumerable<EventDefinition> Definitions => _definitions.Values;

        public void Clear()
        {
            _pending.Clear();
            _scheduled.Clear();
            _memoryFlags.Clear();
            _cooldowns.Clear();
            _onceRealm.Clear();
            _onceCharacter.Clear();
            _history.Clear();
            _nextInstanceNumber = 1;
        }

        public bool Register(EventDefinition definition, out string error)
        {
            error = string.Empty;
            if (definition == null)
            {
                error = "definition is null";
                return false;
            }
            if (!definition.Validate(out error)) return false;
            _definitions[definition.id] = definition;
            return true;
        }

        public bool TryGetDefinition(string eventId, out EventDefinition definition)
        {
            return _definitions.TryGetValue(eventId ?? string.Empty, out definition);
        }

        /// <summary>只按世界事实评估静态权重；0 表示不满足条件或目标策略不成立。</summary>
        public int EvaluateWeight(EventDefinition definition, EventActorFacts actor, EventActorFacts target,
            EventRealmFacts realm, int day, EventRealmFacts targetRealm = null, IList<EventActorFacts> allTargets = null)
        {
            if (definition == null || actor == null || !actor.isAlive) return 0;
            if (definition.targetPolicy != EventTargetPolicy.None && (target == null || !target.isAlive)) return 0;
            if (!EventConditionEvaluator.EvaluateAll(definition.conditions, actor, target, realm, targetRealm, allTargets)) return 0;
            if (IsOnCooldown(definition, actor.realmId, actor.characterId, day)) return 0;
            if (IsOnceUsed(definition, actor.realmId, actor.characterId)) return 0;
            return definition.weight > 0 ? definition.weight : 0;
        }

        public bool IsOnCooldown(EventDefinition definition, int realmId, int actorCharacterId, int day)
        {
            if (definition == null || definition.cooldownDays <= 0) return false;
            string key = CooldownKey(definition.id, realmId, actorCharacterId);
            if (!_cooldowns.TryGetValue(key, out EventCooldownRecord record)) return false;
            return day - record.resolvedDay < definition.cooldownDays;
        }

        public bool IsOnceUsed(EventDefinition definition, int realmId, int actorCharacterId)
        {
            if (definition == null) return false;
            if (definition.oncePerRealm && _onceRealm.Contains(OnceRealmKey(definition.id, realmId))) return true;
            if (definition.oncePerCharacter && _onceCharacter.Contains(OnceCharacterKey(definition.id, realmId, actorCharacterId))) return true;
            return false;
        }

        public bool HasPendingEvent(string eventId, int realmId, int actorCharacterId)
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                PendingChoiceEvent item = _pending[i];
                if (item.eventId == eventId && item.realmId == realmId && item.actorCharacterId == actorCharacterId) return true;
            }
            return false;
        }

        public int PendingCountForRealm(int realmId)
        {
            int count = 0;
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].realmId == realmId) count++;
            }
            return count;
        }

        /// <summary>
        /// 尝试入队（单目标兼容入口）。优先级只用于待决队列满时替换低优先级项，不改变条件判定，也不允许高优先级事件绕过冷却。
        /// </summary>
        public PendingChoiceEvent TryEnqueue(EventDefinition definition, int realmId, EventActorFacts actor,
            EventActorFacts target, EventRealmFacts realm, int day, EventRealmFacts targetRealm = null)
        {
            List<EventActorFacts> targets = target != null ? new List<EventActorFacts> { target } : new List<EventActorFacts>();
            List<EventRealmFacts> targetRealms = targetRealm != null ? new List<EventRealmFacts> { targetRealm } : new List<EventRealmFacts>();
            return TryEnqueueMulti(definition, realmId, actor, targets, realm, day, targetRealms);
        }

        /// <summary>
        /// 多目标入队：按定义 maxTargets 截断（1..8），去重、过滤死亡目标；首目标同时作为条件/权重的主目标。
        /// targetRealms 与 targets 按下标对应，缺失项按 target.realmId 推导。
        /// </summary>
        public PendingChoiceEvent TryEnqueueMulti(EventDefinition definition, int realmId, EventActorFacts actor,
            IList<EventActorFacts> targets, EventRealmFacts realm, int day, IList<EventRealmFacts> targetRealms = null)
        {
            if (definition == null || actor == null) return null;
            EventRealmFacts effectiveRealm = realm ?? new EventRealmFacts { realmId = realmId };
            if (!actor.isAlive) return null;
            List<EventActorFacts> selectedTargets = new List<EventActorFacts>();
            List<int> selectedRealmIds = new List<int>();
            HashSet<int> seenCharacters = new HashSet<int>();
            int limit = definition.maxTargets < 1 ? 1 : Math.Min(definition.maxTargets, 8);
            if (targets != null)
            {
                for (int i = 0; i < targets.Count && selectedTargets.Count < limit; i++)
                {
                    EventActorFacts candidate = targets[i];
                    if (candidate == null || candidate.characterId < 0) continue;
                    if (definition.targetPolicy != EventTargetPolicy.None && !candidate.isAlive) continue;
                    if (!seenCharacters.Add(candidate.characterId)) continue;
                    int candidateRealmId = -1;
                    if (targetRealms != null && i < targetRealms.Count && targetRealms[i] != null)
                        candidateRealmId = targetRealms[i].realmId;
                    else if (candidate.realmId >= 0) candidateRealmId = candidate.realmId;
                    else candidateRealmId = realmId;
                    selectedTargets.Add(candidate);
                    selectedRealmIds.Add(candidateRealmId);
                }
            }
            EventActorFacts primaryTarget = selectedTargets.Count > 0 ? selectedTargets[0] : null;
            EventRealmFacts primaryTargetRealm = targetRealms != null && targetRealms.Count > 0 ? targetRealms[0] : null;
            if (primaryTargetRealm == null && definition.targetPolicy == EventTargetPolicy.None) primaryTargetRealm = effectiveRealm;
            if (definition.targetPolicy != EventTargetPolicy.None && (primaryTarget == null || !primaryTarget.isAlive)) return null;
            int weight = EvaluateWeight(definition, actor, primaryTarget, effectiveRealm, day, primaryTargetRealm, selectedTargets);
            if (weight <= 0) return null;
            if (HasPendingEvent(definition.id, realmId, actor.characterId)) return null;
            if (MaxPendingPerRealm <= 0 || MaxPendingTotal <= 0) return null;
            if (!MakeRoomForPending(realmId, definition.priority)) return null;

            PendingChoiceEvent pending = new PendingChoiceEvent
            {
                instanceId = "evt_" + _nextInstanceNumber++,
                eventId = definition.id,
                realmId = realmId,
                actorCharacterId = actor.characterId,
                targetCharacterId = primaryTarget != null ? primaryTarget.characterId : -1,
                targetRealmId = primaryTarget != null ? (primaryTarget.realmId >= 0 ? primaryTarget.realmId : realmId) : -1,
                createdDay = day,
                expiresDay = definition.expiresInDays > 0 ? day + definition.expiresInDays : 0,
                priority = definition.priority
            };
            for (int i = 0; i < selectedTargets.Count; i++)
            {
                pending.targetCharacterIds.Add(selectedTargets[i].characterId);
                pending.targetRealmIds.Add(selectedRealmIds[i]);
            }
            _pending.Add(pending);
            return pending;
        }

        private bool MakeRoomForPending(int realmId, int incomingPriority)
        {
            if (_pending.Count >= MaxPendingTotal || PendingCountForRealm(realmId) >= MaxPendingPerRealm)
            {
                int lowestIndex = -1;
                int lowestPriority = int.MaxValue;
                for (int i = 0; i < _pending.Count; i++)
                {
                    PendingChoiceEvent item = _pending[i];
                    if (item.realmId != realmId) continue;
                    if (item.priority < lowestPriority)
                    {
                        lowestPriority = item.priority;
                        lowestIndex = i;
                    }
                }
                if (lowestIndex < 0 || incomingPriority <= lowestPriority) return false;
                _pending.RemoveAt(lowestIndex);
            }
            return _pending.Count < MaxPendingTotal && PendingCountForRealm(realmId) < MaxPendingPerRealm;
        }

        public int Expire(int day)
        {
            int removed = 0;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingChoiceEvent item = _pending[i];
                if (item.expiresDay > 0 && day > item.expiresDay)
                {
                    _pending.RemoveAt(i);
                    removed++;
                }
            }
            return removed;
        }

        public PendingChoiceEvent FindPending(string instanceId)
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].instanceId == instanceId) return _pending[i];
            }
            return null;
        }

        /// <summary>选项评估（可见/可用/禁用原因/AI 权重/选择前概率预览）完全委托 D216b 统一实现。</summary>
        public List<TabletopChoiceEvaluation> EvaluateOptions(PendingChoiceEvent instance, EventActorFacts actor,
            EventActorFacts target, TabletopCheckRules rules)
        {
            List<TabletopChoiceEvaluation> result = new List<TabletopChoiceEvaluation>();
            if (instance == null || !_definitions.TryGetValue(instance.eventId, out EventDefinition definition)) return result;
            if (definition.options == null) return result;
            List<TabletopChoiceOption> options = new List<TabletopChoiceOption>(definition.options.Count);
            for (int i = 0; i < definition.options.Count; i++)
            {
                if (definition.options[i] != null) options.Add(definition.options[i].ToChoiceOption());
            }
            TabletopChoiceActorSnapshot actorSnapshot = actor != null ? actor.ToChoiceSnapshot() : new TabletopChoiceActorSnapshot();
            TabletopChoiceActorSnapshot targetSnapshot = target != null ? target.ToChoiceSnapshot() : null;
            return TabletopChoiceEngine.EvaluateOptions(options, actorSnapshot, targetSnapshot, rules ?? TabletopCheckRules.CreateDefault());
        }

        /// <summary>
        /// 用已经通过 PlanCheckSystem/TabletopChoiceEngine 结算的选项结果收尾事件：移出待决队列、写冷却/一次标记、
        /// 按结果码收集效果并记入历史。若 choice 未成功结算，事件保留在待决队列中，可重试。
        /// </summary>
        public EventResolutionOutcome Resolve(string instanceId, TabletopChoiceResolutionResult choice, int day)
        {
            EventResolutionOutcome outcome = new EventResolutionOutcome { instanceId = instanceId ?? string.Empty };
            int pendingIndex = FindPendingIndex(instanceId);
            if (pendingIndex < 0)
            {
                outcome.errorCode = "instance_not_found";
                return outcome;
            }
            PendingChoiceEvent pending = _pending[pendingIndex];
            outcome.realmId = pending.realmId;
            outcome.actorCharacterId = pending.actorCharacterId;
            outcome.targetCharacterId = pending.targetCharacterId;
            outcome.targetRealmId = pending.targetRealmId;
            if (pending.targetCharacterIds != null) outcome.targetCharacterIds.AddRange(pending.targetCharacterIds);
            if (pending.targetRealmIds != null) outcome.targetRealmIds.AddRange(pending.targetRealmIds);
            outcome.eventId = pending.eventId;
            if (!_definitions.TryGetValue(pending.eventId, out EventDefinition definition))
            {
                outcome.errorCode = "event_definition_missing";
                return outcome;
            }
            if (choice == null || !choice.isResolved)
            {
                outcome.errorCode = "choice_not_resolved";
                return outcome;
            }
            EventOptionDefinition option = definition.FindOption(choice.optionId);
            if (option == null)
            {
                outcome.errorCode = "option_not_found";
                return outcome;
            }
            outcome.isResolved = true;
            outcome.optionId = choice.optionId;
            outcome.resultCode = choice.resultCode ?? string.Empty;
            outcome.outcome = choice.outcome;

            _pending.RemoveAt(pendingIndex);
            _cooldowns[CooldownKey(definition.id, pending.realmId, pending.actorCharacterId)] = new EventCooldownRecord
            {
                eventId = definition.id,
                realmId = pending.realmId,
                actorCharacterId = pending.actorCharacterId,
                resolvedDay = day
            };
            if (definition.oncePerRealm) _onceRealm.Add(OnceRealmKey(definition.id, pending.realmId));
            if (definition.oncePerCharacter) _onceCharacter.Add(OnceCharacterKey(definition.id, pending.realmId, pending.actorCharacterId));

            if (option.effects != null)
            {
                for (int i = 0; i < option.effects.Count; i++)
                {
                    EventEffectDefinition effect = option.effects[i];
                    if (effect == null) continue;
                    if (!string.IsNullOrEmpty(effect.resultCode) && effect.resultCode != "*" && effect.resultCode != outcome.resultCode) continue;
                    outcome.effects.Add(effect);
                }
            }
            _history.Add(new EventHistoryRecord
            {
                instanceId = pending.instanceId,
                eventId = definition.id,
                realmId = pending.realmId,
                actorCharacterId = pending.actorCharacterId,
                targetCharacterId = pending.targetCharacterId,
                optionId = outcome.optionId,
                resultCode = outcome.resultCode,
                resolvedDay = day
            });
            if (MaxHistory > 0 && _history.Count > MaxHistory)
            {
                _history.RemoveRange(0, _history.Count - MaxHistory);
            }
            return outcome;
        }

        /// <summary>
        /// 写入一个带作用域的事件记忆旗标；characterId &lt; 0 表示政权级旗标。
        /// expiresDay &gt; 0 为限时旗标（day &gt; expiresDay 后由 ExpireMemoryFlags 清理）；0 为永久。
        /// 已存在同一键时覆盖其到期日并返回 false（保持旧 HashSet.Add 的重复写入语义）。
        /// </summary>
        /// <summary>
        /// 逐目标独立检定的收尾：为每个目标提供一份已结算的选项结果（与待决事件目标清单按下标对应），
        /// 每目标按自己的 resultCode 收集目标类效果（subject=Target/TargetRealm/AllTargets，排除 Chronicle/ScheduleEvent 与 Actor/Realm 全局效果），
        /// 全局效果只按首个目标的结果收集一次到顶层 outcome.effects。任一目标结果无效时不改动待决队列。
        /// </summary>
        public EventResolutionOutcome ResolvePerTarget(string instanceId, IList<TabletopChoiceResolutionResult> choices, int day)
        {
            EventResolutionOutcome outcome = new EventResolutionOutcome { instanceId = instanceId ?? string.Empty, perTargetResolution = true };
            int pendingIndex = FindPendingIndex(instanceId);
            if (pendingIndex < 0)
            {
                outcome.errorCode = "instance_not_found";
                return outcome;
            }
            PendingChoiceEvent pending = _pending[pendingIndex];
            outcome.realmId = pending.realmId;
            outcome.actorCharacterId = pending.actorCharacterId;
            outcome.targetCharacterId = pending.targetCharacterId;
            outcome.targetRealmId = pending.targetRealmId;
            if (pending.targetCharacterIds != null) outcome.targetCharacterIds.AddRange(pending.targetCharacterIds);
            if (pending.targetRealmIds != null) outcome.targetRealmIds.AddRange(pending.targetRealmIds);
            outcome.eventId = pending.eventId;
            if (!_definitions.TryGetValue(pending.eventId, out EventDefinition definition))
            {
                outcome.errorCode = "event_definition_missing";
                return outcome;
            }
            List<int> targetIds = pending.targetCharacterIds != null && pending.targetCharacterIds.Count > 0
                ? new List<int>(pending.targetCharacterIds)
                : new List<int> { pending.targetCharacterId };
            List<int> targetRealmIds = pending.targetRealmIds != null && pending.targetRealmIds.Count > 0
                ? new List<int>(pending.targetRealmIds)
                : new List<int> { pending.targetRealmId };
            if (choices == null || choices.Count != targetIds.Count)
            {
                outcome.errorCode = "target_choice_count_mismatch";
                return outcome;
            }
            TabletopChoiceResolutionResult primaryChoice = choices[0];
            if (primaryChoice == null || !primaryChoice.isResolved)
            {
                outcome.errorCode = "choice_not_resolved";
                return outcome;
            }
            EventOptionDefinition option = definition.FindOption(primaryChoice.optionId);
            if (option == null)
            {
                outcome.errorCode = "option_not_found";
                return outcome;
            }
            if (!option.perTargetResolution)
            {
                outcome.errorCode = "option_not_per_target";
                return outcome;
            }
            for (int i = 0; i < choices.Count; i++)
            {
                TabletopChoiceResolutionResult choice = choices[i];
                if (choice == null || !choice.isResolved)
                {
                    outcome.errorCode = "choice_not_resolved";
                    return outcome;
                }
                if (choice.optionId != primaryChoice.optionId)
                {
                    outcome.errorCode = "option_mismatch";
                    return outcome;
                }
            }

            outcome.isResolved = true;
            outcome.optionId = primaryChoice.optionId;
            outcome.resultCode = primaryChoice.resultCode ?? string.Empty;
            outcome.outcome = primaryChoice.outcome;
            _pending.RemoveAt(pendingIndex);
            _cooldowns[CooldownKey(definition.id, pending.realmId, pending.actorCharacterId)] = new EventCooldownRecord
            {
                eventId = definition.id,
                realmId = pending.realmId,
                actorCharacterId = pending.actorCharacterId,
                resolvedDay = day
            };
            if (definition.oncePerRealm) _onceRealm.Add(OnceRealmKey(definition.id, pending.realmId));
            if (definition.oncePerCharacter) _onceCharacter.Add(OnceCharacterKey(definition.id, pending.realmId, pending.actorCharacterId));

            if (option.effects != null)
            {
                for (int i = 0; i < option.effects.Count; i++)
                {
                    EventEffectDefinition effect = option.effects[i];
                    if (effect == null || !MatchesResultCode(effect, outcome.resultCode)) continue;
                    if (IsGlobalEventEffect(effect)) outcome.effects.Add(effect);
                }
            }
            for (int t = 0; t < choices.Count; t++)
            {
                TabletopChoiceResolutionResult choice = choices[t];
                int targetRealmId = t < targetRealmIds.Count ? targetRealmIds[t] : pending.targetRealmId;
                EventTargetResolutionOutcome targetOutcome = new EventTargetResolutionOutcome
                {
                    targetCharacterId = targetIds[t],
                    targetRealmId = targetRealmId,
                    resultCode = choice.resultCode ?? string.Empty,
                    outcome = choice.outcome
                };
                if (option.effects != null)
                {
                    for (int i = 0; i < option.effects.Count; i++)
                    {
                        EventEffectDefinition effect = option.effects[i];
                        if (effect == null || !MatchesResultCode(effect, targetOutcome.resultCode)) continue;
                        if (!IsGlobalEventEffect(effect)) targetOutcome.effects.Add(effect);
                    }
                }
                outcome.targetOutcomes.Add(targetOutcome);
            }
            _history.Add(new EventHistoryRecord
            {
                instanceId = pending.instanceId,
                eventId = definition.id,
                realmId = pending.realmId,
                actorCharacterId = pending.actorCharacterId,
                targetCharacterId = pending.targetCharacterId,
                optionId = outcome.optionId,
                resultCode = outcome.resultCode,
                resolvedDay = day
            });
            if (MaxHistory > 0 && _history.Count > MaxHistory)
            {
                _history.RemoveRange(0, _history.Count - MaxHistory);
            }
            return outcome;
        }

        private static bool MatchesResultCode(EventEffectDefinition effect, string resultCode)
        {
            return effect != null && (string.IsNullOrEmpty(effect.resultCode) || effect.resultCode == "*"
                || effect.resultCode == (resultCode ?? string.Empty));
        }

        private static bool IsGlobalEventEffect(EventEffectDefinition effect)
        {
            if (effect == null) return true;
            if (effect.kind == EventEffectKind.Chronicle || effect.kind == EventEffectKind.ScheduleEvent) return true;
            return effect.subject == EventEffectSubject.Actor || effect.subject == EventEffectSubject.Realm;
        }

        public bool SetMemoryFlag(int realmId, int characterId, string flag, int expiresDay = 0)
        {
            if (realmId < 0 || string.IsNullOrEmpty(flag)) return false;
            string key = MemoryFlagKey(realmId, characterId, flag);
            bool existed = _memoryFlags.ContainsKey(key);
            _memoryFlags[key] = expiresDay > 0 ? expiresDay : 0;
            return !existed;
        }

        public bool HasMemoryFlag(int realmId, int characterId, string flag, int currentDay = -1)
        {
            if (realmId < 0 || string.IsNullOrEmpty(flag)) return false;
            string key = MemoryFlagKey(realmId, characterId, flag);
            if (!_memoryFlags.TryGetValue(key, out int expiresDay)) return false;
            return currentDay < 0 || expiresDay <= 0 || currentDay <= expiresDay;
        }

        /// <summary>读取某角色（characterId &lt; 0 为政权）的全部记忆旗标，供世界层构造事件事实。</summary>
        public List<string> GetMemoryFlags(int realmId, int characterId, int currentDay = -1)
        {
            List<string> flags = new List<string>();
            if (realmId < 0) return flags;
            string prefix = realmId + "|" + characterId + "|";
            foreach (KeyValuePair<string, int> pair in _memoryFlags)
            {
                if (!pair.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (currentDay >= 0 && pair.Value > 0 && currentDay > pair.Value) continue;
                flags.Add(pair.Key.Substring(prefix.Length));
            }
            flags.Sort(StringComparer.Ordinal);
            return flags;
        }

        /// <summary>读取某记忆旗标的到期日；不存在返回 -1，永久旗标返回 0，限时旗标返回 day > expiresDay 的到期日。</summary>
        public int GetMemoryFlagExpiry(int realmId, int characterId, string flag)
        {
            if (realmId < 0 || string.IsNullOrEmpty(flag)) return -1;
            return _memoryFlags.TryGetValue(MemoryFlagKey(realmId, characterId, flag), out int expiresDay) ? expiresDay : -1;
        }

        /// <summary>清理所有已过期（day &gt; expiresDay）的限时记忆旗标，返回清理数量；永久旗标不受影响。</summary>
        public int ExpireMemoryFlags(int day)
        {
            if (day <= 0) return 0;
            List<string> expired = new List<string>();
            foreach (KeyValuePair<string, int> pair in _memoryFlags)
            {
                if (pair.Value > 0 && day > pair.Value) expired.Add(pair.Key);
            }
            for (int i = 0; i < expired.Count; i++) _memoryFlags.Remove(expired[i]);
            return expired.Count;
        }

        /// <summary>延迟安排一个后续事件（单目标兼容入口）。同一事件+政权+角色只保留一个未到期安排。</summary>
        public ScheduledChoiceEvent Schedule(EventDefinition definition, int realmId, int actorCharacterId,
            int targetCharacterId, int dueDay, int priority, int targetRealmId = -1)
        {
            List<int> targetCharacters = targetCharacterId >= 0 ? new List<int> { targetCharacterId } : new List<int>();
            List<int> targetRealms = targetRealmId >= 0 ? new List<int> { targetRealmId } : new List<int>();
            return ScheduleMulti(definition, realmId, actorCharacterId, targetCharacters, targetRealms, dueDay, priority);
        }

        /// <summary>延迟安排后续事件（多目标清单版）。清单按下标对应，去重并限定最多 8 个；首项镜像主目标字段。</summary>
        public ScheduledChoiceEvent ScheduleMulti(EventDefinition definition, int realmId, int actorCharacterId,
            IList<int> targetCharacterIds, IList<int> targetRealmIds, int dueDay, int priority)
        {
            if (definition == null || string.IsNullOrEmpty(definition.id) || realmId < 0 || actorCharacterId < 0) return null;
            if (MaxScheduled <= 0 || _scheduled.Count >= MaxScheduled) return null;
            for (int i = 0; i < _scheduled.Count; i++)
            {
                ScheduledChoiceEvent existing = _scheduled[i];
                if (existing.eventId == definition.id && existing.realmId == realmId && existing.actorCharacterId == actorCharacterId)
                {
                    return null;
                }
            }
            List<int> characters = new List<int>();
            List<int> realmsForTargets = new List<int>();
            HashSet<int> seen = new HashSet<int>();
            if (targetCharacterIds != null)
            {
                for (int i = 0; i < targetCharacterIds.Count && characters.Count < 8; i++)
                {
                    int characterId = targetCharacterIds[i];
                    if (characterId < 0 || !seen.Add(characterId)) continue;
                    int targetRealmId = targetRealmIds != null && i < targetRealmIds.Count ? targetRealmIds[i] : -1;
                    characters.Add(characterId);
                    realmsForTargets.Add(targetRealmId);
                }
            }
            ScheduledChoiceEvent item = new ScheduledChoiceEvent
            {
                eventId = definition.id,
                realmId = realmId,
                actorCharacterId = actorCharacterId,
                targetCharacterId = characters.Count > 0 ? characters[0] : -1,
                targetRealmId = realmsForTargets.Count > 0 ? realmsForTargets[0] : -1,
                dueDay = dueDay < 0 ? 0 : dueDay,
                priority = priority
            };
            item.targetCharacterIds.AddRange(characters);
            item.targetRealmIds.AddRange(realmsForTargets);
            _scheduled.Add(item);
            return item;
        }

        /// <summary>把因待决队列满而未能入队的到期安排顺延到 retryDay，避免事件链因容量丢失。</summary>
        public bool Reschedule(ScheduledChoiceEvent item, int retryDay)
        {
            if (item == null || string.IsNullOrEmpty(item.eventId) || item.realmId < 0 || item.actorCharacterId < 0) return false;
            if (MaxScheduled <= 0 || _scheduled.Count >= MaxScheduled) return false;
            for (int i = 0; i < _scheduled.Count; i++)
            {
                ScheduledChoiceEvent existing = _scheduled[i];
                if (existing.eventId == item.eventId && existing.realmId == item.realmId && existing.actorCharacterId == item.actorCharacterId)
                {
                    return false;
                }
            }
            ScheduledChoiceEvent copy = CloneScheduled(item);
            copy.dueDay = retryDay < 0 ? 0 : retryDay;
            _scheduled.Add(copy);
            return true;
        }

        /// <summary>取出所有已到期安排（按到期日/插入顺序），由世界层重建事实后调用 TryEnqueue。</summary>
        public List<ScheduledChoiceEvent> CollectDueScheduled(int day)
        {
            List<ScheduledChoiceEvent> due = new List<ScheduledChoiceEvent>();
            for (int i = 0; i < _scheduled.Count;)
            {
                if (_scheduled[i].dueDay <= day)
                {
                    due.Add(_scheduled[i]);
                    _scheduled.RemoveAt(i);
                }
                else
                {
                    i++;
                }
            }
            return due;
        }

        public EventSystemSaveData Capture()
        {
            EventSystemSaveData data = new EventSystemSaveData { nextInstanceNumber = _nextInstanceNumber };
            for (int i = 0; i < _pending.Count; i++) data.pending.Add(ClonePending(_pending[i]));
            for (int i = 0; i < _scheduled.Count; i++) data.scheduled.Add(CloneScheduled(_scheduled[i]));
            foreach (KeyValuePair<string, int> pair in _memoryFlags)
            {
                data.memoryFlags.Add(pair.Key);
                if (pair.Value > 0)
                {
                    data.memoryFlagExpiries.Add(new EventMemoryFlagExpiryRecord { key = pair.Key, expiresDay = pair.Value });
                }
            }
            foreach (EventCooldownRecord record in _cooldowns.Values)
            {
                data.cooldowns.Add(new EventCooldownRecord
                {
                    eventId = record.eventId,
                    realmId = record.realmId,
                    actorCharacterId = record.actorCharacterId,
                    resolvedDay = record.resolvedDay
                });
            }
            data.onceRealmKeys.AddRange(_onceRealm);
            data.onceCharacterKeys.AddRange(_onceCharacter);
            for (int i = 0; i < _history.Count; i++)
            {
                EventHistoryRecord h = _history[i];
                data.history.Add(new EventHistoryRecord
                {
                    instanceId = h.instanceId, eventId = h.eventId, realmId = h.realmId,
                    actorCharacterId = h.actorCharacterId, targetCharacterId = h.targetCharacterId,
                    optionId = h.optionId, resultCode = h.resultCode, resolvedDay = h.resolvedDay
                });
            }
            return data;
        }

        public void Restore(EventSystemSaveData data)
        {
            Clear();
            if (data == null) return;
            _nextInstanceNumber = Math.Max(1, data.nextInstanceNumber);
            if (data.pending != null)
            {
                for (int i = 0; i < data.pending.Count; i++)
                {
                    PendingChoiceEvent item = data.pending[i];
                    if (item == null || string.IsNullOrEmpty(item.instanceId)) continue;
                    _pending.Add(ClonePending(item));
                    int numeric;
                    if (item.instanceId.StartsWith("evt_", StringComparison.Ordinal)
                        && int.TryParse(item.instanceId.Substring(4), out numeric) && numeric >= _nextInstanceNumber)
                    {
                        _nextInstanceNumber = numeric + 1;
                    }
                }
            }
            if (data.scheduled != null)
            {
                for (int i = 0; i < data.scheduled.Count; i++)
                {
                    ScheduledChoiceEvent item = data.scheduled[i];
                    if (item == null || string.IsNullOrEmpty(item.eventId) || item.realmId < 0 || item.actorCharacterId < 0) continue;
                    _scheduled.Add(CloneScheduled(item));
                }
            }
            if (data.memoryFlags != null)
            {
                for (int i = 0; i < data.memoryFlags.Count; i++)
                {
                    if (!string.IsNullOrEmpty(data.memoryFlags[i]) && !_memoryFlags.ContainsKey(data.memoryFlags[i]))
                    {
                        _memoryFlags[data.memoryFlags[i]] = 0;
                    }
                }
            }
            if (data.memoryFlagExpiries != null)
            {
                for (int i = 0; i < data.memoryFlagExpiries.Count; i++)
                {
                    EventMemoryFlagExpiryRecord record = data.memoryFlagExpiries[i];
                    if (record == null || string.IsNullOrEmpty(record.key)) continue;
                    if (_memoryFlags.ContainsKey(record.key) || data.memoryFlags == null || data.memoryFlags.Contains(record.key))
                    {
                        _memoryFlags[record.key] = record.expiresDay > 0 ? record.expiresDay : 0;
                    }
                }
            }
            if (data.cooldowns != null)
            {
                for (int i = 0; i < data.cooldowns.Count; i++)
                {
                    EventCooldownRecord record = data.cooldowns[i];
                    if (record == null || string.IsNullOrEmpty(record.eventId)) continue;
                    _cooldowns[CooldownKey(record.eventId, record.realmId, record.actorCharacterId)] = new EventCooldownRecord
                    {
                        eventId = record.eventId, realmId = record.realmId,
                        actorCharacterId = record.actorCharacterId, resolvedDay = record.resolvedDay
                    };
                }
            }
            if (data.onceRealmKeys != null)
            {
                for (int i = 0; i < data.onceRealmKeys.Count; i++)
                {
                    if (!string.IsNullOrEmpty(data.onceRealmKeys[i])) _onceRealm.Add(data.onceRealmKeys[i]);
                }
            }
            if (data.onceCharacterKeys != null)
            {
                for (int i = 0; i < data.onceCharacterKeys.Count; i++)
                {
                    if (!string.IsNullOrEmpty(data.onceCharacterKeys[i])) _onceCharacter.Add(data.onceCharacterKeys[i]);
                }
            }
            if (data.history != null)
            {
                for (int i = 0; i < data.history.Count; i++)
                {
                    EventHistoryRecord h = data.history[i];
                    if (h == null) continue;
                    _history.Add(new EventHistoryRecord
                    {
                        instanceId = h.instanceId, eventId = h.eventId, realmId = h.realmId,
                        actorCharacterId = h.actorCharacterId, targetCharacterId = h.targetCharacterId,
                        optionId = h.optionId, resultCode = h.resultCode, resolvedDay = h.resolvedDay
                    });
                }
                if (MaxHistory > 0 && _history.Count > MaxHistory) _history.RemoveRange(0, _history.Count - MaxHistory);
            }
        }

        private int FindPendingIndex(string instanceId)
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].instanceId == instanceId) return i;
            }
            return -1;
        }

        private static ScheduledChoiceEvent CloneScheduled(ScheduledChoiceEvent item)
        {
            ScheduledChoiceEvent clone = new ScheduledChoiceEvent
            {
                eventId = item.eventId, realmId = item.realmId, actorCharacterId = item.actorCharacterId,
                targetCharacterId = item.targetCharacterId, targetRealmId = item.targetRealmId,
                dueDay = item.dueDay, priority = item.priority
            };
            if (item.targetCharacterIds != null) clone.targetCharacterIds.AddRange(item.targetCharacterIds);
            if (item.targetRealmIds != null) clone.targetRealmIds.AddRange(item.targetRealmIds);
            return clone;
        }

        private static string MemoryFlagKey(int realmId, int characterId, string flag)
        {
            return realmId + "|" + characterId + "|" + (flag ?? string.Empty);
        }

        private static PendingChoiceEvent ClonePending(PendingChoiceEvent item)
        {
            PendingChoiceEvent clone = new PendingChoiceEvent
            {
                instanceId = item.instanceId, eventId = item.eventId, realmId = item.realmId,
                actorCharacterId = item.actorCharacterId, targetCharacterId = item.targetCharacterId,
                targetRealmId = item.targetRealmId,
                createdDay = item.createdDay, expiresDay = item.expiresDay, priority = item.priority
            };
            if (item.targetCharacterIds != null) clone.targetCharacterIds.AddRange(item.targetCharacterIds);
            if (item.targetRealmIds != null) clone.targetRealmIds.AddRange(item.targetRealmIds);
            return clone;
        }

        private static string CooldownKey(string eventId, int realmId, int actorCharacterId)
        {
            return eventId + "|" + realmId + "|" + actorCharacterId;
        }

        private static string OnceRealmKey(string eventId, int realmId)
        {
            return eventId + "|" + realmId;
        }

        private static string OnceCharacterKey(string eventId, int realmId, int actorCharacterId)
        {
            return eventId + "|" + realmId + "|" + actorCharacterId;
        }
    }

    /// <summary>UI 待决收件箱条目：事件文本 + 选项评估（与结算共用 D216b 规则）。</summary>
    public sealed class ChoiceEventInboxItem
    {
        public string instanceId = string.Empty;
        public string eventId = string.Empty;
        public string category = string.Empty;
        public string title = string.Empty;
        public string body = string.Empty;
        public int realmId = -1;
        public int actorCharacterId = -1;
        public int targetCharacterId = -1;
        public List<int> targetCharacterIds = new List<int>();
        public List<int> targetRealmIds = new List<int>();
        public int createdDay;
        public int expiresDay;
        public int priority;
        /// <summary>D249：生效通知分级（ambient 临近过期可升级为 standard）。</summary>
        public EventMessageTier messageTier;
        public bool notificationEscalated;
        public string notificationReason = string.Empty;
        public List<TabletopChoiceEvaluation> options = new List<TabletopChoiceEvaluation>();
    }
}
