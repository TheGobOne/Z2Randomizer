using CrossPlatformUI.Presets;
using Desktop.Common;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Enemy;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class GuardianOptionTests
{
    private static PalaceRooms LoadRooms() => TestRoomFiles.LoadBundledWithBaseRom();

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
    public void EveryVanillaItemAndBossRoomConverts()
    {
        var vanilla = LoadRooms().RoomsInInputOrder.Where(room => room.Group == RoomGroup.VANILLA).ToList();
        var itemRooms = vanilla.Where(room => room.HasItem && room.Boss == Boss.NONE).ToList();
        var bossRooms = vanilla.Where(room => room.IsBossRoom && room.Boss is >= Boss.HORSEHEAD and <= Boss.BARBA).ToList();
        Assert.AreEqual(5, itemRooms.Count);
        Assert.AreEqual(6, bossRooms.Count);
        foreach (var room in itemRooms) { Assert.IsNotNull(GuardianDoors.ConvertToGuardianRoom(room, 1, true, false), room.Name); }
        foreach (var room in bossRooms) { Assert.IsNotNull(GuardianDoors.ConvertToGuardianRoom(room, 1, false, true), room.Name); }
        // Each option only touches its own kind of room.
        foreach (var room in itemRooms) { Assert.IsNull(GuardianDoors.ConvertToGuardianRoom(room, 1, false, true), room.Name); }
        foreach (var room in bossRooms) { Assert.IsNull(GuardianDoors.ConvertToGuardianRoom(room, 1, true, false), room.Name); }
    }

    [TestMethod]
    public void ConvertedItemRoomsHoldOnlyAKnightInFrontOfTheDoor()
    {
        int converted = 0, withStatue = 0;
        foreach (var room in LoadRooms().RoomsInInputOrder.Where(room => room.HasItem))
        {
            if (GuardianDoors.ConvertToGuardianRoom(room, 1, true, false) is not { } guardian) { continue; }
            converted++;
            var sv = new SideviewEditable<PalaceObject>(guardian.SideView);
            var door = sv.Commands.Single(cmd => cmd.IsLockedDoor());
            var enemies = new EnemiesEditable(guardian.Enemies!).Enemies;
            Assert.IsTrue(enemies.Skip(1).All(enemy => enemy.IdByte == (byte)EnemiesPalace125.STRIKE_FOR_RED_JAR && enemy.Page != door.Page), room.Name);
            var knight = enemies[0];
            // The same statue can wake up as a second knight in palaces 3, 4 and 6.
            var palace4 = GuardianDoors.ConvertToGuardianRoom(room, 4, true, false)!;
            CollectionAssert.AreEqual(knight.Bytes, new EnemiesEditable(palace4.Enemies!).Enemies.Single().Bytes, room.Name);
            withStatue += enemies.Count > 1 ? 1 : 0;
            Assert.AreEqual(GuardianDoors.GuardianEnemyId, knight.IdByte, room.Name);
            bool entersFromLeft = guardian.HasLeftExit;
            Assert.AreEqual(entersFromLeft, knight.X < door.AbsX, $"{room.Name}: the knight must stand between the exit and the door");
            foreach (var item in sv.Commands.Where(cmd => cmd.IsItem()))
            {
                Assert.AreEqual(entersFromLeft, item.AbsX > door.AbsX, $"{room.Name}: the door must stand between the exit and the item");
            }
            Assert.IsTrue(sv.CreateSolidGrid()[knight.X, knight.Y + 2], $"{room.Name}: the knight needs floor under it");
            Assert.AreEqual(0, guardian.LockedDoors(), room.Name);
            Assert.AreEqual(room.Priority + GuardianDoors.PriorityBoost, guardian.Priority, room.Name);
            Assert.IsFalse(GuardianDoors.IsGuardianRoom(room), "the source room must stay untouched");
            Assert.AreEqual(1, room.LockedDoors(), room.Name);
        }
        Assert.AreEqual(15, converted);
        Assert.IsTrue(withStatue > 0, "no item room keeps its red jar statue");
    }

    [TestMethod]
    public void ConvertedRoomsPassTheRoomValidator()
    {
        var rooms = LoadRooms();
        int converted = 0;
        foreach (var room in rooms.RoomsInInputOrder)
        {
            if (GuardianDoors.ConvertToGuardianRoom(room, 1, true, true, rooms.VanillaBossRoom(1)) is not { } guardian) { continue; }
            converted++;
            var errors = RoomValidator.Validate([new(guardian, room.Name)], rooms.RoomsInInputOrder.Where(other => other != room))
                .Where(d => d.Severity == RoomDiagnosticSeverity.Error);
            Assert.AreEqual("", string.Join("\n", errors), room.Name);
            Assert.IsTrue(room.IsDeadEnd && (room.HasLeftExit || room.HasRightExit || room.IsBossRoom), room.Name);
            Assert.AreEqual(1, room.LockedDoors(), room.Name);
            Assert.IsTrue(room.Boss == Boss.NONE || room.IsBossRoom, $"{room.Name}: item rooms with a mini boss keep their key door");
        }
        Assert.AreEqual(28, converted);
    }

    [TestMethod]
    public void RoomsThatCouldPutLinkBehindTheDoorStayUnchanged()
    {
        var rooms = LoadRooms();
        var item = rooms.GetRoomByName("itemRooms M20")!;
        var boss = rooms.GetRoomByName("Vanilla Horsehead Room")!;
        Assert.IsNull(GuardianDoors.ConvertToGuardianRoom(new Room(item) { IsDropZone = true }, 1, true, true));
        Assert.IsNull(GuardianDoors.ConvertToGuardianRoom(new Room(item) { IsEntrance = true }, 1, true, true));
        // An up or down exit without an elevator does not say where Link comes in.
        var downExit = new Room(boss);
        downExit.SetConnections([0xFC, 0, 0xFC, 0xFC]);
        Assert.IsNull(GuardianDoors.ConvertToGuardianRoom(downExit, 1, true, true));
    }

    internal static RandomizerProperties PoolProps(bool noDuplicateNames = false, bool noDuplicateLayouts = false) => new()
    {
        PalaceStyles = Enumerable.Repeat(PalaceStyle.RECONSTRUCTED, 7).ToArray(),
        RemoveItems = [],
        BlockersAnywhere = true,
        ReplaceFireWithDash = true,
        KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
        MarioMode = false,
        ItemGuardian = true,
        BossGuardian = true,
        PalaceItemRoomCounts = [1, 1, 1, 1, 1, 1, 0],
        NoDuplicateRooms = noDuplicateNames,
        NoDuplicateRoomsBySideview = noDuplicateLayouts,
    };

    [TestMethod]
    [DataRow(false, false, 15)]
    [DataRow(true, false, 9)]
    [DataRow(false, true, 9)]
    public void NoDuplicateRoomOptionsKeepOneOfEachGuardianItemRoom(bool byName, bool byLayout, int expected)
    {
        var props = PoolProps(byName, byLayout);
        var spec = RoomPoolSpecDeserializer.FromString("groups_include: [VANILLA, V4_0, V5_0]")!;
        var layouts = new RoomPool(LoadRooms(), 1, props, spec).ItemRooms.Where(GuardianDoors.IsGuardianRoom)
            .Select(GuardianDoors.ItemRoomLayout).ToList();
        Assert.AreEqual(expected, layouts.Count);
        Assert.AreEqual(byName || byLayout, layouts.Count == layouts.Distinct().Count());
    }

    [TestMethod]
    [DataRow(2, 2)] // enough guardian rooms: the plain ones go
    [DataRow(3, 5)] // too few: the plain ones stay, or the palace could never be filled
    public void PlainItemRoomsStayOnlyWhenGuardianRoomsCannotFillThePalace(int itemRooms, int expected)
    {
        var props = PoolProps(noDuplicateLayouts: true);
        props.PalaceItemRoomCounts[0] = itemRooms;
        var pool = new RoomPool(LoadRooms(), 1, props, RoomPoolSpecDeserializer.FromString("groups_include: [VANILLA]")!);
        Assert.AreEqual(expected, pool.ItemRooms.Count);
        Assert.AreEqual(2, pool.ItemRooms.Count(GuardianDoors.IsGuardianRoom));
    }

    [TestMethod]
    public void TheFallbackBossRoomGetsItsGuardianToo()
    {
        var spec = RoomPoolSpecDeserializer.FromString("groups_include: [V5_0]")!; // has no boss rooms
        for (int palace = 1; palace <= 6; palace++)
        {
            var pool = new RoomPool(LoadRooms(), palace, PoolProps(), spec);
            Assert.IsTrue(GuardianDoors.IsGuardianRoom(pool.BossRooms.Single()), $"palace {palace}");
            Assert.IsTrue(GuardianDoors.IsGuardianRoom(pool.DefaultDownBossRoom), $"palace {palace}, Tower");
        }
    }

    [TestMethod]
    public void ConvertedBossRoomsKeepTheirBossBeforeTheDoor()
    {
        int converted = 0;
        var rooms = LoadRooms();
        foreach (var room in rooms.RoomsInInputOrder.Where(room => room.IsBossRoom))
        for (int palace = 1; palace <= 6; palace++)
        {
            var palaceBossRoom = rooms.VanillaBossRoom(palace);
            if (!room.InPoolForPalace(palace)
                || GuardianDoors.ConvertToGuardianRoom(room, palace, false, true, palaceBossRoom) is not { } guardian) { continue; }
            converted++;
            Assert.IsTrue(guardian.HasTag(GuardianDoors.BossTag) && GuardianDoors.IsGuardianRoom(guardian), room.Name);
            // A generic boss room gets the palace's own boss.
            var source = room.TargetPalaceNumber == null ? palaceBossRoom : room;
            Assert.AreEqual(source.Boss, guardian.Boss, room.Name);
            CollectionAssert.AreEqual(source.Enemies, guardian.Enemies, room.Name);
            var sv = new SideviewEditable<PalaceObject>(guardian.SideView);
            var door = sv.Commands.Single(cmd => cmd.IsLockedDoor());
            var boss = new EnemiesEditable(guardian.Enemies!).Enemies.Single(enemy => source.Boss.IsBossEnemy(enemy.IdByte));
            if (!guardian.HasLeftExit) { Assert.IsTrue(sv.Find(cmd => cmd.IsElevator())!.AbsX < boss.X, $"{room.Name}: Link must come in before the boss"); }
            Assert.IsTrue(boss.X < door.AbsX, room.Name);
            Assert.AreNotEqual(0, door.Page, $"{room.Name}: page 0 holds the boss defeat bit");
            Assert.AreNotEqual(boss.Page, door.Page, room.Name);
        }
        Assert.AreEqual(21, converted); // 9 with a side exit, 2 with an elevator, and 2 generic ones in palaces 1 to 5
    }

    [TestMethod]
    public void BossRowTellsTheRomToWaitForTheBossItem()
    {
        var rooms = LoadRooms();
        var knightRoom = GuardianDoors.ConvertToGuardianRoom(rooms.GetRoomByName("itemRooms M20")!, 4, true, false)!;
        var bossRoom = GuardianDoors.ConvertToGuardianRoom(rooms.GetRoomByName("Vanilla Horsehead Room")!, 1, false, true)!;
        CollectionAssert.AreEqual(new (byte, byte)[] { (3, GuardianDoors.BossRowId), (64 + 7, GuardianDoors.GuardianEnemyId) },
            GuardianDoors.PlacedGuardians([GuardianDoorTests.Placed(knightRoom, 4, 7), GuardianDoorTests.Placed(bossRoom, 1, 3)]));

        var noBoss = GuardianDoorTests.Placed(bossRoom, 1, 3);
        noBoss.GeneratedEnemies = new GeneratedEnemyData([0x03, 0x0F, 0x0B]);
        Assert.Throws<ImpossibleException>(() => GuardianDoors.PlacedGuardians([noBoss]));
    }

    [TestMethod]
    [DataRow(false, false, false)]
    [DataRow(false, true, false)]
    [DataRow(false, false, true)]
    [DataRow(false, true, true)]
    [DataRow(true, true, true)]
    public async Task GeneratedPalacesUseGuardianRoomsWhereTheOptionsAsk(bool fairy, bool items, bool bosses)
    {
        int Bank7(int address) => 0x1C010 + address - 0xC000;
        for (int seed = 1; seed <= 3; seed++)
        {
            var config = Config(fairy, items, bosses);
            config.Seed = seed.ToString();
            var (hyrule, rom) = await VanillaRomTestInputs.Generate(config);
            var placed = hyrule.palaces.Where(palace => palace.Number < 7).SelectMany(palace => palace.AllRooms).ToList();
            var itemRooms = placed.Where(room => room.HasItem).ToList();
            var bossRooms = placed.Where(room => room.IsBossRoom).ToList();
            Assert.AreEqual(6, bossRooms.Count);
            Assert.AreNotEqual(0, itemRooms.Count);
            Assert.AreEqual(items ? itemRooms.Count : 0, itemRooms.Count(GuardianDoors.IsGuardianRoom), $"item rooms, seed {seed}");
            Assert.AreEqual(bosses ? 6 : 0, bossRooms.Count(GuardianDoors.IsGuardianRoom), $"boss rooms, seed {seed}");
            Assert.AreEqual(bosses ? 6 : 0, bossRooms.Count(room => room.HasTag(GuardianDoors.BossTag)), $"seed {seed}");
            // The boss hook replaces the call at $DE15 only when a table was added.
            int callTarget = rom[Bank7(0xDE16)] | rom[Bank7(0xDE17)] << 8;
            Assert.AreEqual(items || bosses, callTarget != 0xDE20, $"seed {seed}");
            // The hook that makes locked doors solid to Fairy. Without the option it tests for a guardian door first.
            bool solid = rom[Bank7(0xDE63)] == 0x4C; // jmp
            Assert.AreEqual(fairy || items || bosses, solid, $"seed {seed}");
            if (solid)
            {
                int cadence = Bank7(rom[Bank7(0xDE64)] | rom[Bank7(0xDE65)] << 8);
                Assert.AreEqual(!fairy, rom[cadence + 6] == 0x2C, $"seed {seed}"); // bit GuardianId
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
        var config = Config(false, true, true); // blocking Fairy only at guardian doors takes the most space
        config.MarioMode = true;
        config.RandomizeMusic = true;
        config.KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE;
        config.FluteWarpMode = flute;
        config.Seed = "7";

        var (hyrule, _) = await VanillaRomTestInputs.Generate(config);

        Assert.IsTrue(hyrule.palaces.SelectMany(palace => palace.AllRooms).Any(GuardianDoors.IsGuardianRoom));
    }

    [TestMethod]
    [DataRow(PalaceStyle.SEQUENTIAL)]
    [DataRow(PalaceStyle.RANDOM_WALK)]
    [DataRow(PalaceStyle.VANILLA_WEIGHTED)]
    [DataRow(PalaceStyle.TOWER)]
    [DataRow(PalaceStyle.MIRROR)]
    [DataRow(PalaceStyle.RECONSTRUCTED_LOOPY)]
    [DataRow(PalaceStyle.CHAOS)]
    public async Task EveryItemAndBossRoomIsAGuardianRoomInTheOtherPalaceStyles(PalaceStyle style)
    {
        foreach (var (seed, items, bosses) in new[] { (1, true, true), (2, true, true), (3, true, false), (4, false, true) })
        {
            var config = Config(true, items, bosses, style);
            config.BossRoomsExitType = seed % 2 == 0 ? BossRoomsExitType.PALACE : BossRoomsExitType.OVERWORLD;
            config.Seed = seed.ToString();
            var (hyrule, _) = await VanillaRomTestInputs.Generate(config);
            var plain = hyrule.palaces.Where(palace => palace.Number < 7).SelectMany(palace => palace.AllRooms)
                .Where(room => (items && room.HasItem || bosses && room.IsBossRoom) && !GuardianDoors.IsGuardianRoom(room));
            Assert.AreEqual("", string.Join(", ", plain.Select(room => room.Name)), $"seed {seed}");
        }
    }
}
