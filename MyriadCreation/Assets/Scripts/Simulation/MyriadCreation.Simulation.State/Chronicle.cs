using System;
using System.Collections.Generic;
using System.Linq;

namespace MyriadCreation.Simulation.State
{
    [Serializable]
    public class Chronicle
    {
        private readonly List<ChronicleEntry> _entries = new List<ChronicleEntry>();

        private int _nextEntryId = 1;

        private const int MaxEntries = 500;

        public int CurrentTick { get; set; }

        public int CurrentYear { get; set; } = 1;

        public int Count => _entries.Count;

        public ChronicleEntry Add(string eventType, string description, bool major = false, params int[] participants)
        {
            ChronicleEntry chronicleEntry = new ChronicleEntry
            {
                entryId = _nextEntryId++,
                tick = CurrentTick,
                year = CurrentYear,
                eventType = eventType,
                description = description,
                major = major,
                schemaVersion = 2,
                eventId = $"chronicle:{_nextEntryId - 1}",
                startDay = CurrentTick,
                endDay = CurrentTick,
                recordedDay = CurrentTick,
                timePrecision = "day",
                certainty01 = 1f,
                isPublic = major,
                publicDescription = major ? description : null
            };
            if (participants != null)
            {
                foreach (int pid in participants)
                {
                    // 旧 participants 的既有调用语义是 realmId；负值表示无参与者，不能落成实体。
                    if (pid < 0) continue;
                    chronicleEntry.participants.Add(pid);
                    chronicleEntry.structuredParticipants.Add(new ChronicleParticipant
                    {
                        entityId = pid,
                        entityKind = "realm",
                        role = "participant"
                    });
                }
            }
            chronicleEntry.sources.Add(new ChronicleSource
            {
                kind = "simulation_observation",
                observedDay = CurrentTick,
                reliability01 = 1f
            });
            _entries.Add(chronicleEntry);
            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveAt(0);
            }
            return chronicleEntry;
        }

        public ChronicleEntry Add(ChronicleEntry entry)
        {
            if (entry == null) return null;
            // 新增入口不复用旧 ID（包括已被 FIFO 淘汰的 ID），避免修订和公开查询命中歧义。
            if (entry.entryId <= 0 || entry.entryId < _nextEntryId)
            {
                entry.entryId = _nextEntryId++;
            }
            else
            {
                _nextEntryId = entry.entryId + 1;
            }

            // 这是“新增记录”入口，不是旧档恢复入口；缺失的运行时字段在这里补齐。
            entry.schemaVersion = 2;
            entry.tick = CurrentTick;
            entry.year = CurrentYear;
            if (string.IsNullOrEmpty(entry.eventId)) entry.eventId = $"chronicle:{entry.entryId}";
            if (entry.startDay < 0) entry.startDay = entry.tick;
            if (entry.endDay < 0) entry.endDay = entry.startDay;
            if (entry.recordedDay < 0) entry.recordedDay = CurrentTick;
            if (string.IsNullOrEmpty(entry.timePrecision)) entry.timePrecision = "day";
            entry.certainty01 = Math.Max(0f, Math.Min(1f, entry.certainty01));
            entry.isPublic = entry.isPublic || entry.major;
            if (entry.major && string.IsNullOrEmpty(entry.publicDescription))
                entry.publicDescription = entry.description;
            if (entry.structuredParticipants == null)
                entry.structuredParticipants = new List<ChronicleParticipant>();
            if (entry.structuredParticipants.Count == 0 && entry.participants != null)
            {
                foreach (int pid in entry.participants)
                {
                    if (pid < 0) continue;
                    entry.structuredParticipants.Add(new ChronicleParticipant
                    {
                        entityId = pid,
                        entityKind = "realm",
                        role = "participant"
                    });
                }
            }
            if (entry.sources == null) entry.sources = new List<ChronicleSource>();
            if (entry.sources.Count == 0)
            {
                entry.sources.Add(new ChronicleSource
                {
                    kind = "simulation_observation",
                    observedDay = CurrentTick,
                    reliability01 = entry.certainty01
                });
            }

            _entries.Add(entry);
            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveAt(0);
            }
            return entry;
        }

        public ChronicleEntry Revise(int entryId, string newDescription, string newPublicDescription = null, float certainty = 1f)
        {
            ChronicleEntry original = _entries.FirstOrDefault(e => e.entryId == entryId);
            if (original == null) return null;

            int revisionEntryId = _nextEntryId++;
            ChronicleEntry revision = new ChronicleEntry
            {
                entryId = revisionEntryId,
                tick = CurrentTick,
                year = CurrentYear,
                eventType = original.eventType,
                description = newDescription,
                major = original.major,
                schemaVersion = 2,
                // 修订的是同一历史事件的记录，不伪造一个新的模拟事件 ID。
                eventId = original.eventId ?? $"chronicle:{original.entryId}",
                startDay = original.startDay,
                endDay = original.endDay,
                recordedDay = CurrentTick,
                timePrecision = original.timePrecision,
                locationTileIndex = original.locationTileIndex,
                settlementAnchorId = original.settlementAnchorId,
                certainty01 = Math.Max(0f, Math.Min(1f, certainty)),
                revisionOfEntryId = original.entryId,
                isPublic = original.isPublic || original.major,
                // 没有明确的新公开文本时沿用旧公开文本，绝不把新的内部事实自动公开。
                publicDescription = (original.isPublic || original.major)
                    ? newPublicDescription ?? original.publicDescription
                    : null
            };
            // 迁移旧 participants
            if (original.participants != null)
            {
                foreach (int pid in original.participants)
                {
                    if (pid < 0) continue;
                    revision.participants.Add(pid);
                    revision.structuredParticipants.Add(new ChronicleParticipant
                    {
                        entityId = pid,
                        entityKind = "realm",
                        role = "participant"
                    });
                }
            }
            if (original.structuredParticipants != null)
            {
                foreach (var p in original.structuredParticipants)
                {
                    if (p == null) continue;
                    string entityKind = p.entityKind ?? "realm";
                    if (!revision.structuredParticipants.Any(sp => sp.entityId == p.entityId && sp.entityKind == entityKind))
                    {
                        revision.structuredParticipants.Add(new ChronicleParticipant
                        {
                            entityId = p.entityId,
                            entityKind = entityKind,
                            role = p.role ?? "participant"
                        });
                    }
                }
            }
            revision.causeEntryIds.Add(original.entryId);
            revision.sources.Add(new ChronicleSource
            {
                kind = "chronicle",
                sourceId = original.entryId,
                observedDay = CurrentTick,
                reliability01 = Math.Max(0f, Math.Min(1f, certainty))
            });

            original.replacedByEntryId = revisionEntryId;
            _entries.Add(revision);
            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveAt(0);
            }
            return revision;
        }

        public List<ChronicleEntry> GetEntries()
        {
            return _entries;
        }

        /// <summary>读档还原：保留原 entryId，并把下一条自增 id 推到最大值之后。</summary>
        public void RestoreEntries(IEnumerable<ChronicleEntry> entries, int currentTick, int currentYear)
        {
            _entries.Clear();
            _nextEntryId = 1;
            CurrentTick = currentTick;
            CurrentYear = currentYear;
            if (entries != null)
            {
                foreach (ChronicleEntry entry in entries)
                {
                    if (entry == null) continue;
                    int sourceSchemaVersion = entry.schemaVersion > 0 ? entry.schemaVersion : 1;
                    bool publicRecord = entry.isPublic || entry.major;
                    string publicText = entry.publicDescription;
                    // 只有真正缺少新字段的旧公开记录，才沿用其旧 description 作为兼容播报。
                    if (publicRecord && sourceSchemaVersion < 2 && string.IsNullOrEmpty(publicText))
                        publicText = entry.description;
                    var copy = new ChronicleEntry
                    {
                        entryId = entry.entryId,
                        tick = entry.tick,
                        year = entry.year,
                        eventType = entry.eventType,
                        description = entry.description,
                        major = entry.major,
                        schemaVersion = sourceSchemaVersion,
                        eventId = entry.eventId ?? $"chronicle:{entry.entryId}",
                        startDay = entry.startDay >= 0 ? entry.startDay : entry.tick,
                        endDay = entry.endDay >= 0 ? entry.endDay : entry.tick,
                        recordedDay = entry.recordedDay >= 0 ? entry.recordedDay : entry.tick,
                        timePrecision = !string.IsNullOrEmpty(entry.timePrecision) ? entry.timePrecision : "day",
                        locationTileIndex = entry.locationTileIndex,
                        settlementAnchorId = entry.settlementAnchorId,
                        certainty01 = Math.Max(0f, Math.Min(1f, entry.certainty01)),
                        revisionOfEntryId = entry.revisionOfEntryId,
                        replacedByEntryId = entry.replacedByEntryId,
                        isPublic = publicRecord,
                        publicDescription = publicText
                    };
                    if (entry.participants != null)
                    {
                        foreach (int pid in entry.participants)
                        {
                            if (pid >= 0) copy.participants.Add(pid);
                        }
                    }
                    if (entry.structuredParticipants != null)
                    {
                        foreach (var p in entry.structuredParticipants)
                        {
                            if (p == null) continue;
                            copy.structuredParticipants.Add(new ChronicleParticipant
                            {
                                entityId = p.entityId,
                                entityKind = p.entityKind ?? "realm",
                                role = p.role ?? "participant"
                            });
                        }
                    }
                    if (copy.structuredParticipants.Count == 0 && entry.participants != null)
                    {
                        foreach (int pid in entry.participants)
                        {
                            if (pid < 0) continue;
                            copy.structuredParticipants.Add(new ChronicleParticipant
                            {
                                entityId = pid,
                                entityKind = "realm",
                                role = "participant"
                            });
                        }
                    }
                    if (entry.causeEntryIds != null) copy.causeEntryIds.AddRange(entry.causeEntryIds);
                    if (entry.sources != null)
                    {
                        foreach (var s in entry.sources)
                        {
                            if (s == null) continue;
                            copy.sources.Add(new ChronicleSource
                            {
                                kind = s.kind ?? "unknown",
                                sourceId = s.sourceId,
                                observerId = s.observerId,
                                observedDay = s.observedDay >= 0 ? s.observedDay : entry.tick,
                                reliability01 = Math.Max(0f, Math.Min(1f, s.reliability01))
                            });
                        }
                    }
                    if (sourceSchemaVersion < 2 && copy.sources.Count == 0)
                    {
                        copy.sources.Add(new ChronicleSource
                        {
                            kind = "unknown",
                            observedDay = copy.recordedDay,
                            reliability01 = copy.certainty01
                        });
                    }
                    _entries.Add(copy);
                    if (copy.entryId >= _nextEntryId) _nextEntryId = copy.entryId + 1;
                }
            }
            while (_entries.Count > MaxEntries) _entries.RemoveAt(0);
        }

        public List<ChronicleEntry> GetMajorEntries()
        {
            List<ChronicleEntry> list = new List<ChronicleEntry>();
            for (int num = _entries.Count - 1; num >= 0; num--)
            {
                if (_entries[num].major)
                {
                    list.Add(_entries[num]);
                }
            }
            return list;
        }

        public List<ChronicleEntry> GetEntriesByType(string eventType)
        {
            List<ChronicleEntry> list = new List<ChronicleEntry>();
            for (int num = _entries.Count - 1; num >= 0; num--)
            {
                if (_entries[num].eventType == eventType)
                {
                    list.Add(_entries[num]);
                }
            }
            return list;
        }

        /// <summary>按 entryId 查找公开记录（isPublic 或 major）。</summary>
        public ChronicleEntry GetPublicEntryById(int entryId)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].entryId == entryId && (_entries[i].isPublic || _entries[i].major))
                {
                    return _entries[i];
                }
            }
            return null;
        }

        /// <summary>获取 afterEntryId 之后的公开记录（升序）。</summary>
        public List<ChronicleEntry> GetPublicEntriesAfter(int afterEntryId, int maxRows)
        {
            var result = new List<ChronicleEntry>();
            for (int i = 0; i < _entries.Count && result.Count < maxRows; i++)
            {
                if (_entries[i].entryId > afterEntryId && (_entries[i].isPublic || _entries[i].major))
                {
                    result.Add(_entries[i]);
                }
            }
            return result;
        }
    }
}
