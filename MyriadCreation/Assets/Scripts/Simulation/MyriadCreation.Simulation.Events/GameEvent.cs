using System;
using System.Collections.Generic;
using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.Events
{
    public struct GameEvent
    {
        public GameEventType eventType;

        public int tileIndex;

        public int realmId;

        public float severity;

        public string description;

        // 事件 ID 与发生时间由 GameWorld 主线程入队时统一填写。
        public string eventId;

        public int occurredDay;

        public int occurredYear;

        // 可选的来源编年史 entryId；0 表示未指定，有效 entryId 从 1 开始。
        public int sourceId;

        public string causeEventId;

        // 事实描述与公开播报分开； major 事件可由世界层生成安全公开摘要。
        public bool isPublic;

        public string publicDescription;
    }

    /// <summary>
    /// GameWorld 的唯一待处理事件队列。只由主线程访问；并行生产者先汇入 ConcurrentQueue，再由主线程入队。
    /// 每批固定在调用开始时的积压量，处理期间新入队的事件留到下一批，避免监听器链让单次 tick 永不结束。
    /// </summary>
    public sealed class GameEventQueue
    {
        private readonly Queue<GameEvent> _events = new Queue<GameEvent>();

        public int Count => _events.Count;

        public void Enqueue(GameEvent evt) => _events.Enqueue(evt);

        public int ProcessBatch(Action<GameEvent> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            int batchCount = _events.Count;
            int processed = 0;
            for (int i = 0; i < batchCount; i++)
            {
                GameEvent evt = _events.Dequeue();
                handler(evt);
                processed++;
            }
            return processed;
        }
    }
}
