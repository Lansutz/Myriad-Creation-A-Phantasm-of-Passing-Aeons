using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Simulation.Events;
using MyriadCreation.Simulation.Planning;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>D217：个人认识层、地图知识分层与事件选项核心的 EditMode 覆盖。</summary>
    public class KnowledgeAndEventTests
    {
        [Test]
        public void Acquaintance_IsReciprocalAndSeparateFromFormalRelation()
        {
            var a = new CharacterData { characterId = 101 };
            var b = new CharacterData { characterId = 102 };
            Assert.IsTrue(CharacterAcquaintanceSystem.Meet(a, b, 7, "court"));
            Assert.IsTrue(a.KnowsCharacter(102));
            Assert.IsTrue(b.KnowsCharacter(101));
            Assert.AreEqual(1, a.acquaintances[102].meetCount);
            Assert.IsTrue(CharacterAcquaintanceSystem.Meet(a, b, 12, "event"));
            Assert.AreEqual(7, a.acquaintances[102].firstMetDay);
            Assert.AreEqual(12, a.acquaintances[102].lastMetDay);
            Assert.AreEqual(2, a.acquaintances[102].meetCount);
            Assert.AreEqual("event", a.acquaintances[102].source);
            Assert.IsFalse(a.relations.ContainsKey(102), "认识不等于建立正式关系");
        }

        [Test]
        public void MapKnowledge_LayersAreIndependentAndRoundTrip()
        {
            var knowledge = new MapKnowledge();
            knowledge.EnsureCapacity(16);
            knowledge.MarkKnown(1, 3);
            Assert.IsTrue(knowledge.IsKnown(1, 3, MapKnowledge.MapKnowledgeLayer.Reach));
            Assert.IsFalse(knowledge.IsKnown(1, 3, MapKnowledge.MapKnowledgeLayer.Political));
            knowledge.MarkKnown(1, 3, MapKnowledge.MapKnowledgeLayer.Political | MapKnowledge.MapKnowledgeLayer.Route);
            Assert.IsTrue(knowledge.IsKnown(1, 3, MapKnowledge.MapKnowledgeLayer.Political));
            Assert.IsTrue(knowledge.IsKnown(1, 3, MapKnowledge.MapKnowledgeLayer.Route));
            Assert.AreEqual(MapKnowledge.MapKnowledgeLayer.Reach | MapKnowledge.MapKnowledgeLayer.Route
                | MapKnowledge.MapKnowledgeLayer.Political, knowledge.GetKnownLayers(1, 3));

            var restored = new MapKnowledge();
            restored.Restore(knowledge.Capture(), 16);
            Assert.IsTrue(restored.IsKnown(1, 3, MapKnowledge.MapKnowledgeLayer.Route));
            Assert.IsFalse(restored.IsKnown(1, 3, MapKnowledge.MapKnowledgeLayer.Settlement));
        }

        [Test]
        public void EventDirector_UsesChoiceRulesAndCooldown()
        {
            var definition = new EventDefinition
            {
                id = "editmode.event",
                weight = 5,
                cooldownDays = 100,
                options = new List<EventOptionDefinition>
                {
                    new EventOptionDefinition
                    {
                        optionId = "ok",
                        label = "确定",
                        resolution = TabletopChoiceResolution.Deterministic,
                        deterministicResultCode = "ok_result",
                        outcomes = new List<TabletopChoiceBranch>
                        {
                            new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok_result" }
                        },
                        effects = new List<EventEffectDefinition>
                        {
                            new EventEffectDefinition { resultCode = "ok_result", kind = EventEffectKind.Prestige, subject = EventEffectSubject.Actor, amount = 2f }
                        }
                    }
                }
            };
            var director = new EventDirector();
            Assert.IsTrue(director.Register(definition, out string error), error);
            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
            var realm = new EventRealmFacts { realmId = 1 };
            PendingChoiceEvent pending = director.TryEnqueue(definition, 1, actor, null, realm, 1);
            Assert.IsNotNull(pending);

            List<TabletopChoiceEvaluation> evaluations = director.EvaluateOptions(pending, actor, null, TabletopCheckRules.CreateDefault());
            Assert.AreEqual(1, evaluations.Count);
            Assert.IsTrue(evaluations[0].isEnabled);
            Assert.AreEqual(1f, (float)evaluations[0].preview.successProbability, 1e-6f);

            EventResolutionOutcome outcome = director.Resolve(pending.instanceId, new TabletopChoiceResolutionResult
            {
                isResolved = true,
                optionId = "ok",
                resultCode = "ok_result",
                outcome = TabletopOutcome.Success
            }, 1);
            Assert.IsTrue(outcome.isResolved);
            Assert.AreEqual(1, outcome.effects.Count);
            Assert.AreEqual(EventEffectKind.Prestige, outcome.effects[0].kind);
            Assert.IsTrue(director.IsOnCooldown(definition, 1, 1, 50));
            Assert.IsFalse(director.IsOnCooldown(definition, 1, 1, 101));
        }

        [Test]
        public void EventMemoryAndScheduledChain_AreScopedAndPersisted()
        {
            var definition = new EventDefinition
            {
                id = "editmode.chain",
                weight = 5,
                scheduledOnly = true,
                conditions = new List<EventConditionDefinition>
                {
                    new EventConditionDefinition { kind = EventConditionKind.MemoryFlagPresent, subject = EventConditionSubject.Actor, id = "flag_a" }
                },
                options = new List<EventOptionDefinition>
                {
                    new EventOptionDefinition
                    {
                        optionId = "ok",
                        label = "确定",
                        resolution = TabletopChoiceResolution.Deterministic,
                        deterministicResultCode = "ok_result",
                        outcomes = new List<TabletopChoiceBranch>
                        {
                            new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok_result" }
                        }
                    }
                }
            };
            var director = new EventDirector();
            Assert.IsTrue(director.Register(definition, out string error), error);
            director.SetMemoryFlag(1, 7, "flag_a");
            var actor = new EventActorFacts { characterId = 7, realmId = 1, isAlive = true, isRuler = true };
            actor.memoryFlags.Add("flag_a");
            Assert.AreEqual(5, director.EvaluateWeight(definition, actor, null, new EventRealmFacts { realmId = 1 }, 1));
            Assert.IsNotNull(director.Schedule(definition, 1, 7, -1, 30, 5));
            Assert.AreEqual(1, director.ScheduledCount);
            Assert.AreEqual(0, director.CollectDueScheduled(29).Count);
            var due = director.CollectDueScheduled(30);
            Assert.AreEqual(1, due.Count);
            Assert.AreEqual("editmode.chain", due[0].eventId);
            var pending = director.TryEnqueue(definition, 1, actor, null, new EventRealmFacts { realmId = 1 }, 30);
            Assert.IsNotNull(pending);

            var data = director.Capture();
            var restored = new EventDirector();
            Assert.IsTrue(restored.Register(definition, out error), error);
            restored.Restore(data);
            Assert.IsTrue(restored.HasMemoryFlag(1, 7, "flag_a"));
            Assert.IsTrue(restored.FindPending(pending.instanceId) != null);
        }

        [Test]
        public void ForeignRealmTargets_UseTargetRealmFacts()
        {
            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
            var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
            var actorRealm = new EventRealmFacts { realmId = 1, treasury = 50f };
            var targetRealm = new EventRealmFacts { realmId = 2, treasury = 400f };
            var condition = new EventConditionDefinition
            {
                kind = EventConditionKind.RealmTreasuryAtLeast,
                subject = EventConditionSubject.TargetRealm,
                threshold = 200f
            };
            Assert.IsTrue(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm));
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, null));
            condition.subject = EventConditionSubject.Realm;
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm));
            condition.subject = EventConditionSubject.TargetRealm;

            var definition = new EventDefinition
            {
                id = "editmode.foreign",
                weight = 5,
                targetPolicy = EventTargetPolicy.ForeignRuler,
                conditions = new List<EventConditionDefinition>
                {
                    new EventConditionDefinition { kind = EventConditionKind.TargetExists, subject = EventConditionSubject.Target },
                    condition
                },
                options = new List<EventOptionDefinition>
                {
                    new EventOptionDefinition
                    {
                        optionId = "ok",
                        label = "确定",
                        resolution = TabletopChoiceResolution.Deterministic,
                        deterministicResultCode = "ok_result",
                        outcomes = new List<TabletopChoiceBranch>
                        {
                            new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok_result" }
                        }
                    }
                }
            };
            Assert.IsTrue(definition.Validate(out string error), error);
            var director = new EventDirector();
            Assert.IsTrue(director.Register(definition, out error), error);
            var pending = director.TryEnqueue(definition, 1, actor, target, actorRealm, 1, targetRealm);
            Assert.IsNotNull(pending);
            Assert.AreEqual(2, pending.targetRealmId);
            var outcome = director.Resolve(pending.instanceId, new TabletopChoiceResolutionResult
            {
                isResolved = true, optionId = "ok", resultCode = "ok_result"
            }, 1);
            Assert.AreEqual(2, outcome.targetRealmId);
        }

        [Test]
        public void TargetRealmDiplomaticFacts_DriveRelationAndWarConditions()
        {
            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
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
            Assert.IsTrue(eval(EventConditionKind.TargetRealmRelationAtLeast, 25f));
            Assert.IsFalse(eval(EventConditionKind.TargetRealmRelationBelow, 15f));
            Assert.IsTrue(eval(EventConditionKind.TargetRealmRelationBelow, 40f));
            Assert.IsTrue(eval(EventConditionKind.TargetRealmHasDiplomacy, 0f));
            Assert.IsTrue(eval(EventConditionKind.TargetRealmIsNeighbor, 0f));
            Assert.IsFalse(eval(EventConditionKind.TargetRealmAtWar, 0f));
            targetRealm.isAtWar = true;
            Assert.IsTrue(eval(EventConditionKind.TargetRealmAtWar, 0f));
            Assert.IsFalse(EventConditionEvaluator.Evaluate(new EventConditionDefinition
            {
                kind = EventConditionKind.TargetRealmRelationAtLeast,
                subject = EventConditionSubject.TargetRealm,
                threshold = 0f
            }, actor, target, actorRealm, null));
            Assert.AreEqual(EventTargetPolicy.NeighborRuler, (EventTargetPolicy)8);
            Assert.AreEqual(EventTargetPolicy.HostileRuler, (EventTargetPolicy)9);
            Assert.AreEqual(EventEffectKind.DiplomacyRelation, (EventEffectKind)12);
            Assert.AreEqual(EventEffectKind.DiplomacyTrust, (EventEffectKind)13);
        }

        [Test]
        public void MultiTargetEvent_ClampsDeduplicatesAndPersistsTargets()
        {
            var def = new EventDefinition
            {
                id = "editmode.multi",
                weight = 5,
                targetPolicy = EventTargetPolicy.ForeignRuler,
                maxTargets = 3,
                conditions = new List<EventConditionDefinition> { new EventConditionDefinition { kind = EventConditionKind.TargetExists } },
                options = new List<EventOptionDefinition>
                {
                    new EventOptionDefinition
                    {
                        optionId = "ok", label = "确定",
                        resolution = TabletopChoiceResolution.Deterministic,
                        deterministicResultCode = "ok_result",
                        outcomes = new List<TabletopChoiceBranch>
                        {
                            new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok_result" }
                        }
                    }
                }
            };
            Assert.IsTrue(def.Validate(out string error), error);
            var bad = new EventDefinition { id = "editmode.bad_multi", weight = 1, maxTargets = 9 };
            Assert.IsFalse(bad.Validate(out error) && error.Contains("maxTargets"));
            var legacy = new EventDefinition { id = "editmode.legacy", weight = 1, maxTargets = 0 };
            Assert.IsTrue(legacy.Validate(out error), "旧内容未写 maxTargets 时按 0 兼容单目标");

            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
            var realm = new EventRealmFacts { realmId = 1 };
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
            var director = new EventDirector();
            Assert.IsTrue(director.Register(def, out error), error);
            var pending = director.TryEnqueueMulti(def, 1, actor, targets, realm, 10, targetRealms);
            Assert.IsNotNull(pending);
            Assert.AreEqual(3, pending.targetCharacterIds.Count);
            Assert.AreEqual(3, pending.targetRealmIds.Count);
            Assert.AreEqual(2, pending.targetCharacterId);
            Assert.AreEqual(2, pending.targetRealmId);
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, pending.targetCharacterIds.ToArray());
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, pending.targetRealmIds.ToArray());

            var data = director.Capture();
            var restored = new EventDirector();
            Assert.IsTrue(restored.Register(def, out error), error);
            restored.Restore(data);
            PendingChoiceEvent restoredPending = restored.FindPending(pending.instanceId);
            Assert.IsNotNull(restoredPending);
            Assert.AreEqual(3, restoredPending.targetCharacterIds.Count);
            var outcome = restored.Resolve(pending.instanceId, new TabletopChoiceResolutionResult
            {
                isResolved = true, optionId = "ok", resultCode = "ok_result"
            }, 10);
            Assert.IsTrue(outcome.isResolved);
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, outcome.targetCharacterIds.ToArray());
            Assert.AreEqual(EventEffectSubject.AllTargets, (EventEffectSubject)4);
        }

        [Test]
        public void TargetCountCondition_AndMultiTargetSchedule_PersistRoundTrip()
        {
            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
            var first = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
            var second = new EventActorFacts { characterId = 3, realmId = 3, isAlive = true, isRuler = true };
            var realm = new EventRealmFacts { realmId = 1 };
            var condition = new EventConditionDefinition { kind = EventConditionKind.TargetCountAtLeast, threshold = 2f };
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, first, realm, null, new List<EventActorFacts> { first }));
            Assert.IsTrue(EventConditionEvaluator.Evaluate(condition, actor, first, realm, null, new List<EventActorFacts> { first, second }));
            Assert.IsTrue(EventConditionEvaluator.Evaluate(condition, actor, first, realm), "无目标清单时按主目标 0/1 计，不满足 >=2");

            var def = new EventDefinition
            {
                id = "editmode.multi_schedule",
                weight = 5,
                targetPolicy = EventTargetPolicy.NeighborRuler,
                maxTargets = 3,
                conditions = new List<EventConditionDefinition>
                {
                    new EventConditionDefinition { kind = EventConditionKind.TargetExists },
                    condition
                },
                options = new List<EventOptionDefinition>
                {
                    new EventOptionDefinition
                    {
                        optionId = "ok", label = "确定",
                        resolution = TabletopChoiceResolution.Deterministic,
                        deterministicResultCode = "ok_result",
                        outcomes = new List<TabletopChoiceBranch>
                        {
                            new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok_result" }
                        }
                    }
                }
            };
            Assert.IsTrue(def.Validate(out string error), error);
            var director = new EventDirector();
            Assert.IsTrue(director.Register(def, out error), error);
            Assert.AreEqual(5, director.EvaluateWeight(def, actor, first, realm, 1, null, new List<EventActorFacts> { first, second }));
            Assert.AreEqual(0, director.EvaluateWeight(def, actor, first, realm, 1, null, new List<EventActorFacts> { first }));
            var scheduled = director.ScheduleMulti(def, 1, 1, new List<int> { 2, 3, 2, 4 }, new List<int> { 2, 3, 2, 4 }, 20, 5);
            Assert.IsNotNull(scheduled);
            Assert.AreEqual(3, scheduled.targetCharacterIds.Count);
            Assert.AreEqual(2, scheduled.targetCharacterId);
            var due20 = director.CollectDueScheduled(20);
            Assert.AreEqual(1, due20.Count);
            Assert.IsTrue(director.Reschedule(due20[0], 21));
            var due21 = director.CollectDueScheduled(21);
            Assert.AreEqual(1, due21.Count);
            Assert.IsTrue(director.Reschedule(due21[0], 22));
            var due = director.CollectDueScheduled(22);
            Assert.AreEqual(1, due.Count);
            Assert.AreEqual(3, due[0].targetCharacterIds.Count);
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, due[0].targetCharacterIds.ToArray());

            var data = director.Capture();
            director.Clear();
            director.Restore(data);
            var restored = director.Reschedule(due[0], 25);
            Assert.IsTrue(restored);
            var dueAgain = director.CollectDueScheduled(25);
            Assert.AreEqual(3, dueAgain[0].targetCharacterIds.Count);
        }

        [Test]
        public void TimedMemoryFlag_ExpiresAndPersistsWithExpiry()
        {
            var director = new EventDirector();
            Assert.IsTrue(director.SetMemoryFlag(1, -1, "permanent_flag"), "永久旗标写入");
            Assert.IsTrue(director.SetMemoryFlag(1, 7, "timed_flag", 10), "限时旗标写入");
            Assert.IsTrue(director.HasMemoryFlag(1, 7, "timed_flag"));
            Assert.IsTrue(director.HasMemoryFlag(1, 7, "timed_flag", 10), "到期日当天仍有效");
            Assert.IsFalse(director.HasMemoryFlag(1, 7, "timed_flag", 11), "到期次日按当前日判断为无效");
            Assert.AreEqual(0, director.ExpireMemoryFlags(10), "未到清理日不删除");
            Assert.AreEqual(1, director.ExpireMemoryFlags(11), "过期清理只删除限时旗标");
            Assert.IsFalse(director.HasMemoryFlag(1, 7, "timed_flag"));
            Assert.IsTrue(director.HasMemoryFlag(1, -1, "permanent_flag"), "永久旗标不受清理影响");
            Assert.AreEqual(1, director.GetMemoryFlags(1, -1, 10).Count);

            Assert.IsTrue(director.SetMemoryFlag(1, 7, "timed_flag", 25), "同一旗标再次写入可刷新到期日");
            var data = director.Capture();
            Assert.IsTrue(data.memoryFlags.Contains("1|7|timed_flag"));
            Assert.IsTrue(data.memoryFlagExpiries.Exists(r => r.key == "1|7|timed_flag" && r.expiresDay == 25), "限时到期日随存档捕获");
            var restored = new EventDirector();
            restored.Restore(data);
            Assert.AreEqual(0, restored.ExpireMemoryFlags(25), "恢复后到期日当天仍有效");
            Assert.AreEqual(1, restored.ExpireMemoryFlags(26), "恢复后到期次日清理");
            Assert.IsTrue(restored.HasMemoryFlag(1, -1, "permanent_flag"));
        }

        [Test]
        public void PerTargetResolution_AllocatesGlobalAndTargetEffectsByResult()
        {
            var noTargetOption = new EventOptionDefinition { optionId = "x", perTargetResolution = true };
            var invalidDef = new EventDefinition
            {
                id = "editmode.bad_per_target", weight = 1, targetPolicy = EventTargetPolicy.None,
                options = new List<EventOptionDefinition> { noTargetOption }
            };
            Assert.IsFalse(invalidDef.Validate(out string error) && error.Contains("perTargetResolution"));

            var def = new EventDefinition
            {
                id = "editmode.per_target", weight = 5, targetPolicy = EventTargetPolicy.NeighborRuler, maxTargets = 2,
                conditions = new List<EventConditionDefinition> { new EventConditionDefinition { kind = EventConditionKind.TargetExists } },
                options = new List<EventOptionDefinition>
                {
                    new EventOptionDefinition
                    {
                        optionId = "pact", label = "立约", resolution = TabletopChoiceResolution.SingleCheck,
                        difficulty = 20, perTargetResolution = true,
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
                    }
                }
            };
            Assert.IsTrue(def.Validate(out error), error);
            var director = new EventDirector();
            Assert.IsTrue(director.Register(def, out error), error);
            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
            var realm = new EventRealmFacts { realmId = 1 };
            var targets = new List<EventActorFacts>
            {
                new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true },
                new EventActorFacts { characterId = 3, realmId = 3, isAlive = true, isRuler = true }
            };
            var targetRealms = new List<EventRealmFacts>
            {
                new EventRealmFacts { realmId = 2 }, new EventRealmFacts { realmId = 3 }
            };
            var pending = director.TryEnqueueMulti(def, 1, actor, targets, realm, 10, targetRealms);
            Assert.IsNotNull(pending);

            var mismatch = director.ResolvePerTarget(pending.instanceId, new List<TabletopChoiceResolutionResult>
            {
                new TabletopChoiceResolutionResult { isResolved = true, optionId = "pact", resultCode = "success" }
            }, 10);
            Assert.IsFalse(mismatch.isResolved);
            Assert.AreEqual("target_choice_count_mismatch", mismatch.errorCode);
            Assert.AreEqual(1, director.PendingCount, "校验失败不改变待决队列");

            var outcome = director.ResolvePerTarget(pending.instanceId, new List<TabletopChoiceResolutionResult>
            {
                new TabletopChoiceResolutionResult { isResolved = true, optionId = "pact", resultCode = "success", outcome = TabletopOutcome.Success },
                new TabletopChoiceResolutionResult { isResolved = true, optionId = "pact", resultCode = "failure", outcome = TabletopOutcome.Failure }
            }, 10);
            Assert.IsTrue(outcome.isResolved && outcome.perTargetResolution && outcome.optionId == "pact", "逐目标结算成功");
            Assert.AreEqual(0, director.PendingCount);
            Assert.AreEqual("success", outcome.resultCode, "顶层结果镜像首个目标");
            Assert.AreEqual(2, outcome.effects.Count, "全局效果只收一次（Prestige+Chronicle）");
            Assert.AreEqual(2, outcome.targetOutcomes.Count);
            Assert.AreEqual(2, outcome.targetOutcomes[0].targetCharacterId);
            Assert.AreEqual(2, outcome.targetOutcomes[0].targetRealmId);
            Assert.AreEqual(2, outcome.targetOutcomes[0].effects.Count, "目标0：关系成功效果 + 通配金币");
            Assert.AreEqual(3, outcome.targetOutcomes[1].targetCharacterId);
            Assert.AreEqual(2, outcome.targetOutcomes[1].effects.Count, "目标1：失败压力效果 + 通配金币");
            Assert.AreEqual(EventEffectKind.DiplomacyRelation, outcome.targetOutcomes[0].effects[0].kind);
            Assert.AreEqual(EventEffectKind.Stress, outcome.targetOutcomes[1].effects[0].kind);
        }

        [Test]
        public void PerTargetPreview_EvaluatesEachTargetIndependently()
        {
            TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
            var actor = new TabletopChoiceActorSnapshot { actorId = "1" };
            actor.SetAttribute(TabletopAttribute.Conspiracy, 60f);
            var weakTarget = new TabletopChoiceActorSnapshot { actorId = "2" };
            weakTarget.SetAttribute(TabletopAttribute.Conspiracy, 10f);
            var strongTarget = new TabletopChoiceActorSnapshot { actorId = "3" };
            strongTarget.SetAttribute(TabletopAttribute.Conspiracy, 90f);
            var option = new TabletopChoiceOption
            {
                optionId = "pact",
                label = "立约",
                resolution = TabletopChoiceResolution.Contest,
                attribute = TabletopAttribute.Conspiracy,
                targetAttribute = TabletopAttribute.Conspiracy,
                winsNeeded = 1
            };
            TabletopChoiceEvaluation weak = TabletopChoiceEngine.EvaluateOption(option, actor, weakTarget, rules);
            TabletopChoiceEvaluation strong = TabletopChoiceEngine.EvaluateOption(option, actor, strongTarget, rules);
            Assert.IsTrue(weak.preview != null && strong.preview != null);
            Assert.Greater(weak.preview.successProbability, strong.preview.successProbability,
                "同一选项对弱目标与强目标的胜率预览应不同");
            Assert.IsTrue(weak.isEnabled && strong.isEnabled);

            var evaluation = new TabletopChoiceEvaluation { optionId = "pact", perTargetResolution = true };
            evaluation.targetPreviews.Add(new TabletopChoiceTargetEvaluation
            {
                targetCharacterId = 2, targetRealmId = 2, isEnabled = weak.isEnabled,
                effectiveAiWeight = weak.effectiveAiWeight, preview = weak.preview
            });
            evaluation.targetPreviews.Add(new TabletopChoiceTargetEvaluation
            {
                targetCharacterId = 3, targetRealmId = 3, isEnabled = strong.isEnabled,
                effectiveAiWeight = strong.effectiveAiWeight, preview = strong.preview
            });
            Assert.AreEqual(2, evaluation.targetPreviews.Count);
            Assert.Greater(evaluation.targetPreviews[0].preview.successProbability,
                evaluation.targetPreviews[1].preview.successProbability, "逐目标预览列表按目标保留各自概率");
        }

        [Test]
        public void AllyCondition_RequiresAlliedRealmAndTargetPolicyIsAllyRuler()
        {
            Assert.AreEqual(10, (int)EventTargetPolicy.AllyRuler);
            Assert.AreEqual(24, (int)EventConditionKind.TargetRealmAllied);
            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
            var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
            var actorRealm = new EventRealmFacts { realmId = 1 };
            var allied = new EventRealmFacts { realmId = 2, isAlliedWithActor = true };
            var neutral = new EventRealmFacts { realmId = 2, isAlliedWithActor = false };
            var condition = new EventConditionDefinition
            {
                kind = EventConditionKind.TargetRealmAllied,
                subject = EventConditionSubject.TargetRealm
            };
            Assert.IsTrue(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, allied));
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, neutral));
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, null));
        }

        [Test]
        public void DiplomaticActionEffects_ValidateOnDiplomacyEvent()
        {
            Assert.AreEqual(14, (int)EventEffectKind.DiplomacyEmbassy);
            Assert.AreEqual(15, (int)EventEffectKind.DiplomacyAlliance);
            var def = new EventDefinition
            {
                id = "editmode.diplomacy.actions", weight = 4, targetPolicy = EventTargetPolicy.ForeignRuler,
                options = new List<EventOptionDefinition>
                {
                    new EventOptionDefinition
                    {
                        optionId = "open_embassy", deterministicResultCode = "opened",
                        outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "opened" } },
                        effects = new List<EventEffectDefinition>
                        {
                            new EventEffectDefinition { resultCode = "opened", kind = EventEffectKind.DiplomacyEmbassy, subject = EventEffectSubject.TargetRealm },
                            new EventEffectDefinition { resultCode = "opened", kind = EventEffectKind.DiplomacyAlliance, subject = EventEffectSubject.TargetRealm }
                        }
                    }
                }
            };
            Assert.IsTrue(def.Validate(out string error), error);
        }

        [Test]
        public void DiplomaticBreakAllianceEffect_ValidatesAndUsesDetailType()
        {
            Assert.AreEqual(16, (int)EventEffectKind.DiplomacyBreakAlliance);
            var def = new EventDefinition
            {
                id = "editmode.diplomacy.break", weight = 3, targetPolicy = EventTargetPolicy.AllyRuler,
                options = new List<EventOptionDefinition>
                {
                    new EventOptionDefinition
                    {
                        optionId = "dissolve", deterministicResultCode = "dissolved",
                        outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "dissolved" } },
                        effects = new List<EventEffectDefinition>
                        {
                            new EventEffectDefinition { resultCode = "dissolved", kind = EventEffectKind.DiplomacyBreakAlliance, subject = EventEffectSubject.TargetRealm, detail = "all" },
                            new EventEffectDefinition { resultCode = "dissolved", kind = EventEffectKind.DiplomacyAlliance, subject = EventEffectSubject.TargetRealm, detail = "faction" }
                        }
                    }
                }
            };
            Assert.IsTrue(def.Validate(out string error), error);
        }

        [Test]
        public void AllianceTypeKeys_ParseFormatAndRealmFactsDefaults()
        {
            Assert.AreEqual("non_aggression", AllianceTypeKeys.ToKey(AllianceType.NonAggressionPact));
            Assert.AreEqual("defensive", AllianceTypeKeys.ToKey(AllianceType.DefensiveAlliance));
            Assert.AreEqual("offensive", AllianceTypeKeys.ToKey(AllianceType.OffensiveAlliance));
            Assert.AreEqual("total", AllianceTypeKeys.ToKey(AllianceType.TotalAlliance));
            Assert.AreEqual("faction", AllianceTypeKeys.ToKey(AllianceType.Faction));
            Assert.AreEqual(AllianceType.Faction, AllianceTypeKeys.ParseOrDefault(" FACTION "));
            Assert.AreEqual(AllianceType.NonAggressionPact, AllianceTypeKeys.ParseOrDefault("non-aggression"));
            Assert.AreEqual(AllianceType.DefensiveAlliance, AllianceTypeKeys.ParseOrDefault("unknown"));
            Assert.IsFalse(AllianceTypeKeys.TryParse("all", out _));
            var facts = new EventRealmFacts();
            Assert.AreEqual(0, facts.activeAllianceTypes.Count);
            facts.activeAllianceTypes.Add(AllianceTypeKeys.ToKey(AllianceType.DefensiveAlliance));
            Assert.IsTrue(facts.activeAllianceTypes.Contains("defensive"));
        }

        [Test]
        public void DiplomacyWarEffect_AndTruceConditionValidate()
        {
            Assert.AreEqual(17, (int)EventEffectKind.DiplomacyWar);
            Assert.AreEqual(25, (int)EventConditionKind.TargetRealmHasTruce);
            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
            var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
            var actorRealm = new EventRealmFacts { realmId = 1 };
            var truceRealm = new EventRealmFacts { realmId = 2, isTruceActive = true, hasDiplomaticRelations = true };
            var peaceRealm = new EventRealmFacts { realmId = 2, isTruceActive = false, hasDiplomaticRelations = true };
            var truceCondition = new EventConditionDefinition
            {
                kind = EventConditionKind.TargetRealmHasTruce,
                subject = EventConditionSubject.TargetRealm
            };
            Assert.IsTrue(EventConditionEvaluator.Evaluate(truceCondition, actor, target, actorRealm, truceRealm));
            Assert.IsFalse(EventConditionEvaluator.Evaluate(truceCondition, actor, target, actorRealm, peaceRealm));
            var def = new EventDefinition
            {
                id = "editmode.diplomacy.war", weight = 4, targetPolicy = EventTargetPolicy.NeighborRuler,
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
            Assert.IsTrue(def.Validate(out string error), error);
        }

        [Test]
        public void DiplomaticOrganization_MembershipSharedConditionAndRestore()
        {
            Assert.AreEqual(11, (int)EventTargetPolicy.OrganizationMemberRuler);
            Assert.AreEqual(26, (int)EventConditionKind.TargetRealmSharesOrganization);
            var manager = new DiplomaticOrganizationManager();
            var org = manager.CreateOrganization("council", "组织议事", 1, 1, 10);
            Assert.IsNotNull(org);
            Assert.AreEqual(1, org.organizationId);
            Assert.IsTrue(manager.AddMember(org.organizationId, 2, 12));
            Assert.IsTrue(manager.IsMember(org.organizationId, 2));
            Assert.IsTrue(manager.HasSharedOrganization(1, 2));
            Assert.IsFalse(manager.HasSharedOrganization(1, 3));
            Assert.AreEqual(2, manager.GetMemberRealmIds(org.organizationId).Count);
            Assert.IsTrue(manager.RemoveMember(org.organizationId, 2));
            Assert.IsFalse(manager.HasSharedOrganization(1, 2));
            var snapshot = manager.Capture();
            var restored = new DiplomaticOrganizationManager();
            restored.Restore(snapshot);
            Assert.AreEqual(1, restored.GetOrganizationsOfRealm(1).Count);
            Assert.IsTrue(restored.DissolveOrganization(org.organizationId));
            Assert.AreEqual(0, restored.GetOrganizationsOfRealm(1).Count);
            restored.Clear();
            Assert.AreEqual(0, restored.Count);

            var actor = new EventActorFacts { characterId = 1, realmId = 1, isAlive = true, isRuler = true };
            var target = new EventActorFacts { characterId = 2, realmId = 2, isAlive = true, isRuler = true };
            var actorRealm = new EventRealmFacts { realmId = 1 };
            actorRealm.organizationIds.Add(7);
            var sharedRealm = new EventRealmFacts { realmId = 2 };
            sharedRealm.organizationIds.Add(7);
            var otherRealm = new EventRealmFacts { realmId = 3 };
            otherRealm.organizationIds.Add(8);
            var condition = new EventConditionDefinition
            {
                kind = EventConditionKind.TargetRealmSharesOrganization,
                subject = EventConditionSubject.TargetRealm
            };
            Assert.IsTrue(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, sharedRealm));
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, otherRealm));
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, null));
        }

        [Test]
        public void OrganizationFoundEffect_ValidatesAndCreatesSharedOrganization()
        {
            Assert.AreEqual(18, (int)EventEffectKind.OrganizationFound);
            var def = new EventDefinition
            {
                id = "editmode.diplomacy.organization_proposal", weight = 3, targetPolicy = EventTargetPolicy.ForeignRuler,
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
                            new EventEffectDefinition { resultCode = "found_ok", kind = EventEffectKind.OrganizationFound, subject = EventEffectSubject.TargetRealm, detail = "council|共议组织" }
                        }
                    }
                }
            };
            Assert.IsTrue(def.Validate(out string error), error);
            var manager = new DiplomaticOrganizationManager();
            var org = manager.CreateOrganization("council", "共议组织", 1, 1, 20);
            Assert.IsTrue(manager.AddMember(org.organizationId, 2, 20));
            Assert.IsTrue(manager.HasSharedOrganization(1, 2));
        }

        [Test]
        public void OrganizationLifecycleEffects_LeaveAndDissolveValidate()
        {
            Assert.AreEqual(19, (int)EventEffectKind.OrganizationLeave);
            Assert.AreEqual(20, (int)EventEffectKind.OrganizationDissolve);
            var manager = new DiplomaticOrganizationManager();
            var council = manager.CreateOrganization("council", "议事组织", 1, 1, 10);
            manager.AddMember(council.organizationId, 2, 10);
            var league = manager.CreateOrganization("league", "盟约组织", 2, 2, 11);
            manager.AddMember(league.organizationId, 1, 11);
            List<int> shared = manager.GetSharedOrganizationIds(1, 2);
            Assert.AreEqual(2, shared.Count);
            Assert.AreEqual(0, manager.GetSharedOrganizationIds(1, 3).Count);
            Assert.AreEqual(0, manager.GetSharedOrganizationIds(1, 1).Count);
            Assert.IsTrue(manager.RemoveMember(council.organizationId, 1));
            Assert.AreEqual(1, manager.GetSharedOrganizationIds(1, 2).Count);
            Assert.AreEqual(league.organizationId, manager.GetSharedOrganizationIds(1, 2)[0]);

            var def = new EventDefinition
            {
                id = "editmode.diplomacy.organization_lifecycle", weight = 3, targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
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
            Assert.IsTrue(def.Validate(out string error), error);
        }

        [Test]
        public void OrganizationLeadershipTransfer_RequiresMemberAndValidates()
        {
            Assert.AreEqual(21, (int)EventEffectKind.OrganizationTransferLeadership);
            var manager = new DiplomaticOrganizationManager();
            var org = manager.CreateOrganization("council", "议事组织", 1, 1, 10);
            Assert.AreEqual(1, manager.GetLeaderRealm(org.organizationId));
            Assert.IsFalse(manager.SetLeaderRealm(org.organizationId, 2));
            Assert.AreEqual(1, manager.GetLeaderRealm(org.organizationId));
            Assert.IsTrue(manager.AddMember(org.organizationId, 2, 12));
            Assert.IsTrue(manager.SetLeaderRealm(org.organizationId, 2));
            Assert.AreEqual(2, manager.GetLeaderRealm(org.organizationId));
            Assert.IsFalse(manager.SetLeaderRealm(org.organizationId, 3));
            Assert.IsFalse(manager.SetLeaderRealm(999, 2));
            Assert.IsTrue(manager.DissolveOrganization(org.organizationId));
            Assert.IsFalse(manager.SetLeaderRealm(org.organizationId, 1));

            var def = new EventDefinition
            {
                id = "editmode.diplomacy.organization_leadership", weight = 2, targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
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
            Assert.IsTrue(def.Validate(out string error), error);
        }

        [Test]
        public void OrganizationSeizeLeadership_ContestEffectValidates()
        {
            Assert.AreEqual(22, (int)EventEffectKind.OrganizationSeizeLeadership);
            var manager = new DiplomaticOrganizationManager();
            var org = manager.CreateOrganization("council", "议事组织", 2, 2, 10);
            manager.AddMember(org.organizationId, 1, 12);
            Assert.AreEqual(2, manager.GetLeaderRealm(org.organizationId));
            Assert.IsTrue(manager.SetLeaderRealm(org.organizationId, 1));
            Assert.AreEqual(1, manager.GetLeaderRealm(org.organizationId));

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
                id = "editmode.diplomacy.organization_challenge", weight = 2,
                targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
                conditions = new List<EventConditionDefinition>
                {
                    new EventConditionDefinition { kind = EventConditionKind.TargetRealmSharesOrganization, subject = EventConditionSubject.TargetRealm }
                },
                options = new List<EventOptionDefinition> { option }
            };
            Assert.IsTrue(def.Validate(out string error), error);
        }

        [Test]
        public void OrganizationMemberRole_AppointAndValidate()
        {
            Assert.AreEqual(23, (int)EventEffectKind.OrganizationAppointRole);
            var manager = new DiplomaticOrganizationManager();
            var org = manager.CreateOrganization("council", "议事组织", 1, 1, 10);
            Assert.IsFalse(manager.SetMemberRole(org.organizationId, 2, "chair"));
            Assert.AreEqual(string.Empty, manager.GetMemberRole(org.organizationId, 2));
            Assert.IsTrue(manager.AddMember(org.organizationId, 2, 11, "member"));
            Assert.AreEqual("member", manager.GetMemberRole(org.organizationId, 2));
            Assert.IsTrue(manager.SetMemberRole(org.organizationId, 2, "chair"));
            Assert.AreEqual("chair", manager.GetMemberRole(org.organizationId, 2));
            Assert.AreEqual(1, manager.GetMemberRealmIdsByRole(org.organizationId, "CHAIR").Count);
            Assert.AreEqual(1, manager.GetMemberRealmIdsByRole(org.organizationId, "member").Count);
            Assert.IsFalse(manager.SetMemberRole(org.organizationId, 3, "chair"));
            Assert.IsTrue(manager.DissolveOrganization(org.organizationId));
            Assert.IsFalse(manager.SetMemberRole(org.organizationId, 1, "chair"));
            Assert.AreEqual(string.Empty, manager.GetMemberRole(org.organizationId, 1));
            Assert.AreEqual(0, manager.GetMemberRealmIdsByRole(org.organizationId, "chair").Count);

            var def = new EventDefinition
            {
                id = "editmode.diplomacy.organization_appointment", weight = 2,
                targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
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
            Assert.IsTrue(def.Validate(out string error), error);
        }

        [Test]
        public void OrganizationRoleCondition_RequiresSharedOrganizationAndRole()
        {
            Assert.AreEqual(27, (int)EventConditionKind.TargetRealmHasOrganizationRole);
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
            Assert.IsTrue(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm));
            condition.id = " CHAIR ";
            Assert.IsTrue(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm));
            condition.id = "observer";
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm));
            condition.id = "";
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, targetRealm));
            condition.id = "chair";
            var otherOrg = new EventRealmFacts { realmId = 3 };
            otherOrg.organizationIds.Add(8);
            otherOrg.organizationRoles[8] = new HashSet<string> { "chair" };
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, otherOrg));
            Assert.IsFalse(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, null));
            condition.negate = true;
            Assert.IsTrue(EventConditionEvaluator.Evaluate(condition, actor, target, actorRealm, otherOrg));
        }

        [Test]
        public void OrganizationVotingWeight_AndMotionTallyValidate()
        {
            Assert.AreEqual(24, (int)EventEffectKind.OrganizationSetVotingWeight);
            var manager = new DiplomaticOrganizationManager();
            var org = manager.CreateOrganization("council", "议事组织", 1, 1, 10);
            manager.AddMember(org.organizationId, 2, 11);
            manager.AddMember(org.organizationId, 3, 12);
            Assert.AreEqual(1f, manager.GetMemberVotingWeight(org.organizationId, 1), 1e-6f);
            Assert.AreEqual(3f, manager.GetTotalVotingWeight(org.organizationId), 1e-6f);
            Assert.IsFalse(manager.SetMemberVotingWeight(org.organizationId, 1, -1f));
            Assert.IsFalse(manager.SetMemberVotingWeight(org.organizationId, 1, float.NaN));
            Assert.IsFalse(manager.SetMemberVotingWeight(org.organizationId, 1, float.PositiveInfinity));
            Assert.IsFalse(manager.SetMemberVotingWeight(org.organizationId, 4, 2f));
            Assert.IsTrue(manager.SetMemberVotingWeight(org.organizationId, 2, 2f));
            Assert.AreEqual(4f, manager.GetTotalVotingWeight(org.organizationId), 1e-6f);
            var tieOrFail = manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int> { 2 });
            Assert.IsFalse(tieOrFail.passed);
            Assert.AreEqual(1f, tieOrFail.supportWeight, 1e-6f);
            Assert.AreEqual(2f, tieOrFail.opposeWeight, 1e-6f);
            Assert.AreEqual(1f, tieOrFail.abstainWeight, 1e-6f);
            Assert.AreEqual(1, tieOrFail.supportMembers);
            Assert.AreEqual(1, tieOrFail.opposeMembers);
            Assert.AreEqual(1, tieOrFail.abstainMembers);
            Assert.IsTrue(manager.SetMemberVotingWeight(org.organizationId, 2, 1f));
            var tied = manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int> { 2 });
            Assert.IsFalse(tied.passed);
            Assert.IsTrue(manager.SetMemberVotingWeight(org.organizationId, 2, 0.5f));
            var passed = manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int> { 2 });
            Assert.IsTrue(passed.passed);
            Assert.AreEqual(1f, passed.supportWeight, 1e-6f);
            Assert.AreEqual(0.5f, passed.opposeWeight, 1e-6f);
            var both = manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int> { 1 });
            Assert.AreEqual(1f, both.supportWeight, 1e-6f);
            Assert.AreEqual(0f, both.opposeWeight, 1e-6f);
            var snapshot = manager.Capture();
            var restored = new DiplomaticOrganizationManager();
            restored.Restore(snapshot);
            Assert.AreEqual(0.5f, restored.GetMemberVotingWeight(org.organizationId, 2), 1e-6f);
            Assert.IsTrue(manager.DissolveOrganization(org.organizationId));
            Assert.AreEqual(0f, manager.GetTotalVotingWeight(org.organizationId), 1e-6f);
            Assert.IsFalse(manager.TallyMotion(org.organizationId, new HashSet<int> { 1 }, new HashSet<int>()).passed);

            var def = new EventDefinition
            {
                id = "editmode.diplomacy.organization_weighting", weight = 2,
                targetPolicy = EventTargetPolicy.OrganizationMemberRuler,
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
            Assert.IsTrue(def.Validate(out string error), error);
        }

    [Test]
    public void EventSituation_ProgressClockStagesResolveAndFail()
    {
        var director = new EventSituationDirector();
        var def = new SituationDefinition
        {
            id = "editmode.situation.crisis",
            minProgress = 0f,
            maxProgress = 8f,
            startProgress = 4f,
            dailyDrift = -0.5f,
            stages = new List<SituationStageDefinition>
            {
                new SituationStageDefinition { threshold = 3, eventId = "evt.s3" },
                new SituationStageDefinition { threshold = 6, eventId = "evt.s6" }
            }
        };
        Assert.IsTrue(director.Register(def, out string error), error);
        Assert.IsFalse(director.Register(def, out _));
        var state = director.Start(def.id, 3, 10);
        Assert.IsNotNull(state);
        Assert.IsTrue(state.isActive);
        Assert.IsNull(director.Start(def.id, 3, 10), "同一政权不能重复启动同一事态");

        var transitions = director.Adjust(def.id, 3, 2f);
        Assert.AreEqual(1, transitions.Count);
        Assert.AreEqual(SituationTransitionKind.Stage, transitions[0].kind);
        Assert.AreEqual(1, transitions[0].stageIndex);
        Assert.AreEqual("evt.s6", transitions[0].eventId);

        var drift = director.Tick(12);
        Assert.AreEqual(0, drift.Count);
        Assert.AreEqual(5f, state.progress, 1e-5f);
        var resolved = director.Adjust(def.id, 3, 3f);
        Assert.AreEqual(1, resolved.Count);
        Assert.AreEqual(SituationTransitionKind.Resolved, resolved[0].kind);
        Assert.IsFalse(state.isActive);
        Assert.AreEqual(0, director.Adjust(def.id, 3, -1f).Count, "已解决事态不再接受调整");

        var failedState = director.Start("editmode.situation.second", 3, 0) ?? director.Start(def.id, 4, 0);
        Assert.IsNotNull(failedState);
        var fail = director.Adjust(def.id, 4, -10f);
        Assert.AreEqual(1, fail.Count);
        Assert.AreEqual(SituationTransitionKind.Failed, fail[0].kind);
        Assert.IsFalse(failedState.isActive);

        var snap = director.Capture();
        var restored = new EventSituationDirector();
        Assert.IsTrue(restored.Register(def, out _));
        restored.Restore(snap);
        Assert.IsNotNull(restored.GetState(def.id, 3));
    }


    [Test]
    public void SituationEffects_ValidateAndDriveProgress()
    {
        var startDef = new EventDefinition
        {
            id = "editmode.situation.start", weight = 1,
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "start", deterministicResultCode = "ok",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "ok", kind = EventEffectKind.SituationStart, detail = "court.faction_dispute" }
                    }
                }
            }
        };
        Assert.IsTrue(startDef.Validate(out string error), error);
        var bad = new EventDefinition
        {
            id = "editmode.situation.bad", weight = 1,
            options = new List<EventOptionDefinition>
            {
                new EventOptionDefinition
                {
                    optionId = "bad", deterministicResultCode = "ok",
                    outcomes = new List<TabletopChoiceBranch> { new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "ok" } },
                    effects = new List<EventEffectDefinition>
                    {
                        new EventEffectDefinition { resultCode = "ok", kind = EventEffectKind.SituationAdjust, detail = "" }
                    }
                }
            }
        };
        Assert.IsFalse(bad.Validate(out _), "SituationAdjust 缺少 detail 应校验失败");

        var director = new EventSituationDirector();
        var situation = new SituationDefinition
        {
            id = "court.faction_dispute", minProgress = 0f, maxProgress = 8f, startProgress = 4f,
            stages = new List<SituationStageDefinition> { new SituationStageDefinition { threshold = 6, eventId = "court.petition" } }
        };
        Assert.IsTrue(director.Register(situation, out _));
        Assert.IsNotNull(director.Start("court.faction_dispute", 1, 10));
        var transitions = director.Adjust("court.faction_dispute", 1, 2f);
        Assert.AreEqual(1, transitions.Count);
        Assert.AreEqual(SituationTransitionKind.Stage, transitions[0].kind);
        Assert.AreEqual("court.petition", transitions[0].eventId);
    }


    [Test]
    public void SituationApproaches_DriftBreakdownCostAndValidation()
    {
        var director = new EventSituationDirector();
        var def = new SituationDefinition
        {
            id = "editmode.situation.approach", minProgress = 0f, maxProgress = 8f, startProgress = 4f,
            dailyDrift = -0.25f,
            approaches = new List<SituationApproachDefinition>
            {
                new SituationApproachDefinition { key = "compromise", name = "调停", driftDelta = -0.2f, treasuryPerDay = 0.05f },
                new SituationApproachDefinition { key = "pressure", name = "施压", driftDelta = 0.25f, treasuryPerDay = 0.05f }
            }
        };
        Assert.IsTrue(def.Validate(out string error), error);
        var bad = new SituationDefinition
        {
            id = "editmode.situation.badapproach", maxProgress = 8f,
            approaches = new List<SituationApproachDefinition>
            {
                new SituationApproachDefinition { key = "dup", driftDelta = 0f },
                new SituationApproachDefinition { key = "dup", driftDelta = 0f }
            }
        };
        Assert.IsFalse(bad.Validate(out _), "重复 approach key 被拒绝");
        var badCost = new SituationDefinition
        {
            id = "editmode.situation.badcost", maxProgress = 8f,
            approaches = new List<SituationApproachDefinition>
            {
                new SituationApproachDefinition { key = "x", driftDelta = 0f, treasuryPerDay = -1f }
            }
        };
        Assert.IsFalse(badCost.Validate(out _), "负 treasuryPerDay 被拒绝");

        Assert.IsTrue(director.Register(def, out _));
        Assert.IsNotNull(director.Start(def.id, 1, 0));
        Assert.IsFalse(director.SetApproach(def.id, 1, "missing"), "未知 approach 不能设置");
        Assert.IsTrue(director.SetApproach(def.id, 1, "pressure"));
        Assert.AreEqual(0f, director.GetActiveDrift(def.id, 1), 1e-5f);
        var breakdown = director.GetDriftBreakdown(def.id, 1);
        Assert.AreEqual(2, breakdown.Count);
        Assert.AreEqual(-0.25f, breakdown[0].amount, 1e-5f);
        Assert.AreEqual(0.25f, breakdown[1].amount, 1e-5f);
        Assert.AreEqual("施压", breakdown[1].label);
        var tx = director.Tick(1);
        Assert.AreEqual(0, tx.Count);
        Assert.AreEqual(4f, director.GetState(def.id, 1).progress, 1e-5f);
        Assert.IsTrue(director.SetApproach(def.id, 1, "compromise"));
        Assert.AreEqual(-0.45f, director.GetActiveDrift(def.id, 1), 1e-5f);
        var snapshot = director.Capture();
        Assert.AreEqual("compromise", snapshot[0].approachKey);
        var restored = new EventSituationDirector();
        Assert.IsTrue(restored.Register(def, out _));
        restored.Restore(snapshot);
        Assert.AreEqual("compromise", restored.GetState(def.id, 1).approachKey);
    }

    [Test]
    public void EventSalience_DampensRepeatedCategoryAndExplainsSelection()
    {
        var policy = new EventSaliencePolicy
        {
            repeatWindowDays = 180, repeatDampenPercentPerEntry = 20, maxRepeatDampenPercent = 60,
            minimumEffectiveWeight = 1
        };
        Assert.AreEqual(8, EventCandidateSelector.ComputeEffectiveWeight(10, 1, 0, policy, out int dampen));
        Assert.AreEqual(20, dampen);
        Assert.AreEqual(4, EventCandidateSelector.ComputeEffectiveWeight(10, 4, 0, policy, out dampen));
        Assert.AreEqual(60, dampen, "衰减上限 60%");
        Assert.AreEqual(1, EventCandidateSelector.ComputeEffectiveWeight(1, 5, 0, policy, out _), "正权重至少保留 1");
        Assert.AreEqual(0, EventCandidateSelector.ComputeEffectiveWeight(0, 5, 0, policy, out _), "零权重仍为 0");

        var candidates = new List<EventCandidateInput>
        {
            new EventCandidateInput { eventId = "court.a", category = "court", baseWeight = 10, priority = 5 },
            new EventCandidateInput { eventId = "diplomacy.b", category = "diplomacy", baseWeight = 10, priority = 5 }
        };
        var recency = new List<EventCategoryRecency>
        {
            new EventCategoryRecency { category = "court", recentCount = 2, pendingCount = 1 }
        };
        var result = EventCandidateSelector.Select(candidates, recency, policy, 0);
        Assert.IsTrue(result.hasSelection);
        Assert.AreEqual("court.a", result.selectedEventId);
        Assert.AreEqual(4, result.scores[0].effectiveWeight, "10*(1-60%)=4");
        Assert.AreEqual(10, result.scores[1].effectiveWeight, "不同分类不受影响");
        Assert.AreEqual(14, result.totalEffectiveWeight);
        Assert.IsTrue(result.scores[0].explanation.Contains("近窗口同类=2") && result.scores[0].explanation.Contains("待决同类=1"));
        Assert.AreEqual("diplomacy.b", EventCandidateSelector.Select(candidates, recency, policy, 10).selectedEventId,
            "roll=10 落在第二候选区间");
        Assert.IsFalse(EventCandidateSelector.Select(candidates, recency, policy, 14).hasSelection, "越界 roll 不选中");
        var again = EventCandidateSelector.Select(candidates, recency, policy, 10);
        Assert.AreEqual(result.totalEffectiveWeight, again.totalEffectiveWeight, "同输入同总权重");
        Assert.AreEqual("diplomacy.b", again.selectedEventId, "确定性可复现");
    }

    [Test]
    public void EventSaliencePolicy_ConfigCloneAndValidation()
    {
        var policy = new EventSaliencePolicy
        {
            repeatWindowDays = 240, repeatDampenPercentPerEntry = 25,
            maxRepeatDampenPercent = 75, minimumEffectiveWeight = 2
        };
        Assert.IsTrue(policy.Validate(out string error), error);
        EventSaliencePolicy clone = policy.Clone();
        clone.repeatWindowDays = 30;
        Assert.AreEqual(240, policy.repeatWindowDays, "Clone 互不影响");
        Assert.AreEqual(75, clone.maxRepeatDampenPercent);
        var target = new EventSaliencePolicy();
        target.CopyFrom(policy);
        Assert.AreEqual(25, target.repeatDampenPercentPerEntry);
        Assert.AreEqual(2, target.minimumEffectiveWeight);

        Assert.IsFalse(new EventSaliencePolicy { repeatWindowDays = -1 }.Validate(out _), "负窗口非法");
        Assert.IsFalse(new EventSaliencePolicy { repeatDampenPercentPerEntry = -1 }.Validate(out _), "负衰减非法");
        Assert.IsFalse(new EventSaliencePolicy { maxRepeatDampenPercent = 91 }.Validate(out _), "上限>90 非法");
        Assert.IsFalse(new EventSaliencePolicy { minimumEffectiveWeight = -1 }.Validate(out _), "负下限非法");

        // D245 分组键：传入分组后的 recency 仍复用 D244 评分，未归组时由调用方回落到 category
        var candidates = new List<EventCandidateInput>
        {
            new EventCandidateInput { eventId = "court.faction_tension", category = "court.faction", baseWeight = 10 },
            new EventCandidateInput { eventId = "court.petition", category = "court", baseWeight = 10 }
        };
        var recency = new List<EventCategoryRecency>
        {
            new EventCategoryRecency { category = "court.faction", recentCount = 1, pendingCount = 0 }
        };
        List<EventCandidateScore> scores = EventCandidateSelector.Score(candidates, recency, new EventSaliencePolicy());
        Assert.AreEqual(8, scores[0].effectiveWeight);
        Assert.AreEqual(10, scores[1].effectiveWeight, "同 category 但不同 salienceGroup 互不衰减");
    }

    [Test]
    public void TabletopChoiceOutcomePreviews_ReflectBranchesAndProbabilities()
    {
        var rules = TabletopCheckRules.CreateDefault();
        var actor = new TabletopChoiceActorSnapshot { actorId = "1" };
        actor.SetAttribute(TabletopAttribute.Social, 50f);
        actor.SetSkill("diplomacy", 50f);
        var option = new TabletopChoiceOption
        {
            optionId = "preview.opt", resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Social, skillId = "diplomacy", difficulty = 15,
            outcomes = new List<TabletopChoiceBranch>
            {
                new TabletopChoiceBranch { outcome = TabletopOutcome.Failure, resultCode = "bad", resultSummary = "祸事", effectId = "e_fail", effectAmount = 3 },
                new TabletopChoiceBranch { outcome = TabletopOutcome.Success, resultCode = "good", resultSummary = "成事", effectId = "e_ok", effectAmount = 5 }
            }
        };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, actor, null, rules);
        Assert.AreEqual(4, preview.outcomePreviews.Count);
        double sum = 0;
        for (int i = 0; i < preview.outcomePreviews.Count; i++)
        {
            Assert.AreEqual(preview.bands[i].bandId, preview.outcomePreviews[i].bandId);
            Assert.AreEqual(preview.bands[i].probability, preview.outcomePreviews[i].probability, 1e-12);
            sum += preview.outcomePreviews[i].probability;
        }
        Assert.AreEqual(1.0, sum, 1e-9);
        var crit = preview.outcomePreviews.Find(x => x.bandId == "critical_success");
        Assert.IsNotNull(crit);
        Assert.AreEqual(TabletopOutcome.CriticalSuccess, crit.outcome);
        Assert.AreEqual("good", crit.resultCode, "大成功回落成功分支");
        Assert.AreEqual("e_ok", crit.effectId);
        var fail = preview.outcomePreviews.Find(x => x.bandId == "failure");
        Assert.AreEqual("bad", fail.resultCode);
        Assert.AreEqual("祸事", fail.resultSummary);

        option.resolution = TabletopChoiceResolution.Contest;
        option.targetAttribute = TabletopAttribute.Social;
        option.targetSkillId = "diplomacy";
        option.winsNeeded = 1;
        TabletopChoicePreview contest = TabletopChoiceEngine.BuildPreview(option, actor, actor, rules);
        Assert.AreEqual(2, contest.outcomePreviews.Count);
        Assert.AreEqual(1.0, contest.outcomePreviews[0].probability + contest.outcomePreviews[1].probability, 1e-9);
        Assert.AreEqual("good", contest.outcomePreviews[0].resultCode);
        Assert.AreEqual("bad", contest.outcomePreviews[1].resultCode);
    }

    [Test]
    public void RollMode_AdvantageDisadvantageDistributionAndRolls()
    {
        TabletopDistribution adv = new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage).BuildDistribution();
        TabletopDistribution dis = new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Disadvantage).BuildDistribution();
        Assert.AreEqual(39.0 / 400.0, adv.ProbabilityOf(20), 1e-12);
        Assert.AreEqual(1.0 / 400.0, adv.ProbabilityOf(1), 1e-12);
        Assert.AreEqual(39.0 / 400.0, dis.ProbabilityOf(1), 1e-12);
        Assert.AreEqual(1.0 / 400.0, dis.ProbabilityOf(20), 1e-12);
        Assert.AreEqual(13.825, adv.mean, 1e-12);
        Assert.AreEqual(7.175, dis.mean, 1e-12);
        Assert.AreEqual(4, new TabletopDiceExpression(1, 20, 3, TabletopRollMode.Advantage).BuildDistribution().minTotal);

        var actor = new TabletopChoiceActorSnapshot { actorId = "1" };
        actor.SetAttribute(TabletopAttribute.Social, 50f);
        actor.SetSkill("diplomacy", 50f);
        var option = new TabletopChoiceOption
        {
            optionId = "adv", resolution = TabletopChoiceResolution.SingleCheck,
            attribute = TabletopAttribute.Social, skillId = "diplomacy", difficulty = 15,
            rollMode = TabletopRollMode.Advantage
        };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, actor, null, TabletopCheckRules.CreateDefault());
        Assert.AreEqual(TabletopRollMode.Advantage, preview.rollMode);
        Assert.AreEqual(TabletopRollMode.Advantage, preview.actorProfile.dice.rollMode);
        Assert.AreEqual(TabletopRollMode.Advantage, preview.actorProfile.EffectiveDice.rollMode);
        option.rollMode = TabletopRollMode.Disadvantage;
        TabletopChoicePreview disPreview = TabletopChoiceEngine.BuildPreview(option, actor, null, TabletopCheckRules.CreateDefault());
        Assert.Less(disPreview.successProbability, preview.successProbability);
        var ev = new EventOptionDefinition { optionId = "e", rollMode = TabletopRollMode.Advantage, targetRollMode = TabletopRollMode.Disadvantage };
        Assert.AreEqual(TabletopRollMode.Advantage, ev.ToChoiceOption().rollMode);
        Assert.AreEqual(TabletopRollMode.Disadvantage, ev.ToChoiceOption().targetRollMode);
    }

    [Test]
    public void SituationApproachPreview_ReportsTradeoffsAffordabilityAndEndStates()
    {
        var director = new EventSituationDirector();
        var def = new SituationDefinition
        {
            id = "editmode.situation.preview", minProgress = 0f, maxProgress = 8f, startProgress = 4f,
            dailyDrift = -0.25f,
            approaches = new List<SituationApproachDefinition>
            {
                new SituationApproachDefinition { key = "compromise", name = "调停", driftDelta = -0.2f, treasuryPerDay = 0.05f },
                new SituationApproachDefinition { key = "pressure", name = "施压", driftDelta = 0.25f, treasuryPerDay = 0.05f }
            }
        };
        Assert.IsTrue(director.Register(def, out _));
        SituationApproachPreview idle = director.GetApproachPreview(def.id, 1, 10f);
        Assert.IsNotNull(idle);
        Assert.IsFalse(idle.isActive);
        Assert.AreEqual("situation_not_active", idle.disabledReason);
        Assert.AreEqual(2, idle.options.Count);

        director.Start(def.id, 1, 0);
        SituationApproachPreview preview = director.GetApproachPreview(def.id, 1, 0.01f);
        Assert.IsTrue(preview.isActive);
        Assert.AreEqual(-0.25f, preview.currentEffectiveDrift, 1e-5f);
        SituationApproachOptionPreview comp = preview.options.Find(x => x.key == "compromise");
        Assert.IsNotNull(comp);
        Assert.AreEqual(-0.45f, comp.effectiveDrift, 1e-5f);
        Assert.IsFalse(comp.isAffordable);
        Assert.AreEqual(9, comp.daysToFail);
        Assert.AreEqual(-1, comp.daysToResolve);
        SituationApproachOptionPreview press = preview.options.Find(x => x.key == "pressure");
        Assert.AreEqual(0f, press.effectiveDrift, 1e-5f);
        Assert.AreEqual(-1, press.daysToFail);
        Assert.IsTrue(director.GetApproachPreview(def.id, 1, 0.05f).options.Find(x => x.key == "compromise").isAffordable);
        director.SetApproach(def.id, 1, "compromise");
        SituationApproachPreview withComp = director.GetApproachPreview(def.id, 1, 0.2f);
        Assert.AreEqual("compromise", withComp.currentApproachKey);
        Assert.IsTrue(withComp.canClearApproach);
        Assert.IsTrue(withComp.options.Find(x => x.key == "compromise").isCurrent);
        Assert.AreEqual(-0.45f, withComp.currentEffectiveDrift, 1e-5f);
        director.Adjust(def.id, 1, 100f);
        SituationApproachPreview ended = director.GetApproachPreview(def.id, 1, 0.2f);
        Assert.IsFalse(ended.isActive);
        Assert.AreEqual("situation_ended", ended.disabledReason);
        Assert.IsFalse(ended.options[0].isAvailable);
        Assert.AreEqual("situation_ended", ended.options[0].disabledReason);
    }

    [Test]
    public void EventNotificationTier_DefaultsToStandardAndEscalatesExpiringAmbient()
    {
        var def = new EventDefinition { id = "editmode.notification", weight = 1, expiresInDays = 10,
            options = new List<EventOptionDefinition> { new EventOptionDefinition { optionId = "ok", label = "好" } } };
        Assert.IsTrue(def.Validate(out _));
        Assert.AreEqual(EventMessageTier.Standard, EventNotificationRules.Resolve(def, 0).tier);
        def.messageTier = "ambient";
        Assert.IsTrue(def.Validate(out _));
        EventNotificationPresentation far = EventNotificationRules.Resolve(def, 5);
        Assert.AreEqual(EventMessageTier.Ambient, far.tier);
        Assert.IsFalse(far.escalated);
        EventNotificationPresentation near = EventNotificationRules.Resolve(def, 2);
        Assert.AreEqual(EventMessageTier.Standard, near.tier);
        Assert.IsTrue(near.escalated);
        Assert.AreEqual("ambient_expiring_soon", near.reason);
        def.messageTier = "loud";
        Assert.IsFalse(def.Validate(out _));
    }

    [Test]
    public void PassiveAndGroupChecks_FollowHalfMajorityAndPassiveAdjustments()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        TabletopCheckProfile normal = TabletopCheckProfile.Create(new TabletopDiceExpression(1, 20), 4);
        TabletopPassiveCheckResult passive = TabletopPassiveCheck.Evaluate(normal, 14, rules);
        Assert.AreEqual(14, passive.total);
        Assert.IsTrue(passive.isSuccess);
        TabletopPassiveCheckResult adv = TabletopPassiveCheck.Evaluate(
            TabletopCheckProfile.Create(new TabletopDiceExpression(1, 20, 0, TabletopRollMode.Advantage), 4), 14, rules);
        Assert.AreEqual(19, adv.total);
        Assert.AreEqual(5, adv.rollModeAdjustment);
        Assert.AreEqual(2, TabletopGroupCheck.NeededSuccesses(3));
        Assert.AreEqual(2, TabletopGroupCheck.NeededSuccesses(4));
        double p2 = TabletopGroupCheck.ComputeSuccessProbability(
            new List<TabletopCheckProfile> { TabletopCheckProfile.Create(new TabletopDiceExpression(1, 20), 0), TabletopCheckProfile.Create(new TabletopDiceExpression(1, 20), 0) },
            11, rules);
        Assert.AreEqual(0.75, p2, 1e-9);
        TabletopGroupCheckResult group = TabletopGroupCheck.Resolve(
            new List<TabletopCheckProfile> { TabletopCheckProfile.Create(new TabletopDiceExpression(1, 20), 30), TabletopCheckProfile.Create(new TabletopDiceExpression(1, 20), 30), TabletopCheckProfile.Create(new TabletopDiceExpression(1, 20), -30) },
            new List<string> { "a", "b", "c" }, 11, new System.Random(12345), rules);
        Assert.AreEqual(2, group.successes);
        Assert.IsTrue(group.groupSucceeds);
        Assert.IsFalse(group.allSucceeded);
    }

    [Test]
    public void RollModeSources_AnyAdvantageAndAnyDisadvantageCancelRegardlessOfCount()
    {
        TabletopRollModeResolution both = TabletopRollModeRules.Resolve(new List<TabletopRollMode>
        {
            TabletopRollMode.Disadvantage, TabletopRollMode.Disadvantage, TabletopRollMode.Advantage
        });
        Assert.AreEqual(TabletopRollMode.Normal, both.mode);
        Assert.IsTrue(both.cancelled);
        Assert.AreEqual("cancelled_advantage_and_disadvantage", both.reason);
        Assert.AreEqual(1, both.advantageSourceIds.Count);
        Assert.AreEqual(2, both.disadvantageSourceIds.Count);
        TabletopRollModeResolution onlyAdv = TabletopRollModeRules.Resolve(TabletopRollMode.Advantage,
            new List<TabletopRollMode> { TabletopRollMode.Advantage });
        Assert.AreEqual(TabletopRollMode.Advantage, onlyAdv.mode);
        Assert.IsFalse(onlyAdv.cancelled);
        TabletopCheckProfile profile = CharacterCheckProfiles.BuildFromValues(60f, 50f, TabletopCheckRules.CreateDefault(),
            0, null, TabletopRollMode.Advantage, new List<TabletopRollMode> { TabletopRollMode.Disadvantage });
        Assert.AreEqual(TabletopRollMode.Normal, profile.dice.rollMode);
    }

    [Test]
    public void ChoiceAdditionalRollModes_CancelExplicitAdvantageAndCopyFromEventOptions()
    {
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        var actor = new TabletopChoiceActorSnapshot { actorId = "actor" };
        actor.SetAttribute(TabletopAttribute.Prowess, 60f);
        actor.SetSkill("might", 50f);
        var option = new TabletopChoiceOption
        {
            optionId = "o", resolution = TabletopChoiceResolution.SingleCheck, attribute = TabletopAttribute.Prowess,
            skillId = "might", difficulty = 20, rollMode = TabletopRollMode.Advantage,
            additionalRollModes = new List<TabletopRollMode> { TabletopRollMode.Disadvantage }
        };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, actor, null, rules);
        Assert.AreEqual(TabletopRollMode.Normal, preview.rollMode);
        Assert.IsTrue(preview.rollModeResolution.cancelled);
        Assert.AreEqual(TabletopRollMode.Normal, preview.actorProfile.dice.rollMode);

        var def = new EventOptionDefinition { optionId = "e", label = "e", additionalRollModes = new List<int> { 1, 2 } };
        TabletopChoiceOption converted = def.ToChoiceOption();
        Assert.AreEqual(2, converted.additionalRollModes.Count);
        Assert.AreEqual(TabletopRollMode.Advantage, converted.additionalRollModes[0]);
        Assert.AreEqual(TabletopRollMode.Disadvantage, converted.additionalRollModes[1]);
        var bad = new EventDefinition { id = "bad.event", weight = 1,
            options = new List<EventOptionDefinition> { new EventOptionDefinition { optionId = "bad", label = "bad", additionalRollModes = new List<int> { 3 } } } };
        Assert.IsFalse(bad.Validate(out _));
    }

    [Test]
    public void ConditionRollSources_LowHealthHitsPhysicalAndHighStressHitsMentalOnly()
    {
        var wounded = new CharacterConditionRollSourceInput { health = 30f, stress = 10f };
        var physical = CharacterConditionRollSources.BuildSources(TabletopAttribute.Prowess, wounded);
        Assert.AreEqual(1, physical.Count);
        Assert.AreEqual("condition_low_health", physical[0].sourceId);
        Assert.AreEqual(TabletopRollMode.Disadvantage, physical[0].mode);
        Assert.AreEqual(0, CharacterConditionRollSources.BuildSources(TabletopAttribute.Social, wounded).Count);
        var stressed = new CharacterConditionRollSourceInput { health = 80f, stress = 60f };
        Assert.AreEqual(1, CharacterConditionRollSources.BuildSources(TabletopAttribute.Social, stressed).Count);
        Assert.AreEqual(0, CharacterConditionRollSources.BuildSources(TabletopAttribute.Prowess, stressed).Count);
        Assert.AreEqual(TabletopRollMode.Disadvantage, CharacterConditionRollSources.Resolve(TabletopAttribute.Prowess, wounded).mode);
    }

    [Test]
    public void BasicAbilityCheckProfiles_UseRefinedTwelveAbilitiesAndGroupConditionSources()
    {
        var abilities = new BasicAbilities
        {
            strength = 80f, coordination = 60f, endurance = 40f,
            memory = 70f, logic = 50f, inspiration = 30f,
            eloquence = 90f, insight = 50f, charisma = 70f,
            observation = 20f, intuition = 40f, reaction = 60f
        };
        Assert.AreEqual(80f, TabletopBasicAbilityRules.GetValue(abilities, TabletopBasicAbility.Strength));
        Assert.AreEqual(TabletopAbilityGroup.Perception, TabletopBasicAbilityRules.GetGroup(TabletopBasicAbility.Reaction));
        Assert.AreEqual(60f, TabletopBasicAbilityRules.GetGroupValue(abilities, TabletopAbilityGroup.Physique), 1e-4f);
        Assert.AreEqual(70f, TabletopBasicAbilityRules.GetGroupValue(abilities, TabletopAbilityGroup.Diplomacy), 1e-4f);
        TabletopCheckProfile profile = BasicAbilityCheckProfiles.Build(abilities, TabletopBasicAbility.Strength, TabletopCheckRules.CreateDefault(), 2);
        Assert.AreEqual(80f, profile.attributeValue);
        Assert.AreEqual(3, profile.attributeModifier);
        Assert.AreEqual(5, profile.modifier);
        var wounded = new CharacterConditionRollSourceInput { health = 20f, stress = 10f };
        Assert.AreEqual(1, CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Endurance, wounded).Count);
        Assert.AreEqual(0, CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Insight, wounded).Count);
        var stressed = new CharacterConditionRollSourceInput { health = 90f, stress = 70f };
        Assert.AreEqual(1, CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Logic, stressed).Count);
        Assert.AreEqual(0, CharacterConditionRollSources.BuildSources(TabletopBasicAbility.Observation, stressed).Count);
    }

    [Test]
    public void ChoiceEngine_MigratesLegacyAttributesToBasicAbilitiesAndSpecialties()
    {
        var actor = new TabletopChoiceActorSnapshot { actorId = "rich" };
        float[] values = { 80f, 60f, 40f, 70f, 50f, 30f, 90f, 50f, 70f, 20f, 40f, 60f };
        for (int i = 0; i < 12; i++) actor.SetBasicAbility((TabletopBasicAbility)i, values[i]);
        actor.SetSpecialtyValue(SpecialtyType.Social, 60f);
        TabletopCheckRules rules = TabletopCheckRules.CreateDefault();
        var socialOption = new TabletopChoiceOption { optionId = "s", resolution = TabletopChoiceResolution.SingleCheck, attribute = TabletopAttribute.Social, difficulty = 15 };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(socialOption, actor, null, rules);
        Assert.AreEqual(90f, preview.actorProfile.attributeValue);
        Assert.AreEqual(4, preview.actorProfile.attributeModifier);
        Assert.AreEqual(60f, preview.actorProfile.skillValue);
        Assert.AreEqual(10, preview.actorProfile.modifier);
        var groupOption = new TabletopChoiceOption { optionId = "g", resolution = TabletopChoiceResolution.SingleCheck, abilityGroup = "physique", difficulty = 15 };
        Assert.AreEqual(60f, TabletopChoiceEngine.BuildPreview(groupOption, actor, null, rules).actorProfile.attributeValue, 1e-4f);
        var def = new EventOptionDefinition { optionId = "ev", label = "ev", basicAttribute = "insight", specialtySkill = "conspiracy" };
        Assert.AreEqual("insight", def.ToChoiceOption().basicAttribute);
        var bad = new EventDefinition { id = "bad", weight = 1, options = new List<EventOptionDefinition> { new EventOptionDefinition { optionId = "b", label = "b", basicAttribute = "luck" } } };
        Assert.IsFalse(bad.Validate(out _));
    }

    [Test]
    public void ChoiceRequirements_UseBasicAbilitySpecialtyPracticeAndUnlockedPerk()
    {
        var actor = new TabletopChoiceActorSnapshot { actorId = "rich" };
        float[] values = { 80f, 60f, 40f, 70f, 50f, 30f, 90f, 50f, 70f, 20f, 40f, 60f };
        for (int i = 0; i < 12; i++) actor.SetBasicAbility((TabletopBasicAbility)i, values[i]);
        actor.SetSpecialtyValue(SpecialtyType.Management, 55f);
        actor.SetSpecialtyValue(SpecialtyType.Conspiracy, 65f);
        actor.SetSpecialtyPracticeValue(SpecialtyType.Conspiracy, 320f);
        actor.AddPerk("field_survey");

        Assert.IsTrue(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.BasicAttributeAtLeast, basicAttribute = "logic", threshold = 50f }.IsSatisfied(actor));
        Assert.IsFalse(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.BasicAttributeAtLeast, basicAttribute = "logic", threshold = 51f }.IsSatisfied(actor));
        Assert.IsTrue(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AbilityGroupAtLeast, abilityGroup = "mind", threshold = 50f }.IsSatisfied(actor));
        Assert.IsTrue(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyAtLeast, specialtySkill = "conspiracy", threshold = 65f }.IsSatisfied(actor));
        Assert.IsTrue(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast, specialtySkill = "conspiracy", threshold = 320f }.IsSatisfied(actor));
        Assert.IsFalse(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast, specialtySkill = "conspiracy", threshold = 321f }.IsSatisfied(actor));
        Assert.IsTrue(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.PerkUnlocked, perkId = "field_survey" }.IsSatisfied(actor));
        Assert.IsFalse(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.PerkUnlocked, perkId = "night_raid" }.IsSatisfied(actor));
        // 旧 AttributeAtLeast 的数值原本是 0–100 专长派生值：Management 映射到专长管理值而非基本能力 logic。
        Assert.IsTrue(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Management, threshold = 55f }.IsSatisfied(actor));
        Assert.IsFalse(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.AttributeAtLeast, attribute = TabletopAttribute.Management, threshold = 56f }.IsSatisfied(actor));

        var facts = new EventActorFacts { characterId = 5 };
        facts.basicAbilities[(int)TabletopBasicAbility.Logic] = 50f;
        facts.basicAbilities[(int)TabletopBasicAbility.Memory] = 70f;
        facts.basicAbilities[(int)TabletopBasicAbility.Inspiration] = 30f;
        facts.hasBasicAbilities = true;
        facts.specialties[(int)SpecialtyType.Conspiracy] = 65f;
        facts.specialtyPractice[(int)SpecialtyType.Conspiracy] = 320f;
        facts.unlockedPerks.Add("field_survey");
        Assert.IsTrue(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.BasicAttributeAtLeast, basicAttribute = "logic", threshold = 50f }, facts, null, null));
        Assert.IsTrue(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.AbilityGroupAtLeast, abilityGroup = "mind", threshold = 50f }, facts, null, null));
        Assert.IsTrue(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.SpecialtyPracticeAtLeast, specialtySkill = "conspiracy", threshold = 320f }, facts, null, null));
        Assert.IsTrue(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.PerkUnlocked, perkId = "field_survey" }, facts, null, null));
        Assert.IsFalse(EventConditionEvaluator.Evaluate(new EventConditionDefinition { kind = EventConditionKind.PerkUnlocked, perkId = "night_raid" }, facts, null, null));

    }


    [Test]
    public void SpecialtyTreeTokens_UseParentSpecialtyValueAndGateChoices()
    {
        var actor = new TabletopChoiceActorSnapshot { actorId = "trees" };
        for (int i = 0; i < 12; i++) actor.SetBasicAbility((TabletopBasicAbility)i, 50f);
        actor.SetSpecialtyValue(SpecialtyType.Military, 45f);
        actor.SetSpecialtyValue(SpecialtyType.Management, 55f);
        actor.SetSpecialtyPracticeValue(SpecialtyType.Management, 200f);

        var option = new TabletopChoiceOption
        {
            optionId = "logi", resolution = TabletopChoiceResolution.SingleCheck,
            basicAttribute = "logic", specialtySkill = "logistics", difficulty = 15
        };
        TabletopChoicePreview preview = TabletopChoiceEngine.BuildPreview(option, actor, null, TabletopCheckRules.CreateDefault());
        Assert.AreEqual(45f, preview.actorProfile.skillValue);
        Assert.AreEqual("logistics", preview.actorSpecialtySkill);
        Assert.IsTrue(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyAtLeast, specialtySkill = "strategy", threshold = 45f }.IsSatisfied(actor));
        Assert.IsTrue(new TabletopChoiceRequirement { kind = TabletopChoiceRequirementKind.SpecialtyPracticeAtLeast, specialtySkill = "finance", threshold = 200f }.IsSatisfied(actor));
        Assert.AreEqual(55f, actor.GetSpecialtyTreeValue(SpecialtySkillType.Finance));
        var def = new EventOptionDefinition { optionId = "o", label = "o", specialtySkill = "foreign_affairs" };
        Assert.IsTrue(new EventDefinition { id = "tree", weight = 1, options = new List<EventOptionDefinition> { def } }.Validate(out _));
    }
    }
}
