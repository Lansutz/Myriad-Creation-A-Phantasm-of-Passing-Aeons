using System;
using System.Collections.Generic;
using MyriadCreation.Core.Contracts;
using MyriadCreation.Simulation.State;

namespace MyriadCreation.Simulation.WorldState
{
    /// <summary>
    /// <see cref="IChronicleQuery"/> 的 Simulation 侧适配器：只读转调 Chronicle，不向 UI 泄漏 Simulation 类型。
    /// </summary>
    public sealed class ChronicleQueryAdapter : IChronicleQuery
    {
        private readonly GameWorld _world;

        public ChronicleQueryAdapter(GameWorld world)
        {
            _world = world;
        }

        public int GetLatestChronicleEntryId()
        {
            Chronicle chronicle = _world?.GetChronicle();
            if (chronicle == null) return 0;
            var entries = chronicle.GetEntries();
            if (entries == null || entries.Count == 0) return 0;
            int max = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].entryId > max)
                    max = entries[i].entryId;
            }
            return max;
        }

        public IReadOnlyList<ChronicleReportDto> GetPublicReportsAfter(int afterEntryId, int maxRows)
        {
            Chronicle chronicle = _world?.GetChronicle();
            if (chronicle == null) return Array.Empty<ChronicleReportDto>();
            var entries = chronicle.GetPublicEntriesAfter(afterEntryId, maxRows);
            var result = new List<ChronicleReportDto>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                ChronicleEntry e = entries[i];
                if (e == null) continue;
                result.Add(new ChronicleReportDto
                {
                    entryId = e.entryId,
                    eventId = e.eventId ?? $"chronicle:{e.entryId}",
                    year = e.year,
                    day = e.startDay >= 0 ? e.startDay : e.tick,
                    eventType = e.eventType,
                    // 查询层绝不把内部事实描述回退成公开文本；旧档兼容只在迁移时完成。
                    text = e.publicDescription ?? string.Empty,
                    major = e.major,
                    certainty = e.certainty01,
                    locationTileIndex = e.locationTileIndex
                });
            }
            return result;
        }
    }
}
