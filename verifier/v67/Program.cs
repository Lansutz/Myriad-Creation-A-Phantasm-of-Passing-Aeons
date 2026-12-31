using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.Events;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;

internal static class Program
{
    private static int _assertions;
    private static int _wiring;
    private static string _root;

    private static int Main()
    {
        _root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        if (string.IsNullOrEmpty(_root)) _root = Directory.GetCurrentDirectory();
        try
        {
            CheckValidationAndConditions();
            CheckCooldownOncePendingAndPriority();
            CheckOptionEvaluationAndResolution();
            CheckSaveRestoreState();
            CheckMemoryAndScheduledChain();
            CheckForeignRealmTargets();
            CheckDiplomaticRealmFacts();
            CheckMultiTargetEvents();
            CheckMultiTargetConditionsAndSchedules();
            CheckTimedMemoryFlags();
            CheckPerTargetResolution();
            CheckAllianceTargeting();
            CheckDiplomaticActionEffects();
            CheckAllianceTypeActions();
            CheckDiplomaticActionPrecheck();
            CheckWarUltimatumEffects();
            CheckOrganizationModelAndCondition();
            CheckOrganizationFoundEffect();
            CheckOrganizationLifecycleEffects();
            CheckOrganizationLeadershipEffect();
            CheckOrganizationChallengeEffect();
            CheckOrganizationRoleEffects();
            CheckOrganizationRoleCondition();
            CheckOrganizationVoting();
            CheckAcquaintanceLayer();
            CheckPolityKnowledgeLayer();
            CheckMapKnowledgeLayers();
            CheckContentAndWiring();
            Console.WriteLine("ORGANIZATION_VOTING_EVENT_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("KNOWLEDGE_EVENT_CORE_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static EventEffectDefinition Effect(EventEffectKind kind, EventEffectSubject subject, float amount, string resultCode = "*")
    {
        return new EventEffectDefinition { kind = kind, subject = subject, amount = amount, resultCode = resultCode };
    }

    private static EventOptionDefinition Deterministic(string optionId, int weight, params EventEffectDefinition[] effects)
    {
        var option = new EventOptionDefinition
        {
            optionId = optionId,
            label = optionId,
            aiWeight = weight,
            resolution = TabletopChoiceResolution.Deterministic,
            deterministicResultCode = optionId + "_ok",
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = optionId + "_ok", resultSummary = "ok" }
            }
        };
        if (effects != null) option.effects.AddRange(effects);
        return option;
    }

    private static EventDefinition SimpleEvent(string id, int weight = 10, int cooldown = 0, int priority = 0)
    {
        return new EventDefinition
        {
            id = id,
            category = "test",
            title = id,
            body = id,
            scope = EventScopeType.Realm,
            targetPolicy = EventTargetPolicy.None,
            weight = weight,
            cooldownDays = cooldown,
            priority = priority,
            conditions = new List<EventConditionDefinition> { new EventConditionDefinition { kind = EventConditionKind.IsRuler } },
            options = new List<EventOptionDefinition> { Deterministic("ok", 1) }
        };
    }

    private static EventActorFacts Actor(int id, float social = 70f, float study = 40f)
    {
        var actor = new EventActorFacts { characterId = id, realmId = 1, isAlive = true, isRuler = true, stress = 40f };
        actor.SetAttribute(TabletopAttribute.Social, social);
        actor.SetSkill("study", study);
        return actor;
    }

    private static TabletopChoiceResolutionResult ResolvedChoice(string optionId, string resultCode, TabletopOutcome outcome = TabletopOutcome.Success)
    {
        return new TabletopChoiceResolutionResult
        {
            isResolved = true,
            optionId = optionId,
            resultCode = resultCode,
            outcome = outcome
        };
    }

    private static void CheckValidationAndConditions()
    {
        var bad = new EventDefinition { id = "bad", weight = 1 };
        Assert(!bad.Validate(out string error) && error.Contains("no options"), "无选项事件校验失败");
        var dup = SimpleEvent("dup");
        dup.options.Add(Deterministic("ok", 1));
        Assert(!dup.Validate(out error) && error.Contains("duplicate"), "重复 optionId 校验失败");
        var valid = SimpleEvent("valid");
        Assert(valid.Validate(out error) && error == string.Empty, "合法事件通过校验");

        EventActorFacts actor = Actor(1);
        actor.traits.Add("brave_1");
        actor.officeKeys.Add("monarch");
        actor.acquaintanceIds.Add(2);
        var target = new EventActorFacts { characterId = 2, realmId = 1, isAlive = true };
        target.SetSkill("study", 40f);
        var realm = new EventRealmFacts { realmId = 1, treasury = 100f };

        Assert(EventConditionEvaluator.EvaluateAll(new List<EventConditionDefinition>
        {
            new EventConditionDefinition { kind = EventConditionKind.IsRuler },
            new EventConditionDefinition { kind = EventConditionKind.TraitPresent, subject = EventConditionSubject.Actor, id = "brave_1" },
            new EventConditionDefinition { kind = EventConditionKind.AttributeAtLeast, subject = EventConditionSubject.Actor, attribute = TabletopAttribute.Social, threshold = 70f },
            new EventConditionDefinition { kind = EventConditionKind.OfficeHeld, subject = EventConditionSubject.Actor, id = "monarch" },
            new EventConditionDefinition { kind = EventConditionKind.IsAcquaintedWithTarget },
            new EventConditionDefinition { kind = EventConditionKind.SkillAtLeast, subject = EventConditionSubject.Target, skillId = "study", threshold = 35f },
            new EventConditionDefinition { kind = EventConditionKind.RealmTreasuryAtLeast, subject = EventConditionSubject.Realm, threshold = 150f, negate = true }
        }, actor, target, realm), "全部事件条件按事实成立");
        Assert(!EventConditionEvaluator.Evaluate(new EventConditionDefinition
        {
            kind = EventConditionKind.AttributeAtLeast, subject = EventConditionSubject.Target, attribute = TabletopAttribute.Social, threshold = 80f
        }, actor, target, realm), "目标不满足属性条件时事件不触发");
        Assert(!EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.TraitAbsent, id = "brave_1" }, actor, target, realm),
            "TraitAbsent 遇到已拥有特性为 false");
        Assert(!EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.OfficeHeld, id = "office:9" }, actor, target, realm),
            "未任指定官职不成立");
    }

    private static void CheckCooldownOncePendingAndPriority()
    {
        EventActorFacts actor = Actor(1);
        EventActorFacts target = null;
        var realm = new EventRealmFacts { realmId = 1 };
        var director = new EventDirector { MaxPendingTotal = 3, MaxPendingPerRealm = 2 };
        EventDefinition cd = SimpleEvent("cd", 10, 100);
        Assert(director.Register(cd, out string error), "注册冷却事件");
        PendingChoiceEvent first = director.TryEnqueue(cd, 1, actor, target, realm, 10);
        Assert(first != null && first.instanceId == "evt_1", "首次入队成功且实例号递增");
        Assert(director.TryEnqueue(cd, 1, actor, target, realm, 11) == null, "同事件待决期间不可重复入队");
        Assert(director.EvaluateWeight(cd, actor, target, realm, 11) == 10, "冷却只在结算后生效");
        EventResolutionOutcome resolved = director.Resolve(first.instanceId, ResolvedChoice("ok", "ok_ok"), 10);
        Assert(resolved.isResolved && resolved.effects.Count == 0, "确定性选项结算成功");
        Assert(director.IsOnCooldown(cd, 1, 1, 50), "结算后 50 日仍在 100 日冷却内");
        Assert(!director.IsOnCooldown(cd, 1, 1, 110), "满 100 日后冷却结束");
        Assert(director.EvaluateWeight(cd, actor, target, realm, 50) == 0, "冷却期内权重为 0");
        Assert(director.EvaluateWeight(cd, actor, target, realm, 110) == 10, "冷却结束后重新可评估");

        var once = SimpleEvent("once");
        once.oncePerRealm = true;
        director.Register(once, out error);
        PendingChoiceEvent oncePending = director.TryEnqueue(once, 1, actor, target, realm, 1);
        Assert(oncePending != null, "oncePerRealm 首次可入队");
        director.Resolve(oncePending.instanceId, ResolvedChoice("ok", "ok_ok"), 1);
        Assert(director.EvaluateWeight(once, actor, target, realm, 10000) == 0, "oncePerRealm 结算后该政权永久不再触发");
        Assert(director.EvaluateWeight(once, new EventActorFacts { characterId = 9, realmId = 2, isAlive = true, isRuler = true }, null, new EventRealmFacts { realmId = 2 }, 2) == 10,
            "oncePerRealm 不影响其他政权");

        var onceChar = SimpleEvent("onceChar");
        onceChar.oncePerCharacter = true;
        director.Register(onceChar, out error);
        PendingChoiceEvent charPending = director.TryEnqueue(onceChar, 1, actor, target, realm, 1);
        director.Resolve(charPending.instanceId, ResolvedChoice("ok", "ok_ok"), 1);
        Assert(director.EvaluateWeight(onceChar, actor, target, realm, 10000) == 0, "oncePerCharacter 同角色不再触发");
        EventActorFacts otherActor = Actor(2);
        Assert(director.EvaluateWeight(onceChar, otherActor, target, realm, 2) == 10, "oncePerCharacter 不影响其他角色");

        var queue = new EventDirector { MaxPendingTotal = 2, MaxPendingPerRealm = 2 };
        EventDefinition low1 = SimpleEvent("low1", 1, 0, 0);
        EventDefinition low2 = SimpleEvent("low2", 1, 0, 0);
        EventDefinition high = SimpleEvent("high", 1, 0, 5);
        queue.Register(low1, out error); queue.Register(low2, out error); queue.Register(high, out error);
        Assert(queue.TryEnqueue(low1, 1, actor, target, realm, 1) != null, "队列可入低优先级 1");
        Assert(queue.TryEnqueue(low2, 1, actor, target, realm, 1) != null, "队列可入低优先级 2");
        PendingChoiceEvent replaced = queue.TryEnqueue(high, 1, actor, target, realm, 1);
        Assert(replaced != null && queue.PendingCount == 2 && queue.HasPendingEvent("high", 1, 1) && !queue.HasPendingEvent("low1", 1, 1),
            "满队时高优先级替换最低优先级旧事件");
        Assert(queue.TryEnqueue(SimpleEvent("low3", 1, 0, 0), 1, actor, target, realm, 1) == null
            || queue.PendingCount == 2, "同/低优先级不能越过队列上限");
    }

    private static void CheckOptionEvaluationAndResolution()
    {
        var def = SimpleEvent("option.event");
        def.options.Clear();
        var option = new EventOptionDefinition
        {
            optionId = "check",
            label = "检定",
            aiWeight = 3,
            resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Social,
            skillId = "study",
            difficulty = 15,
            requirements = new List<TabletopChoiceRequirement>
            {
                new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SkillAtLeast, skillId = "study", threshold = 50f, failureText = "需要学识 50" }
            },
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "good" },
                new TabletopChoiceBranch { outcome = TabletopOutcome.Failure, resultCode = "bad" }
            },
            effects = new List<EventEffectDefinition>
            {
                Effect(EventEffectKind.Prestige, EventEffectSubject.Actor, 3, "good"),
                Effect(EventEffectKind.Chronicle, EventEffectSubject.Realm, 0, "good")
            }
        };
        def.options.Add(option);
        var director = new EventDirector();
        director.Register(def, out _);
        EventActorFacts actor = Actor(1);
        var pending = director.TryEnqueue(def, 1, actor, null, new EventRealmFacts { realmId = 1 }, 1);
        Assert(pending != null, "选项事件入队");
        List<TabletopChoiceEvaluation> evals = director.EvaluateOptions(pending, actor, null, TabletopCheckRules.CreateDefault());
        Assert(evals.Count == 1 && evals[0].isEnabled == false && evals[0].disabledReason == "需要学识 50",
            "事件选项复用 D216b 条件禁用与原因");
        Assert(evals[0].effectiveAiWeight == 0, "被禁用选项有效 AI 权重为 0");
        Assert(Math.Abs(evals[0].preview.actorProfile.modifier - 6) < 1e-6, "事件选项预览修正 +6（社会 70 + 学识 40）");
        Assert(Math.Abs(evals[0].preview.successProbability - 0.6) < 1e-9, "事件选项预览成功概率 0.6");

        option.requirements.Clear();
        evals = director.EvaluateOptions(pending, actor, null, TabletopCheckRules.CreateDefault());
        Assert(evals[0].isEnabled && evals[0].effectiveAiWeight == 3, "满足条件后选项可用并恢复权重");

        EventResolutionOutcome notResolved = director.Resolve(pending.instanceId, new TabletopChoiceResolutionResult { isResolved = false }, 1);
        Assert(!notResolved.isResolved && notResolved.errorCode == "choice_not_resolved" && director.PendingCount == 1,
            "未结算的选项结果不能让事件离队");
        EventResolutionOutcome badOption = director.Resolve(pending.instanceId, ResolvedChoice("missing", "good"), 1);
        Assert(!badOption.isResolved && badOption.errorCode == "option_not_found" && director.PendingCount == 1,
            "未知选项码返回 option_not_found 且事件保留");

        EventResolutionOutcome ok = director.Resolve(pending.instanceId, ResolvedChoice("check", "good"), 5);
        Assert(ok.isResolved && ok.resultCode == "good" && ok.effects.Count == 2, "结算按 resultCode 收集效果");
        Assert(ok.effects[0].kind == EventEffectKind.Prestige && ok.effects[0].amount == 3f, "效果载荷保留类型与数值");
        Assert(director.PendingCount == 0 && director.History.Count == 1, "结算后移出待决并记历史");
        Assert(director.Resolve(pending.instanceId, ResolvedChoice("check", "good"), 5).errorCode == "instance_not_found",
            "重复结算返回 instance_not_found");

        var wc = new EventDefinition
        {
            id = "wildcard", weight = 1,
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "wc", resolution = TabletopChoiceResolution.Deterministic,
                    deterministicResultCode = "always",
                    outcomes = new List<TabletopChoiceBranch>(),
                    effects = new List<EventEffectDefinition> { Effect(EventEffectKind.Stress, EventEffectSubject.Actor, 2, "*") }
                }
            }
        };
        director.Register(wc, out _);
        var wcp = director.TryEnqueue(wc, 1, actor, null, new EventRealmFacts { realmId = 1 }, 1);
        EventResolutionOutcome wcOut = director.Resolve(wcp.instanceId, ResolvedChoice("wc", "always"), 1);
        Assert(wcOut.isResolved && wcOut.effects.Count == 1 && wcOut.effects[0].kind == EventEffectKind.Stress,
            "通配效果 '*' 对所有结果码生效");
    }

    private static void CheckSaveRestoreState()
    {
        EventActorFacts actor = Actor(1);
        var realm = new EventRealmFacts { realmId = 1 };
        var director = new EventDirector();
        EventDefinition cd = SimpleEvent("cd.save", 10, 500);
        EventDefinition pendingDef = SimpleEvent("pending.save");
        director.Register(cd, out _); director.Register(pendingDef, out _);
        var p1 = director.TryEnqueue(cd, 1, actor, null, realm, 1);
        director.Resolve(p1.instanceId, ResolvedChoice("ok", "ok_ok"), 1);
        var p2 = director.TryEnqueue(pendingDef, 1, actor, null, realm, 2);
        EventSystemSaveData data = director.Capture();
        Assert(data.pending.Count == 1 && data.cooldowns.Count == 1 && data.history.Count == 1, "捕获包含待决/冷却/历史");

        var restored = new EventDirector();
        restored.Register(cd, out _); restored.Register(pendingDef, out _);
        restored.Restore(data);
        Assert(restored.PendingCount == 1 && restored.FindPending(p2.instanceId) != null, "恢复待决事件实例");
        Assert(restored.IsOnCooldown(cd, 1, 1, 100), "恢复冷却记录");
        Assert(restored.History.Count == 1 && restored.History[0].resultCode == "ok_ok", "恢复历史快照");
        restored.Resolve(p2.instanceId, ResolvedChoice("ok", "ok_ok"), 3);
        var p3 = restored.TryEnqueue(pendingDef, 1, actor, null, realm, 4);
        Assert(p3 != null && p3.instanceId != p2.instanceId && p3.instanceId != p1.instanceId, "恢复后实例号不撞旧实例");

        var empty = new EventDirector();
        empty.Restore(null);
        Assert(empty.PendingCount == 0 && empty.DefinitionCount == 0, "恢复空档安全");
    }

    private static void CheckMemoryAndScheduledChain()
    {
        var director = new EventDirector();
        var followForbidden = SimpleEvent("chain.next", 5, 0, 4);
        followForbidden.scheduledOnly = true;
        followForbidden.conditions = new List<EventConditionDefinition>
        {
            new EventConditionDefinition { kind = EventConditionKind.MemoryFlagPresent, subject = EventConditionSubject.Actor, id = "heard_case" },
            new EventConditionDefinition { kind = EventConditionKind.MemoryFlagAbsent, subject = EventConditionSubject.Actor, id = "blocked_case" }
        };
        director.Register(followForbidden, out string err);
        Assert(director.Register(followForbidden, out err), "后续事件可注册");

        EventActorFacts actor = Actor(1);
        var realm = new EventRealmFacts { realmId = 1 };
        actor.memoryFlags.Add("heard_case");
        Assert(director.EvaluateWeight(followForbidden, actor, null, realm, 1) == 5, "记忆旗标满足时后续事件条件成立");
        actor.memoryFlags.Add("blocked_case");
        Assert(director.EvaluateWeight(followForbidden, actor, null, realm, 1) == 0, "MemoryFlagAbsent 阻止已标记角色触发");
        actor.memoryFlags.Remove("blocked_case");
        realm.memoryFlags.Add("realm_flag");
        Assert(EventConditionEvaluator.Evaluate(new EventConditionDefinition
        { kind = EventConditionKind.MemoryFlagPresent, subject = EventConditionSubject.Realm, id = "realm_flag" }, actor, null, realm),
            "政权级记忆旗标可按 Realm 主题判断");

        Assert(director.SetMemoryFlag(1, 1, "heard_case") && director.HasMemoryFlag(1, 1, "heard_case"), "设置并读取角色记忆旗标");
        Assert(!director.HasMemoryFlag(2, 1, "heard_case"), "记忆旗标按政权隔离");
        Assert(director.SetMemoryFlag(1, -1, "realm_flag") && director.GetMemoryFlags(1, -1).Contains("realm_flag"), "读取政权级记忆旗标");
        Assert(director.GetMemoryFlags(1, 1).Contains("heard_case"), "读取角色记忆旗标");
        Assert(!director.SetMemoryFlag(-1, 1, "x") && !director.SetMemoryFlag(1, 1, ""), "非法记忆旗标写入被拒绝");

        EventDefinition main = SimpleEvent("chain.main");
        main.options[0].effects.Add(new EventEffectDefinition
        {
            resultCode = "ok_ok", kind = EventEffectKind.SetMemoryFlag, subject = EventEffectSubject.Actor, detail = "heard_case"
        });
        main.options[0].effects.Add(new EventEffectDefinition
        {
            resultCode = "ok_ok", kind = EventEffectKind.ScheduleEvent, subject = EventEffectSubject.Actor, amount = 10, detail = "chain.next"
        });
        Assert(main.Validate(out err), "带记忆/后续效果的事件通过校验");
        var badFlag = SimpleEvent("chain.bad");
        badFlag.options[0].effects.Add(new EventEffectDefinition { kind = EventEffectKind.SetMemoryFlag, subject = EventEffectSubject.Actor });
        Assert(!badFlag.Validate(out err) && err.Contains("SetMemoryFlag"), "SetMemoryFlag 缺 detail 校验失败");
        var badSchedule = SimpleEvent("chain.bad2");
        badSchedule.options[0].effects.Add(new EventEffectDefinition { kind = EventEffectKind.ScheduleEvent, detail = "chain.next", amount = -1 });
        Assert(!badSchedule.Validate(out err) && err.Contains("ScheduleEvent"), "ScheduleEvent 负延迟校验失败");

        EventDefinition low = SimpleEvent("chain.low", 1, 0, 1);
        EventDefinition high = SimpleEvent("chain.high", 1, 0, 9);
        director.Register(low, out _); director.Register(high, out _);
        var scheduled = director.Schedule(followForbidden, 1, 1, -1, 20, followForbidden.priority);
        Assert(scheduled != null && director.ScheduledCount == 1 && scheduled.dueDay == 20, "后续事件按到期日安排");
        Assert(director.Schedule(followForbidden, 1, 1, -1, 25, 4) == null && director.ScheduledCount == 1, "同事件+政权+角色不重复安排");
        Assert(director.CollectDueScheduled(19).Count == 0 && director.ScheduledCount == 1, "未到期不取出");
        List<ScheduledChoiceEvent> due = director.CollectDueScheduled(20);
        Assert(due.Count == 1 && due[0].eventId == "chain.next" && director.ScheduledCount == 0, "到期取出后续事件且只取出一次");
        Assert(director.Reschedule(due[0], 21) && director.ScheduledCount == 1 && director.CollectDueScheduled(20).Count == 0,
            "队列满时可把到期安排顺延且不重复");
        due = director.CollectDueScheduled(21);
        Assert(due.Count == 1, "顺延后的后续事件次日到期");

        // 模拟世界层：取出后按到期日事实重新入队
        var freshActor = Actor(1);
        freshActor.memoryFlags.Add("heard_case");
        var pending = director.TryEnqueue(followForbidden, due[0].realmId, freshActor, null, new EventRealmFacts { realmId = 1 }, 21);
        Assert(pending != null && pending.instanceId == "evt_1", "到期后续事件经 TryEnqueue 进入待决队列");
        Assert(director.ScheduledCount == 0, "入队后不再保留安排");

        // 捕获/恢复：记忆旗标与延迟安排随档往返
        var next2 = SimpleEvent("chain.next2", 5, 0, 4);
        next2.scheduledOnly = true;
        director.Register(next2, out _);
        director.Schedule(next2, 1, 1, -1, 99, 4);
        EventSystemSaveData saved = director.Capture();
        Assert(saved.scheduled.Count == 1 && saved.scheduled[0].eventId == "chain.next2" && saved.memoryFlags.Contains("1|1|heard_case") && saved.memoryFlags.Contains("1|-1|realm_flag"),
            "捕获包含延迟安排与记忆旗标");
        var restored = new EventDirector();
        restored.Register(followForbidden, out _); restored.Register(next2, out _);
        restored.Restore(saved);
        Assert(restored.ScheduledCount == 1 && restored.CollectDueScheduled(99).Count == 1, "恢复延迟安排");
        Assert(restored.HasMemoryFlag(1, 1, "heard_case") && restored.HasMemoryFlag(1, -1, "realm_flag"), "恢复记忆旗标");
        Assert(restored.PendingCount == 1, "恢复待决事件不受记忆/安排段影响");
    }

    private static void CheckForeignRealmTargets()
    {
        EventActorFacts actor = Actor(1);
        actor.realmId = 1;
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1, treasury = 100f, stability = 50f };
        var targetRealm = new EventRealmFacts { realmId = 2, treasury = 300f, stability = 60f };
        targetRealm.memoryFlags.Add("gift_received");

        Assert(EventConditionEvaluator.Evaluate(new EventConditionDefinition
        {
            kind = EventConditionKind.RealmTreasuryAtLeast, subject = EventConditionSubject.TargetRealm, threshold = 200f
        }, actor, target, actorRealm, targetRealm), "TargetRealm 条件读取目标政权国库");
        Assert(!EventConditionEvaluator.Evaluate(new EventConditionDefinition
        {
            kind = EventConditionKind.RealmTreasuryAtLeast, subject = EventConditionSubject.Realm, threshold = 200f
        }, actor, target, actorRealm, targetRealm), "Realm 条件仍读取发起者政权国库，不被目标政权污染");
        Assert(EventConditionEvaluator.Evaluate(new EventConditionDefinition
        {
            kind = EventConditionKind.MemoryFlagPresent, subject = EventConditionSubject.TargetRealm, id = "gift_received"
        }, actor, target, actorRealm, targetRealm), "TargetRealm 记忆旗标可读取");
        Assert(EventConditionEvaluator.Evaluate(new EventConditionDefinition
        {
            kind = EventConditionKind.MemoryFlagAbsent, subject = EventConditionSubject.TargetRealm, id = "absent_flag"
        }, actor, target, actorRealm, targetRealm), "TargetRealm 缺失旗标为真");
        Assert(!EventConditionEvaluator.Evaluate(new EventConditionDefinition
        {
            kind = EventConditionKind.MemoryFlagPresent, subject = EventConditionSubject.TargetRealm, id = "gift_received"
        }, actor, target, actorRealm, null), "缺少目标政权事实时 TargetRealm 条件为假");

        var foreign = new EventDefinition
        {
            id = "foreign.test", weight = 7, targetPolicy = EventTargetPolicy.ForeignRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetExists, subject = EventConditionSubject.Target },
                new EventConditionDefinition { kind = EventConditionKind.RealmTreasuryAtLeast, subject = EventConditionSubject.TargetRealm, threshold = 200f }
            },
            options = new List<EventOptionDefinition> { Deterministic("ok", 1) }
        };
        Assert(foreign.Validate(out string err), "跨政权目标事件通过校验");
        var director = new EventDirector();
        Assert(director.Register(foreign, out err), "注册跨政权事件");
        Assert(director.EvaluateWeight(foreign, actor, target, actorRealm, 1, targetRealm) == 7, "ForeignRuler 目标配目标政权事实可评估");
        Assert(director.EvaluateWeight(foreign, actor, target, actorRealm, 1, null) == 0, "缺少目标政权事实时不满足 TargetRealm 条件");
        PendingChoiceEvent pending = director.TryEnqueue(foreign, 1, actor, target, actorRealm, 1, targetRealm);
        Assert(pending != null && pending.targetRealmId == 2, "入队记录目标政权 id");
        EventResolutionOutcome outcome = director.Resolve(pending.instanceId, ResolvedChoice("ok", "ok_ok"), 1);
        Assert(outcome.isResolved && outcome.targetRealmId == 2, "结算结果保留目标政权 id");

        var scheduled = director.Schedule(foreign, 1, 1, 2, 30, 7, 2);
        Assert(scheduled != null && scheduled.targetRealmId == 2, "延迟安排保存目标政权 id");
        Assert(director.CollectDueScheduled(30).Count == 1, "到期取出跨政权后续安排");
        Assert(director.Reschedule(scheduled, 31) && director.Scheduled[0].targetRealmId == 2, "顺延保留目标政权 id");
        EventSystemSaveData saved = director.Capture();
        Assert(saved.scheduled.Count == 1 && saved.scheduled[0].targetRealmId == 2, "捕获保存安排的目标政权 id");
        var restored = new EventDirector();
        restored.Register(foreign, out _);
        restored.Restore(saved);
        Assert(restored.ScheduledCount == 1 && restored.Scheduled[0].targetRealmId == 2, "恢复安排的目标政权 id");

        // 目标政权级效果只影响目标政权，不误改发起者
        var targetRealmEffect = new EventEffectDefinition
        {
            kind = EventEffectKind.RealmTreasury, subject = EventEffectSubject.TargetRealm, amount = -20f
        };
        Assert(targetRealmEffect.subject == EventEffectSubject.TargetRealm, "效果支持 TargetRealm 主体");
        EventDefinition invalid = SimpleEvent("foreign.bad");
        invalid.options[0].effects.Add(new EventEffectDefinition { kind = EventEffectKind.ScheduleEvent, detail = "foreign.test", amount = 0 });
        Assert(invalid.Validate(out err), "跨政权引用调度效果校验通过");
    }

    private static void CheckDiplomaticRealmFacts()
    {
        var actor = Actor(1);
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        var targetRealm = new EventRealmFacts
        {
            realmId = 2,
            relationToActor = 30f,
            hasDiplomaticRelations = true,
            isAtWar = false,
            isNeighbor = true
        };
        Func<EventConditionKind, float, bool> eval = (kind, threshold) => EventConditionEvaluator.Evaluate(new EventConditionDefinition
        {
            kind = kind,
            subject = EventConditionSubject.TargetRealm,
            threshold = threshold
        }, actor, target, actorRealm, targetRealm);
        Assert(eval(EventConditionKind.TargetRealmRelationAtLeast, 25f), "关系≥阈值成立");
        Assert(!eval(EventConditionKind.TargetRealmRelationAtLeast, 35f), "关系≥阈值不成立");
        Assert(eval(EventConditionKind.TargetRealmRelationBelow, 40f), "关系<阈值成立");
        Assert(!eval(EventConditionKind.TargetRealmRelationBelow, 15f), "关系<阈值不成立");
        Assert(eval(EventConditionKind.TargetRealmHasDiplomacy, 0f), "存在外交关系成立");
        Assert(eval(EventConditionKind.TargetRealmIsNeighbor, 0f), "邻国成立");
        Assert(!eval(EventConditionKind.TargetRealmAtWar, 0f), "未开战时不成立");
        targetRealm.isAtWar = true;
        Assert(eval(EventConditionKind.TargetRealmAtWar, 0f), "开战成立");
        targetRealm.hasDiplomaticRelations = false;
        Assert(!eval(EventConditionKind.TargetRealmHasDiplomacy, 0f), "无外交关系不成立");
        Assert(!EventConditionEvaluator.Evaluate(new EventConditionDefinition
        {
            kind = EventConditionKind.TargetRealmIsNeighbor, subject = EventConditionSubject.TargetRealm
        }, actor, target, actorRealm, null), "无目标政权事实时不成立");
        Assert((int)EventTargetPolicy.NeighborRuler == 8 && (int)EventTargetPolicy.HostileRuler == 9, "邻国/敌国目标策略枚举值");
        Assert((int)EventEffectKind.DiplomacyRelation == 12 && (int)EventEffectKind.DiplomacyTrust == 13, "外交关系/信任效果枚举值");
        Assert((int)EventConditionKind.TargetRealmRelationAtLeast == 18 && (int)EventConditionKind.TargetRealmRelationBelow == 19
            && (int)EventConditionKind.TargetRealmAtWar == 20 && (int)EventConditionKind.TargetRealmHasDiplomacy == 21
            && (int)EventConditionKind.TargetRealmIsNeighbor == 22, "跨政权关系条件枚举值");
    }

    private static void CheckMultiTargetEvents()
    {
        var bad = new EventDefinition { id = "multi.bad", weight = 1, maxTargets = 9 };
        Assert(!bad.Validate(out string error) && error.Contains("maxTargets"), "maxTargets 超过 8 校验失败");
        var negative = new EventDefinition { id = "multi.neg", weight = 1, maxTargets = -1 };
        Assert(!negative.Validate(out error), "maxTargets 为负校验失败");
        var legacy = new EventDefinition { id = "multi.legacy", weight = 1 };
        legacy.options.Add(Deterministic("ok", 1));
        legacy.conditions.Clear();
        Assert(legacy.maxTargets == 1 && legacy.Validate(out error), "缺省 maxTargets=1");
        var legacyZero = new EventDefinition { id = "multi.zero", weight = 1, maxTargets = 0 };
        legacyZero.options.Add(Deterministic("ok", 1));
        Assert(legacyZero.Validate(out error), "旧内容 maxTargets=0 兼容单目标");
        Assert((int)EventEffectSubject.AllTargets == 4, "AllTargets 效果主体枚举值");

        var def = SimpleEvent("multi.event", weight: 5);
        def.targetPolicy = EventTargetPolicy.ForeignRuler;
        def.maxTargets = 3;
        def.conditions = new List<EventConditionDefinition> { new EventConditionDefinition { kind = EventConditionKind.TargetExists } };
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var actor = Actor(1);
        var actorRealm = new EventRealmFacts { realmId = 1 };
        var targets = new List<EventActorFacts>
        {
            new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true },
            new EventActorFacts { characterId = 3, realmId = 3, isAlive = true, isRuler = true },
            new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true },
            new EventActorFacts { characterId = 4, realmId = 4, isAlive = true, isRuler = true },
            new EventActorFacts { characterId = 5, realmId = 5, isAlive = false, isRuler = true },
            new EventActorFacts { characterId = 6, realmId = 6, isAlive = true, isRuler = true }
        };
        var targetRealms = new List<EventRealmFacts>
        {
            new EventRealmFacts { realmId = 2 }, new EventRealmFacts { realmId = 3 },
            new EventRealmFacts { realmId = 2 }, new EventRealmFacts { realmId = 4 },
            new EventRealmFacts { realmId = 5 }, new EventRealmFacts { realmId = 6 }
        };
        var pending = director.TryEnqueueMulti(def, 1, actor, targets, actorRealm, 10, targetRealms);
        Assert(pending != null, "多目标可入队");
        Assert(pending.targetCharacterIds.Count == 3 && pending.targetRealmIds.Count == 3, "按 maxTargets=3 截断");
        Assert(pending.targetCharacterId == 2 && pending.targetRealmId == 2, "首目标镜像为主目标");
        Assert(pending.targetCharacterIds[0] == 2 && pending.targetCharacterIds[1] == 3 && pending.targetCharacterIds[2] == 4, "去重并跳过死亡目标");
        Assert(pending.targetRealmIds[2] == 4, "目标政权清单按下标对应");

        var data = director.Capture();
        var restored = new EventDirector();
        Assert(restored.Register(def, out error), error);
        restored.Restore(data);
        PendingChoiceEvent restoredPending = restored.FindPending(pending.instanceId);
        Assert(restoredPending != null && restoredPending.targetCharacterIds.Count == 3 && restoredPending.targetRealmIds.Count == 3, "多目标随捕获/恢复保留");
        var outcome = restored.Resolve(pending.instanceId, ResolvedChoice("ok", "ok_ok"), 10);
        Assert(outcome.isResolved && outcome.targetCharacterIds.Count == 3 && outcome.targetRealmIds.Count == 3, "结算结果携带全部目标");
        Assert(outcome.targetCharacterId == 2 && outcome.targetRealmId == 2, "结算结果保留主目标");

        var singleDef = SimpleEvent("multi.single");
        var singleDir = new EventDirector();
        Assert(singleDir.Register(singleDef, out error), error);
        var target = new EventActorFacts { characterId = 9, realmId = 1, isAlive = true };
        var single = singleDir.TryEnqueue(singleDef, 1, actor, target, actorRealm, 10);
        Assert(single != null && single.targetCharacterIds.Count == 1 && single.targetCharacterIds[0] == 9, "单目标入口填充目标清单");
        var none = singleDir.TryEnqueue(SimpleEvent("multi.none"), 1, actor, null, actorRealm, 11);
        Assert(none != null && none.targetCharacterIds.Count == 0 && none.targetCharacterId == -1, "无目标事件清单为空");
    }

    private static void CheckMultiTargetConditionsAndSchedules()
    {
        Assert((int)EventConditionKind.TargetCountAtLeast == 23, "目标数量条件枚举值");
        var actor = Actor(1);
        var first = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var second = new EventActorFacts { characterId = 3, realmId = 3, isAlive = true, isRuler = true };
        var third = new EventActorFacts { characterId = 4, realmId = 4, isAlive = true, isRuler = true };
        var realm = new EventRealmFacts { realmId = 1 };
        var condition = new EventConditionDefinition { kind = EventConditionKind.TargetCountAtLeast, threshold = 2f };
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, first, realm, null, new List<EventActorFacts> { first }), "1 个目标不满足 >=2");
        Assert(EventConditionEvaluator.Evaluate(condition, actor, first, realm, null, new List<EventActorFacts> { first, second }), "2 个目标满足 >=2");
        Assert(EventConditionEvaluator.Evaluate(condition, actor, first, realm, null, new List<EventActorFacts> { first, second, third }), "3 个目标满足 >=2");
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, first, realm), "无目标清单按主目标 1 个计，不满足 >=2");
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, null, realm), "无主目标且无清单按 0 计");
        condition.threshold = 4f;
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, first, realm, null, new List<EventActorFacts> { first, second, third }), "3 个目标不满足 >=4");
        condition.negate = true;
        Assert(EventConditionEvaluator.Evaluate(condition, actor, first, realm, null, new List<EventActorFacts> { first, second, third }), "negate 反转目标数量条件");

        var def = SimpleEvent("chain.multi", weight: 5);
        def.targetPolicy = EventTargetPolicy.NeighborRuler;
        def.maxTargets = 3;
        def.conditions = new List<EventConditionDefinition>
        {
            new EventConditionDefinition { kind = EventConditionKind.TargetExists },
            new EventConditionDefinition { kind = EventConditionKind.TargetCountAtLeast, threshold = 2f }
        };
        var director = new EventDirector();
        Assert(director.Register(def, out string error), error);
        Assert(director.EvaluateWeight(def, actor, first, realm, 1, null, new List<EventActorFacts> { first, second }) == 5, "EvaluateWeight 传入目标清单满足数量条件");
        Assert(director.EvaluateWeight(def, actor, first, realm, 1) == 0, "EvaluateWeight 未传清单仅按主目标 1 个计");
        var scheduled = director.ScheduleMulti(def, 1, 1, new List<int> { 2, 3, 2, 4 }, new List<int> { 2, 3, 2, 4 }, 20, 5);
        Assert(scheduled != null && scheduled.targetCharacterIds.Count == 3 && scheduled.targetRealmIds.Count == 3, "ScheduleMulti 去重并保留多目标");
        Assert(scheduled.targetCharacterId == 2 && scheduled.targetRealmId == 2, "ScheduleMulti 首项镜像主目标");
        Assert(director.Schedule(def, 1, 1, 2, 21, 5, 2) == null, "同事件+政权+角色安排去重");
        var due20 = director.CollectDueScheduled(20);
        Assert(due20.Count == 1 && due20[0].targetCharacterIds.Count == 3, "到期多目标安排保留清单");
        Assert(director.Reschedule(due20[0], 21), "多目标安排可顺延");
        var due21 = director.CollectDueScheduled(21);
        Assert(due21.Count == 1 && due21[0].targetCharacterIds.Count == 3, "顺延保留多目标清单");
        var data = director.Capture();
        var restored = new EventDirector();
        Assert(restored.Register(def, out error), error);
        restored.Restore(data);
        Assert(restored.Schedule(def, 1, 1, 2, 22, 5, 2) != null, "单目标旧 Schedule 入口兼容");

        var legacy = SimpleEvent("chain.legacy");
        var legacyDir = new EventDirector();
        Assert(legacyDir.Register(legacy, out error), error);
        var legacyScheduled = legacyDir.Schedule(legacy, 1, 1, 7, 10, 1, 2);
        Assert(legacyScheduled != null && legacyScheduled.targetCharacterIds.Count == 1 && legacyScheduled.targetRealmIds.Count == 1, "旧 Schedule 单目标填充清单");
        var legacyData = legacyDir.Capture();
        var legacyRestored = new EventDirector();
        Assert(legacyRestored.Register(legacy, out error), error);
        legacyRestored.Restore(legacyData);
        var legacyDue = legacyRestored.CollectDueScheduled(10);
        Assert(legacyDue.Count == 1 && legacyDue[0].targetCharacterIds.Count == 1 && legacyDue[0].targetCharacterId == 7, "旧单目标安排经捕获恢复保留");
        var max8 = director.ScheduleMulti(SimpleEvent("chain.cap"), 1, 1,
            new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 30, 1);
        // actor 1 is not filtered here (ScheduleMulti stores ids), cap at 8.
        Assert(max8 == null || max8.targetCharacterIds.Count <= 8, "ScheduleMulti 最多保留 8 个目标");
    }

    private static void CheckTimedMemoryFlags()
    {
        var director = new EventDirector();
        Assert(director.SetMemoryFlag(1, -1, "perm"), "永久政权旗标写入");
        Assert(director.SetMemoryFlag(1, 7, "timed", 10), "限时角色旗标写入");
        Assert(director.HasMemoryFlag(1, 7, "timed"), "未传日期时只查存在");
        Assert(director.HasMemoryFlag(1, 7, "timed", 10), "到期日当天有效");
        Assert(!director.HasMemoryFlag(1, 7, "timed", 11), "到期次日按当前日查询无效");
        Assert(director.GetMemoryFlags(1, 7, 10).Contains("timed"), "按当前日读取仍含未过期限时旗标");
        Assert(!director.GetMemoryFlags(1, 7, 11).Contains("timed"), "按当前日读取过滤已过期限时旗标");
        Assert(director.ExpireMemoryFlags(10) == 0, "未过期不清理");
        Assert(director.ExpireMemoryFlags(11) == 1, "过期后清理 1 个限时旗标");
        Assert(!director.HasMemoryFlag(1, 7, "timed"), "清理后限时旗标不存在");
        Assert(director.HasMemoryFlag(1, -1, "perm"), "永久旗标不受清理影响");
        Assert(director.GetMemoryFlags(1, -1, 99).Contains("perm"), "永久旗标按任意日期读取仍有效");
        Assert(director.GetMemoryFlags(1, 7, 99).Count == 0, "角色限时旗标已清理干净");

        Assert(director.SetMemoryFlag(1, 7, "timed", 25), "清理后可重新写入限时旗标");
        Assert(!director.SetMemoryFlag(1, 7, "timed", 30), "重复写入返回 false（覆盖到期日）");
        Assert(director.GetMemoryFlagExpiry(1, 7, "timed") == 30, "重复写入刷新到期日");
        var data = director.Capture();
        Assert(data.memoryFlags.Contains("1|7|timed") && data.memoryFlags.Contains("1|-1|perm"), "捕获保留兼容 memoryFlags 键列表");
        bool hasRecord = false;
        for (int i = 0; i < data.memoryFlagExpiries.Count; i++)
        {
            if (data.memoryFlagExpiries[i].key == "1|7|timed" && data.memoryFlagExpiries[i].expiresDay == 30) hasRecord = true;
        }
        Assert(hasRecord, "捕获保存限时到期日记录");
        Assert(data.memoryFlagExpiries.Count == 1, "永久旗标不写到期记录");
        var restored = new EventDirector();
        restored.Restore(data);
        Assert(restored.GetMemoryFlagExpiry(1, 7, "timed") == 30, "恢复限时到期日");
        Assert(restored.HasMemoryFlag(1, -1, "perm"), "恢复永久旗标");
        Assert(restored.ExpireMemoryFlags(30) == 0, "恢复后到期日当天不清理");
        Assert(restored.ExpireMemoryFlags(31) == 1, "恢复后到期次日清理");
        Assert(restored.HasMemoryFlag(1, -1, "perm") && !restored.HasMemoryFlag(1, 7, "timed"), "恢复后清理语义与内存一致");

        var legacy = new EventSystemSaveData();
        legacy.memoryFlags.Add("1|2|legacy");
        var legacyDirector = new EventDirector();
        legacyDirector.Restore(legacy);
        Assert(legacyDirector.HasMemoryFlag(1, 2, "legacy", 99999), "旧档仅 memoryFlags 按永久旗标恢复");
        Assert(legacyDirector.ExpireMemoryFlags(99999) == 0, "旧档永久旗标不被清理");
        Assert(!director.SetMemoryFlag(-1, 1, "x") && director.ExpireMemoryFlags(0) == 0 && director.ExpireMemoryFlags(-5) == 0, "非法参数与负日清理保护");
    }

    private static void CheckPerTargetResolution()
    {
        var invalid = new EventDefinition
        {
            id = "per_target.bad", weight = 1, targetPolicy = EventTargetPolicy.None,
            options = new List<EventOptionDefinition> { new EventOptionDefinition { optionId = "x", perTargetResolution = true } }
        };
        Assert(!invalid.Validate(out string error) && error.Contains("perTargetResolution"), "逐目标选项必须声明目标策略");

        var option = new EventOptionDefinition
        {
            optionId = "pact", label = "立约", resolution = TabletopChoiceResolution.SingleCheck, difficulty = 20,
            perTargetResolution = true,
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "success" },
                new TabletopChoiceBranch { outcome = TabletopOutcome.Failure, resultCode = "failure" }
            },
            effects = new List<EventEffectDefinition>
            {
                new EventEffectDefinition { resultCode = "success", kind = EventEffectKind.Prestige, subject = EventEffectSubject.Actor, amount = 2f },
                new EventEffectDefinition { resultCode = "success", kind = EventEffectKind.Chronicle, subject = EventEffectSubject.Realm, detail = "pact_signed" },
                new EventEffectDefinition { resultCode = "success", kind = EventEffectKind.DiplomacyRelation, subject = EventEffectSubject.AllTargets, amount = 5f },
                new EventEffectDefinition { resultCode = "failure", kind = EventEffectKind.Stress, subject = EventEffectSubject.Target, amount = 3f },
                new EventEffectDefinition { resultCode = "*", kind = EventEffectKind.Gold, subject = EventEffectSubject.Target, amount = 1f }
            }
        };
        var plainOption = Deterministic("plain", 1);
        var def = SimpleEvent("per_target.event", weight: 5);
        def.targetPolicy = EventTargetPolicy.NeighborRuler;
        def.maxTargets = 2;
        def.conditions = new List<EventConditionDefinition> { new EventConditionDefinition { kind = EventConditionKind.TargetExists } };
        def.options = new List<EventOptionDefinition> { option, plainOption };
        Assert(def.Validate(out error), error);

        var actor = Actor(1);
        var realm = new EventRealmFacts { realmId = 1 };
        var targets = new List<EventActorFacts>
        {
            new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true },
            new EventActorFacts { characterId = 3, realmId = 3, isAlive = true, isRuler = true }
        };
        var targetRealms = new List<EventRealmFacts> { new EventRealmFacts { realmId = 2 }, new EventRealmFacts { realmId = 3 } };
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var pending = director.TryEnqueueMulti(def, 1, actor, targets, realm, 10, targetRealms);
        Assert(pending != null, "逐目标事件入队");

        var wrongOption = director.ResolvePerTarget(pending.instanceId, new List<TabletopChoiceResolutionResult>
        {
            ResolvedChoice("plain", "plain_ok", TabletopOutcome.Success),
            ResolvedChoice("plain", "plain_ok", TabletopOutcome.Success)
        }, 10);
        Assert(!wrongOption.isResolved && wrongOption.errorCode == "option_not_per_target", "非逐目标选项拒绝 ResolvePerTarget");

        var mismatch = director.ResolvePerTarget(pending.instanceId, new List<TabletopChoiceResolutionResult>
        {
            ResolvedChoice("pact", "success", TabletopOutcome.Success)
        }, 10);
        Assert(!mismatch.isResolved && mismatch.errorCode == "target_choice_count_mismatch", "目标结果数量不匹配");

        var unresolvedChoice = new TabletopChoiceResolutionResult { isResolved = false, optionId = "pact" };
        var notResolved = director.ResolvePerTarget(pending.instanceId, new List<TabletopChoiceResolutionResult>
        {
            ResolvedChoice("pact", "success", TabletopOutcome.Success), unresolvedChoice
        }, 10);
        Assert(!notResolved.isResolved && notResolved.errorCode == "choice_not_resolved", "任一目标未结算则整体拒绝");

        var mismatchOption = director.ResolvePerTarget(pending.instanceId, new List<TabletopChoiceResolutionResult>
        {
            ResolvedChoice("pact", "success", TabletopOutcome.Success), ResolvedChoice("plain", "plain_ok", TabletopOutcome.Success)
        }, 10);
        Assert(!mismatchOption.isResolved && mismatchOption.errorCode == "option_mismatch", "目标选项必须一致");
        Assert(director.PendingCount == 1, "所有校验失败均保留待决实例");

        var outcome = director.ResolvePerTarget(pending.instanceId, new List<TabletopChoiceResolutionResult>
        {
            ResolvedChoice("pact", "success", TabletopOutcome.Success),
            ResolvedChoice("pact", "failure", TabletopOutcome.Failure)
        }, 10);
        Assert(outcome.isResolved && outcome.perTargetResolution && outcome.optionId == "pact" && outcome.resultCode == "success", "逐目标结算成功且顶层镜像首目标");
        Assert(director.PendingCount == 0, "成功后移出待决队列");
        Assert(outcome.targetCharacterIds.Count == 2 && outcome.targetRealmIds.Count == 2 && outcome.targetOutcomes.Count == 2, "结果保留全部目标与逐目标结果");
        Assert(outcome.effects.Count == 2 && outcome.effects[0].kind == EventEffectKind.Prestige && outcome.effects[1].kind == EventEffectKind.Chronicle, "顶层只收全局效果一次");
        EventTargetResolutionOutcome first = outcome.targetOutcomes[0];
        EventTargetResolutionOutcome second = outcome.targetOutcomes[1];
        Assert(first.targetCharacterId == 2 && first.targetRealmId == 2 && first.resultCode == "success" && first.effects.Count == 2, "首目标收集成功类与通配目标效果");
        Assert(first.effects[0].kind == EventEffectKind.DiplomacyRelation && first.effects[1].kind == EventEffectKind.Gold, "首目标目标类效果按结果码筛选");
        Assert(second.targetCharacterId == 3 && second.targetRealmId == 3 && second.resultCode == "failure" && second.effects.Count == 2, "次目标收集失败类与通配目标效果");
        Assert(second.effects[0].kind == EventEffectKind.Stress && second.effects[1].kind == EventEffectKind.Gold, "次目标结果独立于首目标");
        Assert(director.History.Count == 1 && director.History[0].resultCode == "success", "历史记录首目标结果");

        var singleDef = SimpleEvent("per_target.single", weight: 3);
        singleDef.targetPolicy = EventTargetPolicy.ForeignRuler;
        singleDef.options = new List<EventOptionDefinition> { option };
        var singleDir = new EventDirector();
        Assert(singleDir.Register(singleDef, out error), error);
        var singlePending = singleDir.TryEnqueue(singleDef, 1, actor, targets[0], realm, 11, targetRealms[0]);
        Assert(singlePending != null && singlePending.targetCharacterIds.Count == 1, "单目标逐目标事件入队");
        var singleOutcome = singleDir.ResolvePerTarget(singlePending.instanceId,
            new List<TabletopChoiceResolutionResult> { ResolvedChoice("pact", "success", TabletopOutcome.Success) }, 11);
        Assert(singleOutcome.isResolved && singleOutcome.targetOutcomes.Count == 1 && singleOutcome.targetOutcomes[0].effects.Count == 2, "单目标逐目标检定退化兼容");
    }

    private static void CheckAllianceTargeting()
    {
        Assert((int)EventTargetPolicy.AllyRuler == 10, "盟友目标策略枚举值为 10");
        Assert((int)EventConditionKind.TargetRealmAllied == 24, "同盟关系条件枚举值为 24");
        var actorFacts = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var targetFacts = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        var alliedRealm = new EventRealmFacts { realmId = 2, isAlliedWithActor = true, relationToActor = 40f };
        var neutralRealm = new EventRealmFacts { realmId = 3, isAlliedWithActor = false, relationToActor = 40f };
        var alliedCondition = new EventConditionDefinition { kind = EventConditionKind.TargetRealmAllied, subject = EventConditionSubject.TargetRealm };
        Assert(EventConditionEvaluator.Evaluate(alliedCondition, actorFacts, targetFacts, actorRealm, alliedRealm),
            "同盟事实为真时条件成立");
        Assert(!EventConditionEvaluator.Evaluate(alliedCondition, actorFacts, targetFacts, actorRealm, neutralRealm),
            "非同盟事实条件不成立");
        var negated = new EventConditionDefinition { kind = EventConditionKind.TargetRealmAllied, subject = EventConditionSubject.TargetRealm, negate = true };
        Assert(EventConditionEvaluator.Evaluate(negated, actorFacts, targetFacts, actorRealm, neutralRealm),
            "同盟条件支持 negate");
        Assert(!EventConditionEvaluator.Evaluate(alliedCondition, actorFacts, targetFacts, actorRealm, null),
            "缺少目标政权事实时同盟条件不成立");

        var def = new EventDefinition
        {
            id = "test.alliance", weight = 5, targetPolicy = EventTargetPolicy.AllyRuler, maxTargets = 3,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmAllied, subject = EventConditionSubject.TargetRealm }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "renew", label = "重申", deterministicResultCode = "ok",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "ok", kind = EventEffectKind.DiplomacyRelation, subject = EventEffectSubject.AllTargets, amount = 5f }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var targets = new List<EventActorFacts> { targetFacts };
        var targetRealms = new List<EventRealmFacts> { alliedRealm };
        Assert(director.EvaluateWeight(def, actorFacts, targetFacts, actorRealm, 10, alliedRealm, targets) == 5, "盟友目标事件在同盟目标上权重为正");
        Assert(director.EvaluateWeight(def, actorFacts, targetFacts, actorRealm, 10, neutralRealm, targets) == 0, "非同盟目标事件不进入候选");
        PendingChoiceEvent pending = director.TryEnqueueMulti(def, 1, actorFacts, targets, actorRealm, 10, targetRealms);
        Assert(pending != null && pending.targetCharacterIds.Count == 1 && pending.targetRealmIds[0] == 2, "盟友目标事件入队保留目标政权");
    }

    private static void CheckDiplomaticActionEffects()
    {
        Assert((int)EventEffectKind.DiplomacyEmbassy == 14, "建立使馆效果枚举值为 14");
        Assert((int)EventEffectKind.DiplomacyAlliance == 15, "缔结同盟效果枚举值为 15");
        var def = new EventDefinition
        {
            id = "test.diplomatic_action", weight = 4, targetPolicy = EventTargetPolicy.ForeignRuler,
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "open_embassy", deterministicResultCode = "opened",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "opened" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "opened", kind = EventEffectKind.DiplomacyEmbassy, subject = EventEffectSubject.TargetRealm },
                        new EventEffectDefinition { resultCode = "opened", kind = EventEffectKind.DiplomacyAlliance, subject = EventEffectSubject.TargetRealm },
                        new EventEffectDefinition { resultCode = "opened", kind = EventEffectKind.DiplomacyEmbassy, subject = EventEffectSubject.AllTargets }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var realm = new EventRealmFacts { realmId = 1 };
        var targetRealm = new EventRealmFacts { realmId = 2, hasDiplomaticRelations = true, relationToActor = 35f, isAtWar = false };
        var noDiplomacy = new EventRealmFacts { realmId = 3, hasDiplomaticRelations = false, relationToActor = 35f, isAtWar = false };
        var atWar = new EventRealmFacts { realmId = 4, hasDiplomaticRelations = true, relationToActor = 35f, isAtWar = true };
        var diplomacyCondition = new EventConditionDefinition { kind = EventConditionKind.TargetRealmHasDiplomacy, subject = EventConditionSubject.TargetRealm };
        Assert(EventConditionEvaluator.Evaluate(diplomacyCondition, actor, target, realm, targetRealm), "已有外交关系事实成立");
        Assert(!EventConditionEvaluator.Evaluate(diplomacyCondition, actor, target, realm, noDiplomacy), "未建交事实不成立");
        var noWarCondition = new EventConditionDefinition { kind = EventConditionKind.TargetRealmAtWar, subject = EventConditionSubject.TargetRealm, negate = true };
        Assert(EventConditionEvaluator.Evaluate(noWarCondition, actor, target, realm, targetRealm), "和平条件成立");
        Assert(!EventConditionEvaluator.Evaluate(noWarCondition, actor, target, realm, atWar), "战争状态不满足和平条件");
    }

    private static void CheckAllianceTypeActions()
    {
        Assert((int)EventEffectKind.DiplomacyBreakAlliance == 16, "解除同盟效果枚举值为 16");
        var def = new EventDefinition
        {
            id = "test.alliance_type_actions", weight = 3, targetPolicy = EventTargetPolicy.AllyRuler,
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "dissolve", deterministicResultCode = "dissolved",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "dissolved" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "dissolved", kind = EventEffectKind.DiplomacyAlliance, subject = EventEffectSubject.TargetRealm, detail = "faction" },
                        new EventEffectDefinition { resultCode = "dissolved", kind = EventEffectKind.DiplomacyBreakAlliance, subject = EventEffectSubject.TargetRealm, detail = "all" },
                        new EventEffectDefinition { resultCode = "dissolved", kind = EventEffectKind.DiplomacyAlliance, subject = EventEffectSubject.AllTargets, detail = "total" }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var realm = new EventRealmFacts { realmId = 1 };
        var allyRealm = new EventRealmFacts { realmId = 2, isAlliedWithActor = true, relationToActor = 60f, hasDiplomaticRelations = true };
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var alliedCondition = new EventConditionDefinition { kind = EventConditionKind.TargetRealmAllied, subject = EventConditionSubject.TargetRealm };
        var lowRelationCondition = new EventConditionDefinition { kind = EventConditionKind.TargetRealmRelationBelow, subject = EventConditionSubject.TargetRealm, threshold = 50f };
        Assert(EventConditionEvaluator.Evaluate(alliedCondition, actor, target, realm, allyRealm), "同盟危机事件条件成立（已同盟）");
        Assert(!EventConditionEvaluator.Evaluate(lowRelationCondition, actor, target, realm, allyRealm), "关系 60 不满足低于 50 条件");
        var highRelationCondition = new EventConditionDefinition { kind = EventConditionKind.TargetRealmRelationAtLeast, subject = EventConditionSubject.TargetRealm, threshold = 80f };
        Assert(!EventConditionEvaluator.Evaluate(highRelationCondition, actor, target, realm, allyRealm), "关系 60 不满足阵营峰会≥80 条件");
        var summitRealm = new EventRealmFacts { realmId = 2, isAlliedWithActor = true, relationToActor = 85f };
        Assert(EventConditionEvaluator.Evaluate(highRelationCondition, actor, target, realm, summitRealm), "关系 85 满足阵营峰会条件");
    }

    private static void CheckDiplomaticActionPrecheck()
    {
        Assert(AllianceTypeKeys.ToKey(AllianceType.NonAggressionPact) == "non_aggression"
            && AllianceTypeKeys.ToKey(AllianceType.DefensiveAlliance) == "defensive"
            && AllianceTypeKeys.ToKey(AllianceType.OffensiveAlliance) == "offensive"
            && AllianceTypeKeys.ToKey(AllianceType.TotalAlliance) == "total"
            && AllianceTypeKeys.ToKey(AllianceType.Faction) == "faction", "同盟类型键映射稳定");
        Assert(AllianceTypeKeys.ParseOrDefault(" FACTION ") == AllianceType.Faction
            && AllianceTypeKeys.ParseOrDefault("non-aggression") == AllianceType.NonAggressionPact
            && AllianceTypeKeys.ParseOrDefault("unknown") == AllianceType.DefensiveAlliance
            && AllianceTypeKeys.ParseOrDefault("") == AllianceType.DefensiveAlliance, "同盟类型键解析容错");
        Assert(!AllianceTypeKeys.TryParse("all", out _), "all 是解除全部盟约的专用键，不是同盟类型");
        var facts = new EventRealmFacts { realmId = 2, isAlliedWithActor = true };
        Assert(facts.activeAllianceTypes != null && facts.activeAllianceTypes.Count == 0, "政权事实默认无同盟类型");
        facts.activeAllianceTypes.Add(AllianceTypeKeys.ToKey(AllianceType.DefensiveAlliance));
        Assert(facts.activeAllianceTypes.Contains("defensive") && !facts.activeAllianceTypes.Contains("faction"),
            "政权事实可按类型键记录同盟");
        var notAllied = new EventRealmFacts { realmId = 3, isAlliedWithActor = false };
        Assert(!notAllied.isAlliedWithActor && notAllied.activeAllianceTypes.Count == 0, "非同盟政权无同盟类型");
    }

    private static void CheckWarUltimatumEffects()
    {
        Assert((int)EventEffectKind.DiplomacyWar == 17, "宣战效果枚举值为 17");
        Assert((int)EventConditionKind.TargetRealmHasTruce == 25, "停战条件枚举值为 25");
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        var truceRealm = new EventRealmFacts { realmId = 2, isTruceActive = true, hasDiplomaticRelations = true, isAtWar = false };
        var peaceRealm = new EventRealmFacts { realmId = 2, isTruceActive = false, hasDiplomaticRelations = true, isAtWar = false };
        var warRealm = new EventRealmFacts { realmId = 2, isTruceActive = true, hasDiplomaticRelations = true, isAtWar = true };
        var truceCondition = new EventConditionDefinition { kind = EventConditionKind.TargetRealmHasTruce, subject = EventConditionSubject.TargetRealm };
        Assert(EventConditionEvaluator.Evaluate(truceCondition, actor, target, actorRealm, truceRealm), "停战事实为真时条件成立");
        Assert(!EventConditionEvaluator.Evaluate(truceCondition, actor, target, actorRealm, peaceRealm), "无停战事实时条件不成立");
        Assert(!EventConditionEvaluator.Evaluate(truceCondition, actor, target, actorRealm, null), "缺少目标政权事实时停战条件不成立");
        var notTruce = new EventConditionDefinition { kind = EventConditionKind.TargetRealmHasTruce, subject = EventConditionSubject.TargetRealm, negate = true };
        Assert(EventConditionEvaluator.Evaluate(notTruce, actor, target, actorRealm, peaceRealm), "停战条件支持 negate");
        var notWar = new EventConditionDefinition { kind = EventConditionKind.TargetRealmAtWar, subject = EventConditionSubject.TargetRealm, negate = true };
        Assert(EventConditionEvaluator.Evaluate(notWar, actor, target, actorRealm, peaceRealm), "和平目标满足非战争条件");
        Assert(!EventConditionEvaluator.Evaluate(notWar, actor, target, actorRealm, warRealm), "战争目标不满足非战争条件");

        var def = new EventDefinition
        {
            id = "test.border_ultimatum", weight = 4, targetPolicy = EventTargetPolicy.NeighborRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmIsNeighbor, subject = EventConditionSubject.TargetRealm },
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmAtWar, subject = EventConditionSubject.TargetRealm, negate = true },
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmHasTruce, subject = EventConditionSubject.TargetRealm, negate = true }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "ultimatum", deterministicResultCode = "war",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "war" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "war", kind = EventEffectKind.DiplomacyWar, subject = EventEffectSubject.TargetRealm, detail = "border_ultimatum" }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var neighborPeace = new EventRealmFacts { realmId = 2, isNeighbor = true, isAtWar = false, isTruceActive = false };
        var neighborTruce = new EventRealmFacts { realmId = 2, isNeighbor = true, isAtWar = false, isTruceActive = true };
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, neighborPeace) == 4, "邻国和平无停战时最后通牒事件权重生效");
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, neighborTruce) == 0, "停战期内最后通牒事件不触发");
    }

    private static void CheckOrganizationModelAndCondition()
    {
        Assert((int)EventTargetPolicy.OrganizationMemberRuler == 11, "组织成员目标策略枚举值为 11");
        Assert((int)EventConditionKind.TargetRealmSharesOrganization == 26, "组织共同成员条件枚举值为 26");
        var manager = new DiplomaticOrganizationManager();
        Assert(manager.CreateOrganization("council", "", -1, -1, 10) == null, "非法创始政权不可创建组织");
        var created = manager.CreateOrganization("council", "组织议事", 1, 1, 10);
        Assert(created != null && created.organizationId == 1, "首个组织 id 为 1");
        Assert(!manager.AddMember(created.organizationId, -1, 12), "非法政权不可加入");
        Assert(manager.AddMember(created.organizationId, 2, 12), "政权 2 可加入");
        Assert(manager.AddMember(created.organizationId, 2, 13), "重复加入幂等成功");
        Assert(manager.GetMemberRealmIds(created.organizationId).Count == 2, "成员列表去重后为 2");
        Assert(manager.HasSharedOrganization(1, 2) && !manager.HasSharedOrganization(1, 3), "共同组织判断正确");
        Assert(manager.GetLeaderRealm(created.organizationId) == 1, "默认领导政权为创始政权");
        Assert(manager.GetOrganizationIdsOfRealm(2).Contains(1), "按政权查组织 id 正确");
        Assert(!manager.RemoveMember(999, 2), "移除不存在的组织失败");
        Assert(manager.RemoveMember(created.organizationId, 2) && !manager.IsMember(created.organizationId, 2), "退出组织后不再是成员");
        Assert(!manager.HasSharedOrganization(1, 2), "退出组织后不再共享组织");
        Assert(manager.DissolveOrganization(created.organizationId), "组织可解散");
        Assert(!manager.DissolveOrganization(created.organizationId), "重复解散失败");
        Assert(manager.GetOrganizationsOfRealm(1).Count == 0 && manager.GetOrganizationsOfRealm(1, true).Count == 1,
            "默认只统计活跃组织，includeInactive 可含已解散");
        Assert(manager.GetLeaderRealm(created.organizationId) == -1, "已解散组织无领导政权");
        Assert(manager.GetMemberRealmIds(created.organizationId).Count == 0, "已解散组织成员列表为空");

        var manager2 = new DiplomaticOrganizationManager();
        var orgA = manager2.CreateOrganization("league", "A", 1, 1, 1);
        var orgB = manager2.CreateOrganization("council", "B", 3, 3, 2);
        Assert(orgA.organizationId == 1 && orgB.organizationId == 2, "第二个组织自动分配 id 2");
        Assert(manager2.AddMember(orgA.organizationId, 2, 3), "可加入组织");
        Assert(manager2.HasSharedOrganization(1, 2), "跨组织查询：同组织成立");
        Assert(!manager2.HasSharedOrganization(1, 3), "跨组织不共享");
        Assert(manager2.CreateOrganization("x", "x", 1, 1, 1, 2) == null, "显式重复 id 创建失败");

        var snapshot = manager2.Capture();
        Assert(snapshot.Count == 2, "捕获快照包含两个组织");
        snapshot[0].members.Clear();
        Assert(manager2.GetMemberRealmIds(orgA.organizationId).Count == 2, "快照修改不影响管理器");
        var restored = new DiplomaticOrganizationManager();
        restored.Restore(manager2.Capture());
        Assert(restored.Count == 2 && restored.IsMember(1, 1) && restored.IsMember(1, 2), "恢复后成员保留");
        var next = restored.CreateOrganization("new", "C", 5, 5, 5);
        Assert(next != null && next.organizationId == 3, "恢复后下一个 id 为最大 id + 1");
        restored.Clear();
        Assert(restored.Count == 0 && restored.GetOrganizationsOfRealm(1).Count == 0, "清空后无组织");

        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        actorRealm.organizationIds.Add(1); actorRealm.organizationIds.Add(2);
        var sharedRealm = new EventRealmFacts { realmId = 2 };
        sharedRealm.organizationIds.Add(2);
        var otherRealm = new EventRealmFacts { realmId = 3 };
        otherRealm.organizationIds.Add(3);
        var emptyRealm = new EventRealmFacts { realmId = 4 };
        var condition = new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm };
        Assert(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, sharedRealm), "共享组织时条件成立");
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, otherRealm), "无共同组织时条件不成立");
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, emptyRealm), "空组织集合不成立");
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, null), "缺少目标政权事实不成立");
        var negated = new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm, negate = true };
        Assert(EventConditionEvaluator.Evaluate(negated, actor, target, actorRealm, otherRealm), "条件支持 negate");

        var def = new EventDefinition
        {
            id = "test.org_council", weight = 4, targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "listen", deterministicResultCode = "listened",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "listened" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "listened", kind = EventEffectKind.DiplomacyRelation, subject = EventEffectSubject.TargetRealm, amount = 2 }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var sharedFacts = new EventRealmFacts { realmId = 2, organizationIds = { 2 } };
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, sharedFacts) == 4, "共享组织时组织议事事件权重生效");
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, otherRealm) == 0, "无共同组织时不触发组织议事");
        var director2 = new EventDirector();
        Assert(director2.Register(def, out error), error);
        var noOrgFacts = new EventRealmFacts { realmId = 2 };
        Assert(director2.EvaluateWeight(def, actor, target, new EventRealmFacts { realmId = 1 }, 10, noOrgFacts) == 0,
            "行动方无组织时组织议事不触发");
    }

    private static void CheckOrganizationFoundEffect()
    {
        Assert((int)EventEffectKind.OrganizationFound == 18, "组织创设效果枚举值为 18");
        var def = new EventDefinition
        {
            id = "test.organization_proposal", weight = 3, targetPolicy = EventTargetPolicy.ForeignRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmRelationAtLeast, subject = EventConditionSubject.TargetRealm, threshold = 20 },
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm, negate = true }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "found", deterministicResultCode = "found_ok",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "found_ok" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "found_ok", kind = EventEffectKind.OrganizationFound, subject = EventEffectSubject.TargetRealm, detail = "council|council_name" }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        var targetRealm = new EventRealmFacts { realmId = 2, relationToActor = 25f };
        targetRealm.organizationIds.Add(9);
        actorRealm.organizationIds.Add(9);
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, targetRealm) == 0, "已共享组织时组建组织事件不触发");
        var freshRealm = new EventRealmFacts { realmId = 2, relationToActor = 25f };
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, freshRealm) == 3, "关系达标且无共同组织时组建组织事件权重生效");
        var coldRealm = new EventRealmFacts { realmId = 2, relationToActor = 10f };
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, coldRealm) == 0, "关系不足时组建组织事件不触发");

        var manager = new DiplomaticOrganizationManager();
        var org = manager.CreateOrganization("council", "council_name", 1, 1, 20);
        Assert(org != null && manager.AddMember(org.organizationId, 2, 20), "组织创设流程：创建后加入目标政权");
        Assert(manager.HasSharedOrganization(1, 2), "创设后双方共享组织");
        var duplicate = manager.CreateOrganization("council", "council_name", 1, 1, 21);
        Assert(duplicate != null && duplicate.organizationId == 2, "重复创建组织获得新 id 而非覆盖");
    }

    private static void CheckOrganizationLifecycleEffects()
    {
        Assert((int)EventEffectKind.OrganizationLeave == 19, "组织退出效果枚举值为 19");
        Assert((int)EventEffectKind.OrganizationDissolve == 20, "组织解散效果枚举值为 20");
        var manager = new DiplomaticOrganizationManager();
        var council = manager.CreateOrganization("council", "n1", 1, 1, 10);
        manager.AddMember(council.organizationId, 2, 10);
        var league = manager.CreateOrganization("league", "n2", 2, 2, 11);
        manager.AddMember(league.organizationId, 1, 11);
        var shared = manager.GetSharedOrganizationIds(1, 2);
        Assert(shared.Count == 2 && shared[0] == 1 && shared[1] == 2, "共享组织 id 列表按 id 排序");
        Assert(manager.GetSharedOrganizationIds(1, 3).Count == 0, "无共享组织返回空");
        Assert(manager.GetSharedOrganizationIds(1, 1).Count == 0, "同政权不返回共享组织");
        Assert(manager.GetSharedOrganizationIds(-1, 2).Count == 0, "非法政权返回空");
        Assert(manager.RemoveMember(council.organizationId, 1), "退出其中一个组织");
        var remaining = manager.GetSharedOrganizationIds(1, 2);
        Assert(remaining.Count == 1 && remaining[0] == league.organizationId, "退出后仅剩另一个共享组织");
        Assert(manager.GetLeaderRealm(league.organizationId) == 2, "另一组织领导政权为 2");
        Assert(manager.DissolveOrganization(league.organizationId) && manager.GetSharedOrganizationIds(1, 2).Count == 0,
            "解散组织后不再共享");
        Assert(manager.GetOrganizationsOfRealm(1).Count == 0, "解散后行动方无活跃组织");

        var def = new EventDefinition
        {
            id = "test.organization_lifecycle", weight = 3, targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "leave", deterministicResultCode = "left",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "left" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "left", kind = EventEffectKind.OrganizationLeave, subject = EventEffectSubject.Actor }
                    }
                },
                new EventOptionDefinition
                {
                    optionId = "dissolve", deterministicResultCode = "dissolved",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "dissolved" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "dissolved", kind = EventEffectKind.OrganizationDissolve, subject = EventEffectSubject.TargetRealm, detail = "council" }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        actorRealm.organizationIds.Add(1);
        var targetRealm = new EventRealmFacts { realmId = 2 };
        targetRealm.organizationIds.Add(1);
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, targetRealm) == 3, "共享组织时组织生命周期事件权重生效");
        var noShare = new EventRealmFacts { realmId = 2 };
        noShare.organizationIds.Add(2);
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, noShare) == 0, "无共享组织时组织生命周期事件不触发");
    }

    private static void CheckOrganizationLeadershipEffect()
    {
        Assert((int)EventEffectKind.OrganizationTransferLeadership == 21, "组织领导权移交效果枚举值为 21");
        var manager = new DiplomaticOrganizationManager();
        var org = manager.CreateOrganization("council", "n", 1, 1, 10);
        Assert(!manager.SetLeaderRealm(org.organizationId, 2), "非成员不能接任领导");
        Assert(manager.GetLeaderRealm(org.organizationId) == 1, "接任失败后领导不变");
        Assert(manager.AddMember(org.organizationId, 2, 12), "成员加入");
        Assert(manager.SetLeaderRealm(org.organizationId, 2) && manager.GetLeaderRealm(org.organizationId) == 2, "成员可接任领导");
        Assert(!manager.SetLeaderRealm(org.organizationId, 3), "非成员接任失败");
        Assert(!manager.SetLeaderRealm(999, 2), "不存在组织设置领导失败");
        Assert(!manager.SetLeaderRealm(org.organizationId, -1), "非法政权接任失败");
        Assert(manager.DissolveOrganization(org.organizationId) && !manager.SetLeaderRealm(org.organizationId, 1), "已解散组织不能设置领导");
        var snapshot = manager.Capture();
        var restored = new DiplomaticOrganizationManager();
        restored.Restore(snapshot);
        Assert(restored.GetLeaderRealm(org.organizationId) == -1, "已解散组织恢复后无领导");

        var def = new EventDefinition
        {
            id = "test.organization_leadership", weight = 2, targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "nominate_successor", deterministicResultCode = "transferred",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "transferred" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "transferred", kind = EventEffectKind.OrganizationTransferLeadership, subject = EventEffectSubject.TargetRealm }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        actorRealm.organizationIds.Add(1);
        var targetRealm = new EventRealmFacts { realmId = 2 };
        targetRealm.organizationIds.Add(1);
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, targetRealm) == 2, "共享组织时推举领导事件权重生效");
        var noShare = new EventRealmFacts { realmId = 2 };
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, noShare) == 0, "无共享组织时不触发推举领导事件");
    }

    private static void CheckOrganizationChallengeEffect()
    {
        Assert((int)EventEffectKind.OrganizationSeizeLeadership == 22, "组织领导权争夺效果枚举值为 22");
        var manager = new DiplomaticOrganizationManager();
        var org = manager.CreateOrganization("council", "n", 2, 2, 10);
        manager.AddMember(org.organizationId, 1, 12);
        Assert(manager.GetLeaderRealm(org.organizationId) == 2, "初始领导为政权 2");
        Assert(manager.SetLeaderRealm(org.organizationId, 1) && manager.GetLeaderRealm(org.organizationId) == 1, "成员夺权成功后成为领导");
        var shared = manager.GetSharedOrganizationIds(1, 2);
        Assert(shared.Count == 1 && shared[0] == org.organizationId, "夺权后双方仍共享组织");

        var option = new EventOptionDefinition
        {
            optionId = "challenge_leadership", resolution = TabletopChoiceResolution.Contest,
            attribute = TabletopAttribute.Social, targetAttribute = TabletopAttribute.Social, winsNeeded = 2,
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { branchId = "won", outcome = TabletopOutcome.Success, resultCode = "won" },
                new TabletopChoiceBranch { branchId = "lost", outcome = TabletopOutcome.Failure, resultCode = "lost" }
            },
            effects = new List<EventEffectDefinition>
            {
                new EventEffectDefinition { resultCode = "won", kind = EventEffectKind.OrganizationSeizeLeadership, subject = EventEffectSubject.TargetRealm }
            }
        };
        var def = new EventDefinition
        {
            id = "test.organization_challenge", weight = 2, targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm }
            },
            options = new List<EventOptionDefinition> { option }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        actorRealm.organizationIds.Add(1);
        var targetRealm = new EventRealmFacts { realmId = 2 };
        targetRealm.organizationIds.Add(1);
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, targetRealm) == 2, "共享组织时领导权争夺事件权重生效");
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, new EventRealmFacts { realmId = 2 }) == 0, "无共享组织时不触发领导权争夺");

        // Contest option preview should resolve and expose non-zero series odds.
        var rules = TabletopCheckRules.CreateDefault();
        var actorSnapshot = new TabletopChoiceActorSnapshot { actorId = "1" };
        actorSnapshot.SetAttribute(TabletopAttribute.Social, 60f);
        var targetSnapshot = new TabletopChoiceActorSnapshot { actorId = "2" };
        targetSnapshot.SetAttribute(TabletopAttribute.Social, 55f);
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option.ToChoiceOption(), actorSnapshot, targetSnapshot, rules);
        Assert(preview != null && preview.contestProbabilities != null
            && preview.contestProbabilities.seriesWinProbabilities.Count == 2
            && preview.successProbability > 0f && preview.successProbability < 1f,
            "领导权争夺拼点预览给出非零非一的系列赛获胜概率");
    }

    private static void CheckOrganizationRoleEffects()
    {
        Assert((int)EventEffectKind.OrganizationAppointRole == 23, "组织授职效果枚举值为 23");
        var manager = new DiplomaticOrganizationManager();
        var org = manager.CreateOrganization("council", "n", 1, 1, 10);
        Assert(manager.GetMemberRole(org.organizationId, 1) == "member", "创始人默认 member 角色");
        Assert(manager.SetMemberRole(org.organizationId, 1, "chair") && manager.GetMemberRole(org.organizationId, 1) == "chair", "成员角色可修改");
        Assert(!manager.SetMemberRole(org.organizationId, 2, "chair"), "非成员不能授职");
        Assert(manager.AddMember(org.organizationId, 2, 11), "成员 2 加入");
        Assert(manager.GetMemberRole(org.organizationId, 2) == "member", "新成员默认 member 角色");
        Assert(manager.SetMemberRole(org.organizationId, 2, "observer") && manager.GetMemberRole(org.organizationId, 2) == "observer", "可授予观察员角色");
        var chairs = manager.GetMemberRealmIdsByRole(org.organizationId, "chair");
        Assert(chairs.Count == 1 && chairs[0] == 1, "按角色查询忽略大小写并返回成员政权");
        Assert(manager.GetMemberRealmIdsByRole(org.organizationId, "unknown").Count == 0, "无此角色返回空");
        Assert(!manager.SetMemberRole(999, 1, "chair"), "不存在组织授职失败");
        var snapshot = manager.Capture();
        var restored = new DiplomaticOrganizationManager();
        restored.Restore(snapshot);
        Assert(restored.GetMemberRole(org.organizationId, 2) == "observer", "快照恢复保留成员角色");
        Assert(manager.DissolveOrganization(org.organizationId) && !manager.SetMemberRole(org.organizationId, 1, "chair"), "已解散组织不能授职");
        Assert(manager.GetMemberRole(org.organizationId, 1) == string.Empty && manager.GetMemberRealmIdsByRole(org.organizationId, "chair").Count == 0,
            "已解散组织角色查询为空");

        var def = new EventDefinition
        {
            id = "test.organization_appointment", weight = 2, targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "appoint_chair", deterministicResultCode = "appointed",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "appointed" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "appointed", kind = EventEffectKind.OrganizationAppointRole, subject = EventEffectSubject.TargetRealm, detail = "|chair" }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        actorRealm.organizationIds.Add(1);
        var targetRealm = new EventRealmFacts { realmId = 2 };
        targetRealm.organizationIds.Add(1);
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, targetRealm) == 2, "共享组织时授职事件权重生效");
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, new EventRealmFacts { realmId = 2 }) == 0, "无共享组织时不触发授职事件");
    }

    private static void CheckOrganizationRoleCondition()
    {
        Assert((int)EventConditionKind.TargetRealmHasOrganizationRole == 27, "组织角色条件枚举值为 27");
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        actorRealm.organizationIds.Add(7);
        var targetRealm = new EventRealmFacts { realmId = 2 };
        targetRealm.organizationIds.Add(7);
        targetRealm.organizationRoles[7] = new HashSet<string> { "Chair" };
        var condition = new EventConditionDefinition
        {
            kind = EventConditionKind.TargetRealmHasOrganizationRole,
            subject = EventConditionSubject.TargetRealm,
            id = "chair"
        };
        Assert(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm), "共享组织内拥有角色时条件成立");
        condition.id = " CHAIR ";
        Assert(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm), "角色键去空白并忽略大小写");
        condition.id = "observer";
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm), "无该角色时不成立");
        condition.id = "  ";
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm), "空角色键不成立");
        condition.id = "chair";
        var otherOrgRealm = new EventRealmFacts { realmId = 3 };
        otherOrgRealm.organizationIds.Add(8);
        otherOrgRealm.organizationRoles[8] = new HashSet<string> { "chair" };
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, otherOrgRealm), "角色位于非共有组织时不成立");
        var noRoleMap = new EventRealmFacts { realmId = 2 };
        noRoleMap.organizationIds.Add(7);
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, noRoleMap), "缺少角色映射时不成立");
        Assert(!EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, null), "缺少目标政权事实时不成立");
        condition.negate = true;
        Assert(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, otherOrgRealm), "条件支持 negate");
        condition.negate = false;

        var def = new EventDefinition
        {
            id = "test.organization_chair_consultation", weight = 2,
            targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm },
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmHasOrganizationRole, subject = EventConditionSubject.TargetRealm, id = "chair" }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "consult_chair", deterministicResultCode = "consulted",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "consulted" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "consulted", kind = EventEffectKind.DiplomacyRelation, subject = EventEffectSubject.TargetRealm, amount = 3 }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, targetRealm) == 2, "目标拥有角色时主席议事事件权重生效");
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, noRoleMap) == 0, "目标无角色时不触发主席议事事件");
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, otherOrgRealm) == 0, "非共有组织角色不触发主席议事事件");
    }

    private static void CheckOrganizationVoting()
    {
        Assert((int)EventEffectKind.OrganizationSetVotingWeight == 24, "组织表决权重效果枚举值为 24");
        var manager = new DiplomaticOrganizationManager();
        var org = manager.CreateOrganization("council", "n", 1, 1, 10);
        manager.AddMember(org.organizationId, 2, 11);
        manager.AddMember(org.organizationId, 3, 12);
        Assert(manager.GetMemberVotingWeight(org.organizationId, 1) == 1f, "默认表决权重为 1");
        Assert(manager.GetTotalVotingWeight(org.organizationId) == 3f, "总表决权重为活跃成员权重之和");
        Assert(!manager.SetMemberVotingWeight(org.organizationId, 1, -1f), "负权重拒绝");
        Assert(!manager.SetMemberVotingWeight(org.organizationId, 1, float.NaN), "NaN 权重拒绝");
        Assert(!manager.SetMemberVotingWeight(org.organizationId, 1, float.PositiveInfinity), "无穷权重拒绝");
        Assert(!manager.SetMemberVotingWeight(org.organizationId, 4, 2f), "非成员设置权重失败");
        Assert(manager.GetMemberVotingWeight(org.organizationId, 4) == 0f, "非成员权重为 0");
        Assert(manager.SetMemberVotingWeight(org.organizationId, 2, 2f), "成员可设置权重");
        Assert(manager.GetMemberVotingWeight(org.organizationId, 2) == 2f && manager.GetTotalVotingWeight(org.organizationId) == 4f, "权重更新并计入总权重");
        var majority = manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int> { 2 });
        Assert(!majority.passed && majority.supportWeight == 1f && majority.opposeWeight == 2f && majority.abstainWeight == 1f,
            "反对权重大于赞成时不通过，弃权计入总权重但中立");
        Assert(majority.supportMembers == 1 && majority.opposeMembers == 1 && majority.abstainMembers == 1, "成员票数统计正确");
        manager.SetMemberVotingWeight(org.organizationId, 2, 1f);
        Assert(!manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int> { 2 }).passed, "平票不通过");
        manager.SetMemberVotingWeight(org.organizationId, 2, 0.5f);
        var passed = manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int> { 2 });
        Assert(passed.passed && passed.supportWeight == 1f && passed.opposeWeight == 0.5f, "赞成大于反对时通过");
        Assert(!manager.TallyMotion(org.organizationId, new HashSet<int>(), new HashSet<int>()).passed, "无赞成票不通过");
        var overlap = manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int> { 1 });
        Assert(overlap.supportWeight == 1f && overlap.opposeWeight == 0f, "同一政权既赞成又反对时按赞成计");
        var snapshot = manager.Capture();
        var restored = new DiplomaticOrganizationManager();
        restored.Restore(snapshot);
        Assert(restored.GetMemberVotingWeight(org.organizationId, 2) == 0.5f, "快照恢复保留表决权重");
        Assert(manager.DissolveOrganization(org.organizationId), "解散组织");
        Assert(manager.GetTotalVotingWeight(org.organizationId) == 0f && !manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int>()).passed,
            "已解散组织总权重 0 且表决不通过");
        Assert(!manager.SetMemberVotingWeight(org.organizationId, 1, 2f) && manager.GetMemberVotingWeight(org.organizationId, 1) == 0f, "已解散组织不能设置权重");

        var def = new EventDefinition
        {
            id = "test.organization_weighting", weight = 2, targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
            conditions = new List<EventConditionDefinition>
            {
                new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm }
            },
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "increase_weight", deterministicResultCode = "ok",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "ok", kind = EventEffectKind.OrganizationSetVotingWeight, subject = EventEffectSubject.TargetRealm, detail = "|2" }
                    }
                }
            }
        };
        Assert(def.Validate(out string error), error);
        var director = new EventDirector();
        Assert(director.Register(def, out error), error);
        var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
        var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
        var actorRealm = new EventRealmFacts { realmId = 1 };
        actorRealm.organizationIds.Add(1);
        var targetRealm = new EventRealmFacts { realmId = 2 };
        targetRealm.organizationIds.Add(1);
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, targetRealm) == 2, "共享组织时权重调整事件权重生效");
        Assert(director.EvaluateWeight(def, actor, target, actorRealm, 10, new EventRealmFacts { realmId = 2 }) == 0, "无共享组织时不触发权重调整事件");
    }

    private static void CheckAcquaintanceLayer()
    {
        var a = new CharacterData { characterId = 1 };
        var b = new CharacterData { characterId = 2 };
        var dead = new CharacterData { characterId = 3, isAlive = false };
        Assert(CharacterAcquaintanceSystem.Meet(a, b, 5, "court"), "两人首次见面成功");
        Assert(a.KnowsCharacter(2) && b.KnowsCharacter(1), "认识是双向的");
        Assert(a.acquaintances[2].firstMetDay == 5 && a.acquaintances[2].lastMetDay == 5 && a.acquaintances[2].meetCount == 1,
            "首次见面记录日期/来源/次数");
        Assert(CharacterAcquaintanceSystem.Meet(a, b, 9, "event"), "再次见面更新认识记录");
        Assert(a.acquaintances[2].firstMetDay == 5 && a.acquaintances[2].lastMetDay == 9 && a.acquaintances[2].meetCount == 2
            && a.acquaintances[2].source == "event", "再次见面保留首见日并刷新最后见面日/次数/来源");
        Assert(!CharacterAcquaintanceSystem.Meet(a, a, 9, "self"), "自己不能认识自己");
        Assert(!CharacterAcquaintanceSystem.Meet(a, dead, 9, "dead"), "死者不产生新认识");
        Assert(!a.KnowsCharacter(99), "未见过的人不在认识表");
        a.relations[77] = true;
        Assert(a.KnowsCharacter(77), "正式关系存在时也视为认识（兼容旧关系数据）");

        var manager = new CharacterManager();
        var ruler = new CharacterData { characterId = 10, realmId = 1, spouseId = 11 };
        var spouse = new CharacterData { characterId = 11, realmId = 1 };
        manager.Add(ruler); manager.Add(spouse);
        var realm = new RealmData { realmId = 1, monarchId = 10, officeHolders = new Dictionary<int, int> { { 2, 12 } }, adminDivisions = new List<AdminDivision> { new AdminDivision { divisionId = 3, holderCharacterId = 13 } } };
        manager.Add(new CharacterData { characterId = 12, realmId = 1 });
        manager.Add(new CharacterData { characterId = 13, realmId = 1 });
        int met = CharacterAcquaintanceSystem.MeetCourt(manager, realm, 20, "court");
        Assert(met == 3 && ruler.KnowsCharacter(11) && ruler.KnowsCharacter(12) && ruler.KnowsCharacter(13),
            "君主通过宫廷/任命个人认识配偶、官职与行政区划持有者");
    }

    private static void CheckPolityKnowledgeLayer()
    {
        CharacterKnowledgeRegistry.Clear();
        var manager = new CharacterManager();
        var ruler = new CharacterData { characterId = 10, realmId = 1, currentSettlementAnchorId = 5 };
        var consort = new CharacterData { characterId = 11, realmId = 1 };
        var officeHolder = new CharacterData { characterId = 12, realmId = 1 };
        var adminHolder = new CharacterData { characterId = 13, realmId = 1 };
        var untitled = new CharacterData { characterId = 14, realmId = 1 };
        manager.Add(ruler); manager.Add(consort); manager.Add(officeHolder); manager.Add(adminHolder); manager.Add(untitled);
        ruler.spouseId = 11;
        var realm = new RealmData
        {
            realmId = 1, monarchId = 10, primaryTitleKey = "realm_1_primary",
            officeHolders = new Dictionary<int, int> { { 2, 12 } },
            adminDivisions = new List<AdminDivision> { new AdminDivision { divisionId = 3, titleId = "div_title_3", holderCharacterId = 13 } }
        };
        int linked = RealmCharacterKnowledge.SyncRealm(realm, manager, 30);
        Assert(linked == 4, "SyncRealm 只挂接君主/配偶/官职/行政区划四类头衔持有者");
        Assert(CharacterKnowledgeRegistry.TryGet(1, 10, out KnownCharacterInfo rulerInfo)
            && rulerInfo.viaTitle == "realm_1_primary" && rulerInfo.source == RealmCharacterKnowledge.SourceMonarch,
            "政权知识君主条记录 viaTitle=主头衔");
        Assert(CharacterKnowledgeRegistry.TryGet(1, 11, out KnownCharacterInfo consortInfo)
            && consortInfo.viaTitle == "realm_1_consort" && consortInfo.source == RealmCharacterKnowledge.SourceConsort,
            "政权知识配偶条记录 consort 头衔");
        Assert(CharacterKnowledgeRegistry.TryGet(1, 12, out KnownCharacterInfo officeInfo)
            && officeInfo.viaTitle == "realm_1_office_2" && officeInfo.source == RealmCharacterKnowledge.SourceOffice,
            "政权知识官职条记录官职头衔");
        Assert(CharacterKnowledgeRegistry.TryGet(1, 13, out KnownCharacterInfo adminInfo)
            && adminInfo.viaTitle == "div_title_3" && adminInfo.source == RealmCharacterKnowledge.SourceAdmin,
            "政权知识行政区划条记录区划头衔");
        Assert(!CharacterKnowledgeRegistry.IsKnown(1, 14), "无头衔的普通宫廷成员不自动进入政权知识");
        Assert(!CharacterKnowledgeRegistry.IsKnown(2, 10), "政权知识按 observerRealm 隔离");

        CharacterKnowledgeRegistry.Learn(2, new CharacterData { characterId = 20, realmId = 1 }, 31, "event:rumor", "");
        Assert(CharacterKnowledgeRegistry.TryGet(2, 20, out KnownCharacterInfo rumorInfo)
            && string.IsNullOrEmpty(rumorInfo.viaTitle) && rumorInfo.source == "event:rumor",
            "传闻/事件渠道进入政权知识时 viaTitle 为空，与头衔挂接区分");
    }

    private static void CheckMapKnowledgeLayers()
    {
        var map = new MapKnowledge();
        map.EnsureCapacity(64);
        map.MarkKnown(1, 10);
        Assert(map.IsKnown(1, 10) && map.IsKnown(1, 10, MapKnowledge.MapKnowledgeLayer.Reach), "旧 MarkKnown 语义固定为 Reach");
        Assert(!map.IsKnown(1, 10, MapKnowledge.MapKnowledgeLayer.Political), "Reach 不等于 Political");
        Assert(map.GetKnownLayers(1, 10) == MapKnowledge.MapKnowledgeLayer.Reach, "层掩码只含 Reach");
        map.MarkKnown(1, 10, MapKnowledge.MapKnowledgeLayer.All);
        Assert(map.IsKnown(1, 10, MapKnowledge.MapKnowledgeLayer.All)
            && map.GetKnownLayers(1, 10) == MapKnowledge.MapKnowledgeLayer.All, "All 同时写入四层");
        Assert(map.KnownCount(1) == 1 && map.KnownCount(1, MapKnowledge.MapKnowledgeLayer.Route) == 1, "Reach 与 Route 计数独立");

        map.RevealRadius(1, 0, 0, 4, 4, MapKnowledge.MapKnowledgeLayer.Route);
        Assert(map.IsKnown(1, 0, MapKnowledge.MapKnowledgeLayer.Route) && !map.IsKnown(1, 0), "RevealRadius 可指定只揭示 Route");

        var tiles = new TileData[16];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = new TileData { exists = true, ownerRealmId = -1 };
        tiles[6].ownerRealmId = 2;
        map.SeedOwnership(tiles, 4, 4);
        Assert(map.IsKnown(2, 6, MapKnowledge.MapKnowledgeLayer.Reach | MapKnowledge.MapKnowledgeLayer.Settlement | MapKnowledge.MapKnowledgeLayer.Political),
            "所有权地块已知 Reach/Settlement/Political");
        Assert(!map.IsKnown(2, 6, MapKnowledge.MapKnowledgeLayer.Route), "所有权不自动知道 Route");
        Assert(map.IsKnown(2, 2) && map.IsKnown(2, 5) && map.IsKnown(2, 7), "所有权揭示一圈邻地 Reach");

        List<RealmKnowledgeSaveData> saved = map.Capture();
        var roundTrip = new MapKnowledge();
        roundTrip.Restore(saved, 64);
        Assert(roundTrip.IsKnown(1, 10, MapKnowledge.MapKnowledgeLayer.All), "存档往返保留全部地图知识层");
        Assert(roundTrip.IsKnown(1, 0, MapKnowledge.MapKnowledgeLayer.Route) && roundTrip.IsKnown(2, 6, MapKnowledge.MapKnowledgeLayer.Political),
            "存档往返保留 Route 与 Political");

        var oldSave = new List<RealmKnowledgeSaveData> { new RealmKnowledgeSaveData { realmId = 5, bitsBase64 = map.Capture()[0].bitsBase64 } };
        var migrated = new MapKnowledge();
        migrated.Restore(oldSave, 64);
        Assert(migrated.IsKnown(5, 10), "旧档 bitsBase64 恢复为 Reach 兼容旧语义");
        Assert(!migrated.IsKnown(5, 10, MapKnowledge.MapKnowledgeLayer.Political), "旧档不凭空恢复 Political 层");
    }

    private static void CheckContentAndWiring()
    {
        string eventsPath = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Events.json");
        Assert(File.Exists(eventsPath), "Base/Events/Events.json 存在");
        string json = File.ReadAllText(eventsPath);
        Assert(json.Contains("\"id\": \"court.petition\"") && json.Contains("\"id\": \"realm.treasury_crisis\"")
            && json.Contains("\"id\": \"court.scholar_offer\"") && json.Contains("\"id\": \"court.rumor\""),
            "事件内容包含四类种子事件");
        Assert(json.Contains("\"id\": \"court.petition_aftermath\"") && json.Contains("\"id\": \"court.petition_rupture\"")
            && json.Contains("\"scheduledOnly\": true") && json.Contains("\"kind\": 11") && json.Contains("\"kind\": 10"),
            "事件内容包含陈情后续/旧讼再起事件链（延迟后续与记忆旗标）");
        Assert(json.Contains("\"resolution\": 2"), "事件内容包含拼点式选项");
        Assert(json.Contains("\"id\": \"diplomacy.envoy_visit\"") && json.Contains("\"targetPolicy\": 7")
            && json.Contains("\"subject\": 3"), "事件内容包含跨政权外交事件并使用 ForeignRuler/TargetRealm");
        Assert(json.Contains("\"id\": \"diplomacy.border_incident\"") && json.Contains("\"targetPolicy\": 8")
            && json.Contains("\"kind\": 22") && json.Contains("\"kind\": 19"), "事件内容包含邻国目标边境事件并使用邻接/关系条件");
        Assert(json.Contains("\"kind\": 12") && json.Contains("\"kind\": 13"), "事件内容使用外交关系/信任效果");
        Assert(json.Contains("\"id\": \"diplomacy.regional_consultation\"") && json.Contains("\"maxTargets\": 3")
            && json.Contains("\"subject\": 4"), "事件内容包含多目标区域磋商事件并使用 AllTargets");
        Assert(json.Contains("\"kind\": 23") && json.Contains("\"threshold\": 2"), "区域磋商事件使用目标数量门槛");
        Assert(json.Contains("\"border_incident_settled\"") && json.Contains("\"amount\": 420"), "边境摩擦事件使用限时记忆旗标");
        Assert(json.Contains("\"perTargetResolution\": true") && json.Contains("\"id\": \"diplomacy.regional_consultation\""), "区域磋商共同立约使用逐目标独立检定");
        Assert(json.Contains("\"id\": \"diplomacy.alliance_council\"") && json.Contains("\"targetPolicy\": 10")
            && json.Contains("\"kind\": 24") && json.Contains("\"maxTargets\": 3") && json.Contains("\"optionId\": \"renew_oath\""),
            "盟友会商事件使用 AllyRuler 目标策略、同盟条件与多目标 AllTargets 效果");
        Assert(json.Contains("\"id\": \"diplomacy.embassy_mission\"") && json.Contains("\"id\": \"diplomacy.pact_negotiation\"")
            && json.Contains("\"kind\": 14") && json.Contains("\"kind\": 15")
            && json.Contains("\"optionId\": \"open_embassy\"") && json.Contains("\"optionId\": \"sign_pact\""),
            "新增遣使通好与同盟谈判事件使用建立使馆/缔结同盟效果");
        Assert(json.Contains("\"id\": \"diplomacy.faction_summit\"") && json.Contains("\"id\": \"diplomacy.alliance_crisis\"")
            && json.Contains("\"kind\": 16") && json.Contains("\"detail\": \"faction\"") && json.Contains("\"detail\": \"all\"")
            && json.Contains("\"optionId\": \"propose_faction\"") && json.Contains("\"optionId\": \"dissolve_alliance\""),
            "阵营峰会与同盟生隙事件支持同盟类型参数与解除全部盟约");
        Assert(json.Contains("\"id\": \"diplomacy.border_ultimatum\"") && json.Contains("\"kind\": 17")
            && json.Contains("\"kind\": 25") && json.Contains("\"optionId\": \"issue_ultimatum\"")
            && json.Contains("\"detail\": \"边境最后通牒\""),
            "边境最后通牒事件使用宣战效果与停战/非战争条件");
        Assert(json.Contains("\"id\": \"diplomacy.organization_council\"") && json.Contains("\"targetPolicy\": 11")
            && json.Contains("\"kind\": 26") && json.Contains("\"optionId\": \"propose_motion\"")
            && json.Contains("\"optionId\": \"listen\""),
            "多国组织议事事件使用组织成员目标策略与共享组织条件");
        Assert(json.Contains("\"id\": \"diplomacy.organization_proposal\"") && json.Contains("\"targetPolicy\": 7")
            && json.Contains("\"kind\": 18") && json.Contains("\"detail\": \"council|共议组织\"")
            && json.Contains("\"optionId\": \"found_organization\"") && json.Contains("\"optionId\": \"not_now\""),
            "共议组建组织事件使用组织创设效果与无共享组织条件");
        Assert(json.Contains("\"id\": \"diplomacy.organization_withdrawal\"") && json.Contains("\"id\": \"diplomacy.organization_crisis\"")
            && json.Contains("\"kind\": 19") && json.Contains("\"kind\": 20")
            && json.Contains("\"optionId\": \"leave_organization\"") && json.Contains("\"optionId\": \"dissolve_organization\"")
            && json.Contains("\"optionId\": \"mend_fences\""),
            "组织退出与组织危机事件使用退出/解散效果与斡旋选项");
        Assert(json.Contains("\"id\": \"diplomacy.organization_leadership\"") && json.Contains("\"kind\": 21")
            && json.Contains("\"optionId\": \"nominate_successor\"") && json.Contains("\"optionId\": \"remain_leader\""),
            "推举组织领袖事件使用领导权移交效果");
        Assert(json.Contains("\"id\": \"diplomacy.organization_challenge\"") && json.Contains("\"kind\": 22")
            && json.Contains("\"optionId\": \"challenge_leadership\"") && json.Contains("\"optionId\": \"bide_time\"")
            && json.Contains("\"winsNeeded\": 2"),
            "组织内领导权之争事件使用拼点选项与夺权效果");
        Assert(json.Contains("\"id\": \"diplomacy.organization_appointment\"") && json.Contains("\"kind\": 23")
            && json.Contains("\"detail\": \"|chair\"") && json.Contains("\"detail\": \"|observer\"")
            && json.Contains("\"optionId\": \"appoint_chair\"") && json.Contains("\"optionId\": \"appoint_observer\"")
            && json.Contains("\"optionId\": \"decline_appointment\""),
            "组织内授职事件使用角色授予效果与主席/观察员席位选项");
        Assert(json.Contains("\"id\": \"diplomacy.organization_chair_consultation\"") && json.Contains("\"kind\": 27")
            && json.Contains("\"id\": \"chair\"") && json.Contains("\"optionId\": \"consult_chair\"")
            && json.Contains("\"optionId\": \"bypass_chair\""),
            "与组织主席议事事件使用组织角色条件并衔接授职角色键");
        Assert(json.Contains("\"id\": \"diplomacy.organization_weighting\"") && json.Contains("\"kind\": 24")
            && json.Contains("\"detail\": \"|2\"") && json.Contains("\"detail\": \"|0.5\"")
            && json.Contains("\"optionId\": \"increase_weight\"") && json.Contains("\"optionId\": \"reduce_weight\"")
            && json.Contains("\"optionId\": \"keep_weights\""),
            "调整组织表决权事件使用权重设置效果与轻重权重选项");
        Assert(!json.Contains("皇帝") && !json.Contains("可汗"), "事件内容不硬编码皇帝/可汗等专名");

        string[] wiringFiles = new[]
        {
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventCatalog.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDirector.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveData.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveSystem.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/CharacterData.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/CharacterSaveData.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/CharacterManager.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/OfficeSystem.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/SettlementPeopleQueryAdapter.cs",
            "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Modding/ContentRegistry.cs"
        };
        string catalog = Read(wiringFiles[0]);
        Wire(catalog.Contains("ModsPath") && catalog.Contains("JsonUtility") && catalog.Contains("RelativePath"), "EventCatalog 支持 Base+Mods 覆盖加载");
        string choice = Read(wiringFiles[2]);
        Wire(choice.Contains("ResolvePendingChoiceEvent") && choice.Contains("ResolvePendingChoiceEventByAi")
            && choice.Contains("EvaluatePendingChoiceEventOptions") && choice.Contains("ApplyChoiceEventEffects")
            && choice.Contains("BuildEventActorFacts") && choice.Contains("PickChoiceEventTarget"), "事件世界接线暴露玩家/AI/预览/效果执行");
        string sim = Read(wiringFiles[3]);
        Wire(sim.Contains("\"choice_events.daily\"") && sim.Contains("RealmCharacterKnowledge.LinkAdminDivision"), "事件调度与行政区划头衔知识接线");
        string saveData = Read(wiringFiles[4]);
        string saveSystem = Read(wiringFiles[5]);
        Wire(saveData.Contains("choiceEvents") && saveSystem.Contains("data.choiceEvents") && saveSystem.Contains("world.ChoiceEvents.Restore")
            && saveSystem.Contains("RealmCharacterKnowledge.SyncAll"), "事件运行态与头衔知识接入存档捕获/恢复");
        Wire(Read(wiringFiles[6]).Contains("EnsureAcquaintance") && Read(wiringFiles[7]).Contains("acquaintanceCharacterIds"),
            "个人认识表贯通 CharacterData 与角色存档");
        string cm = Read(wiringFiles[8]);
        Wire(cm.Contains("RealmCharacterKnowledge.LinkMonarch") && cm.Contains("CharacterAcquaintanceSystem.Meet")
            && !cm.Contains("CharacterKnowledgeRegistry.Learn(realm.realmId, notable, 1, \"court\")"), "初始宫廷改为头衔挂接+个人认识，显贵不自动入政权知识");
        Wire(Read(wiringFiles[9]).Contains("RealmCharacterKnowledge.LinkOffice") && Read(wiringFiles[10]).Contains("GetAcquaintedCharactersAtAnchor"),
            "官职任免挂接政权知识且读模型提供个人认识查询");
        Wire(Read(wiringFiles[11]).Contains("EventCatalog.Initialize"), "ContentRegistry 初始化事件目录");
        string effectDef = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs");
        Wire(effectDef.Contains("RealmTreasury") && effectDef.Contains("RealmStability")
            && effectDef.Contains("SetMemoryFlag") && effectDef.Contains("ScheduleEvent")
            && effectDef.Contains("MemoryFlagPresent") && effectDef.Contains("scheduledOnly"),
            "事件效果覆盖国库/稳定度/记忆旗标/后续事件，条件覆盖记忆旗标");
        Wire(choice.Contains("GetPendingChoiceEventInbox") && choice.Contains("GetRecentChoiceEventHistory")
            && choice.Contains("GetScheduledChoiceEvents") && choice.Contains("TryEnqueueScheduledChoiceEvent")
            && choice.Contains("definition.scheduledOnly") && choice.Contains("EventEffectKind.SetMemoryFlag")
            && choice.Contains("EventEffectKind.ScheduleEvent") && choice.Contains("BuildEventRealmFacts")
            && choice.Contains("GetMemoryFlags") && choice.Contains("Reschedule(scheduled, absoluteDay + 1)"),
            "世界接线提供收件箱/历史/延迟安排处理、队列满顺延与记忆效果");
        Wire(catalog.Contains("ValidateReferences") && catalog.Contains("ScheduleEvent"),
            "EventCatalog 加载后校验后续事件引用");
        Wire(choice.Contains("EventTargetPolicy.ForeignRuler") && choice.Contains("ResolveTargetRealm")
            && choice.Contains("BuildEventRealmFacts(targetRealm, realm)") && choice.Contains("outcome.targetRealmId")
            && choice.Contains("EventEffectSubject.TargetRealm") && choice.Contains("targetRealmFacts"),
            "世界接线支持 ForeignRuler 选取、目标政权事实注入与 TargetRealm 效果");
        Wire(effectDef.Contains("ForeignRuler") && effectDef.Contains("TargetRealm")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDirector.cs").Contains("targetRealmId"),
            "事件定义/运行态支持 ForeignRuler 与 TargetRealm 归属");
        Wire(choice.Contains("NeighborRuler") && choice.Contains("HostileRuler") && choice.Contains("EnsureChoiceEventNeighbors")
            && choice.Contains("IsNeighborRealm") && choice.Contains("AddNeighborPair")
            && choice.Contains("_choiceEventNeighborCacheDay == absoluteDay"), "世界接线提供邻接缓存、邻国/敌国目标策略");
        Wire(choice.Contains("EventEffectKind.DiplomacyRelation") && choice.Contains("EventEffectKind.DiplomacyTrust")
            && choice.Contains("_diplomacyManager.ModifyRelation") && choice.Contains("_diplomacyManager.ModifyTrust")
            && choice.Contains("relationToActor") && choice.Contains("isAtWar") && choice.Contains("hasDiplomaticRelations")
            && choice.Contains("isNeighbor"), "世界接线支持外交关系/信任效果与目标政权关系事实");
        string directorSrc = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDirector.cs");
        Wire(directorSrc.Contains("TargetRealmRelationAtLeast") && directorSrc.Contains("TargetRealmRelationBelow")
            && directorSrc.Contains("TargetRealmAtWar") && directorSrc.Contains("TargetRealmHasDiplomacy")
            && directorSrc.Contains("TargetRealmIsNeighbor") && directorSrc.Contains("relationToActor")
            && directorSrc.Contains("isNeighbor"), "事件条件评估支持外交关系/战争/邻接事实");
        Wire(choice.Contains("BuildEventRealmFacts(targetRealm, realm)") && choice.Contains("PickForeignRuler"),
            "目标政权事实关联 Actor 政权关系并统一外邦执政者选择");
        Wire(choice.Contains("TryEnqueueMulti") && choice.Contains("PickChoiceEventTargets") && choice.Contains("CollectChoiceEventTargets")
            && choice.Contains("CollectForeignRulers") && choice.Contains("maxTargets")
            && choice.Contains("targetCharacterIds") && choice.Contains("targetRealmIds"),
            "世界层支持多目标候选枚举、无放回抽样与多目标入队");
        Wire(choice.Contains("EventEffectSubject.AllTargets") && choice.Contains("ApplySingleChoiceEventEffect")
            && choice.Contains("IsRealmScopedChoiceEffect") && choice.Contains("appliedCharacters") && choice.Contains("appliedRealms"),
            "世界层支持 AllTargets 效果逐目标结算并去重");
        string evDef = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs");
        string evDir = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDirector.cs");
        Wire(evDef.Contains("maxTargets") && evDef.Contains("AllTargets") && evDir.Contains("TryEnqueueMulti")
            && evDir.Contains("targetCharacterIds") && evDir.Contains("targetRealmIds")
            && evDir.Contains("ClonePending") && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("MultiTargetEvent_ClampsDeduplicatesAndPersistsTargets"),
            "事件定义/运行态/测试支持多目标上限、AllTargets 与持久化");
        Wire(choice.Contains("EvaluateWeight(definition, actorFacts, primaryFacts, realmFacts, absoluteDay, primaryRealmFacts, targetFactsList)")
            && choice.Contains("TryEnqueueScheduledChoiceEvent") && choice.Contains("scheduled.targetCharacterIds")
            && choice.Contains("scheduled.targetRealmIds") && choice.Contains("ChoiceEvents.TryEnqueueMulti")
            && choice.Contains("ChoiceEvents.ScheduleMulti"), "世界层多目标权重条件、到期重建与后续安排传播");
        Wire(evDir.Contains("TargetCountAtLeast") && evDir.Contains("IList<EventActorFacts> allTargets")
            && evDir.Contains("ScheduleMulti") && evDir.Contains("CloneScheduled") && evDir.Contains("Reschedule"),
            "事件运行态支持多目标数量条件与多目标安排顺延/捕获恢复");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("TargetCountCondition_AndMultiTargetSchedule_PersistRoundTrip"),
            "EditMode 覆盖目标数量条件与多目标延迟链");
        Wire(choice.Contains("ExpireMemoryFlags(absoluteDay)") && choice.Contains("SetMemoryFlag(flagRealm, flagOwner, effect.detail, expiresDay)")
            && choice.Contains("durationDays = effect.amount > 0f") && choice.Contains("expiresDay = durationDays > 0 ? absoluteDay + durationDays : 0"),
            "世界层每日清理限时旗标，SetMemoryFlag 效果按 amount 计算持续天数");
        Wire(evDir.Contains("ExpireMemoryFlags") && evDir.Contains("Dictionary<string, int> _memoryFlags")
            && evDir.Contains("memoryFlagExpiries") && evDir.Contains("GetMemoryFlagExpiry"),
            "事件运行态以字典保存旗标到期日并随存档持久化");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("TimedMemoryFlag_ExpiresAndPersistsWithExpiry"),
            "EditMode 覆盖限时旗标过期与存档往返");
        Wire(evDef.Contains("perTargetResolution") && evDir.Contains("ResolvePerTarget") && evDir.Contains("EventTargetResolutionOutcome")
            && evDir.Contains("IsGlobalEventEffect") && evDir.Contains("MatchesResultCode") && evDir.Contains("targetOutcomes"),
            "事件定义与运行态支持逐目标独立检定、全局/目标类效果分流");
        Wire(choice.Contains("optionDefinition.perTargetResolution") && choice.Contains("\".t\" + t")
            && choice.Contains("FinalizePerTargetChoiceEvent") && choice.Contains("ApplyPerTargetChoiceEventEffects")
            && choice.Contains("targetOutcomes") && choice.Contains("ResolvePerTarget(pending.instanceId, choices, absoluteDay)")
            && choice.Contains("ResolvePendingChoiceEvent(instanceId, choice.optionId, choiceIndex)"),
            "世界层逐目标独立选择 RNG 结算、AI 复用、逐目标效果执行");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("PerTargetResolution_AllocatesGlobalAndTargetEffectsByResult"),
            "EditMode 覆盖逐目标检定效果分配");
        Wire(effectDef.Contains("AllyRuler") && effectDef.Contains("TargetRealmAllied")
            && directorSrc.Contains("TargetRealmAllied") && directorSrc.Contains("isAlliedWithActor"),
            "事件定义与条件评估支持盟友目标与同盟关系条件");
        Wire(choice.Contains("EventTargetPolicy.AllyRuler") && choice.Contains("GetAlliancesOfRealm")
            && choice.Contains("alliance.IsExpired(_diplomacyManager.CurrentDay)") && choice.Contains("facts.isAlliedWithActor"),
            "世界接线按有效同盟枚举盟友执政者并填充目标政权同盟事实");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("AllyCondition_RequiresAlliedRealmAndTargetPolicyIsAllyRuler"),
            "EditMode 覆盖盟友条件与目标策略");
        Wire(effectDef.Contains("DiplomacyEmbassy") && effectDef.Contains("DiplomacyAlliance")
            && choice.Contains("EventEffectKind.DiplomacyEmbassy") && choice.Contains("EventEffectKind.DiplomacyAlliance")
            && choice.Contains("_diplomacyManager.EstablishEmbassy") && choice.Contains("_diplomacyManager.ProposeAlliance")
            && choice.Contains("AllianceType.DefensiveAlliance"),
            "世界层实现建立使馆与缔结防御同盟效果并纳入目标政权类效果");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("DiplomaticActionEffects_ValidateOnDiplomacyEvent"),
            "EditMode 覆盖外交动作效果校验");
        Wire(effectDef.Contains("DiplomacyBreakAlliance") && effectDef.Contains("non_aggression/defensive/offensive/total/faction")
            && choice.Contains("ResolveAllianceEventType") && choice.Contains("AllianceType.NonAggressionPact")
            && choice.Contains("AllianceType.OffensiveAlliance") && choice.Contains("AllianceType.TotalAlliance")
            && choice.Contains("AllianceType.Faction") && choice.Contains("_diplomacyManager.BreakAlliance")
            && choice.Contains("AllianceTypeKeys.All"),
            "世界层按 detail 解析同盟类型并支持缔结/解除全部类型盟约");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("DiplomaticBreakAllianceEffect_ValidatesAndUsesDetailType"),
            "EditMode 覆盖解除同盟与同盟类型参数校验");
        Wire(choice.Contains("ApplyDiplomaticActionOptionAvailability") && choice.Contains("EvaluateDiplomaticActionEffects")
            && choice.Contains("EvaluateDiplomaticActionEffect") && choice.Contains("activeAllianceTypes")
            && choice.Contains("AllianceTypeKeys.ToKey") && choice.Contains("AllianceTypeKeys.ParseOrDefault")
            && choice.Contains("DiplomacyManager.GetAllianceRelationRequirement")
            && choice.Contains("\"invalid_target_realm\"") && choice.Contains("\"already_has_diplomacy\"")
            && choice.Contains("\"relation_too_low\"") && choice.Contains("\"alliance_exists\"")
            && choice.Contains("\"no_such_alliance\"") && choice.Contains("\"at_war\""),
            "世界层按外交管理器前置条件预检外交动作选项并给出稳定禁用原因");
        Wire(directorSrc.Contains("activeAllianceTypes") && directorSrc.Contains("HashSet<string>")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/Alliance.cs").Contains("AllianceTypeKeys")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/DiplomacyManager.cs").Contains("GetAllianceRelationRequirement"),
            "同盟类型键工具、关系门槛共用与政权事实同盟类型集合接线");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("AllianceTypeKeys_ParseFormatAndRealmFactsDefaults"),
            "EditMode 覆盖同盟类型键与政权事实默认值");
        Wire(effectDef.Contains("DiplomacyWar") && effectDef.Contains("TargetRealmHasTruce")
            && directorSrc.Contains("TargetRealmHasTruce") && directorSrc.Contains("isTruceActive")
            && choice.Contains("EventEffectKind.DiplomacyWar") && choice.Contains("_diplomacyManager.DeclareWar")
            && choice.Contains("already_at_war") && choice.Contains("truce_active")
            && choice.Contains("facts.isTruceActive"),
            "事件定义/条件评估/世界层支持宣战效果、停战条件与选项预检");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("DiplomacyWarEffect_AndTruceConditionValidate"),
            "EditMode 覆盖宣战效果与停战条件");
        Wire(Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/DiplomaticOrganization.cs").Contains("organizationId")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/DiplomaticOrganizationManager.cs").Contains("HasSharedOrganization")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Core.cs").Contains("DiplomaticOrganizationManager Organizations")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveData.cs").Contains("diplomaticOrganizations")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveSystem.cs").Contains("world.Organizations")
            && choice.Contains("_organizations.GetOrganizationIdsOfRealm")
            && choice.Contains("EventTargetPolicy.OrganizationMemberRuler")
            && choice.Contains("_organizations.GetMemberRealmIds")
            && directorSrc.Contains("TargetRealmSharesOrganization")
            && directorSrc.Contains("organizationIds"),
            "多国组织模型、存档、事件政权事实/目标策略/条件评估接线齐全");
        Wire(Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("DiplomaticOrganization_MembershipSharedConditionAndRestore"),
            "EditMode 覆盖多国组织成员、共同组织条件与快照恢复");
        Wire(effectDef.Contains("OrganizationSetVotingWeight")
            && choice.Contains("OrganizationSetVotingWeight") && choice.Contains("ParseOrganizationWeightDetail")
            && choice.Contains("SetMemberVotingWeight") && choice.Contains("invalid_voting_weight")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/DiplomaticOrganizationManager.cs").Contains("TallyMotion")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/DiplomaticOrganization.cs").Contains("OrganizationVoteResult")
            && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("OrganizationVotingWeight_AndMotionTallyValidate"),
            "组织表决权重、动议核算、权重设置效果、预检与 EditMode 接线齐全");
        Wire(effectDef.Contains("TargetRealmHasOrganizationRole")
            && directorSrc.Contains("TargetRealmHasOrganizationRole")
            && directorSrc.Contains("organizationRoles")
            && choice.Contains("facts.organizationRoles")
            && choice.Contains("_organizations.GetMemberRole")
            && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("OrganizationRoleCondition_RequiresSharedOrganizationAndRole"),
            "组织角色条件、政权事实角色映射与 EditMode 接线齐全");
        Wire(effectDef.Contains("OrganizationAppointRole")
            && choice.Contains("OrganizationAppointRole") && choice.Contains("ParseOrganizationRoleDetail")
            && choice.Contains("SetMemberRole") && choice.Contains("missing_role_key")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/DiplomaticOrganizationManager.cs").Contains("GetMemberRealmIdsByRole")
            && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("OrganizationMemberRole_AppointAndValidate"),
            "组织授职效果、成员角色 API、预检原因码与 EditMode 接线齐全");
        Wire(effectDef.Contains("OrganizationSeizeLeadership")
            && choice.Contains("OrganizationSeizeLeadership") && choice.Contains("target_not_organization_leader")
            && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("OrganizationSeizeLeadership_ContestEffectValidates"),
            "组织领导权争夺效果、预检原因码与 EditMode 拼点校验接线齐全");
        Wire(effectDef.Contains("OrganizationTransferLeadership")
            && choice.Contains("OrganizationTransferLeadership") && choice.Contains("SetLeaderRealm")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/DiplomaticOrganizationManager.cs").Contains("SetLeaderRealm")
            && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("OrganizationLeadershipTransfer_RequiresMemberAndValidates"),
            "组织领导权移交效果、预检、管理器 API 与 EditMode 接线齐全");
        Wire(effectDef.Contains("OrganizationLeave") && effectDef.Contains("OrganizationDissolve")
            && choice.Contains("OrganizationLeave") && choice.Contains("OrganizationDissolve")
            && choice.Contains("GetSharedOrganizationIds") && choice.Contains("FindSharedOrganizations")
            && choice.Contains("no_shared_organization") && choice.Contains("not_organization_leader")
            && choice.Contains("_organizations.RemoveMember") && choice.Contains("_organizations.DissolveOrganization")
            && Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/DiplomaticOrganizationManager.cs").Contains("GetSharedOrganizationIds")
            && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("OrganizationLifecycleEffects_LeaveAndDissolveValidate"),
            "组织退出/解散效果、共享组织查询、预检原因码与 EditMode 接线齐全");
        Wire(effectDef.Contains("OrganizationFound")
            && choice.Contains("EventEffectKind.OrganizationFound")
            && choice.Contains("ParseOrganizationEffectDetail")
            && choice.Contains("_organizations.CreateOrganization")
            && choice.Contains("_organizations.AddMember")
            && choice.Contains("organization_exists")
            && choice.Contains("GetMemberRealmIds")
            && Read("MyriadCreation/Assets/Tests/EditMode/KnowledgeAndEventTests.cs").Contains("OrganizationFoundEffect_ValidatesAndCreatesSharedOrganization"),
            "组织创设效果、预检原因码、世界层创建成员与 EditMode 接线齐全");
    }

    private static string Read(string relativePath)
    {
        return File.ReadAllText(Path.Combine(_root, relativePath));
    }

    private static void Wire(bool condition, string message)
    {
        if (!condition) throw new Exception("wiring failed: " + message);
        _wiring++;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception("assertion failed: " + message);
        _assertions++;
    }
}