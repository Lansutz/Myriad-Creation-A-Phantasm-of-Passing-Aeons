using System;
using System.Collections.Generic;
using MyriadCreation.Simulation.Planning;

namespace MyriadCreation.Simulation.Events
{
    /// <summary>事件作用域：Realm=政权层事件（由执政者处理），Character=角色个人事件。</summary>
    public enum EventScopeType
    {
        Realm = 0,
        Character = 1
    }

    /// <summary>事件目标人物的选取策略（纯数据，不硬编码具体文明或头衔）。</summary>
    public enum EventTargetPolicy
    {
        None = 0,
        Spouse = 1,
        Acquainted = 2,
        Courtier = 3,
        OfficeHolder = 4,
        AdminDivisionHolder = 5,
        AnyAdult = 6,
        /// <summary>他国执政者（跨政权/外交事件目标；由世界层从其它政权的存活君主中确定选择）。</summary>
        ForeignRuler = 7,
        /// <summary>与本政权地界相邻的政权执政者（按地块四邻接计算，确定性选择）。</summary>
        NeighborRuler = 8,
        /// <summary>与本政权处于战争状态的政权执政者。</summary>
        HostileRuler = 9,
        /// <summary>与本政权存在有效同盟/阵营关系的政权执政者（按外交关系中的活跃且未过期 Alliance 判定）。</summary>
        AllyRuler = 10,
        /// <summary>与本政权同属至少一个活跃多国组织的其它政权执政者（按组织成员表确定性选择）。</summary>
        OrganizationMemberRuler = 11
    }

    public enum EventConditionSubject
    {
        Actor = 0,
        Target = 1,
        Realm = 2,
        /// <summary>目标所属政权（跨政权事件检查他国国库/稳定/记忆旗标）。</summary>
        TargetRealm = 3
    }

    public enum EventConditionKind
    {
        TraitPresent = 0,
        TraitAbsent = 1,
        AttributeAtLeast = 2,
        AttributeBelow = 3,
        SkillAtLeast = 4,
        SkillBelow = 5,
        StressAtLeast = 6,
        NotorietyAtLeast = 7,
        PrestigeAtLeast = 8,
        GoldAtLeast = 9,
        OfficeHeld = 10,
        IsRuler = 11,
        IsAlive = 12,
        IsAcquaintedWithTarget = 13,
        RealmTreasuryAtLeast = 14,
        TargetExists = 15,
        MemoryFlagPresent = 16,
        MemoryFlagAbsent = 17,
        /// <summary>Actor 政权与 TargetRealm 的好感/关系 ≥ threshold。</summary>
        TargetRealmRelationAtLeast = 18,
        /// <summary>Actor 政权与 TargetRealm 的好感/关系 &lt; threshold。</summary>
        TargetRealmRelationBelow = 19,
        /// <summary>TargetRealm 与 Actor 处于战争状态。</summary>
        TargetRealmAtWar = 20,
        /// <summary>TargetRealm 与 Actor 存在外交关系（hasDiplomaticRelations）。</summary>
        TargetRealmHasDiplomacy = 21,
        /// <summary>TargetRealm 与 Actor 地界相邻。</summary>
        TargetRealmIsNeighbor = 22,
        /// <summary>本次事件实际选中的目标数量 ≥ threshold（多目标门槛；无目标事实时按主目标 0/1 计）。</summary>
        TargetCountAtLeast = 23,
        /// <summary>TargetRealm 与 Actor 存在有效同盟/阵营关系。</summary>
        TargetRealmAllied = 24,
        /// <summary>TargetRealm 与 Actor 处于停战期（当前日早于 truceUntilDay）。</summary>
        TargetRealmHasTruce = 25,
        /// <summary>TargetRealm 与 Actor 同属至少一个活跃多国组织。</summary>
        TargetRealmSharesOrganization = 26,
        /// <summary>TargetRealm 在与 Actor 共有的某个活跃多国组织中拥有指定角色键（condition.id，去空白、忽略大小写）。</summary>
        TargetRealmHasOrganizationRole = 27,
        /// <summary>D256：12 项基本能力门槛（basicAttribute 或旧 attribute 映射）。</summary>
        BasicAttributeAtLeast = 28,
        BasicAttributeBelow = 29,
        /// <summary>D256：四组均值门槛（abilityGroup）。</summary>
        AbilityGroupAtLeast = 30,
        AbilityGroupBelow = 31,
        /// <summary>D256：专长派生值 0–100 门槛（specialtySkill 或旧 attribute 映射）。</summary>
        SpecialtyAtLeast = 32,
        SpecialtyBelow = 33,
        /// <summary>D256：专长真实实践累计门槛。</summary>
        SpecialtyPracticeAtLeast = 34,
        SpecialtyPracticeBelow = 35,
        /// <summary>D256：专精节点（动词/战术）已解锁，condition.perkId。</summary>
        PerkUnlocked = 36
    }

    public enum EventEffectKind
    {
        Notoriety = 0,
        Stress = 1,
        Prestige = 2,
        Gold = 3,
        OpinionActorToTarget = 4,
        Acquaintance = 5,
        RealmKnowledge = 6,
        Chronicle = 7,
        RealmTreasury = 8,
        RealmStability = 9,
        /// <summary>写入事件记忆旗标；detail=旗标名，subject 决定写 Actor/Target/Realm 作用域。</summary>
        SetMemoryFlag = 10,
        /// <summary>延迟安排后续事件；detail=后续事件 id，amount=延迟天数（≥0）。</summary>
        ScheduleEvent = 11,
        /// <summary>调整 Actor 政权到 TargetRealm 的外交关系值；amount=变化量，detail=原因。</summary>
        DiplomacyRelation = 12,
        /// <summary>调整 Actor 政权对 TargetRealm 的外交信任；amount=变化量。</summary>
        DiplomacyTrust = 13,
        /// <summary>与 TargetRealm 建立外交关系（使馆）；调用 DiplomacyManager.EstablishEmbassy。</summary>
        DiplomacyEmbassy = 14,
        /// <summary>与 TargetRealm 缔结同盟；detail 选择类型（non_aggression/defensive/offensive/total/faction，空=defensive），调用 DiplomacyManager.ProposeAlliance。</summary>
        DiplomacyAlliance = 15,
        /// <summary>与 TargetRealm 解除同盟；detail 选择类型（同上，空=defensive），detail="all" 依次解除全部类型；调用 DiplomacyManager.BreakAlliance。</summary>
        DiplomacyBreakAlliance = 16,
        /// <summary>向 TargetRealm 宣战；detail 可作宣战理由文本（空则使用 event:事件id），调用 DiplomacyManager.DeclareWar。</summary>
        DiplomacyWar = 17,
        /// <summary>与 TargetRealm 共同创立多国组织；detail 格式为 "kindKey|nameKey"（无分隔符时仅作 kindKey，空则 kindKey=organization）。</summary>
        OrganizationFound = 18,
        /// <summary>行动方政权退出与 TargetRealm 共享的组织；detail 为空表示全部共享组织，非空时按 kindKey 过滤。</summary>
        OrganizationLeave = 19,
        /// <summary>行动方政权解散其领导且与 TargetRealm 共享的组织；detail 为空表示全部，非空时按 kindKey 过滤；仅领导政权可解散。</summary>
        OrganizationDissolve = 20,
        /// <summary>行动方政权把其在共享组织中的领导权移交给 TargetRealm（目标须为组织成员）；detail 空=全部，非空按 kindKey 过滤。</summary>
        OrganizationTransferLeadership = 21,
        /// <summary>行动方政权夺取由 TargetRealm 领导且与之共享的组织领导权（行动方须为组织成员）；detail 空=全部，非空按 kindKey 过滤。</summary>
        OrganizationSeizeLeadership = 22,
        /// <summary>行动方作为组织领导政权，为 TargetRealm 授予组织内角色；detail 格式为 "kindKey|roleKey"（无分隔符时整串作 roleKey 且不限组织类型；kindKey 为空表示不限）。</summary>
        OrganizationAppointRole = 23,
        /// <summary>行动方作为组织领导政权，设置 TargetRealm 的组织表决权重；detail 格式为 "kindKey|weight"（无分隔符时整串作 weight，kindKey 为空不限；weight 须为非负有限数）。</summary>
        OrganizationSetVotingWeight = 24,
        /// <summary>在行动方政权启动持续事态；detail=事态定义 id（须存在于 SituationCatalog）。</summary>
        SituationStart = 25,
        /// <summary>调整行动方政权活跃持续事态的进度；detail=事态定义 id，amount=进度变化量（可为负）。</summary>
        SituationAdjust = 26,
        /// <summary>为行动方政权活跃持续事态选择/切换应对方式；detail 格式为 "situationId|approachKey"（逐日漂移修正与物质成本见定义）。</summary>
        SituationSetApproach = 27
    }

    public enum EventEffectSubject
    {
        Actor = 0,
        Target = 1,
        Realm = 2,
        /// <summary>目标所属政权（跨政权事件影响他国国库/稳定/记忆旗标）。</summary>
        TargetRealm = 3,
        /// <summary>对本次事件选中的全部目标逐一生效（多目标事件；单目标时等同 Target/TargetRealm）。</summary>
        AllTargets = 4
    }

    /// <summary>
    /// 事件触发条件（纯数据）。事件不是“随机弹窗”，而是由明确、可审计的世界事实触发；
    /// 不满足条件时权重为 0，不进入候选池。
    /// </summary>
    [Serializable]
    public sealed class EventConditionDefinition
    {
        public EventConditionKind kind;
        public EventConditionSubject subject;
        public TabletopAttribute attribute;
        /// <summary>D256：新体系基本能力/组/专长 token（为空时旧 attribute 映射）。</summary>
        public string basicAttribute = string.Empty;
        public string abilityGroup = string.Empty;
        public string specialtySkill = string.Empty;
        /// <summary>D256：PerkUnlocked 读取的专精节点 id。</summary>
        public string perkId = string.Empty;
        public string skillId = string.Empty;
        /// <summary>特性 id / 官职槽位键 / 头衔键（按 kind 解释）。</summary>
        public string id = string.Empty;
        public float threshold;
        public bool negate;
    }

    /// <summary>事件结果分支的效果载荷。分支本身由 TabletopChoiceBranch 决定，效果表按 resultCode 匹配。</summary>
    [Serializable]
    public sealed class EventEffectDefinition
    {
        /// <summary>匹配结果码；"*" 表示任意结果码都生效。</summary>
        public string resultCode = string.Empty;
        public EventEffectKind kind;
        public EventEffectSubject subject;
        public float amount;
        /// <summary>编年史/摘要文本 key 或额外参数（如特性 id、目标职位键）。</summary>
        public string detail = string.Empty;
    }

    /// <summary>
    /// 事件选项定义：复用 D216b 的 TabletopChoiceOption 语义（条件可见/禁用、AI 权重、预览、成功/失败/部分成功），
    /// 额外挂接结果效果表。JSON 用数字存枚举，避免 Unity JsonUtility 不支持字符串枚举。
    /// </summary>
    /// <summary>D249：事件通知分级。只影响 UI 呈现/是否打断，不改变触发条件、权重、冷却或结算。</summary>
    public enum EventMessageTier
    {
        Ambient = 0,
        Standard = 1,
        Urgent = 2
    }

    public sealed class EventNotificationPresentation
    {
        public EventMessageTier tier = EventMessageTier.Standard;
        public EventMessageTier configuredTier = EventMessageTier.Standard;
        public bool escalated;
        public int daysUntilExpiry = -1;
        public string reason = string.Empty;
    }

    /// <summary>
    /// D249 通知分级规则（借鉴 CK3 消息分级/事件频率讨论，但不照搬）：
    /// 1) 未配置 messageTier 的事件一律 Standard（不过度打扰，也不静默）；
    /// 2) Ambient（低利害、可汇总）事件在临近过期（剩余 ≤2 天）时升级为 Standard，避免“被折叠后悄悄过期”；
    /// 3) Urgent 永不降级，也不因过期临近而改变；无过期日（expiresInDays=0）不升级。
    /// 分级是确定性的纯函数，不引任何隐藏修正。
    /// </summary>
    public static class EventNotificationRules
    {
        public const int AmbientEscalateWithinDays = 2;

        public static bool TryParseTier(string value, out EventMessageTier tier)
        {
            tier = EventMessageTier.Standard;
            if (string.IsNullOrWhiteSpace(value)) return true;
            switch (value.Trim().ToLowerInvariant())
            {
                case "ambient": tier = EventMessageTier.Ambient; return true;
                case "standard": tier = EventMessageTier.Standard; return true;
                case "urgent": tier = EventMessageTier.Urgent; return true;
                default: return false;
            }
        }

        public static EventMessageTier GetConfiguredTier(string messageTier)
        {
            return TryParseTier(messageTier, out EventMessageTier tier) ? tier : EventMessageTier.Standard;
        }

        public static EventNotificationPresentation Resolve(string messageTier, int expiresInDays, int daysUntilExpiry)
        {
            EventNotificationPresentation result = new EventNotificationPresentation();
            EventMessageTier configured = GetConfiguredTier(messageTier);
            result.configuredTier = configured;
            result.tier = configured;
            result.daysUntilExpiry = daysUntilExpiry;
            if (configured == EventMessageTier.Ambient && expiresInDays > 0 && daysUntilExpiry >= 0
                && daysUntilExpiry <= AmbientEscalateWithinDays)
            {
                result.tier = EventMessageTier.Standard;
                result.escalated = true;
                result.reason = "ambient_expiring_soon";
            }
            else if (configured == EventMessageTier.Ambient)
            {
                result.reason = "ambient";
            }
            else if (configured == EventMessageTier.Urgent)
            {
                result.reason = "urgent";
            }
            else
            {
                result.reason = "standard";
            }
            return result;
        }

        public static EventNotificationPresentation Resolve(EventDefinition definition, int daysUntilExpiry)
        {
            if (definition == null)
            {
                return new EventNotificationPresentation { reason = "missing_definition" };
            }
            return Resolve(definition.messageTier, definition.expiresInDays, daysUntilExpiry);
        }
    }

    [Serializable]
    public sealed class EventOptionDefinition
    {
        public string optionId = string.Empty;
        public string label = string.Empty;
        public string description = string.Empty;
        public string tone = string.Empty;
        public int aiWeight = 1;
        public TabletopChoiceResolution resolution;
        /// <summary>D255：新体系主属性名（12 项基本能力名或 "overall"）；空则用 abilityGroup，再空则按旧 attribute 映射。</summary>
        public string basicAttribute = string.Empty;
        /// <summary>D255：四组名 physique/mind/diplomacy/perception。</summary>
        public string abilityGroup = string.Empty;
        /// <summary>D255：可选专长技能名（prowess/social/military/management/conspiracy/scholarship）。</summary>
        public string specialtySkill = string.Empty;
        public TabletopAttribute attribute;
        public string skillId = string.Empty;
        public int difficulty;
        public int situationalModifier;
        /// <summary>D247：行动方优势/劣势（0 普通、1 优势、2 劣势）。</summary>
        public TabletopRollMode rollMode = TabletopRollMode.Normal;
        /// <summary>D256：拼点对手的新体系主属性/组/专长（为空时回退 targetAttribute 映射）。</summary>
        public string targetBasicAttribute = string.Empty;
        public string targetAbilityGroup = string.Empty;
        public string targetSpecialtySkill = string.Empty;
        public TabletopAttribute targetAttribute;
        public string targetSkillId = string.Empty;
        public int targetSituationalModifier;
        /// <summary>D252：附加优势/劣势来源，JSON 用数字枚举 0/1/2（0 会被忽略）；与 rollMode 合并时互抵。</summary>
        public List<int> additionalRollModes = new List<int>();
        /// <summary>D247：拼点对手优势/劣势。</summary>
        public TabletopRollMode targetRollMode = TabletopRollMode.Normal;
        public int winsNeeded = 2;
        /// <summary>true 时对该事件选中的每个目标分别进行一次独立检定/拼点，并按各自结果分别施加目标类效果。</summary>
        public bool perTargetResolution;
        public string deterministicResultCode = string.Empty;
        public string deterministicResultSummary = string.Empty;
        public List<TabletopChoiceRequirement> requirements = new List<TabletopChoiceRequirement>();
        public List<TabletopChoiceBranch> outcomes = new List<TabletopChoiceBranch>();
        public List<EventEffectDefinition> effects = new List<EventEffectDefinition>();

        internal static readonly string[] BasicAttributeTokens =
        {
            "strength", "coordination", "endurance", "memory", "logic", "inspiration",
            "eloquence", "insight", "charisma", "observation", "intuition", "reaction", "overall"
        };
        internal static readonly string[] AbilityGroupTokens = { "physique", "mind", "diplomacy", "perception" };
        /// <summary>D257：6 项专精名 + 19 棵技能树 token 均可作为 specialtySkill（树数值取父专精）。</summary>
        internal static readonly string[] SpecialtySkillTokens =
        {
            "prowess", "social", "military", "management", "conspiracy", "scholarship",
            "foreign_affairs", "interpersonal", "family",
            "plotting", "intimidation", "manipulation", "incitement",
            "command", "strategy", "logistics",
            "finance", "construction", "administration",
            "medicine", "craft", "philosophy", "literature",
            "combat", "survival"
        };

        internal static bool IsValidAttributeToken(string value, string[] allowed)
        {
            if (string.IsNullOrWhiteSpace(value)) return true;
            string v = value.Trim().ToLowerInvariant();
            for (int i = 0; i < allowed.Length; i++)
            {
                if (allowed[i] == v) return true;
            }
            return false;
        }

        public TabletopChoiceOption ToChoiceOption()
        {
            return new TabletopChoiceOption
            {
                optionId = optionId,
                label = label,
                description = description,
                tone = tone,
                aiWeight = aiWeight,
                resolution = resolution,
                basicAttribute = basicAttribute ?? string.Empty,
                abilityGroup = abilityGroup ?? string.Empty,
                specialtySkill = specialtySkill ?? string.Empty,
                attribute = attribute,
                skillId = skillId,
                difficulty = difficulty,
                situationalModifier = situationalModifier,
                rollMode = rollMode,
                additionalRollModes = additionalRollModes != null
                    ? additionalRollModes.FindAll(x => x >= 0 && x <= 2).ConvertAll(x => (TabletopRollMode)x)
                    : new List<TabletopRollMode>(),
                targetBasicAttribute = targetBasicAttribute ?? string.Empty,
                targetAbilityGroup = targetAbilityGroup ?? string.Empty,
                targetSpecialtySkill = targetSpecialtySkill ?? string.Empty,
                targetAttribute = targetAttribute,
                targetSkillId = targetSkillId,
                targetSituationalModifier = targetSituationalModifier,
                targetRollMode = targetRollMode,
                winsNeeded = winsNeeded,
                deterministicResultCode = deterministicResultCode,
                deterministicResultSummary = deterministicResultSummary,
                requirements = requirements != null ? new List<TabletopChoiceRequirement>(requirements) : new List<TabletopChoiceRequirement>(),
                outcomes = outcomes != null ? new List<TabletopChoiceBranch>(outcomes) : new List<TabletopChoiceBranch>()
            };
        }
    }

    /// <summary>
    /// 事件定义（数据驱动；与具体文明、宗教、皇帝/可汗等专名无关）。
    /// 关键设计约束（借鉴 CK3 但避免其缺陷）：
    /// 1) 事件是“外部境遇/启动台”，不是玩家核心操作的唯一入口；
    /// 2) 触发器显式化（条件+冷却+每局/每角色一次），不靠不可审计的随机脉冲堆量；
    /// 3) 每个选项必须是真实取舍，选项用 D216b 统一概率预览与条件约束，AI 只能看见玩家可见的可用选项；
    /// 4) 文本/效果/选项全部数据化，Mod 可按 eventId 覆盖，不在代码里硬编码文明分支。
    /// </summary>
    [Serializable]
    public sealed class EventDefinition
    {
        public string id = string.Empty;
        public string category = string.Empty;
        /// <summary>D245：可选显著性分组键；为空时回落到 category，用于跨分类把同一事件链/主题归入同一抗重复池。</summary>
        public string salienceGroup = string.Empty;
        /// <summary>D249：通知分级 "ambient"/"standard"/"urgent"；空 = standard。只影响 UI 呈现，不影响规则。</summary>
        public string messageTier = string.Empty;
        public string title = string.Empty;
        public string body = string.Empty;
        public EventScopeType scope;
        public EventTargetPolicy targetPolicy;
        /// <summary>按 targetPolicy 候选池最多选取的目标数（1..8；1 = 旧单目标行为）。</summary>
        public int maxTargets = 1;
        public int weight = 1;
        /// <summary>同一政权+角色再次触发的最小间隔天数；0 = 不限制。</summary>
        public int cooldownDays;
        /// <summary>待决事件超时天数；0 = 不过期（等待玩家处理）。</summary>
        public int expiresInDays;
        public bool oncePerRealm;
        public bool oncePerCharacter;
        /// <summary>仅由其他事件的 ScheduleEvent 效果入队，不进入每日随机候选池（事件链后续节点）。</summary>
        public bool scheduledOnly;
        public int priority;
        public List<EventConditionDefinition> conditions = new List<EventConditionDefinition>();
        public List<EventOptionDefinition> options = new List<EventOptionDefinition>();

        public EventOptionDefinition FindOption(string optionId)
        {
            if (options == null || string.IsNullOrEmpty(optionId)) return null;
            for (int i = 0; i < options.Count; i++)
            {
                EventOptionDefinition option = options[i];
                if (option != null && option.optionId == optionId) return option;
            }
            return null;
        }

        public bool Validate(out string error)
        {
            if (string.IsNullOrEmpty(id))
            {
                error = "event id is empty";
                return false;
            }
            if (weight <= 0)
            {
                error = "event " + id + " weight must be > 0";
                return false;
            }
            if (cooldownDays < 0 || expiresInDays < 0)
            {
                error = "event " + id + " has negative cooldownDays/expiresInDays";
                return false;
            }
            // 旧内容未写 maxTargets 时反序列化为 0，按单目标（1）兼容；显式配置限定 0..8。
            if (maxTargets < 0 || maxTargets > 8)
            {
                error = "event " + id + " maxTargets must be between 0 and 8";
                return false;
            }
            if (!EventNotificationRules.TryParseTier(messageTier, out _))
            {
                error = "event " + id + " has invalid messageTier (expected ambient/standard/urgent)";
                return false;
            }
            if (options == null || options.Count == 0)
            {
                error = "event " + id + " has no options";
                return false;
            }
            if (conditions != null)
            {
                for (int c = 0; c < conditions.Count; c++)
                {
                    EventConditionDefinition condition = conditions[c];
                    if (condition == null) continue;
                    if (!EventOptionDefinition.IsValidAttributeToken(condition.basicAttribute, EventOptionDefinition.BasicAttributeTokens))
                    {
                        error = "event " + id + " condition has invalid basicAttribute '" + condition.basicAttribute + "'";
                        return false;
                    }
                    if (!EventOptionDefinition.IsValidAttributeToken(condition.abilityGroup, EventOptionDefinition.AbilityGroupTokens))
                    {
                        error = "event " + id + " condition has invalid abilityGroup '" + condition.abilityGroup + "'";
                        return false;
                    }
                    if (!EventOptionDefinition.IsValidAttributeToken(condition.specialtySkill, EventOptionDefinition.SpecialtySkillTokens))
                    {
                        error = "event " + id + " condition has invalid specialtySkill '" + condition.specialtySkill + "'";
                        return false;
                    }
                    if (condition.kind == EventConditionKind.PerkUnlocked && string.IsNullOrWhiteSpace(condition.perkId))
                    {
                        error = "event " + id + " PerkUnlocked condition needs perkId";
                        return false;
                    }
                }
            }
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < options.Count; i++)
            {
                EventOptionDefinition option = options[i];
                if (option == null || string.IsNullOrEmpty(option.optionId))
                {
                    error = "event " + id + " has option with empty id";
                    return false;
                }
                if (!ids.Add(option.optionId))
                {
                    error = "event " + id + " has duplicate option id " + option.optionId;
                    return false;
                }
                if (option.winsNeeded < 1)
                {
                    error = "event " + id + " option " + option.optionId + " winsNeeded must be >= 1";
                    return false;
                }
                if (!EventOptionDefinition.IsValidAttributeToken(option.basicAttribute, EventOptionDefinition.BasicAttributeTokens))
                {
                    error = "event " + id + " option " + option.optionId + " has invalid basicAttribute '" + option.basicAttribute + "'";
                    return false;
                }
                if (!EventOptionDefinition.IsValidAttributeToken(option.abilityGroup, EventOptionDefinition.AbilityGroupTokens))
                {
                    error = "event " + id + " option " + option.optionId + " has invalid abilityGroup '" + option.abilityGroup + "'";
                    return false;
                }
                if (!EventOptionDefinition.IsValidAttributeToken(option.specialtySkill, EventOptionDefinition.SpecialtySkillTokens))
                {
                    error = "event " + id + " option " + option.optionId + " has invalid specialtySkill '" + option.specialtySkill + "'";
                    return false;
                }
                if (option.requirements != null)
                {
                    for (int r = 0; r < option.requirements.Count; r++)
                    {
                        TabletopChoiceRequirement requirement = option.requirements[r];
                        if (requirement == null) continue;
                        if (!EventOptionDefinition.IsValidAttributeToken(requirement.basicAttribute, EventOptionDefinition.BasicAttributeTokens))
                        {
                            error = "event " + id + " option " + option.optionId + " requirement has invalid basicAttribute '" + requirement.basicAttribute + "'";
                            return false;
                        }
                        if (!EventOptionDefinition.IsValidAttributeToken(requirement.abilityGroup, EventOptionDefinition.AbilityGroupTokens))
                        {
                            error = "event " + id + " option " + option.optionId + " requirement has invalid abilityGroup '" + requirement.abilityGroup + "'";
                            return false;
                        }
                        if (!EventOptionDefinition.IsValidAttributeToken(requirement.specialtySkill, EventOptionDefinition.SpecialtySkillTokens))
                        {
                            error = "event " + id + " option " + option.optionId + " requirement has invalid specialtySkill '" + requirement.specialtySkill + "'";
                            return false;
                        }
                        if (requirement.kind == TabletopChoiceRequirementKind.PerkUnlocked && string.IsNullOrWhiteSpace(requirement.perkId))
                        {
                            error = "event " + id + " option " + option.optionId + " PerkUnlocked requirement needs perkId";
                            return false;
                        }
                    }
                }
                if (option.additionalRollModes != null)
                {
                    for (int m = 0; m < option.additionalRollModes.Count; m++)
                    {
                        int modeValue = option.additionalRollModes[m];
                        if (modeValue < 0 || modeValue > 2)
                        {
                            error = "event " + id + " option " + option.optionId + " has invalid additionalRollModes value " + modeValue;
                            return false;
                        }
                    }
                }
                if (!EventOptionDefinition.IsValidAttributeToken(option.targetBasicAttribute, EventOptionDefinition.BasicAttributeTokens))
                {
                    error = "event " + id + " option " + option.optionId + " has invalid targetBasicAttribute '" + option.targetBasicAttribute + "'";
                    return false;
                }
                if (!EventOptionDefinition.IsValidAttributeToken(option.targetAbilityGroup, EventOptionDefinition.AbilityGroupTokens))
                {
                    error = "event " + id + " option " + option.optionId + " has invalid targetAbilityGroup '" + option.targetAbilityGroup + "'";
                    return false;
                }
                if (!EventOptionDefinition.IsValidAttributeToken(option.targetSpecialtySkill, EventOptionDefinition.SpecialtySkillTokens))
                {
                    error = "event " + id + " option " + option.optionId + " has invalid targetSpecialtySkill '" + option.targetSpecialtySkill + "'";
                    return false;
                }
                if (option.perTargetResolution && targetPolicy == EventTargetPolicy.None)
                {
                    error = "event " + id + " option " + option.optionId + " perTargetResolution requires a target policy";
                    return false;
                }
                if (option.effects != null)
                {
                    for (int j = 0; j < option.effects.Count; j++)
                    {
                        EventEffectDefinition effect = option.effects[j];
                        if (effect == null) continue;
                        if (effect.kind == EventEffectKind.SetMemoryFlag && string.IsNullOrEmpty(effect.detail))
                        {
                            error = "event " + id + " option " + option.optionId + " SetMemoryFlag needs detail";
                            return false;
                        }
                        if ((effect.kind == EventEffectKind.SituationStart || effect.kind == EventEffectKind.SituationAdjust
                            || effect.kind == EventEffectKind.SituationSetApproach)
                            && string.IsNullOrWhiteSpace(effect.detail))
                        {
                            error = "event " + id + " option " + option.optionId + " " + effect.kind + " needs detail situationId";
                            return false;
                        }
                        if (effect.kind == EventEffectKind.SituationAdjust
                            && (float.IsNaN(effect.amount) || float.IsInfinity(effect.amount)))
                        {
                            error = "event " + id + " option " + option.optionId + " SituationAdjust amount must be finite";
                            return false;
                        }
                        if (effect.kind == EventEffectKind.ScheduleEvent)
                        {
                            if (string.IsNullOrEmpty(effect.detail))
                            {
                                error = "event " + id + " option " + option.optionId + " ScheduleEvent needs detail eventId";
                                return false;
                            }
                            if (effect.amount < 0f)
                            {
                                error = "event " + id + " option " + option.optionId + " ScheduleEvent delay must be >= 0";
                                return false;
                            }
                        }
                    }
                }
            }
            error = string.Empty;
            return true;
        }
    }
}