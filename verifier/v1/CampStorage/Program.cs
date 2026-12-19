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
        Near(CampData.BaseStorageCapacity, Camp(0f).StorageCapacity, 0.0001f, "empty camp retains minimum physical storage");
        Near(CampData.BaseStorageCapacity, Camp(50f).StorageCapacity, 0.0001f, "small camp uses minimum storage");
        Near(200f * CampData.FoodPerPersonPerDay * CampData.StorageReserveDays,
            Camp(200f).StorageCapacity, 0.0001f, "storage scales from population and food units");

        var fullWorld = new GameWorld { tiles = new[] { Land(0f, coast: true) } };
        CampData full = Camp(50f);
        full.supplies = full.StorageCapacity + 25f;
        float overstock = full.supplies;
        full.Tick(fullWorld, 1f);
        Near(overstock - 0.5f, full.supplies, 0.0001f, "legacy overstock is consumed rather than deleted");
        Near(1f, fullWorld.tiles[0].wildlife, 0.0001f, "full storage does not kill wildlife");
        Near(1f, fullWorld.tiles[0].fishStock, 0.0001f, "full storage does not catch fish");

        var partialWorld = new GameWorld { tiles = new[] { Land(0f, coast: true) } };
        CampData partial = Camp(50f);
        partial.supplies = partial.StorageCapacity - 0.02f;
        partial.Tick(partialWorld, 1f);
        Near(partial.StorageCapacity - 0.5f, partial.supplies, 0.0001f, "harvest fills only free storage before consumption");
        Near(1f - 0.02f / EcosystemSystem.WildlifeFoodCapacityPerUnit,
            partialWorld.tiles[0].wildlife, 0.0001f, "wildlife decreases by accepted meat only");
        Near(1f, partialWorld.tiles[0].fishStock, 0.0001f, "uncaught fish remain in stock");

        TileData fishTile = Land(0f, coast: true);
        Near(0.02f, EcosystemSystem.HarvestFishForPeople(ref fishTile, 50f, 1f, 0.02f), 0.0001f,
            "fish harvest respects receiver limit");
        Near(1f - 0.02f / EcosystemSystem.FishFoodCapacityPerUnit, fishTile.fishStock, 0.0001f,
            "fish stock loss equals accepted food");

        TileData defaultTile = Land(0f, coast: true);
        Near(0.05f, EcosystemSystem.HarvestForPeople(ref defaultTile, 50f, 1f), 0.0001f,
            "existing unlimited hunting call remains compatible");
        Near(0.05f, EcosystemSystem.HarvestFishForPeople(ref defaultTile, 50f, 1f), 0.0001f,
            "existing unlimited fishing call remains compatible");

        var livingWorld = new GameWorld { tiles = new[] { Land(1f) } };
        CampData living = Camp(50f);
        living.supplies = 50f;
        for (int day = 0; day < 2200; day++)
        {
            living.Tick(livingWorld, 1f);
            Assert(living.supplies <= living.StorageCapacity + 0.0001f, $"daily storage bound at day {day}");
        }
        Assert(!living.isAbandoned, "productive camp still survives five-year regression");
        Near(100f, living.permanence, 0.0001f, "productive camp can still evolve");

        Console.WriteLine($"CAMP_STORAGE_CORE_CHECK_OK assertions={_assertions}");
        return 0;
    }
}
