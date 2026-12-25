using CrossPlatformUI.Presets;
using Desktop.Common;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Enemy;
using Z2Randomizer.RandomizerCore.Flags;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class GuardianOptionTests
{
    private static PalaceRooms LoadRooms() =>
        new(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(VanillaRomTestInputs.ReadBaseRom()));

    private static readonly Boss[] PalaceBosses = [Boss.HORSEHEAD, Boss.HELMETHEAD, Boss.REBONACK, Boss.CAROCK, Boss.GOOMA, Boss.BARBA];

    private static Room? Convert(PalaceRooms rooms, Room room, int palace, bool items, bool bosses) =>
        GuardianDoors.ConvertToGuardianRoom(room, rooms.VanillaBossRoom(palace), items, bosses);

    private static RandomizerConfiguration Config(bool fairy, bool items, bool bosses, PalaceStyle style = PalaceStyle.RECONSTRUCTED) =>
        new(StandardPreset.Preset.SerializeFlags())
        {
            LockedDoorsBlockFairy = fairy,
            ItemGuardian = items,
            BossGuardian = bosses,
            NormalPalaceStyle = style,
            GpStyle = PalaceStyle.RECONSTRUCTED,
            ShareSeedAcrossDifficulty = true,
        };

    [TestMethod]
    [DataRow(true, PalaceStyle.RECONSTRUCTED, true)]
    [DataRow(false, PalaceStyle.RECONSTRUCTED, true)]
    [DataRow(true, PalaceStyle.VANILLA, false)]
    [DataRow(true, PalaceStyle.SHUFFLED, false)] // Vanilla Shuffle never reads the room pool
    public void OptionsSurviveFlagsAndExportOnlyWhenTheyCanApply(bool fairy, PalaceStyle style, bool expected)
    {
        // Config leaves the Great Palace on Reconstructed. That must not switch the options on: only palaces 1 to 6 change.
        var roundTrip = new RandomizerConfiguration(Config(fairy, true, true, style).SerializeFlags());
        Assert.AreEqual(expected, roundTrip.ItemGuardian);
        Assert.AreEqual(expected, roundTrip.BossGuardian);
        var props = roundTrip.Export(new Random(42));
        Assert.AreEqual(expected, props.ItemGuardian);
        Assert.AreEqual(expected, props.BossGuardian);
    }

    [TestMethod]
    public void FlagStringsFromBeforeTheOptionsStillLoad()
    {
        // Such a string can end right before the two options, which are read last.
        var reader = new FlagReader("A");
        reader.Take(6);
        Assert.IsFalse(reader.ReadBool());
        Assert.IsFalse(reader.ReadBool());
        Assert.Throws<IndexOutOfRangeException>(() => reader.ReadBool());
    }

    [TestMethod]
    public void EachOptionOnlyConvertsItsOwnKindOfVanillaRoom()
    {
        var rooms = LoadRooms();
        var vanilla = rooms.RoomsInInputOrder.Where(room => room.Group == RoomGroup.VANILLA).ToList();
        var bossRooms = vanilla.Where(room => room.IsBossRoom && room.Boss is >= Boss.HORSEHEAD and <= Boss.BARBA).ToList();
        Assert.AreEqual(6, bossRooms.Count);
        foreach (var room in bossRooms) { Assert.IsNotNull(Convert(rooms, room, 1, false, true), room.Name); }
        foreach (var room in bossRooms) { Assert.IsNull(Convert(rooms, room, 1, true, false), room.Name); }
        // The other three vanilla item rooms have their exit on the right.
        var itemRooms = vanilla.Where(room => room.HasItem).ToList();
        CollectionAssert.AreEqual(new[] { "itemRooms M11", "itemRooms M31", "Vanilla P6 Rebo Item Room" },
            itemRooms.Where(room => Convert(rooms, room, 1, true, false) != null).Select(room => room.Name).ToArray());
        foreach (var room in itemRooms) { Assert.IsNull(Convert(rooms, room, 1, false, true), room.Name); }
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    [DataRow(5)]
    public void ConvertedItemRoomsHoldOnlyThePalaceBossInFrontOfTheDoor(int palace)
    {
        var rooms = LoadRooms();
        int converted = 0;
        foreach (var room in rooms.RoomsInInputOrder.Where(room => room.HasItem))
        {
            if (Convert(rooms, room, palace, true, false) is not { } guardian) { continue; }
            converted++;
            Assert.AreEqual(PalaceBosses[palace - 1], guardian.Boss, room.Name);
            Assert.IsTrue(guardian.HasTag(GuardianDoors.BossTag) && GuardianDoors.IsGuardianRoom(guardian), room.Name);
            var boss = new EnemiesEditable(guardian.Enemies!).Enemies.Single();
            Assert.IsTrue(guardian.Boss.IsBossEnemy(boss.IdByte), room.Name);
            var vanillaBoss = new EnemiesEditable(rooms.VanillaBossRoom(palace).Enemies!).Enemies[0];
            CollectionAssert.AreEqual(vanillaBoss.Bytes, boss.Bytes, $"{room.Name}: the boss must stand where it does in its own room");
            var sv = new SideviewEditable<PalaceObject>(guardian.SideView);
            var door = sv.Commands.Single(cmd => cmd.IsLockedDoor());
            Assert.IsTrue(guardian.HasLeftExit && boss.Page < door.Page, room.Name);
            Assert.IsTrue(sv.Commands.Where(cmd => cmd.IsItem()).All(item => item.Page > door.Page), room.Name);
            Assert.IsTrue(guardian.GetItemBit(0) && guardian.GetItemBit(boss.Page), $"{room.Name}: a cleared bit means the boss is dead");
            var solid = sv.CreateSolidGrid();
            for (int x = boss.Page * 16; x < boss.Page * 16 + 16; x++)
            {
                Assert.IsTrue(solid[x, 11] && !solid[x, 10] && !solid[x, 9] && !solid[x, 8], $"{room.Name}: the arena is not flat at {x}");
            }
            Assert.AreEqual(0, guardian.LockedDoors(), room.Name);
            Assert.AreEqual(room.Priority + GuardianDoors.PriorityBoost, guardian.Priority, room.Name);
            Assert.IsFalse(GuardianDoors.IsGuardianRoom(room), "the source room must stay untouched");
            Assert.AreEqual(1, room.LockedDoors(), room.Name);
        }
        Assert.AreEqual(9, converted);
    }

    [TestMethod]
    public void OnlyBarbasOwnRoomsHaveHisLavaPits()
    {
        var rooms = LoadRooms();
        Assert.IsTrue(rooms.RoomsInInputOrder.Where(room => room.HasItem).All(room => Convert(rooms, room, 6, true, false) == null));

        var barbaRooms = rooms.RoomsInInputOrder.Where(room => room.HasItem && room.Boss == Boss.BARBA).ToList();
        Assert.AreEqual(3, barbaRooms.Count);
        static string Arena(Room room)
        {
            var solid = new SideviewEditable<PalaceObject>(room.SideView).CreateSolidGrid();
            return string.Concat(Enumerable.Range(16, 16).SelectMany(x => Enumerable.Range(0, 13).Select(y => solid[x, y] ? '#' : '.')));
        }
        foreach (var room in barbaRooms)
        {
            Assert.AreEqual(Arena(rooms.VanillaBossRoom(6)), Arena(room), room.Name);
            Assert.IsFalse(RoomValidator.Validate([new(room, room.Name)]).Any(d => d.Severity == RoomDiagnosticSeverity.Error), room.Name);
        }
        Assert.AreEqual(3, barbaRooms.Select(GuardianDoors.ItemRoomLayout).Distinct().Count());
    }

    [TestMethod]
    public void ConvertedRoomsPassTheRoomValidator()
    {
        var rooms = LoadRooms();
        int converted = 0;
        foreach (var room in rooms.RoomsInInputOrder)
        {
            if (Convert(rooms, room, 1, true, true) is not { } guardian) { continue; }
            converted++;
            var errors = RoomValidator.Validate([new(guardian, room.Name)], rooms.RoomsInInputOrder.Where(other => other != room))
                .Where(d => d.Severity == RoomDiagnosticSeverity.Error);
            Assert.AreEqual("", string.Join("\n", errors), room.Name);
        }
        Assert.AreEqual(18, converted);
    }

    [TestMethod]
    public void RoomsThatCouldPutLinkBehindTheDoorStayUnchanged()
    {
        var rooms = LoadRooms();
        var item = rooms.GetRoomByName("itemRooms M11")!;
        var boss = rooms.GetRoomByName("Vanilla Horsehead Room")!;
        Assert.IsNull(Convert(rooms, new Room(item) { IsDropZone = true }, 1, true, true));
        Assert.IsNull(Convert(rooms, new Room(item) { IsEntrance = true }, 1, true, true));
        // A generic boss room takes another room's enemies after the pool is built.
        Assert.IsNull(Convert(rooms, new Room(boss) { TargetPalaceNumber = null }, 1, true, true));
    }

    private static RandomizerProperties PoolProps(bool noDuplicateNames = false, bool noDuplicateLayouts = false) => new()
    {
        PalaceStyles = Enumerable.Repeat(PalaceStyle.RECONSTRUCTED, 7).ToArray(),
        RemoveItems = [],
        RemoveLongDeadEnds = false,
        IncludeExpertRooms = true,
        BlockersAnywhere = true,
        ReplaceFireWithDash = true,
        KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
        MarioMode = false,
        LockedDoorsBlockFairy = true,
        ItemGuardian = true,
        BossGuardian = true,
        NoDuplicateRooms = noDuplicateNames,
        NoDuplicateRoomsBySideview = noDuplicateLayouts,
    };

    [TestMethod]
    [DataRow("groups_include: [VANILLA, V4_0, V5_0]", false, false)]
    [DataRow("groups_include: [VANILLA, V4_0, V5_0]", true, false)]
    [DataRow("groups_include: [VANILLA, V4_0, V5_0]", false, true)]
    [DataRow("groups_include: [VANILLA]", false, true)] // one layout is too few, so other bundled rooms join
    [DataRow("groups_include: [V5_0]", false, false)] // the same
    public void PoolsOnlyKeepItemRoomsThatFitTheBoss(string pool, bool byName, bool byLayout)
    {
        var props = PoolProps(byName, byLayout);
        var spec = RoomPoolSpecDeserializer.FromString(pool)!;
        for (int palace = 1; palace <= 6; palace++)
        {
            var itemRooms = new RoomPool(LoadRooms(), palace, props, spec).ItemRooms;
            Assert.IsTrue(itemRooms.All(room => GuardianDoors.IsGuardianRoom(room) && room.Boss == PalaceBosses[palace - 1]), $"palace {palace}");
            Assert.IsTrue(itemRooms.Count >= 3, $"palace {palace} can have three item rooms, but only {itemRooms.Count} fit");
            if (byName || byLayout) { Assert.AreEqual(itemRooms.Count, itemRooms.Select(GuardianDoors.ItemRoomLayout).Distinct().Count()); }
        }
    }

    [TestMethod]
    public void TheFallbackBossRoomGetsItsGuardianToo()
    {
        var spec = RoomPoolSpecDeserializer.FromString("groups_include: [V5_0]")!; // has no boss rooms
        for (int palace = 1; palace <= 6; palace++)
        {
            Assert.IsTrue(GuardianDoors.IsGuardianRoom(new RoomPool(LoadRooms(), palace, PoolProps(), spec).BossRooms.Single()), $"palace {palace}");
        }
    }

    [TestMethod]
    public void ConvertedBossRoomsKeepTheirBossBeforeTheDoor()
    {
        int converted = 0;
        var rooms = LoadRooms();
        foreach (var room in rooms.RoomsInInputOrder.Where(room => room.IsBossRoom))
        {
            if (Convert(rooms, room, 1, false, true) is not { } guardian) { continue; }
            converted++;
            Assert.IsTrue(guardian.HasTag(GuardianDoors.BossTag) && GuardianDoors.IsGuardianRoom(guardian), room.Name);
            CollectionAssert.AreEqual(room.Enemies, guardian.Enemies, room.Name);
            var door = new SideviewEditable<PalaceObject>(guardian.SideView).Commands.Single(cmd => cmd.IsLockedDoor());
            var boss = new EnemiesEditable(guardian.Enemies!).Enemies.Single(enemy => room.Boss.IsBossEnemy(enemy.IdByte));
            Assert.IsTrue(boss.X < door.AbsX, room.Name);
            Assert.AreNotEqual(0, door.Page, $"{room.Name}: page 0 holds the boss defeat bit");
            Assert.AreNotEqual(boss.Page, door.Page, room.Name);
        }
        Assert.AreEqual(9, converted);
    }

    [TestMethod]
    public void OnlyDeadEndsWithOneKeyDoorConvert()
    {
        var rooms = LoadRooms();
        foreach (var room in rooms.RoomsInInputOrder.Where(room => room.HasItem || room.IsBossRoom))
        {
            if (Convert(rooms, room, 1, true, true) == null) { continue; }
            int exits = new[] { room.HasLeftExit, room.HasRightExit, room.HasUpExit, room.HasDownExit }.Count(exit => exit);
            Assert.AreEqual(1, exits, room.Name);
            Assert.IsTrue(room.HasLeftExit || room.HasRightExit, room.Name);
            Assert.AreEqual(1, room.LockedDoors(), room.Name);
        }
    }

    [TestMethod]
    public void BossRowTellsTheRomToWaitForTheBossItem()
    {
        var rooms = LoadRooms();
        var itemRoom = Convert(rooms, rooms.GetRoomByName("itemRooms M11")!, 4, true, false)!;
        var bossRoom = Convert(rooms, rooms.GetRoomByName("Vanilla Horsehead Room")!, 1, false, true)!;
        Room Placed(Room room, int palace, byte map)
        {
            var placed = new Room(room) { Enabled = true, FinalPalaceNumber = palace, Map = map };
            placed.GeneratedEnemies = new GeneratedEnemyData(placed.Enemies!);
            return placed;
        }

        var table = GuardianDoors.BuildTable([Placed(itemRoom, 4, 7), Placed(bossRoom, 1, 3)])!;

        Assert.AreEqual(GuardianDoors.BossRowId, table[64 + 7]);
        Assert.AreEqual(GuardianDoors.BossRowId, table[3]);
        Assert.AreEqual(2, table.Count(row => row != 0));

        var noBoss = Placed(bossRoom, 1, 3);
        noBoss.GeneratedEnemies = new GeneratedEnemyData([0x03, 0x0F, 0x0B]);
        Assert.Throws<ImpossibleException>(() => GuardianDoors.BuildTable([noBoss]));
    }

    [TestMethod]
    [DataRow(false, false, false)]
    [DataRow(false, true, false)]
    [DataRow(false, false, true)]
    [DataRow(false, true, true)]
    [DataRow(true, true, true)]
    public async Task GeneratedPalacesUseGuardianRoomsWhereTheOptionsAsk(bool fairy, bool items, bool bosses)
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        int Bank7(int address) => 0x1C010 + address - 0xC000;
        for (int seed = 1; seed <= 3; seed++)
        {
            var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug),
                new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(vanilla)), null!);
            var config = Config(fairy, items, bosses);
            config.Seed = seed.ToString();

            var result = await hyrule.Randomize(vanilla, config, _ => Task.CompletedTask, CancellationToken.None);

            Assert.IsTrue(result.success, $"seed {seed}");
            var placed = hyrule.palaces.Where(palace => palace.Number < 7).SelectMany(palace => palace.AllRooms).ToList();
            var itemRooms = placed.Where(room => room.HasItem).ToList();
            var bossRooms = placed.Where(room => room.IsBossRoom).ToList();
            Assert.AreEqual(6, bossRooms.Count);
            Assert.AreEqual(items, itemRooms.All(GuardianDoors.IsGuardianRoom), $"item rooms, seed {seed}");
            Assert.AreEqual(bosses, bossRooms.All(GuardianDoors.IsGuardianRoom), $"boss rooms, seed {seed}");
            Assert.AreEqual(items, itemRooms.Any(GuardianDoors.IsGuardianRoom), $"item rooms, seed {seed}");
            Assert.AreEqual(bosses, bossRooms.Any(GuardianDoors.IsGuardianRoom), $"boss rooms, seed {seed}");
            foreach (var palace in hyrule.palaces.Where(palace => items && palace.Number < 7))
            {
                Assert.IsTrue(palace.ItemRooms.All(room => room.Boss == PalaceBosses[palace.Number - 1]), $"palace {palace.Number}, seed {seed}");
                Assert.IsTrue(palace.ItemRooms.All(room => room.LinkRequirements.Contains(RequirementType.REFLECT) == (palace.Number == 4)), $"palace {palace.Number}, seed {seed}");
            }
            // Helmethead and Gooma share an enemy id. With a second Helmethead room, the rom tells them apart by palace.
            bool twoHelmetheads = hyrule.palaces[1].ItemRooms.Any(room => room.Boss == Boss.HELMETHEAD);
            int helmetCheck = 0x10010 + (result.romdata![0x13AD4] | result.romdata[0x13AD5] << 8) - 0x8000;
            Assert.AreEqual(twoHelmetheads ? 0x6C : 0x61, result.romdata[helmetCheck + 3], $"seed {seed}"); // eor PalaceNumber or MapNumber
            if (bosses) { Assert.IsTrue(bossRooms.All(room => room.HasTag(GuardianDoors.BossTag)), $"seed {seed}"); }
            // The boss hook replaces the call at $DE15 only when a table was added.
            int callTarget = result.romdata![Bank7(0xDE16)] | result.romdata[Bank7(0xDE17)] << 8;
            Assert.AreEqual(items || bosses, callTarget != 0xDE20, $"seed {seed}");
            // The hook that makes locked doors solid to Fairy. Without the option it tests for a guardian door first.
            bool solid = result.romdata[Bank7(0xDE63)] == 0x4C; // jmp
            Assert.AreEqual(fairy || items || bosses, solid, $"seed {seed}");
            if (solid)
            {
                int cadence = Bank7(result.romdata[Bank7(0xDE64)] | result.romdata[Bank7(0xDE65)] << 8);
                Assert.AreEqual(!fairy, result.romdata[cadence + 6] == 0x2C, $"seed {seed}"); // bit GuardianId
            }
        }
    }

    /// The builds with the least free space in the fixed rom bank.
    [TestMethod]
    [DataRow(FluteWarpMode.VISITED_PALACES)]
    [DataRow(FluteWarpMode.VISITED_TOWNS)]
    [DataRow(FluteWarpMode.CLEARED_PALACES)]
    public async Task GuardianDoorsFitIntoTheFullestRom(FluteWarpMode flute)
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug),
            new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(vanilla)), null!);
        var config = Config(false, true, true); // blocking Fairy only at guardian doors takes the most space
        config.MarioMode = true;
        config.RandomizeMusic = true;
        config.KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE;
        config.FluteWarpMode = flute;
        config.Seed = "7";

        var result = await hyrule.Randomize(vanilla, config, _ => Task.CompletedTask, CancellationToken.None);

        Assert.IsTrue(result.success, flute.ToString());
        Assert.IsTrue(hyrule.palaces.SelectMany(palace => palace.AllRooms).Any(GuardianDoors.IsGuardianRoom));
    }

    /// Two item rooms, no repeats and only vanilla rooms: the hardest case for the few rooms that fit a boss.
    [TestMethod]
    [DataRow(PalaceStyle.RECONSTRUCTED)]
    [DataRow(PalaceStyle.SEQUENTIAL)]
    [DataRow(PalaceStyle.RANDOM_WALK)]
    [DataRow(PalaceStyle.VANILLA_WEIGHTED)]
    [DataRow(PalaceStyle.TOWER)]
    [DataRow(PalaceStyle.MIRROR)]
    [DataRow(PalaceStyle.CHAOS)]
    public async Task EveryPalaceCanHaveTwoBossItemRooms(PalaceStyle style)
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug),
            new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(vanilla)), null!);
        var config = Config(true, true, true, style);
        config.PalaceItemRoomCount = PalaceItemRoomCount.TWO;
        config.NoDuplicateRoomsByEnemies = true;
        config.NoDuplicateRoomsByLayout = true;
        config.Seed = "1";

        var result = await hyrule.Randomize(vanilla, config, _ => Task.CompletedTask, CancellationToken.None);

        Assert.IsTrue(result.success, style.ToString());
        foreach (var palace in hyrule.palaces.Where(palace => palace.Number < 7))
        {
            Assert.AreEqual(2, palace.ItemRooms.Count, $"palace {palace.Number}");
            bool tooShort = style == PalaceStyle.MIRROR && hyrule.Props.PalaceLengths[palace.Number - 1] < 16;
            Assert.IsTrue(palace.ItemRooms.All(room => tooShort ? !GuardianDoors.IsGuardianRoom(room) : room.Boss == PalaceBosses[palace.Number - 1]), $"palace {palace.Number}");
        }
    }

    [TestMethod]
    [DataRow(PalaceStyle.SEQUENTIAL, true)]
    [DataRow(PalaceStyle.RANDOM_WALK, true)]
    [DataRow(PalaceStyle.VANILLA_WEIGHTED, true)]
    [DataRow(PalaceStyle.TOWER, false)] // Tower only takes boss rooms with a down exit
    [DataRow(PalaceStyle.MIRROR, true)]
    [DataRow(PalaceStyle.CHAOS, true)]
    public async Task OtherPalaceStylesGenerateWithBothOptions(PalaceStyle style, bool hasBossGuardians)
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        int itemGuardians = 0, bossGuardians = 0;
        for (int seed = 1; seed <= 3; seed++)
        {
            var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug),
                new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(vanilla)), null!);
            var config = Config(true, true, true, style);
            config.Seed = seed.ToString();

            var result = await hyrule.Randomize(vanilla, config, _ => Task.CompletedTask, CancellationToken.None);

            Assert.IsTrue(result.success, $"{style}, seed {seed}");
            var guardianRooms = hyrule.palaces.SelectMany(palace => palace.AllRooms).Where(GuardianDoors.IsGuardianRoom).ToList();
            itemGuardians += guardianRooms.Count(room => room.HasItem);
            bossGuardians += guardianRooms.Count(room => room.IsBossRoom);
        }
        Assert.IsTrue(itemGuardians > 0, $"{style} never used a guardian item room");
        Assert.AreEqual(hasBossGuardians, bossGuardians > 0, $"{style} boss rooms");
    }
}
