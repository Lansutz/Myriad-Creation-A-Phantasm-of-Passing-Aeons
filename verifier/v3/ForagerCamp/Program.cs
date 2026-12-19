using System;
using MyriadCreation.Core.Data;
using MyriadCreation.Core.Enums;
using MyriadCreation.Simulation.Actors;
using MyriadCreation.Simulation.Systems;
using MyriadCreation.Simulation.WorldState;

internal static class Program
{
    private static int _assertions;

    private static void Assert(bool condition, string message)
    {
        _assertions++;
        if (!condition) throw new InvalidOperationException($"ASSERT {_assertions}: {message}");
    }

    private static void Near(float expected, float actual, float epsilon, string message)
    {
        Assert(Math.Abs(expected - actual) <= epsilon, $"{message}; expected={expected}, actual={actual}");
    }

    private static TileData Land(float fertility, bool coast = false)
    {
        return new TileData
        {
            exists = true,
            isLand = true,
            fertility = fertility,
            npp = 1f,
            vegetation = 1f,
            wildlife = 1f,
            fishStock = coast ? 1f : 0f,
            isCoast = coast,
            biome = GameEnums.BiomeType.TemperateGrassland
        };
    }

    private static CampData Camp(float population)
    {
        return new CampData
        {
            tileIndex = 0,
            population = population,
            morale = 80f,
            type = CampType.Refugee
        };
    }

    public static int Main()
    {
        TileData gatherTile = Land(0f);
        gatherTile.vegetation = 0.001f;
        Near(1f, EcosystemSystem.GatherPlantsForPeople(ref gatherTile, 100f, 10f), 0.0001f,
            "plant gathering is limited by remaining vegetation");
        Near(0f, gatherTile.vegetation, 0.0001f, "vegetation loss equals accepted plant food");
        Near(0f, EcosystemSystem.GatherPlantsForPeople(ref gatherTile, 100f, 1f), 0.0001f,
            "depleted vegetation is not reset to NPP by gathering");

        TileData noStorageTile = Land(0f);
        Near(0f, EcosystemSystem.GatherPlantsForPeople(ref noStorageTile, 100f, 1f, 0f), 0.0001f,
            "zero receiver capacity gathers no plants");
        Near(1f, noStorageTile.vegetation, 0.0001f, "rejected plant harvest leaves vegetation untouched");
        TileData limitedTile = Land(0f);
        Near(0.02f, EcosystemSystem.GatherPlantsForPeople(ref limitedTile, 100f, 1f, 0.02f), 0.0001f,
            "plant gathering respects the receiver limit");
        Near(1f - 0.02f * EcosystemSystem.VegetationLossPerGatheredFood,
            limitedTile.vegetation, 0.0001f, "only accepted plant food reduces vegetation");

        var foragerWorld = new GameWorld { tiles = new[] { Land(0f) } };
        CampData forager = Camp(50f);
        forager.type = CampType.Forager;
        forager.supplies = 50f;
        var ordinaryWorld = new GameWorld { tiles = new[] { Land(0f) } };
        CampData ordinary = Camp(50f);
        ordinary.supplies = 50f;
        forager.Tick(foragerWorld, 1f);
        ordinary.Tick(ordinaryWorld, 1f);
        Assert(forager.supplies > ordinary.supplies,
            "forager uses plants where zero-fertility agriculture yields nothing");
        Assert(foragerWorld.tiles[0].vegetation < 1f, "forager plant intake reduces real vegetation");
        Near(1f, ordinaryWorld.tiles[0].vegetation, 0.0001f,
            "ordinary camps retain agricultural plant logic");

        var evolvingWorld = new GameWorld { tiles = new[] { Land(0f) } };
        CampData evolving = Camp(50f);
        evolving.type = CampType.Forager;
        for (int day = 0; day < 2200; day++)
        {
            evolving.Tick(evolvingWorld, 1f);
            if ((day + 1) % 30 == 0) EcosystemSystem.Tick(evolvingWorld.tiles, 30f);
            Assert(evolving.supplies <= evolving.StorageCapacity + 0.0001f,
                $"forager daily storage bound at day {day}");
        }
        Assert(!evolving.isAbandoned, "forager camp survives with monthly ecological recovery");
        Assert(evolvingWorld.tiles[0].vegetation > 0f, "sustainable foraging does not exhaust the tile");
        Near(100f, evolving.permanence, 0.0001f,
            "forager camp accumulates permanence through the existing camp path");
        Assert(evolving.CanEvolveToSettlement,
            "forager camp is eligible for the existing settlement evolution chain");

        Console.WriteLine($"FORAGER_CAMP_CORE_CHECK_OK assertions={_assertions}");
        return 0;
    }
}
