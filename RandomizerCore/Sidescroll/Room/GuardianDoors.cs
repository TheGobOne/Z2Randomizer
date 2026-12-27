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

    /// <summary>The table id for "the room's boss is the guardian" (BOSS_ID in GuardianDoor.s). It matches no enemy.</summary>
    internal const byte BossRowId = 0x3F;

    /// <summary>
    /// Marks a room whose door opens when bosses in other rooms are dead (see <see cref="GauntletPalaceGenerator"/>).
    /// Its table id is <see cref="GateRowId"/> plus the number of gauntlet bosses, which must all be dead.
    /// </summary>
    internal const string GateTag = "GauntletGate";
    internal const byte GateRowId = 0x40;

    /// <summary>Generators pick the highest-priority room that fits, so converted rooms win over plain ones.</summary>
    internal const int PriorityBoost = 1000;

    /// <summary>Marks a room whose boss is the guardian (Item Guardian and Boss Guardian options).</summary>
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
    /// The rows GuardianDoor.s searches, one per placed guardian room: its palace group and map,
    /// and the guardian's enemy id (BossRowId for a boss, GateRowId and up for a gate).
    /// </summary>
    internal static List<(byte Key, byte Id)> PlacedGuardians(IEnumerable<Room> placedRooms)
    {
        List<(byte Key, byte Id)> rows = [];
        foreach (Room room in placedRooms.Where(room => room.Enabled && IsGuardianRoom(room)))
        {
            bool gate = room.HasTag(GateTag);
            int guardians = new EnemiesEditable(room.GeneratedEnemies!.Bytes).Enemies.Count(enemy => IsGuardian(room, enemy.IdByte));
            if (guardians != 1 && !gate)
            {
                throw new ImpossibleException($"Guardian room {room.Name} has {guardians} guardians, not 1.");
            }
            rows.Add((RoomKey(room), gate ? (byte)(GateRowId + placedRooms.Count(GauntletPalaceGenerator.IsGauntletBossRoom)) : room.HasTag(BossTag) ? BossRowId : GuardianEnemyId));
        }
        rows.Sort();
        return rows;
    }

    /// <summary>How the assembly tables name a placed room: its palace group and map.</summary>
    internal static byte RoomKey(Room room)
    {
        var group = room.PalaceGroup ?? throw new ImpossibleException($"Guardian room {room.Name} has no palace group.");
        return (byte)((int)group << 6 | room.Map);
    }

    /// <summary>
    /// Item Guardian and Boss Guardian turn a room's key door into a guardian door.
    /// Returns a changed copy, or null when the room does not qualify. A room qualifies when it has
    /// one exit, so Link always enters in front of the door, and exactly one key door that stands
    /// between that exit and what it protects (the item, or the end of the boss room).
    /// An item room gets the palace's own boss as its only enemy, where that boss stands in the palace's boss room.
    /// It needs an arena there (see <see cref="HasArena"/>). Link must come in from the left: from the right, the item
    /// would be on page 0, where Carock and Barba record their defeat. Barba also needs his lava pits, so only the rooms
    /// made for him have him (BundledRooms/BossItemRooms.yaml).
    /// A generic boss room also gets the boss of <paramref name="palaceBossRoom"/>, the palace's own boss room.
    /// </summary>
    internal static Room? ConvertToGuardianRoom(Room room, Room palaceBossRoom, bool items, bool bosses)
    {
        bool item = items && room.HasItem && !room.IsBossRoom && palaceBossRoom.Boss is >= Boss.HORSEHEAD and < Boss.BARBA;
        var bossSource = item || room.TargetPalaceNumber == null ? palaceBossRoom : room;
        bool boss = bosses && room.IsBossRoom && bossSource.Boss is >= Boss.HORSEHEAD and <= Boss.BARBA;
        if (!(item || boss) || IsGuardianRoom(room) || room.MirrorSideView != null || room.LinkedRoomName != null
            || room.SideView.Length == 0 || room.Enemies == null
            // Link could come in behind the door.
            || !room.IsDeadEnd || room.IsDropZone || room.IsEntrance)
        {
            return null;
        }

        var sv = new SideviewEditable<PalaceObject>(room.SideView);
        var doors = sv.Commands.Where(cmd => cmd.IsLockedDoor()).ToList();
        if (sv.SpritePalette != 0 || doors.Count != 1) { return null; }
        var door = doors[0];
        // The door's page must exist (bit set), hold no collectable, and not be page 0, which a boss uses to record its defeat.
        if (!room.GetItemBit(door.Page) || door.Page == 0 || sv.Commands.Any(cmd => cmd.HasExtra() && cmd.Page == door.Page)) { return null; }

        // Link comes in at the side exit or, in a boss room, by the elevator.
        int? entryX = room.HasLeftExit ? 0 : room.HasRightExit ? int.MaxValue : boss ? sv.Find(cmd => cmd.IsElevator())?.AbsX : null;
        if (entryX == null) { return null; }
        bool exitLeft = entryX < door.AbsX;
        bool InFront(int x) => exitLeft ? x < door.AbsX : x > door.AbsX;
        var converted = new Room(room);
        if (boss)
        {
            converted.Boss = bossSource.Boss;
            converted.Enemies = bossSource.Enemies!.ToArray();
            var enemies = new EnemiesEditable(converted.Enemies).Enemies.Where(enemy => enemy.IdByte == BossEnemyId(converted.Boss)).ToList();
            if (enemies.Count != 1 || enemies[0].Page == door.Page || enemies[0].Page == 0 || !InFront(enemies[0].X)) { return null; }
        }
        else
        {
            var items_ = sv.Commands.Where(cmd => cmd.IsItem()).ToList();
            if (items_.Count == 0 || items_.Any(cmd => InFront(cmd.AbsX))) { return null; }
            var guardian = FindBoss(bossSource);
            // The boss's own requirements are added later (see Palaces.cs). They cannot be combined with the room's.
            if (!exitLeft || door.Page <= guardian.Page || !HasArena(sv, guardian.Page) || !room.LinkRequirements.IsEmpty()) { return null; }
            SetItemGuardian(converted, bossSource);
        }
        converted.Tags.AddRange([Tag, BossTag]);
        converted.Priority += PriorityBoost;
        return converted;
    }

    /// <summary>
    /// Makes the boss of <paramref name="bossRoom"/> the only enemy of a converted item room, where he stands in his own room.
    /// Bosses 1 to 5 all stand on page 1, so a room that fits one of them fits the other four.
    /// </summary>
    internal static void SetItemGuardian(Room itemRoom, Room bossRoom)
    {
        var boss = FindBoss(bossRoom);
        itemRoom.Boss = bossRoom.Boss;
        itemRoom.Enemies = [3, .. boss.Bytes];
        // Bosses use these two bits. A cleared bit means the boss is already dead.
        itemRoom.SetItemBit(0, true);
        itemRoom.SetItemBit(boss.Page, true);
        itemRoom.EnemyShuffle = null;
    }

    private static EnemyEntry FindBoss(Room bossRoom) => new EnemiesEditable(bossRoom.Enemies!).Enemies.First(enemy => enemy.IdByte == BossEnemyId(bossRoom.Boss));

    /// <summary>The room's layout without its item, which the randomizer replaces.</summary>
    internal static string ItemRoomLayout(Room room)
    {
        var sv = new SideviewEditable<PalaceObject>(room.SideView);
        return Convert.ToHexString(room.SideView.AsSpan(1, 3)) + string.Concat(sv.Commands.Select(cmd =>
            $" {cmd.AbsX}:{Convert.ToHexString(cmd.HasExtra() ? cmd.Bytes.AsSpan(0, 2) : cmd.Bytes)}"));
    }

    /// <summary>
    /// A boss locks the screen on its page and walks from side to side. That takes flat floor, three open rows
    /// above it, and headroom except at the page's edges.
    /// </summary>
    private static bool HasArena(SideviewEditable<PalaceObject> sv, int page)
    {
        bool[,] grid = sv.CreateSolidGrid();
        bool Open(int x, int top, int bottom) => Enumerable.Range(top, bottom - top + 1).All(y => !grid[x, y]);
        return Enumerable.Range(page * 16, 16).All(x => grid[x, 11] && Open(x, 8, 10))
            && Enumerable.Range(page * 16 + 1, 14).All(x => Open(x, 4, 7));
    }
}
