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
/// Fairy cannot pass the closed door either, with or without Locked Doors Block Fairy.
/// </summary>
internal static class GuardianDoors
{
    internal const string Tag = "GuardianDoor";

    /// <summary>Blue Iron Knuckle in palaces 1 to 6, Blue Fokka in the Great Palace.</summary>
    internal const byte GuardianEnemyId = 0x1A;

    internal const int MapsPerGroup = 64;

    /// <summary>The table id for "the room's boss is the guardian" (BOSS_ID in GuardianDoor.s). It matches no enemy.</summary>
    internal const byte BossRowId = 0x3F;

    /// <summary>Generators pick the highest-priority room that fits, so converted rooms win over plain ones.</summary>
    internal const int PriorityBoost = 1000;

    /// <summary>Marks a boss room whose boss is the guardian (Boss Guardian option).</summary>
    internal const string BossTag = "GuardianBoss";

    internal static bool IsGuardianRoom(Room room) => room.HasTag(Tag);

    /// <summary>The enemy whose death opens the room's door: the knight, or the room's boss.</summary>
    internal static byte GuardianId(Room room) => room.HasTag(BossTag) ? BossEnemyId(room.Boss) : GuardianEnemyId;

    private static byte BossEnemyId(Boss boss) => boss switch
    {
        Boss.HORSEHEAD => (byte)EnemiesPalace125.HORSEHEAD,
        Boss.HELMETHEAD or Boss.GOOMA => (byte)EnemiesPalace125.HELMETHEAD_OR_GOOMA,
        Boss.REBONACK => (byte)EnemiesPalace346.REBONAK,
        Boss.CAROCK => (byte)EnemiesPalace346.CAROCK,
        Boss.BARBA => (byte)EnemiesPalace346.BARBA,
        _ => throw new ArgumentOutOfRangeException(nameof(boss), boss, "This boss cannot be a guardian."),
    };

    /// <summary>Enemy shuffling leaves the guardian where the room author put it.</summary>
    internal static bool IsGuardian(Room room, byte enemyId) => IsGuardianRoom(room) && enemyId == GuardianId(room);

    /// <summary>
    /// Link always enters in front of the door, on the side of the guardian. Logic must never need him to
    /// cross from behind the door to the front, so the room has to block that route or have no exit there.
    /// Mirroring does not flip a room's requirements, so guardian rooms carry the NoMirror tag.
    /// </summary>
    internal static bool CanCrossFromBehind(Room room, int guardianX, int doorX)
    {
        var (front, behind) = guardianX < doorX ? (Direction.WEST, Direction.EAST) : (Direction.EAST, Direction.WEST);
        return room.HasExitInDirection(behind) && room.LinkRequirements.AreSatisfiedBy(RequirementTypeExtensions.ALL, RequirementTarget.EXIT, behind, front);
    }

    /// <summary>
    /// The table GuardianDoor.s reads: one byte per map for each palace group (1/2/5, 3/4/6, Great Palace).
    /// 0 = ordinary room, otherwise the guardian's enemy id (BossRowId for a boss).
    /// Returns null when no placed room is a guardian room.
    /// </summary>
    internal static byte[]? BuildTable(IEnumerable<Room> placedRooms)
    {
        byte[]? table = null;
        foreach (Room room in placedRooms.Where(room => room.Enabled && IsGuardianRoom(room)))
        {
            int guardians = new EnemiesEditable(room.GeneratedEnemies!.Bytes).Enemies.Count(enemy => IsGuardian(room, enemy.IdByte));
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
            table[group * MapsPerGroup + room.Map] = room.HasTag(BossTag) ? BossRowId : GuardianEnemyId;
        }
        return table;
    }

    /// <summary>
    /// Item Guardian and Boss Guardian turn a room's key door into a guardian door.
    /// Returns a changed copy, or null when the room does not qualify. A room qualifies when it has
    /// one exit, so Link always enters in front of the door, and exactly one key door that stands
    /// between that exit and what it protects (the item, or the end of the boss room).
    /// Item rooms also get a knight in front of the door as their only enemy.
    /// </summary>
    internal static Room? ConvertToGuardianRoom(Room room, int palaceNumber, bool items, bool bosses)
    {
        bool item = items && room.HasItem && room.Boss == Boss.NONE;
        bool boss = bosses && room.IsBossRoom && room.Boss is >= Boss.HORSEHEAD and <= Boss.BARBA;
        if (!(item || boss) || IsGuardianRoom(room) || room.MirrorSideView != null || room.LinkedRoomName != null
            || room.IsStub || room.SideView.Length == 0 || room.Enemies == null
            // Link could fall in, or start, behind the door.
            || room.IsDropZone || room.IsEntrance
            // A generic boss room gets its enemies later, from the palace's own boss.
            || (boss && room.TargetPalaceNumber == null))
        {
            return null;
        }
        bool exitLeft = room.HasLeftExit;
        if ((exitLeft ? 1 : 0) + (room.HasRightExit ? 1 : 0) + (room.HasUpExit ? 1 : 0) + (room.HasDownExit ? 1 : 0) != 1
            || !(exitLeft || room.HasRightExit))
        {
            return null;
        }

        var sv = new SideviewEditable<PalaceObject>(room.SideView);
        var doors = sv.Commands.Where(cmd => cmd.IsLockedDoor()).ToList();
        if (sv.SpritePalette != 0 || doors.Count != 1) { return null; }
        var door = doors[0];
        // The door's page must exist (bit set), hold no collectable, and not be page 0, which a boss uses to record its defeat.
        if (!room.GetItemBit(door.Page) || door.Page == 0 || sv.Commands.Any(cmd => cmd.HasExtra() && cmd.Page == door.Page)) { return null; }

        bool InFront(int x) => exitLeft ? x < door.AbsX : x > door.AbsX;
        var converted = new Room(room);
        if (boss)
        {
            converted.Tags.Add(BossTag);
            var enemies = new EnemiesEditable(room.Enemies).Enemies.Where(enemy => enemy.IdByte == BossEnemyId(room.Boss)).ToList();
            if (enemies.Count != 1 || enemies[0].Page == door.Page || enemies[0].Page == 0 || !InFront(enemies[0].X)) { return null; }
        }
        else
        {
            var items_ = sv.Commands.Where(cmd => cmd.IsItem()).ToList();
            if (items_.Count == 0 || items_.Any(cmd => InFront(cmd.AbsX) || cmd.Page == door.Page)) { return null; }
            if (FindKnightSpot(sv, door.AbsX, exitLeft) is not (int x, int y)) { return null; }
            var knight = new EnemyEntry { X = x, Y = y, IdByte = GuardianEnemyId };
            // The red jar statue shares its page's item-presence bit, so it cannot stand on the door's or the item's page.
            // In palaces 3, 4 and 6 the same statue can wake up as a second knight.
            var statues = palaceNumber is 1 or 2 or 5
                ? new EnemiesEditable(room.Enemies).Enemies.Where(enemy => enemy.IdByte == (byte)EnemiesPalace125.STRIKE_FOR_RED_JAR
                    && enemy.Page != door.Page && items_.All(cmd => cmd.Page != enemy.Page))
                : [];
            byte[] enemies = [.. statues.Prepend(knight).SelectMany(enemy => enemy.Bytes)];
            converted.Enemies = [(byte)(enemies.Length + 1), .. enemies];
            converted.EnemyShuffle = null;
        }
        converted.Tags.Add(Tag);
        converted.Priority += PriorityBoost;
        return converted;
    }

    /// <summary>The room's layout without its item, which the randomizer replaces.</summary>
    internal static string ItemRoomLayout(Room room)
    {
        var sv = new SideviewEditable<PalaceObject>(room.SideView);
        return Convert.ToHexString(room.SideView.AsSpan(1, 3)) + string.Concat(sv.Commands.Select(cmd =>
            $" {cmd.AbsX}:{Convert.ToHexString(cmd.HasExtra() ? cmd.Bytes.AsSpan(0, 2) : cmd.Bytes)}"));
    }

    /// <summary>A spot on the floor in front of the door, between it and the room's exit.</summary>
    private static (int x, int y)? FindKnightSpot(SideviewEditable<PalaceObject> sv, int doorX, bool exitLeft)
    {
        bool[,] grid = sv.CreateSolidGrid();
        int width = grid.GetLength(0);
        for (int step = 6; step <= 24; step++)
        {
            int x = exitLeft ? doorX - step : doorX + step;
            if (x < 6 || x > width - 8) { continue; }
            int y = SolidGridHelper.FindFloor(grid, x, 8, 1, 2);
            if (y != 0) { return (x, y); }
        }
        return null;
    }
}
