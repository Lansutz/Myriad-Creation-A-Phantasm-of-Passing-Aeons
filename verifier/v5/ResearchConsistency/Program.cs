using System;
using System.Collections.Generic;
using System.IO;
using MyriadCreation.Content.Definitions;
using MyriadCreation.Core.Data;
using MyriadCreation.Simulation.AI;
using MyriadCreation.Simulation.Culture;
using MyriadCreation.Simulation.Scheduling;
using MyriadCreation.Simulation.State;
using MyriadCreation.Simulation.Systems;

internal static class Program
{
    private static int _assertions;
    private static int _wiring;

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new InvalidOperationException($"ASSERT {_assertions}: {message}");
    }

    private sealed class TestScheduler : ISimulationScheduler
    {
        private Action<SimulationTickContext> _execute;
        public int Count => _execute == null ? 0 : 1;
        public void MarkDirty(string dirtyKey) { }
        public void Register(string id, SimulationCadence cadence, int order, Action<SimulationTickContext> execute)
        {
            Assert(id == InnovationResearchSchedule.ScheduleId && cadence == SimulationCadence.Daily && order == 29,
                "the existing daily research schedule identity is preserved");
            _execute = execute;
        }
        public void RegisterDirty(string id, SimulationCadence cadence, int order, string dirtyKey, Action<SimulationTickContext> execute)
            => throw new NotSupportedException();
        public void RegisterPhased(string id, SimulationCadence cadence, int order,
            Action<SimulationTickContext> compute, Action<SimulationTickContext> apply) => throw new NotSupportedException();
        public bool Unregister(string id) { _execute = null; return true; }
        public void Tick(int deltaDays) => _execute?.Invoke(new SimulationTickContext(deltaDays, 1, deltaDays));
    }

    private static InnovationDef Root(int id, float cost = 1000f) => new InnovationDef
    {
        innovationId = id, innovationName = "测试" + id, researchCost = cost,
        field = InnovationField.Agriculture
    };

    public static int Main()
    {
        var switching = new InnovationTree();
        switching.RegisterInnovation(Root(1001));
        switching.RegisterInnovation(Root(1002));
        Assert(switching.StartResearch(1, 1001), "first project starts");
        switching.DailyTick(1, 25f);
        Assert(Math.Abs(switching.GetResearchProgress(1) - 0.025f) < 0.0001f,
            "first project accumulates its own points");
        Assert(switching.StartResearch(1, 1002), "different project can replace current research");
        Assert(switching.GetCurrentResearch(1).innovationId == 1002
            && Math.Abs(switching.GetResearchProgress(1)) < 0.0001f,
            "switching projects cannot transfer old points");
        switching.DailyTick(1, 5f);
        float beforeRestart = switching.GetResearchProgress(1);
        Assert(switching.StartResearch(1, 1002)
            && Math.Abs(switching.GetResearchProgress(1) - beforeRestart) < 0.0001f,
            "restarting the same project preserves progress");

        var scheduled = new InnovationTree();
        scheduled.RegisterInnovation(Root(2002, 100f));
        scheduled.RegisterInnovation(Root(2003, 100f));
        scheduled.RegisterInnovation(new InnovationDef
        {
            innovationId = 2001, innovationName = "文化与学习", researchCost = 1000f,
            field = InnovationField.Agriculture,
            prerequisiteTree = InnovationPrerequisiteNode.Any(
                InnovationPrerequisiteNode.Leaf(2002), InnovationPrerequisiteNode.Leaf(2003))
        });
        Assert(scheduled.GrantInnovation(7, 2002), "one of two alternative prerequisites is known");
        Assert(Math.Abs(scheduled.GetLearningDifficulty(7, 2001) - 0.7f) < 0.0001f,
            "one of two known prerequisites yields learning difficulty 0.7");
        Assert(scheduled.StartResearch(7, 2001), "alternative prerequisite allows research");
        var realms = new Dictionary<int, RealmData>
        {
            [7] = new RealmData { realmId = 7, primaryCultureId = 9 }
        };
        var cultures = new Dictionary<int, CultureData>
        {
            [9] = new CultureData
            {
                cultureId = 9,
                innovationAffinities = new List<string> { InnovationField.Agriculture.ToString() }
            }
        };
        var scheduler = new TestScheduler();
        InnovationResearchSchedule.Register(scheduler, scheduled, new AIManager(),
            () => realms, () => Array.Empty<TileData>(), () => cultures);
        scheduler.Tick(90);
        Assert(Math.Abs(scheduled.GetResearchProgress(7) * 1000f - 39.375f) < 0.001f,
            "90 days apply base rate, deltaDays, learning difficulty and culture affinity together");

        var baselineTree = new InnovationTree();
        baselineTree.RegisterInnovation(Root(3001));
        Assert(baselineTree.StartResearch(3, 3001), "baseline root project starts");
        var baselineRealms = new Dictionary<int, RealmData> { [3] = new RealmData { realmId = 3 } };
        var baselineScheduler = new TestScheduler();
        InnovationResearchSchedule.Register(baselineScheduler, baselineTree, new AIManager(),
            () => baselineRealms, () => Array.Empty<TileData>());
        baselineScheduler.Tick(90);
        Assert(Math.Abs(baselineTree.GetResearchProgress(3) * 1000f - 45f) < 0.001f,
            "D156 deltaDays behavior remains 90 x 0.5 = 45 without culture modifiers");

        string root = Environment.GetEnvironmentVariable("PROJECT_ROOT");
        Assert(!string.IsNullOrEmpty(root) && Directory.Exists(root), "project root supplied");
        string treeSource = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/InnovationTree.cs");
        Assert(!treeSource.Contains("MonthlyTickProgress(")
            && !File.Exists(Path.Combine(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.State/InnovationProgressConfig.cs")),
            "obsolete monthly research implementation and config are removed"); _wiring++;
        string world = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.WorldState/GameWorld.Simulation.cs");
        Assert(world.Contains("() => realms, () => tiles, () => cultures"),
            "GameWorld supplies its real culture table to the existing research schedule"); _wiring++;
        string executor = Read(root, "MyriadCreation/Assets/Scripts/Simulation/MyriadCreation.Simulation.Systems/ResearchPlanExecutor.cs");
        Assert(executor.Contains("GetEffectiveStats") && !executor.Contains("character.scholarship / 100f"),
            "personal verification uses effective rather than raw scholarship"); _wiring++;
        string batchingTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/InnovationResearchBatchingTests.cs");
        Assert(batchingTests.Contains("DailyResearchSchedule_AppliesLearningDifficultyAndPrimaryCultureAffinity")
            && batchingTests.Contains("DailyResearchSchedule_ScalesProgressWithDeltaDays"),
            "Unity tests cover culture/learning wiring and preserve the deltaDays regression"); _wiring++;
        string systemTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/InnovationSystemTests.cs");
        Assert(systemTests.Contains("StartResearch_SwitchingProjectResetsPointsButRestartingSameProjectPreservesThem"),
            "Unity tests cover project switching and same-project restart"); _wiring++;
        string planTests = Read(root, "MyriadCreation/Assets/Tests/EditMode/ResearchPlanExecutorTests.cs");
        Assert(planTests.Contains("VerificationProgress_UsesEffectiveScholarship")
            && planTests.Contains("0.0065f"),
            "Unity behavior test distinguishes effective scholarship from the old raw-value result"); _wiring++;

        Console.WriteLine($"RESEARCH_CONSISTENCY_CORE_CHECK_OK assertions={_assertions} wiring={_wiring}");
        return 0;
    }

    private static string Read(string root, string relative)
    {
        string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        Assert(File.Exists(path), "required source exists: " + relative);
        return File.ReadAllText(path);
    }
}
