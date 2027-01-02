using FluentAssertions;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Overworld;
using TestWorld = Z2Randomizer.Tests.WorldCharacterizationTests.TestWorld;

namespace Z2Randomizer.Tests;

[TestClass]
public class ReachabilitySimulationTests
{
    private readonly TestWorld west = new(3, 4);
    private readonly Location trophyCave = new(LocationID.WEST_CAVE_TROPHY, 31, 2, 0, Continent.WEST);
    private readonly Location medicineCave = new(LocationID.WEST_CAVE_MEDICINE, 31, 3, 0, Continent.WEST);
    private readonly List<Location> itemLocations;
    private readonly List<World> worlds;
    private readonly ReachabilitySimulation simulation;
    private readonly RandomizerProperties props = new()
    {
        StartGlove = false, StartRaft = false, MarioMode = false,
        StartHearts = 4, MaxHearts = 4, StartMagicContainers = 4, MaxMagicContainers = 4,
        HiddenPalace = false, HiddenKasuto = false
    };
    private readonly GettableItemSet items = new GettableItemSet.Builder()
        .Excluding(Enum.GetValues<Collectable>().Except([Collectable.GLOVE, Collectable.RAFT])).Build();
    private int failures;

    public ReachabilitySimulationTests()
    {
        worlds = [west, new TestWorld(3, 4), new TestWorld(3, 4), new TestWorld(3, 4)];
        var start = new Location(LocationID.WEST_NORTH_PALACE, 31, 0, 0, Continent.WEST);
        west.SetStart(start);
        west.AddLocation(start);
        west.AddLocation(trophyCave);
        west.AddLocation(medicineCave);
        // The mountain at (1, 1) blocks both caves.
        west.map[start.Pos] = Terrain.ROAD;
        west.map[trophyCave.Pos] = Terrain.ROAD;
        west.map[medicineCave.Pos] = Terrain.ROAD;
        trophyCave.SetCollectables([Collectable.GLOVE]);
        medicineCave.SetCollectables([Collectable.RAFT]);
        itemLocations = [trophyCave, medicineCave];
        simulation = new(() => itemLocations);
    }

    private bool CheckShuffle()
    {
        foreach (var world in worlds) world.ResetVisitabilityState();
        items.Reset();
        return simulation.IsEverythingReachable(worlds, props, items, ref failures);
    }

    [TestMethod]
    public void RepeatedFailuresCountUntilTheItemHoldersChange()
    {
        CheckShuffle().Should().BeFalse();
        itemLocations.Reverse();
        CheckShuffle().Should().BeFalse();
        simulation.ConsecutiveIdenticalFailures.Should().Be(2);

        trophyCave.SetCollectables([Collectable.RAFT]);
        medicineCave.SetCollectables([Collectable.GLOVE]);
        CheckShuffle().Should().BeFalse();
        simulation.ConsecutiveIdenticalFailures.Should().Be(1, "the missing items and counts are unchanged but their holders moved");
    }

    [TestMethod]
    public void MinorItemRollsPreserveTheCountUntilAProgressionItemChangesSlots()
    {
        trophyCave.SetCollectables([Collectable.GLOVE, Collectable.BLUE_JAR]);
        CheckShuffle().Should().BeFalse();
        trophyCave.SetCollectables([Collectable.GLOVE, Collectable.ONEUP]);
        CheckShuffle().Should().BeFalse();
        simulation.ConsecutiveIdenticalFailures.Should().Be(2);

        trophyCave.SetCollectables([Collectable.ONEUP, Collectable.GLOVE]);
        CheckShuffle().Should().BeFalse();
        simulation.ConsecutiveIdenticalFailures.Should().Be(1);
    }

    [TestMethod]
    public void TerrainResetAndSuccessBothClearRepeatedFailures()
    {
        CheckShuffle().Should().BeFalse();
        simulation.ResetStuckTracking();
        simulation.ConsecutiveIdenticalFailures.Should().Be(0);
        CheckShuffle().Should().BeFalse();
        simulation.ConsecutiveIdenticalFailures.Should().Be(1);

        west.map[1, 1] = Terrain.ROAD;
        CheckShuffle().Should().BeTrue();
        simulation.ConsecutiveIdenticalFailures.Should().Be(0);
        west.map[1, 1] = Terrain.MOUNTAIN;
        CheckShuffle().Should().BeFalse();
        simulation.ConsecutiveIdenticalFailures.Should().Be(1);
    }
}
