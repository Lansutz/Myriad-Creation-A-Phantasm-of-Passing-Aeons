using System.Collections.Generic;

namespace MyriadCreation.Core.Contracts
{
    /// <summary>编年史时间精度。</summary>
    public enum ChronicleTimePrecision
    {
        Day,
        Year,
        Interval,
        Unknown
    }

    /// <summary>编年史参与者实体种类。</summary>
    public enum ChronicleEntityKind
    {
        Realm,
        Character,
        Settlement,
        Faith,
        Army,
        Navy,
        Other
    }

    /// <summary>编年史来源种类。</summary>
    public enum ChronicleSourceKind
    {
        SimulationObservation,
        Chronicle,
        Rumor,
        OralTradition,
        WrittenRecord,
        Unknown
    }

    /// <summary>编年史公开播报 DTO（UI 只读）。</summary>
    public sealed class ChronicleReportDto
    {
        public int entryId;
        public string eventId;
        public int year;
        public int day;
        public string eventType;
        public string text;
        public bool major;
        public float certainty;
        public int locationTileIndex = -1;
    }

    /// <summary>编年史只读查询契约（事件/播报）。</summary>
    public interface IChronicleQuery
    {
        /// <summary>当前最新 entryId；无记录返回 0。</summary>
        int GetLatestChronicleEntryId();

        /// <summary>获取 afterEntryId 之后的公开播报记录（升序，最多 maxRows 条）。</summary>
        IReadOnlyList<ChronicleReportDto> GetPublicReportsAfter(int afterEntryId, int maxRows);
    }
}
