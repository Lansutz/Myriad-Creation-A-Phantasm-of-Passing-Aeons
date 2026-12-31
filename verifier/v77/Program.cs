using System;
using System.IO;
using MyriadCreation.Simulation.Events;

internal static class Program
{
    private static int _assertions;
    private static int _failures;

    private static void Check(bool condition, string name)
    {
        _assertions++;
        if (!condition) { _failures++; Console.WriteLine("FAIL " + name); }
    }

    private static int Main()
    {
        Check(EventNotificationRules.TryParseTier("", out var t) && t == EventMessageTier.Standard, "empty=standard");
        Check(EventNotificationRules.TryParseTier("AMBIENT", out t) && t == EventMessageTier.Ambient, "ambient");
        Check(EventNotificationRules.TryParseTier(" urgent ", out t) && t == EventMessageTier.Urgent, "urgent");
        Check(!EventNotificationRules.TryParseTier("loud", out _), "invalid rejected");

        var ambient = EventNotificationRules.Resolve("ambient", 30, 10);
        Check(ambient.tier == EventMessageTier.Ambient && !ambient.escalated && ambient.reason == "ambient", "ambient far");
        var escalating = EventNotificationRules.Resolve("ambient", 30, 2);
        Check(escalating.tier == EventMessageTier.Standard && escalating.escalated && escalating.reason == "ambient_expiring_soon", "escalate <=2");
        Check(escalating.configuredTier == EventMessageTier.Ambient, "configured kept");
        Check(!EventNotificationRules.Resolve("ambient", 0, 0).escalated, "no expiry no escalate");
        Check(!EventNotificationRules.Resolve("ambient", 30, -1).escalated, "unknown expiry no escalate");
        Check(EventNotificationRules.Resolve("urgent", 30, 0).tier == EventMessageTier.Urgent && !EventNotificationRules.Resolve("urgent", 30, 0).escalated, "urgent never downgrade");
        Check(EventNotificationRules.Resolve("standard", 30, 1).reason == "standard", "standard");
        Check(EventNotificationRules.Resolve((EventDefinition)null, 1).reason == "missing_definition", "null def");

        var def = new EventDefinition { id = "e", title = "t" };
        Check(EventNotificationRules.Resolve(def, 5).tier == EventMessageTier.Standard && def.messageTier == "", "default field standard");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT") ?? ".";
        string src = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDefinition.cs"));
        string dir = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Events/EventDirector.cs"));
        string world = File.ReadAllText(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.ChoiceEvents.cs"));
        Check(src.Contains("public string messageTier = string.Empty;"), "definition field");
        Check(src.Contains("TryParseTier(messageTier, out _)"), "validation wired");
        Check(dir.Contains("public EventMessageTier messageTier;") && dir.Contains("public bool notificationEscalated;"), "inbox fields");
        Check(world.Contains("EventNotificationRules.Resolve(definition, daysUntilExpiry)") && world.Contains("messageTier = notification.tier"), "world wiring");

        if (_failures > 0) { Console.WriteLine("NOTIFICATION_TIER_CHECK_FAILED failures=" + _failures); return 1; }
        Console.WriteLine("NOTIFICATION_TIER_CHECK_OK assertions=" + _assertions + " wiring=4");
        return 0;
    }
}
