using CrossPlatformUI.Presets;
using Desktop.Common;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Enemy;
using Z2Randomizer.RandomizerCore.Flags;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Palace;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class GuardianOptionTests
{
    private static PalaceRooms LoadRooms() => TestRoomFiles.LoadBundledWithBaseRom();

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
            Assert.IsTrue(room.IsDeadEnd && (room.HasLeftExit || room.HasRightExit || room.IsBossRoom), room.Name);
            Assert.AreEqual(1, room.LockedDoors(), room.Name);
        }
        Assert.AreEqual(22, converted);
    }

    [TestMethod]
    public void RoomsThatCouldPutLinkBehindTheDoorStayUnchanged()
    {
        var rooms = LoadRooms();
        var item = rooms.GetRoomByName("itemRooms M11")!;
        var boss = rooms.GetRoomByName("Vanilla Horsehead Room")!;
        Assert.IsNull(Convert(rooms, new Room(item) { IsDropZone = true }, 1, true, true));
        Assert.IsNull(Convert(rooms, new Room(item) { IsEntrance = true }, 1, true, true));
        // An up or down exit without an elevator does not say where Link comes in.
        var downExit = new Room(boss);
        downExit.SetConnections([0xFC, 0, 0xFC, 0xFC]);
        Assert.IsNull(Convert(rooms, downExit, 1, true, true));
    }

    internal static RandomizerProperties PoolProps(bool noDuplicateNames = false, bool noDuplicateLayouts = false) => new()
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
        PalaceItemRoomCounts = [1, 1, 1, 1, 1, 1, 0],
        NoDuplicateRooms = noDuplicateNames,
        NoDuplicateRoomsBySideview = noDuplicateLayouts,
    };

    [TestMethod]
    [DataRow("groups_include: [VANILLA, V4_0, V5_0]", false, false)]
    [DataRow("groups_include: [VANILLA, V4_0, V5_0]", true, false)]
    [DataRow("groups_include: [VANILLA, V4_0, V5_0]", false, true)]
    [DataRow("groups_include: [VANILLA]", false, true)] // one layout is too few, so other bundled rooms join
    [DataRow("groups_include: [VANILLA]", false, false)] // the same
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
            Assert.AreEqual(itemRooms.Count, itemRooms.Select(GuardianDoors.ItemRoomLayout).Distinct().Count(), $"palace {palace} repeats a layout");
        }
    }

    [TestMethod]
    [DataRow(false, false, false)]
    [DataRow(true, false, false)]
    [DataRow(true, true, true)]
    public void ShuffleNeedsItemGuardian(bool shuffle, bool items, bool expected)
    {
        var config = Config(false, items, false);
        config.ShuffleItemGuardians = shuffle;
        var roundTrip = new RandomizerConfiguration(config.SerializeFlags());
        Assert.AreEqual(expected, roundTrip.ShuffleItemGuardians);
        Assert.AreEqual(expected, roundTrip.Export(new Random(42)).ShuffleItemGuardians);
    }

    [TestMethod]
    public void FlagStringsFromBeforeShuffleItemGuardiansLoad()
    {
        int shorter = 0;
        // Together these add 0 to 5 bits to the string, so it ends at every place in a 6-bit character.
        foreach (int lifeCap in new[] { 8, 7 })
        foreach (bool swapPalaces in new[] { false, true })
        foreach (bool shuffleEncounters in new[] { false, true })
        {
            var config = Config(false, true, true);
            (config.LifeLevelCap, config.PalacesCanSwapContinents, config.ShuffleEncounters, config.ShuffleItemGuardians) = (lifeCap, swapPalaces, shuffleEncounters, true);
            string on = config.SerializeFlags();
            config.ShuffleItemGuardians = false;
            string flags = config.SerializeFlags();
            // The option is the last bit. When it is alone in the last character, the older string is one character shorter.
            bool alone = FlagBuilder.ENCODING_TABLE.IndexOf(on[^1]) == 0b100000 && flags[^1] == FlagBuilder.ENCODING_TABLE[0];
            string old = alone ? flags[..^1] : flags;
            shorter += alone ? 1 : 0;
            Assert.AreEqual(flags, new RandomizerConfiguration(old).SerializeFlags());
        }
        Assert.IsTrue(shorter > 0);
    }

    [TestMethod]
    [DataRow("groups_include: [VANILLA, V4_0, V5_0]")]
    [DataRow("groups_include: [VANILLA]")]
    [DataRow("groups_include: [V5_0]")]
    public void ShuffledItemRoomsHaveAnyBossInAnyPalace(string pool)
    {
        var props = PoolProps(noDuplicateLayouts: true);
        props.ShuffleItemGuardians = true;
        var spec = RoomPoolSpecDeserializer.FromString(pool)!;
        var rooms = LoadRooms();
        var r = new Random(1);
        for (int palace = 1; palace <= 6; palace++)
        {
            var bosses = new Dictionary<Boss, int>();
            for (int i = 0; i < 40; i++)
            {
                var itemRooms = new RoomPool(rooms, palace, props, spec, r).ItemRooms;
                Assert.IsTrue(itemRooms.Count >= 3 && itemRooms.All(GuardianDoors.IsGuardianRoom), $"palace {palace}");
                Assert.AreEqual(itemRooms.Count, itemRooms.Select(GuardianDoors.ItemRoomLayout).Distinct().Count(), $"palace {palace} repeats a layout");
                Assert.AreEqual(1, itemRooms.Select(room => room.Priority).Distinct().Count(), $"palace {palace} prefers some bosses");
                foreach (var room in itemRooms)
                {
                    bosses[room.Boss] = bosses.GetValueOrDefault(room.Boss) + 1;
                    Assert.AreEqual(room.Boss == Boss.BARBA, room.Name.StartsWith("Barba Item Room"), $"{room.Boss} in {room.Name}");
                    var boss = new EnemiesEditable(room.Enemies!).Enemies.Single();
                    var ownRoom = rooms.VanillaBossRoom((int)room.Boss);
                    Assert.AreEqual(room.Boss, ownRoom.Boss);
                    CollectionAssert.AreEqual(new EnemiesEditable(ownRoom.Enemies!).Enemies[0].Bytes, boss.Bytes, $"{room.Boss} must stand where he does in his own room");
                    Assert.AreEqual(1, boss.Page, "a room that fits one boss fits the others only if they all stand on the same page");
                }
            }
            CollectionAssert.AreEquivalent(PalaceBosses, bosses.Keys, $"palace {palace}");
            int total = bosses.Values.Sum();
            foreach (var (boss, count) in bosses) { Assert.IsTrue(count > total / 12 && count < total / 4, $"palace {palace}: {boss} {count} of {total}"); }
        }
        // Later palaces and seeds use the same source rooms.
        Assert.IsFalse(rooms.RoomsInInputOrder.Any(room => room.HasItem && GuardianDoors.IsGuardianRoom(room) && room.Boss != Boss.BARBA));
    }

    [TestMethod]
    public void ShuffledGuardianFallbacksRespectSpecExclusions()
    {
        var rooms = LoadRooms();
        var barbaNames = rooms.RoomsInInputOrder.Where(room => room.HasItem && room.Boss == Boss.BARBA).Select(room => room.Name).ToList();
        var extraItem = rooms.RoomsInInputOrder.First(room => room.Group != RoomGroup.VANILLA && room.HasItem && Convert(rooms, room, 1, true, false) != null).Name;
        string yaml = $"""
            groups_include: [VANILLA]
            rooms_exclude:
              - "{barbaNames[0]}"
              - "{extraItem}"
            rooms:
              - name: "{barbaNames[1]}"
                enabled: false
            """;
        var spec = RoomPoolSpecDeserializer.FromString(yaml)!;
        var props = PoolProps(noDuplicateLayouts: true);
        props.ShuffleItemGuardians = true;
        var r = new Random(1);
        bool sawAllowedBarba = false;
        for (int i = 0; i < 40; i++)
        {
            var names = new RoomPool(rooms, 1, props, spec, r).ItemRooms.Select(room => room.Name).ToHashSet();
            Assert.IsFalse(names.Contains(barbaNames[0]), "rooms_exclude must block Barba fallback");
            Assert.IsFalse(names.Contains(barbaNames[1]), "enabled: false must block Barba fallback");
            Assert.IsFalse(names.Contains(extraItem), "rooms_exclude must block bundled item fallback");
            sawAllowedBarba |= names.Contains(barbaNames[2]);
        }
        Assert.IsTrue(sawAllowedBarba);
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    public async Task ShuffledGuardiansReachTheRomWithTheirRequirements(bool mario, bool hardBosses)
    {
        var bosses = new HashSet<Boss>();
        for (int seed = 1; seed <= 4; seed++)
        {
            var config = Config(false, true, true);
            config.ShuffleItemGuardians = true;
            config.PalaceItemRoomCount = PalaceItemRoomCount.TWO;
            config.MarioMode = mario;
            config.HardBosses = hardBosses;
            config.Seed = seed.ToString();
            var (hyrule, rom) = await VanillaRomTestInputs.Generate(config);
            var itemRooms = hyrule.palaces.Where(palace => palace.Number < 7).SelectMany(palace => palace.ItemRooms).ToList();
            Assert.AreEqual(12, itemRooms.Count);
            foreach (var room in itemRooms)
            {
                bosses.Add(room.Boss);
                Assert.IsTrue(GuardianDoors.IsGuardianRoom(room), room.Name);
                bool Needs(RequirementType requirement) => room.GetEffectiveRequirements(mario).Contains(requirement);
                Assert.AreEqual(room.Boss == Boss.CAROCK, Needs(RequirementType.REFLECT), $"{room.Boss}, seed {seed}");
                Assert.AreEqual(mario && room.Boss == Boss.GOOMA, Needs(RequirementType.HAMMER), $"{room.Boss}, seed {seed}");
            }
            // The lists in bank 4, which the rom searches by room.
            byte[] bank4 = rom[0x10010..0x14010];
            Assert.IsTrue(bank4.AsSpan().IndexOf(itemRooms.Select(GuardianDoors.RoomKey).ToArray()) >= 0, $"seed {seed}");
            Assert.IsTrue(bank4.AsSpan().IndexOf([(byte)0, .. itemRooms.Select(room => (byte)room.Boss)]) >= 0, $"seed {seed}");
        }
        Assert.AreEqual(6, bosses.Count);
    }

    [TestMethod]
    public void PlainItemRoomsStayWhenBossRoomsCannotFillThePalace()
    {
        var props = PoolProps(noDuplicateLayouts: true);
        props.PalaceItemRoomCounts[5] = 4; // only three item rooms fit Barba
        var pool = new RoomPool(LoadRooms(), 6, props, RoomPoolSpecDeserializer.FromString("groups_include: [VANILLA]")!);
        Assert.AreEqual(3, pool.ItemRooms.Count(GuardianDoors.IsGuardianRoom));
        Assert.IsTrue(pool.ItemRooms.Count > 3);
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
                || Convert(rooms, room, palace, false, true) is not { } guardian) { continue; }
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
        var itemRoom = Convert(rooms, rooms.GetRoomByName("itemRooms M11")!, 4, true, false)!;
        var bossRoom = Convert(rooms, rooms.GetRoomByName("Vanilla Horsehead Room")!, 1, false, true)!;
        CollectionAssert.AreEqual(new (byte, byte)[] { (3, GuardianDoors.BossRowId), (64 + 7, GuardianDoors.BossRowId) },
            GuardianDoors.PlacedGuardians([GuardianDoorTests.Placed(itemRoom, 4, 7), GuardianDoorTests.Placed(bossRoom, 1, 3)]));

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
            foreach (var palace in hyrule.palaces.Where(palace => items && palace.Number < 7))
            {
                Assert.IsTrue(palace.ItemRooms.All(room => room.Boss == PalaceBosses[palace.Number - 1]), $"palace {palace.Number}, seed {seed}");
                Assert.IsTrue(palace.ItemRooms.All(room => room.LinkRequirements.Contains(RequirementType.REFLECT) == (palace.Number == 4)), $"palace {palace.Number}, seed {seed}");
            }
            // Helmethead and Gooma share an enemy id. With a second Helmethead room, the rom tells them apart by palace.
            bool twoHelmetheads = hyrule.palaces[1].ItemRooms.Any(room => room.Boss == Boss.HELMETHEAD);
            int helmetCheck = 0x10010 + (rom[0x13AD4] | rom[0x13AD5] << 8) - 0x8000;
            Assert.AreEqual(twoHelmetheads ? 0x6C : 0x61, rom[helmetCheck + 3], $"seed {seed}"); // eor PalaceNumber or MapNumber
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
    [DataRow(FluteWarpMode.VISITED_PALACES, false)]
    [DataRow(FluteWarpMode.VISITED_TOWNS, false)]
    [DataRow(FluteWarpMode.CLEARED_PALACES, false)]
    [DataRow(FluteWarpMode.VISITED_PALACES, true)]
    [DataRow(FluteWarpMode.VISITED_TOWNS, true)]
    [DataRow(FluteWarpMode.CLEARED_PALACES, true)]
    public async Task GuardianDoorsFitIntoTheFullestRom(FluteWarpMode flute, bool shuffle)
    {
        var config = Config(false, true, true); // blocking Fairy only at guardian doors takes the most space
        config.ShuffleItemGuardians = shuffle;
        config.MarioMode = true;
        config.RandomizeMusic = true;
        config.KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE;
        config.FluteWarpMode = flute;
        config.Seed = "7";

        var (hyrule, _) = await VanillaRomTestInputs.Generate(config);

        Assert.IsTrue(hyrule.palaces.SelectMany(palace => palace.AllRooms).Any(GuardianDoors.IsGuardianRoom));
    }

    /// Two item rooms, no repeats and only vanilla rooms: the hardest case for the few rooms that fit a boss.
    [TestMethod]
    [DataRow(PalaceStyle.RECONSTRUCTED, false)]
    [DataRow(PalaceStyle.SEQUENTIAL, false)]
    [DataRow(PalaceStyle.RANDOM_WALK, false)]
    [DataRow(PalaceStyle.VANILLA_WEIGHTED, false)]
    [DataRow(PalaceStyle.TOWER, false)]
    [DataRow(PalaceStyle.MIRROR, false)]
    [DataRow(PalaceStyle.CHAOS, false)]
    [DataRow(PalaceStyle.RECONSTRUCTED, true)]
    [DataRow(PalaceStyle.SEQUENTIAL, true)]
    [DataRow(PalaceStyle.RANDOM_WALK, true)]
    [DataRow(PalaceStyle.VANILLA_WEIGHTED, true)]
    [DataRow(PalaceStyle.TOWER, true)]
    [DataRow(PalaceStyle.MIRROR, true)]
    [DataRow(PalaceStyle.CHAOS, true)]
    public async Task EveryPalaceCanHaveTwoBossItemRooms(PalaceStyle style, bool shuffle)
    {
        var config = Config(true, true, true, style);
        config.ShuffleItemGuardians = shuffle;
        config.PalaceItemRoomCount = PalaceItemRoomCount.TWO;
        config.NoDuplicateRoomsByEnemies = true;
        config.NoDuplicateRoomsByLayout = true;
        config.Seed = "1";

        var (hyrule, _) = await VanillaRomTestInputs.Generate(config);

        foreach (var palace in hyrule.palaces.Where(palace => palace.Number < 7))
        {
            Assert.AreEqual(2, palace.ItemRooms.Count, $"palace {palace.Number}");
            bool tooShort = style == PalaceStyle.MIRROR && hyrule.Props.PalaceLengths[palace.Number - 1] < 16;
            Assert.IsTrue(palace.ItemRooms.All(room => tooShort ? !GuardianDoors.IsGuardianRoom(room) : shuffle ? GuardianDoors.IsGuardianRoom(room) : room.Boss == PalaceBosses[palace.Number - 1]), $"palace {palace.Number}");
        }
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

    [TestMethod]
    public void MirrorFallbackVanillaBossRoomBecomesBossGuardianWhenOtherBossRoomExists()
    {
        var rooms = LoadRooms();
        var nonLeftBoss = rooms.BundledRooms.BossRooms(RoomGroup.V4_0)
            .First(room => room.Enabled && room.InPoolForPalace(1) && room.CategorizeExits() != RoomExitType.DEADEND_EXIT_LEFT);
        var props = PoolProps();
        props.PalaceStyles = Enumerable.Repeat(PalaceStyle.MIRROR, 7).ToArray();
        props.BossRoomsExitToPalace = Enumerable.Repeat(true, 7).ToArray();
        props.ItemGuardian = false;
        var spec = RoomPoolSpecDeserializer.FromString($"rooms_include:\n  - \"{nonLeftBoss.Name}\"\n")!;

        var pool = new RoomPool(rooms, 1, props, spec);

        Assert.IsTrue(pool.BossRooms.Count >= 2);
        Assert.IsTrue(pool.BossRooms.Any(room => room.CategorizeExits() == RoomExitType.DEADEND_EXIT_LEFT));
        Assert.IsTrue(pool.BossRooms.All(GuardianDoors.IsGuardianRoom));
    }
}
