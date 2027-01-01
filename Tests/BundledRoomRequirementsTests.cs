using FluentAssertions;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using static Z2Randomizer.RandomizerCore.Direction;
using static Z2Randomizer.RandomizerCore.RequirementType;

namespace Z2Randomizer.Tests;

[TestClass]
public class BundledRoomRequirementsTests
{
    private static readonly PalaceRooms Rooms = TestRoomFiles.LoadNonVanillaRooms();

    [TestMethod]
    public void TetrisBlockClipsKeepsTraversalAndKeyAccessSeparate()
    {
        var requirements = Rooms.GetRoomByName("Tetris Block Clips")!.LinkRequirements;
        RequirementType[] fairy = [FAIRY, FOUR_CONTAINERS];

        requirements.AreSatisfiedBy([], RequirementTarget.EXIT, WEST, EAST).Should().BeFalse();
        requirements.AreSatisfiedBy([GLOVE], RequirementTarget.EXIT, WEST, EAST).Should().BeTrue();
        requirements.AreSatisfiedBy(fairy, RequirementTarget.EXIT, WEST, EAST).Should().BeTrue();

        requirements.KeyIsAccessible([GLOVE], WEST).Should().BeFalse();
        requirements.KeyIsAccessible(fairy, WEST).Should().BeFalse();
        requirements.KeyIsAccessible([JUMP, TWO_CONTAINERS, UPSTAB], WEST).Should().BeFalse();
        requirements.KeyIsAccessible([GLOVE, JUMP, TWO_CONTAINERS], WEST).Should().BeTrue();
        requirements.KeyIsAccessible([GLOVE, UPSTAB], WEST).Should().BeTrue();
    }

    [TestMethod]
    public void EunosM27RequiresGloveOnlyForTravelToOrFromTheNorthElevator()
    {
        var room = Rooms.GetRoomByName("eunosRooms M27")!;
        room.HasUpExit.Should().BeTrue();
        room.HasLeftExit.Should().BeTrue();
        room.HasDownExit.Should().BeTrue();
        room.HasDrop.Should().BeTrue();
        room.HasRightExit.Should().BeFalse();

        var requirements = room.LinkRequirements;
        foreach (var (from, to) in new[] { (NORTH, SOUTH), (NORTH, WEST), (WEST, NORTH) })
        {
            requirements.AreSatisfiedBy([], RequirementTarget.EXIT, from, to).Should().BeFalse();
            requirements.AreSatisfiedBy([GLOVE], RequirementTarget.EXIT, from, to).Should().BeTrue();
        }
        requirements.AreSatisfiedBy([], RequirementTarget.EXIT, WEST, SOUTH).Should().BeTrue();
    }

    [TestMethod]
    [DataRow("winterSolsticeGP M1")]
    [DataRow("winterSolsticeGP M5")]
    public void WinterSolsticeRequiresGloveAndDirectionalStabAtTheElevator(string name)
    {
        var requirements = Rooms.GetRoomByName(name)!.LinkRequirements;
        foreach (var side in new[] { WEST, EAST })
        {
            CheckRoute(side, SOUTH, DOWNSTAB);
            CheckRoute(SOUTH, side, UPSTAB);
        }
        requirements.AreSatisfiedBy([], RequirementTarget.EXIT, WEST, EAST).Should().BeTrue();
        requirements.AreSatisfiedBy([], RequirementTarget.EXIT, EAST, WEST).Should().BeTrue();

        void CheckRoute(Direction from, Direction to, RequirementType stab)
        {
            requirements.AreSatisfiedBy([GLOVE], RequirementTarget.EXIT, from, to).Should().BeFalse();
            requirements.AreSatisfiedBy([stab], RequirementTarget.EXIT, from, to).Should().BeFalse();
            requirements.AreSatisfiedBy([GLOVE, stab], RequirementTarget.EXIT, from, to).Should().BeTrue();
        }
    }

    [TestMethod]
    public void EasternShadowM3RequiresDownstabAndJumpWithGloveOnlyFromTheElevator()
    {
        var requirements = Rooms.GetRoomByName("easternShadow M3")!.LinkRequirements;
        requirements.AreSatisfiedBy([FAIRY, FOUR_CONTAINERS], RequirementTarget.EXIT, SOUTH, EAST).Should().BeTrue();
        requirements.AreSatisfiedBy([GLOVE, DOWNSTAB, JUMP, TWO_CONTAINERS], RequirementTarget.EXIT, SOUTH, EAST).Should().BeTrue();
        requirements.AreSatisfiedBy([GLOVE, DOWNSTAB], RequirementTarget.EXIT, SOUTH, EAST).Should().BeFalse();
        requirements.AreSatisfiedBy([GLOVE, JUMP, TWO_CONTAINERS], RequirementTarget.EXIT, SOUTH, EAST).Should().BeFalse();
        requirements.AreSatisfiedBy([DOWNSTAB, JUMP, TWO_CONTAINERS], RequirementTarget.EXIT, SOUTH, EAST).Should().BeFalse();

        requirements.AreSatisfiedBy([], RequirementTarget.EXIT, EAST, SOUTH).Should().BeFalse();
        requirements.AreSatisfiedBy([GLOVE], RequirementTarget.EXIT, EAST, SOUTH).Should().BeTrue();
        requirements.AreSatisfiedBy([FAIRY, FOUR_CONTAINERS], RequirementTarget.EXIT, EAST, SOUTH).Should().BeTrue();
    }

    [TestMethod]
    public void MirroredP4M17DoorSeparatesTheWestSideFromBothOtherExits()
    {
        var requirements = Rooms.GetRoomByName("Vanilla P4 M17 (Mirrored)")!.LinkRequirements;
        foreach (var side in new[] { EAST, SOUTH })
        {
            requirements.AreSatisfiedBy([], RequirementTarget.EXIT, WEST, side).Should().BeFalse();
            requirements.AreSatisfiedBy([], RequirementTarget.EXIT, side, WEST).Should().BeFalse();
            requirements.AreSatisfiedBy([KEY], RequirementTarget.EXIT, WEST, side).Should().BeTrue();
            requirements.AreSatisfiedBy([KEY], RequirementTarget.EXIT, side, WEST).Should().BeTrue();
        }
        requirements.AreSatisfiedBy([], RequirementTarget.EXIT, EAST, SOUTH).Should().BeTrue();
        requirements.AreSatisfiedBy([], RequirementTarget.EXIT, SOUTH, EAST).Should().BeTrue();
    }

    [TestMethod]
    [DataRow(WEST)]
    [DataRow(EAST)]
    [DataRow(SOUTH)]
    public void MirroredP4M17FloorKeyRequiresAllAbilitiesAndPaymentUnlessEnteringFromWest(Direction from)
    {
        var requirements = Rooms.GetRoomByName("Vanilla P4 M17 (Mirrored)")!.LinkRequirements;
        requirements.AreSatisfiedBy([GLOVE, UPSTAB, JUMP, TWO_CONTAINERS], RequirementTarget.KEY, from).Should().Be(from == WEST);
        requirements.AreSatisfiedBy([KEY, GLOVE, UPSTAB, JUMP, TWO_CONTAINERS], RequirementTarget.KEY, from).Should().BeTrue();
        requirements.AreSatisfiedBy([KEY, UPSTAB, JUMP, TWO_CONTAINERS], RequirementTarget.KEY, from).Should().BeFalse();
        requirements.AreSatisfiedBy([KEY, GLOVE, JUMP, TWO_CONTAINERS], RequirementTarget.KEY, from).Should().BeFalse();
        requirements.AreSatisfiedBy([KEY, GLOVE, UPSTAB], RequirementTarget.KEY, from).Should().BeFalse();
    }
}
