using System;
using System.Diagnostics;
using System.IO;
using MyriadCreation.Simulation.Events;

internal static class Program
{
    private static int _assertions;

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new InvalidOperationException($"ASSERT {_assertions}: {message}");
    }

    private static GameEvent Event(int id) => new GameEvent { eventId = $"evt:{id}", tileIndex = id };

    public static int Main()
    {
        const int total = 30000;
        var queue = new GameEventQueue();
        for (int i = 1; i <= total; i++) queue.Enqueue(Event(i));
        Assert(queue.Count == total, "burst enqueue preserves every event");
        int expected = 1;
        var watch = Stopwatch.StartNew();
        int processed = queue.ProcessBatch(evt =>
        {
            Assert(evt.tileIndex == expected && evt.eventId == $"evt:{expected}", "FIFO order and event identity remain stable");
            expected++;
            if (evt.tileIndex == 1) queue.Enqueue(Event(total + 1));
        });
        watch.Stop();
        Assert(processed == total, "30x burst processes exactly the initial batch");
        Assert(expected == total + 1, "all initial events observed exactly once");
        Assert(queue.Count == 1, "reentrant production remains pending for next batch");
        int followUp = queue.ProcessBatch(evt => Assert(evt.eventId == "evt:30001", "deferred event is preserved"));
        Assert(followUp == 1 && queue.Count == 0, "next batch drains the deferred event");

        var chain = new GameEventQueue();
        chain.Enqueue(Event(1));
        int chainId = 1;
        int chainProcessed = 0;
        for (int batch = 0; batch < 30; batch++)
        {
            int count = chain.ProcessBatch(evt =>
            {
                chainProcessed++;
                Assert(evt.tileIndex == chainId, "listener chain remains FIFO across batches");
                chainId++;
                chain.Enqueue(Event(chainId));
            });
            Assert(count == 1, "an endlessly producing listener cannot extend the current batch");
            Assert(chain.Count == 1, "one follow-up remains bounded between batches");
        }
        Assert(chainProcessed == 30 && chainId == 31, "thirty batches make forward progress without reentrant overflow");
        chain.ProcessBatch(_ => { });
        Assert(chain.Count == 0, "chain queue drains after production stops");
        Assert(queue.ProcessBatch(_ => { }) == 0, "empty queue is a no-op");
        bool nullRejected = false;
        try { queue.ProcessBatch(null); }
        catch (ArgumentNullException) { nullRejected = true; }
        Assert(nullRejected, "null batch handler is rejected explicitly");

        string worldPath = Environment.GetEnvironmentVariable("GAMEWORLD_SRC");
        Assert(!string.IsNullOrEmpty(worldPath) && File.Exists(worldPath), "GameWorld source path supplied");
        string world = File.ReadAllText(worldPath);
        Assert(world.Contains("LastProcessedEventCount = _eventQueue.ProcessBatch(evt =>"), "GameWorld uses the snapshot-batch queue");
        Assert(world.Contains("IGameEventListener[] listeners = _eventListeners.ToArray();"), "listener mutation uses a batch snapshot");
        Assert(!world.Contains("_eventQueue.Dequeue()"), "no unbounded dequeue loop bypasses the queue policy");

        Console.WriteLine($"EVENT_QUEUE_CORE_CHECK_OK assertions={_assertions} burst={total} chain_batches=30 elapsed_ms={watch.ElapsedMilliseconds} wiring=1");
        return 0;
    }
}
