using System;
using System.Collections.Generic;
using System.Linq;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.WorldState;

namespace MyriadCreation.Infrastructure.Save
{
    [Serializable]
    public class ChronicleSaveData
    {
        public int currentTick;
        public int currentYear = 1;
        public List<ChronicleEntrySaveData> entries = new List<ChronicleEntrySaveData>();
    }

    /// <summary>编年史运行态入档；旧档无 chronicle 段时清空静态/上一局残留。</summary>
    public static class ChroniclePersistence
    {
        public static ChronicleSaveData Capture(GameWorld world)
        {
            Chronicle chronicle = world?.GetChronicle();
            if (chronicle == null) return null;

            var data = new ChronicleSaveData
            {
                currentTick = chronicle.CurrentTick,
                currentYear = chronicle.CurrentYear
            };
            List<ChronicleEntry> entries = chronicle.GetEntries();
            if (entries == null) return data;
            foreach (ChronicleEntry entry in entries)
            {
                if (entry == null) continue;
                data.entries.Add(new ChronicleEntrySaveData
                {
                    entryId = entry.entryId,
                    tick = entry.tick,
                    year = entry.year,
                    eventType = entry.eventType,
                    description = entry.description,
                    major = entry.major,
                    participants = entry.participants != null ? entry.participants.ToArray() : new int[0],
                    schemaVersion = entry.schemaVersion > 0 ? entry.schemaVersion : 2,
                    eventId = entry.eventId ?? $"chronicle:{entry.entryId}",
                    startDay = entry.startDay,
                    endDay = entry.endDay,
                    recordedDay = entry.recordedDay,
                    timePrecision = entry.timePrecision ?? "day",
                    locationTileIndex = entry.locationTileIndex,
                    settlementAnchorId = entry.settlementAnchorId,
                    structuredParticipants = entry.structuredParticipants?
                        .Where(p => p != null)
                        .Select(p => new ChronicleParticipantSaveData
                        {
                            entityId = p.entityId,
                            entityKind = p.entityKind,
                            role = p.role
                        }).ToArray(),
                    causeEntryIds = entry.causeEntryIds?.ToArray(),
                    sources = entry.sources?
                        .Where(s => s != null)
                        .Select(s => new ChronicleSourceSaveData
                        {
                            kind = s.kind,
                            sourceId = s.sourceId,
                            observerId = s.observerId,
                            observedDay = s.observedDay,
                            reliability01 = s.reliability01
                        }).ToArray(),
                    certainty01 = entry.certainty01,
                    revisionOfEntryId = entry.revisionOfEntryId,
                    replacedByEntryId = entry.replacedByEntryId,
                    isPublic = entry.isPublic,
                    publicDescription = entry.publicDescription
                });
            }
            return data;
        }

        public static void Restore(GameWorld world, ChronicleSaveData saved)
        {
            Chronicle chronicle = world?.GetChronicle();
            if (chronicle == null) return;

            var entries = new List<ChronicleEntry>();
            if (saved?.entries != null)
            {
                foreach (ChronicleEntrySaveData dto in saved.entries)
                {
                    if (dto == null) continue;
                    var entry = new ChronicleEntry
                    {
                        entryId = dto.entryId,
                        tick = dto.tick,
                        year = dto.year,
                        eventType = dto.eventType,
                        description = dto.description,
                        major = dto.major,
                        schemaVersion = dto.schemaVersion > 0 ? dto.schemaVersion : 1,
                        eventId = dto.eventId ?? $"chronicle:{dto.entryId}",
                        startDay = dto.startDay,
                        endDay = dto.endDay,
                        recordedDay = dto.recordedDay,
                        timePrecision = dto.timePrecision ?? "day",
                        locationTileIndex = dto.locationTileIndex,
                        settlementAnchorId = dto.settlementAnchorId,
                        certainty01 = dto.certainty01,
                        revisionOfEntryId = dto.revisionOfEntryId,
                        replacedByEntryId = dto.replacedByEntryId,
                        isPublic = dto.isPublic || dto.major,
                        // 旧公开文本兼容统一由 Chronicle.RestoreEntries 按 schemaVersion 处理。
                        publicDescription = dto.publicDescription
                    };
                    if (dto.participants != null) entry.participants.AddRange(dto.participants);
                    if (dto.structuredParticipants != null)
                    {
                        foreach (var p in dto.structuredParticipants)
                        {
                            if (p == null) continue;
                            entry.structuredParticipants.Add(new ChronicleParticipant
                            {
                                entityId = p.entityId,
                                entityKind = p.entityKind ?? "realm",
                                role = p.role ?? "participant"
                            });
                        }
                    }
                    if (entry.structuredParticipants.Count == 0 && dto.participants != null)
                    {
                        foreach (int pid in dto.participants)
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
                    if (dto.causeEntryIds != null) entry.causeEntryIds.AddRange(dto.causeEntryIds);
                    if (dto.sources != null)
                    {
                        foreach (var s in dto.sources)
                        {
                            if (s == null) continue;
                            entry.sources.Add(new ChronicleSource
                            {
                                kind = s.kind ?? "unknown",
                                sourceId = s.sourceId,
                                observerId = s.observerId,
                                observedDay = s.observedDay,
                                reliability01 = s.reliability01
                            });
                        }
                    }
                    entries.Add(entry);
                }
            }
            chronicle.RestoreEntries(entries, saved?.currentTick ?? 0, saved?.currentYear ?? 1);
            world.RestoreEventIdCounterFromChronicle();
        }
    }
}
