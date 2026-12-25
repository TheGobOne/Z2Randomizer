using System;
using System.Collections.Generic;
using System.Linq;
using Z2Randomizer.RandomizerCore.Enemy;
using Z2Randomizer.RandomizerCore.Sidescroll.Palace;

namespace Z2Randomizer.RandomizerCore.Sidescroll.Room;

/// <summary>
/// A room tagged <see cref="Tag"/> has one red locked door that no key opens.
/// It opens for good when the room's guardian dies (see Asm/GuardianDoor.s).
/// Logic treats the room as free to cross: the guardian can always be killed.
/// Rooms with these doors only enter the pool with Locked Doors Block Fairy on,
/// because the fairy would otherwise walk through the closed door.
/// </summary>
internal static class GuardianDoors
{
    internal const string Tag = "GuardianDoor";

    /// <summary>Blue Iron Knuckle in palaces 1 to 6, Blue Fokka in the Great Palace.</summary>
    internal const byte GuardianEnemyId = 0x1A;

    internal const int MapsPerGroup = 64;

    internal static bool IsGuardianRoom(Room room) => room.HasTag(Tag);

    /// <summary>Enemy shuffling leaves the guardian where the room author put it.</summary>
    internal static bool IsGuardian(Room room, byte enemyId) => enemyId == GuardianEnemyId && IsGuardianRoom(room);

    /// <summary>The page that holds the room's door. The door's item-presence bit is that page's bit.</summary>
    internal static int DoorPage(byte[] sideview) =>
        new SideviewEditable<PalaceObject>(sideview).Commands.Single(cmd => cmd.IsLockedDoor()).Page;

    /// <summary>
    /// Link always enters in front of the door, on the side of the guardian. Logic must never need him to
    /// cross from behind the door to the front, so the room has to block that route.
    /// Mirroring does not flip a room's requirements, so guardian rooms carry the NoMirror tag.
    /// </summary>
    internal static bool CanCrossFromBehind(Room room, int guardianX, int doorX)
    {
        var (front, behind) = guardianX < doorX ? (Direction.WEST, Direction.EAST) : (Direction.EAST, Direction.WEST);
        return room.LinkRequirements.AreSatisfiedBy(RequirementTypeExtensions.ALL, RequirementTarget.EXIT, behind, front);
    }

    /// <summary>
    /// The table GuardianDoor.s reads: one byte per map for each palace group (1/2/5, 3/4/6, Great Palace).
    /// 0 = ordinary room, otherwise (door page &lt;&lt; 6) | guardian enemy id.
    /// Returns null when no placed room is a guardian room.
    /// </summary>
    internal static byte[]? BuildTable(IEnumerable<Room> placedRooms)
    {
        byte[]? table = null;
        foreach (Room room in placedRooms.Where(room => room.Enabled && IsGuardianRoom(room)))
        {
            int guardians = new EnemiesEditable(room.GeneratedEnemies!.Bytes).Enemies.Count(enemy => enemy.IdByte == GuardianEnemyId);
            if (guardians != 1)
            {
                throw new ImpossibleException($"Guardian room {room.Name} has {guardians} guardians, not 1.");
            }
            int group = room.PalaceGroup switch
            {
                PalaceGrouping.Palace125 => 0,
                PalaceGrouping.Palace346 => 1,
                PalaceGrouping.PalaceGp => 2,
                _ => throw new ImpossibleException($"Guardian room {room.Name} has no palace group."),
            };
            table ??= new byte[3 * MapsPerGroup];
            table[group * MapsPerGroup + room.Map] = (byte)(DoorPage(room.SideView) << 6 | GuardianEnemyId);
        }
        return table;
    }
}
