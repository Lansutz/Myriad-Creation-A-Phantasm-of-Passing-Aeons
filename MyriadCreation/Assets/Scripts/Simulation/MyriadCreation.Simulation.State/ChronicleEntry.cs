using System;
using System.Collections.Generic;

namespace MyriadCreation.Simulation.State
{
    [Serializable]
    public class ChronicleParticipant
    {
        public int entityId;
        public string entityKind;
        public string role;
    }

    [Serializable]
    public class ChronicleSource
    {
        public string kind;
        public int sourceId = -1;
        public int observerId = -1;
        public int observedDay = -1;
        public float reliability01 = 1f;
    }

    [Serializable]
    public class ChronicleEntry
    {
        public int entryId;

        public int tick;

        public int year;

        public string eventType;

        public string description;

        public bool major;

        public List<int> participants = new List<int>();

        // 缺省按旧记录处理；Chronicle.Add/Revise 会显式写入当前版本 2。
        // 这样 JsonUtility 读取缺少该字段的旧档时，不会被字段初始化器误标为新格式。
        public int schemaVersion = 1;

        public string eventId;

        public int startDay = -1;

        public int endDay = -1;

        public int recordedDay = -1;

        public string timePrecision = "day";

        public int locationTileIndex = -1;

        public int settlementAnchorId = -1;

        public List<ChronicleParticipant> structuredParticipants = new List<ChronicleParticipant>();

        public List<int> causeEntryIds = new List<int>();

        public List<ChronicleSource> sources = new List<ChronicleSource>();

        public float certainty01 = 1f;

        public int revisionOfEntryId = -1;

        public int replacedByEntryId = -1;

        public bool isPublic;

        public string publicDescription;
    }
}
