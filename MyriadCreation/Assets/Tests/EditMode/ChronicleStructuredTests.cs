using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Contracts;
using MyriadCreation.Simulation.Events;
using MyriadCreation.Simulation.State;

namespace MyriadCreation.Tests.EditMode
{
    public class ChronicleStructuredTests
    {
        [Test]
        public void OldAdd_AutoStructured()
        {
            var chronicle = new Chronicle();
            chronicle.CurrentTick = 100;
            chronicle.CurrentYear = 2;

            var entry = chronicle.Add("war", "宣战", true, 1, 2);

            Assert.IsNotNull(entry);
            Assert.AreEqual(1, entry.entryId);
            Assert.AreEqual(100, entry.tick);
            Assert.AreEqual(2, entry.year);
            Assert.AreEqual("war", entry.eventType);
            Assert.AreEqual("宣战", entry.description);
            Assert.IsTrue(entry.major);
            Assert.AreEqual(2, entry.participants.Count);
            Assert.AreEqual(1, entry.participants[0]);
            Assert.AreEqual(2, entry.participants[1]);

            Assert.AreEqual(2, entry.schemaVersion);
            Assert.AreEqual("chronicle:1", entry.eventId);
            Assert.AreEqual(100, entry.startDay);
            Assert.AreEqual(100, entry.endDay);
            Assert.AreEqual(100, entry.recordedDay);
            Assert.AreEqual("day", entry.timePrecision);
            Assert.AreEqual(1f, entry.certainty01, 0.0001f);
            Assert.IsTrue(entry.isPublic);
            Assert.AreEqual("宣战", entry.publicDescription);

            Assert.AreEqual(2, entry.structuredParticipants.Count);
            Assert.AreEqual(1, entry.structuredParticipants[0].entityId);
            Assert.AreEqual("realm", entry.structuredParticipants[0].entityKind);
            Assert.AreEqual("participant", entry.structuredParticipants[0].role);

            Assert.AreEqual(1, entry.sources.Count);
            Assert.AreEqual("simulation_observation", entry.sources[0].kind);
            Assert.AreEqual(100, entry.sources[0].observedDay);
            Assert.AreEqual(1f, entry.sources[0].reliability01, 0.0001f);
        }

        [Test]
        public void Add_ChronicleEntry_Raw()
        {
            var chronicle = new Chronicle();
            chronicle.CurrentTick = 50;

            var raw = new ChronicleEntry
            {
                eventType = "custom",
                description = "自定义",
                major = false
            };
            var result = chronicle.Add(raw);

            Assert.AreEqual(1, result.entryId);
            Assert.AreEqual("custom", result.eventType);
            Assert.AreEqual(50, result.tick);

            var duplicate = chronicle.Add(new ChronicleEntry
            {
                entryId = result.entryId,
                eventType = "duplicate",
                description = "不得复用旧 ID"
            });
            Assert.AreEqual(2, duplicate.entryId);
            Assert.AreEqual(2, chronicle.GetEntries().Select(e => e.entryId).Distinct().Count());
        }

        [Test]
        public void FactAndBroadcast_Separated()
        {
            var chronicle = new Chronicle();
            chronicle.CurrentTick = 10;

            var entry = chronicle.Add("economy", "事实描述", false);
            Assert.AreEqual("事实描述", entry.description);
            Assert.IsFalse(entry.isPublic);
            Assert.IsNull(entry.publicDescription);

            var major = chronicle.Add("war", "战争事实", true);
            Assert.AreEqual("战争事实", major.description);
            Assert.IsTrue(major.isPublic);
            Assert.AreEqual("战争事实", major.publicDescription);
        }

        [Test]
        public void Revise_CreatesChain()
        {
            var chronicle = new Chronicle();
            chronicle.CurrentTick = 10;

            var original = chronicle.Add("war", "旧描述", true, 5);
            // 模拟旧结构化记录缺少种类与角色；修订时应回退并与旧 participants 去重。
            original.structuredParticipants[0].entityKind = null;
            original.structuredParticipants[0].role = null;
            int origId = original.entryId;
            chronicle.CurrentTick = 20;

            var revision = chronicle.Revise(origId, "修订描述", "公开修订", 0.8f);

            Assert.IsNotNull(revision);
            Assert.AreEqual(2, revision.entryId);
            Assert.AreEqual(origId, revision.revisionOfEntryId);
            Assert.AreEqual("修订描述", revision.description);
            Assert.AreEqual("公开修订", revision.publicDescription);
            Assert.AreEqual(0.8f, revision.certainty01, 0.0001f);
            Assert.AreEqual(20, revision.recordedDay);

            Assert.AreEqual(revision.entryId, original.replacedByEntryId);
            Assert.AreEqual(1, revision.causeEntryIds.Count);
            Assert.AreEqual(origId, revision.causeEntryIds[0]);

            // structuredParticipants 应迁移旧 participants，并补全旧结构化字段而不产生重复项。
            var migratedParticipants = revision.structuredParticipants
                .Where(p => p.entityId == 5 && p.entityKind == "realm")
                .ToList();
            Assert.AreEqual(1, migratedParticipants.Count);
            Assert.AreEqual("participant", migratedParticipants[0].role);
        }

        [Test]
        public void Max500_Limit()
        {
            var chronicle = new Chronicle();
            for (int i = 0; i < 520; i++)
            {
                chronicle.Add("info", $"e{i}");
            }
            Assert.AreEqual(500, chronicle.Count);
            var entries = chronicle.GetEntries();
            Assert.AreEqual(500, entries.Count);
            // 最早的是 e20
            Assert.AreEqual("e20", entries[0].description);
        }

        [Test]
        public void PublicQuery_ByEntryId()
        {
            var chronicle = new Chronicle();
            var pub = chronicle.Add("war", "公开", true);
            var hidden = chronicle.Add("spy", "秘密", false);

            var found = chronicle.GetPublicEntryById(pub.entryId);
            Assert.IsNotNull(found);
            Assert.AreEqual(pub.entryId, found.entryId);

            var notFound = chronicle.GetPublicEntryById(hidden.entryId);
            Assert.IsNull(notFound);
        }

        [Test]
        public void PublicQuery_AfterEntryId()
        {
            var chronicle = new Chronicle();
            var e1 = chronicle.Add("war", "第一条", true);
            var e2 = chronicle.Add("peace", "第二条", true);
            var e3 = chronicle.Add("spy", "第三条", false);
            var e4 = chronicle.Add("economy", "第四条", true);

            var after = chronicle.GetPublicEntriesAfter(e1.entryId, 10);
            // 应返回 e2 和 e4（e3 不是公开的）
            Assert.AreEqual(2, after.Count);
            Assert.AreEqual(e2.entryId, after[0].entryId);
            Assert.AreEqual(e4.entryId, after[1].entryId);
        }

        [Test]
        public void RestoreEntries_OldArchive_MissingFields()
        {
            var chronicle = new Chronicle();
            var oldEntries = new List<ChronicleEntry>
            {
                new ChronicleEntry
                {
                    entryId = 7,
                    tick = 5,
                    year = 1,
                    eventType = "old",
                    description = "旧记录",
                    major = true,
                    participants = new List<int> { 3 }
                }
            };
            chronicle.RestoreEntries(oldEntries, 10, 2);

            var entries = chronicle.GetEntries();
            Assert.AreEqual(1, entries.Count);
            var e = entries[0];
            Assert.AreEqual(7, e.entryId);
            Assert.AreEqual("旧记录", e.description);
            Assert.AreEqual(1, e.schemaVersion); // 缺省按旧记录 v1，恢复时不误标为 v2
            Assert.AreEqual("chronicle:7", e.eventId);
            Assert.AreEqual(5, e.startDay); // tick 回退
            Assert.AreEqual(5, e.endDay);
            Assert.AreEqual(5, e.recordedDay);
            Assert.AreEqual("day", e.timePrecision);
            Assert.AreEqual(1f, e.certainty01, 0.0001f);
            Assert.IsTrue(e.isPublic); // major 旧记录默认 isPublic=true
            Assert.AreEqual("旧记录", e.publicDescription);
            Assert.AreEqual(1, e.structuredParticipants.Count);
            Assert.AreEqual(3, e.structuredParticipants[0].entityId);
            Assert.AreEqual("realm", e.structuredParticipants[0].entityKind);
        }

        [Test]
        public void RestoreEntries_NextIdTracked()
        {
            var chronicle = new Chronicle();
            var oldEntries = new List<ChronicleEntry>
            {
                new ChronicleEntry { entryId = 5, tick = 1, year = 1, eventType = "a", description = "a" },
                new ChronicleEntry { entryId = 12, tick = 2, year = 1, eventType = "b", description = "b" }
            };
            chronicle.RestoreEntries(oldEntries, 3, 1);
            var next = chronicle.Add("c", "c");
            Assert.AreEqual(13, next.entryId);
        }

        [Test]
        public void RestoreEntries_Schema2WithoutPublicText_DoesNotExposeFactDescription()
        {
            var chronicle = new Chronicle();
            chronicle.RestoreEntries(new[]
            {
                new ChronicleEntry
                {
                    entryId = 3,
                    schemaVersion = 2,
                    eventType = "secret",
                    description = "内部事实",
                    isPublic = true,
                    publicDescription = null
                }
            }, 10, 1);

            ChronicleEntry restored = chronicle.GetEntries()[0];
            Assert.AreEqual("内部事实", restored.description);
            Assert.IsTrue(restored.isPublic);
            Assert.IsNull(restored.publicDescription);
        }

        [Test]
        public void GameWorldEventPipeline_UsesCalendarCauseSourceAndSafePublicText()
        {
            var world = new UnityEngine.GameObject("ChronicleEventPipeline").AddComponent<MyriadCreation.Simulation.WorldState.GameWorld>();
            try
            {
                world.mapWidth = 4;
                world.mapHeight = 4;
                world.calendar.daysPerYear = 100;
                world.InitializeWorld();
                world.currentYear = 2;
                world.currentDay = 3;
                var processEvents = typeof(MyriadCreation.Simulation.WorldState.GameWorld).GetMethod(
                    "ProcessEvents", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(processEvents);

                world.EnqueueEvent(new GameEvent
                {
                    eventType = GameEventType.NaturalDisaster,
                    tileIndex = -1,
                    realmId = -1,
                    description = "内部震源计算细节",
                    publicDescription = "北部发生地震",
                    sourceId = 7
                });
                processEvents.Invoke(world, null);

                ChronicleEntry first = world.GetChronicle().GetEntries()[0];
                Assert.AreEqual(202, first.startDay);
                Assert.AreEqual(2, first.year);
                Assert.AreEqual("内部震源计算细节", first.description);
                Assert.AreEqual("北部发生地震", first.publicDescription);
                Assert.AreEqual(0, first.structuredParticipants.Count);
                Assert.AreEqual(1, first.sources.Count);
                Assert.AreEqual(7, first.sources[0].sourceId);

                world.EnqueueEvent(new GameEvent
                {
                    eventType = GameEventType.NaturalDisaster,
                    tileIndex = -1,
                    realmId = -1,
                    description = "不得直接公开",
                    causeEventId = first.eventId
                });
                processEvents.Invoke(world, null);

                ChronicleEntry second = world.GetChronicle().GetEntries()[1];
                Assert.AreEqual(first.entryId, second.causeEntryIds[0]);
                Assert.AreEqual("不得直接公开", second.description);
                Assert.AreNotEqual(second.description, second.publicDescription);
                StringAssert.Contains("自然灾害", second.publicDescription);

                world.tiles[0].ownerRealmId = 2;
                world.EnqueueEvent(new GameEvent
                {
                    eventType = GameEventType.Famine,
                    tileIndex = 0,
                    severity = 10f
                });
                world.EnqueueEvent(new GameEvent { eventType = GameEventType.SeasonChange });
                processEvents.Invoke(world, null);

                ChronicleEntry famine = world.GetChronicle().GetEntries()[2];
                ChronicleEntry season = world.GetChronicle().GetEntries()[3];
                Assert.AreEqual(0, famine.locationTileIndex);
                Assert.AreEqual(2, famine.structuredParticipants[0].entityId);
                Assert.AreEqual(-1, season.locationTileIndex);
                Assert.AreEqual(0, season.structuredParticipants.Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(world.gameObject);
            }
        }

        [Test]
        public void ChroniclePersistence_RestoresStructuredFieldsAndAdvancesEventIds()
        {
            var world = new UnityEngine.GameObject("ChronicleSaveSource").AddComponent<MyriadCreation.Simulation.WorldState.GameWorld>();
            var restoredWorld = new UnityEngine.GameObject("ChronicleSaveTarget").AddComponent<MyriadCreation.Simulation.WorldState.GameWorld>();
            try
            {
                world.mapWidth = restoredWorld.mapWidth = 4;
                world.mapHeight = restoredWorld.mapHeight = 4;
                world.InitializeWorld();
                restoredWorld.InitializeWorld();
                ChronicleEntry original = world.GetChronicle().Add("war", "内部事实", true, 2);
                original.eventId = "evt:41";
                original.publicDescription = "公开战争摘要";
                original.certainty01 = 0.6f;
                original.causeEntryIds.Add(9);
                original.sources[0].sourceId = 8;

                var saved = MyriadCreation.Infrastructure.Save.ChroniclePersistence.Capture(world);
                MyriadCreation.Infrastructure.Save.ChroniclePersistence.Restore(restoredWorld, saved);

                ChronicleEntry restored = restoredWorld.GetChronicle().GetEntries()[0];
                Assert.AreEqual("内部事实", restored.description);
                Assert.AreEqual("公开战争摘要", restored.publicDescription);
                Assert.AreEqual(0.6f, restored.certainty01, 0.0001f);
                Assert.AreEqual(9, restored.causeEntryIds[0]);
                Assert.AreEqual(8, restored.sources[0].sourceId);
                Assert.AreEqual(2, restored.structuredParticipants[0].entityId);
                Assert.AreNotSame(original.sources[0], restored.sources[0]);

                restoredWorld.EnqueueEvent(new GameEvent
                {
                    eventType = GameEventType.NaturalDisaster,
                    tileIndex = -1,
                    realmId = -1
                });
                var processEvents = typeof(MyriadCreation.Simulation.WorldState.GameWorld).GetMethod(
                    "ProcessEvents", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                processEvents.Invoke(restoredWorld, null);
                Assert.AreEqual("evt:42", restoredWorld.GetChronicle().GetEntries()[1].eventId);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(world.gameObject);
                UnityEngine.Object.DestroyImmediate(restoredWorld.gameObject);
            }
        }

        [Test]
        public void EventPipeline_ThirtySpeedStepsOfBurstTraffic_DrainsWithoutDuplicatingIds()
        {
            var world = new UnityEngine.GameObject("ChronicleEventStress").AddComponent<MyriadCreation.Simulation.WorldState.GameWorld>();
            try
            {
                world.mapWidth = 4;
                world.mapHeight = 4;
                world.InitializeWorld();
                const int speedSteps = 30;
                const int eventsPerStep = 1000;
                const int total = speedSteps * eventsPerStep;
                for (int i = 0; i < total; i++)
                {
                    world.EnqueueEvent(new GameEvent
                    {
                        eventType = GameEventType.EconomicCrisis,
                        realmId = -1,
                        description = "30x 压力事件"
                    });
                }
                var processEvents = typeof(MyriadCreation.Simulation.WorldState.GameWorld).GetMethod(
                    "ProcessEvents", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var watch = System.Diagnostics.Stopwatch.StartNew();

                processEvents.Invoke(world, null);
                watch.Stop();

                Assert.AreEqual(0, world.PendingEventCount, "30 个高速步的事件量必须在同一批有界处理完");
                Assert.AreEqual(total, world.LastProcessedEventCount);
                var entries = world.GetChronicle().GetEntries();
                Assert.AreEqual(500, entries.Count, "编年史仍遵守既有 500 条 FIFO 上限");
                Assert.AreEqual("evt:29501", entries[0].eventId);
                Assert.AreEqual("evt:30000", entries[entries.Count - 1].eventId);
                Assert.AreEqual(500, entries.Select(entry => entry.eventId).Distinct().Count(), "压力下事件 ID 不得重复");
                TestContext.WriteLine($"EVENT_PIPELINE_30X_STRESS events={total} elapsed_ms={watch.ElapsedMilliseconds}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(world.gameObject);
            }
        }

        private sealed class ReentrantEventListener : IGameEventListener
        {
            private readonly MyriadCreation.Simulation.WorldState.GameWorld _world;
            private int _remaining = 1;
            public ReentrantEventListener(MyriadCreation.Simulation.WorldState.GameWorld world) => _world = world;
            public void OnGameEvent(GameEvent evt)
            {
                if (_remaining-- <= 0) return;
                _world.EnqueueEvent(new GameEvent
                {
                    eventType = GameEventType.EconomicCrisis,
                    realmId = -1,
                    description = "监听器后续事件"
                });
            }
        }

        [Test]
        public void EventPipeline_ReentrantListener_DefersNewEventToNextBatch()
        {
            var world = new UnityEngine.GameObject("ChronicleEventReentrant").AddComponent<MyriadCreation.Simulation.WorldState.GameWorld>();
            try
            {
                world.mapWidth = 4;
                world.mapHeight = 4;
                world.InitializeWorld();
                world.RegisterEventListener(new ReentrantEventListener(world));
                world.EnqueueEvent(new GameEvent { eventType = GameEventType.EconomicCrisis, realmId = -1 });
                var processEvents = typeof(MyriadCreation.Simulation.WorldState.GameWorld).GetMethod(
                    "ProcessEvents", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

                processEvents.Invoke(world, null);

                Assert.AreEqual(1, world.LastProcessedEventCount, "首批只处理调用前已经积压的事件");
                Assert.AreEqual(1, world.PendingEventCount, "监听器新事件必须留到下一批，不能让当前 tick 无限追赶");
                processEvents.Invoke(world, null);
                Assert.AreEqual(1, world.LastProcessedEventCount);
                Assert.AreEqual(0, world.PendingEventCount);
                Assert.AreEqual(2, world.GetChronicle().GetEntries().Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(world.gameObject);
            }
        }

        private sealed class SelfUnregisteringListener : IGameEventListener
        {
            private readonly MyriadCreation.Simulation.WorldState.GameWorld _world;
            public int Calls { get; private set; }
            public SelfUnregisteringListener(MyriadCreation.Simulation.WorldState.GameWorld world) => _world = world;
            public void OnGameEvent(GameEvent evt)
            {
                Calls++;
                _world.UnregisterEventListener(this);
            }
        }

        [Test]
        public void EventPipeline_ListenerCanUnregisterDuringCallback()
        {
            var world = new UnityEngine.GameObject("ChronicleEventListenerMutation").AddComponent<MyriadCreation.Simulation.WorldState.GameWorld>();
            try
            {
                world.mapWidth = 4;
                world.mapHeight = 4;
                world.InitializeWorld();
                var listener = new SelfUnregisteringListener(world);
                world.RegisterEventListener(listener);
                var processEvents = typeof(MyriadCreation.Simulation.WorldState.GameWorld).GetMethod(
                    "ProcessEvents", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                world.EnqueueEvent(new GameEvent { eventType = GameEventType.EconomicCrisis, realmId = -1 });
                world.EnqueueEvent(new GameEvent { eventType = GameEventType.EconomicCrisis, realmId = -1 });

                processEvents.Invoke(world, null);

                Assert.AreEqual(2, listener.Calls, "本批使用监听器快照，注销不得破坏正在进行的枚举");
                Assert.AreEqual(0, world.PendingEventCount);
                world.EnqueueEvent(new GameEvent { eventType = GameEventType.EconomicCrisis, realmId = -1 });
                processEvents.Invoke(world, null);
                Assert.AreEqual(2, listener.Calls, "下一批起已注销监听器不再接收事件");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(world.gameObject);
            }
        }

        [Test]
        public void ChronicleQueryAdapter_MapsCorrectly()
        {
            var world = new UnityEngine.GameObject("ChronicleTestWorld").AddComponent<MyriadCreation.Simulation.WorldState.GameWorld>();
            try
            {
                world.mapWidth = 4;
                world.mapHeight = 4;
                world.InitializeWorld();
                var chronicle = world.GetChronicle();
                chronicle.Add("war", "战争", true, 1);
                chronicle.Add("economy", "经济", true, 2);
                chronicle.Add("spy", "间谍", false, 3);

                var adapter = new MyriadCreation.Simulation.WorldState.ChronicleQueryAdapter(world);
                int latest = adapter.GetLatestChronicleEntryId();
                Assert.AreEqual(3, latest);

                var reports = adapter.GetPublicReportsAfter(0, 10);
                Assert.AreEqual(2, reports.Count); // spy 不是公开的
                Assert.AreEqual("war", reports[0].eventType);
                Assert.AreEqual("economy", reports[1].eventType);
                Assert.AreEqual(1f, reports[0].certainty, 0.0001f);

                var afterFirst = adapter.GetPublicReportsAfter(1, 10);
                Assert.AreEqual(1, afterFirst.Count);
                Assert.AreEqual(2, afterFirst[0].entryId);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(world.gameObject);
            }
        }
    }
}
