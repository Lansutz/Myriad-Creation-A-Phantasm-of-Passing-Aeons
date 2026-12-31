using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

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
            CheckContent();
            CheckWiring();
            Console.WriteLine("SITUATION_WORLD_CHECK_OK assertions=" + _assertions + " wiring=" + _wiring);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("SITUATION_WORLD_CHECK_FAIL: " + ex.Message);
            return 1;
        }
    }

    private static void CheckContent()
    {
        string eventsPath = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Events.json");
        string situationsPath = Path.Combine(_root, "MyriadCreation/Assets/StreamingAssets/Base/Events/Situations.json");
        Assert(File.Exists(eventsPath), "Events.json exists");
        Assert(File.Exists(situationsPath), "Situations.json exists");

        var eventIds = new HashSet<string>(StringComparer.Ordinal);
        using (JsonDocument eventsDoc = JsonDocument.Parse(File.ReadAllText(eventsPath)))
        {
            foreach (JsonElement e in eventsDoc.RootElement.GetProperty("events").EnumerateArray())
            {
                string id = e.GetProperty("id").GetString();
                Assert(!string.IsNullOrEmpty(id), "event id nonempty");
                eventIds.Add(id);
            }
        }
        Assert(eventIds.Count >= 24, "existing events retained");

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(situationsPath));
        JsonElement list = doc.RootElement.GetProperty("situations");
        Assert(list.GetArrayLength() == 2, "two base situations loaded");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int index = 0;
        foreach (JsonElement s in list.EnumerateArray())
        {
            string id = s.GetProperty("id").GetString();
            Assert(!string.IsNullOrWhiteSpace(id) && seen.Add(id), "situation id unique");
            double min = s.GetProperty("minProgress").GetDouble();
            double max = s.GetProperty("maxProgress").GetDouble();
            double start = s.GetProperty("startProgress").GetDouble();
            double drift = s.GetProperty("dailyDrift").GetDouble();
            Assert(max > min && start >= min && start <= max && !double.IsNaN(drift), "situation bounds valid #" + index);
            int last = int.MinValue;
            foreach (JsonElement stage in s.GetProperty("stages").EnumerateArray())
            {
                int threshold = stage.GetProperty("threshold").GetInt32();
                string eventId = stage.GetProperty("eventId").GetString();
                Assert(threshold > min && threshold < max && threshold > last, "stage thresholds ascending within bounds");
                last = threshold;
                Assert(!string.IsNullOrEmpty(eventId) && eventIds.Contains(eventId), "stage event reference exists: " + eventId);
            }
            index++;
        }
    }

    private static void CheckWiring()
    {
        string catalog = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/SituationCatalog.cs");
        Wire(catalog.Contains("SituationCatalog") && catalog.Contains("Events/Situations.json")
            && catalog.Contains("ContentPaths.ModsPath") && catalog.Contains("EventCatalog.TryGet")
            && catalog.Contains("definition.Validate"),
            "SituationCatalog 加载 Base+Mods 覆盖并校验引用");
        Wire(Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Modding/ContentRegistry.cs")
            .Contains("SituationCatalog.Initialize(streamingAssetsPath)"),
            "ContentRegistry 自动初始化 SituationCatalog");
        string world = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs");
        Wire(world.Contains("EventSituationDirector EventSituations")
            && world.Contains("EnsureChoiceEventDefinitions")
            && world.Contains("SituationCatalog.All.Values")
            && world.Contains("TickEventSituations(absoluteDay)")
            && world.Contains("EventSituations.Tick(absoluteDay)")
            && world.Contains("ChoiceEvents.Schedule(definition, transition.realmId"),
            "GameWorld 注册事态定义、每日 Tick 并将阶段转变排入延迟事件");
        string events = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDirector.cs");
        Wire(events.Contains("List<SituationState> situations"),
            "EventSystemSaveData 持久化事态状态列表");
        string save = Read("MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Persistence/SaveSystem.cs");
        Wire(save.Contains("data.choiceEvents.situations = world.EventSituations.Capture()")
            && save.Contains("world.EventSituations.Restore(data.choiceEvents.situations)")
            && save.Contains("world.EventSituations.Clear()"),
            "SaveSystem 捕获/恢复/清空持续事态");
        Wire(Read("docs/plan-v3/D241_SITUATION_WORLD_INTEGRATION.md").Contains("SituationCatalog")
            && Read("docs/plan-v3/D241_SITUATION_WORLD_INTEGRATION.md").Contains("TickEventSituations"),
            "D241 接入设计文档记录目录、世界与存档接线");
        Wire(File.Exists(Path.Combine(_root, "docs/plan-v3/RESEARCH_NOTES_SYSTEM_DESIGN.md")),
            "系统设计资料笔记存在");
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
