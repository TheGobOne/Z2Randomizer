using System.Reflection;
using Desktop.Common;
using CrossPlatformUI.Presets;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Enemy;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Palace;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class GauntletPalaceTests
{
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task EachWingHasThreeBossesAndTheGateIsBelowTheCenter(bool removeTbird)
    {
        var rooms = new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(VanillaRomTestInputs.ReadBaseRom()));
        var props = new RandomizerProperties { RemoveTbird = removeTbird, ShufflePalaceItems = false, DropsMayBypassBosses = false, RequireTbird = false };
        var palace = await new GauntletPalaceGenerator(rooms).GeneratePalace(props, null!, new Random(1), 0, 7, 0);

        foreach (var room in palace.AllRooms)
        {
            var errors = RoomValidator.Validate([new(room, room.Name)]).Where(d => d.Severity == RoomDiagnosticSeverity.Error);
            Assert.AreEqual("", string.Join("\n", errors), room.Name);
            Assert.IsTrue(room.Right == null || room.Right.Left == room);
            Assert.IsTrue(room.Down == null || room.Down.Up == room);
        }

        var center = palace.Entrance!.Down!;
        foreach (var room in new[] { center.Left!, center, center.Right!, center.Down! })
        {
            CollectionAssert.AreEquivalent(
                new[] { EnemiesGreatPalace.FAIRY, EnemiesGreatPalace.STRIKE_FOR_RED_JAR_OR_FOKKA },
                new EnemiesEditable<EnemiesGreatPalace>(room.Enemies!).Enemies.Select(enemy => enemy.Id).ToArray(), room.Name);
        }
        Assert.AreEqual("Gauntlet Center Hub", center.Name);
        Assert.AreEqual("Gauntlet Hub", center.Left!.Name);
        Assert.AreEqual("Gauntlet Hub", center.Right!.Name);
        CollectionAssert.AreNotEqual(center.SideView, center.Left.SideView);
        foreach (var hub in new[] { center.Left!, center, center.Right! })
        {
            var sideView = new SideviewEditable<GreatPalaceObject>(hub.SideView);
            Assert.AreEqual(1, sideView.PageCount);
            var solid = sideView.CreateSolidGrid();
            int shaft = sideView.Find(command => command.IsElevator())!.AbsX;
            for (int x = 0; x < 16; x++)
            {
                if (x == shaft || x == shaft + 1) { continue; }
                Assert.IsTrue(solid[x, 10] && !solid[x, 9] && !solid[x, 8] && !solid[x, 7], $"the floor is level at {x}");
            }
        }
        CollectionAssert.AreEqual(
            new[] { Boss.HORSEHEAD, Boss.HELMETHEAD, Boss.REBONACK, Boss.CAROCK, Boss.GOOMA, Boss.BARBA },
            new[] { center.Left!.Up!, center.Left.Down!, center.Left.Left!, center.Right!.Up!, center.Right.Down!, center.Right.Right! }.Select(room => room.Boss).ToArray());
        var gate = center.Down!;
        Assert.IsTrue(gate.HasTag(GuardianDoors.GateTag));
        Assert.IsTrue(gate.GetItemBit(3), "the gate's own bit, see GATE_PAGE in GuardianDoor.s");

        List<Boss> end = [];
        for (var room = gate.Right; room != null; room = room.Right) { end.Add(room.Boss); }
        // With Thunderbird, Dark Link fights before Thunderbird and the last room only plays the ending.
        CollectionAssert.AreEqual(removeTbird ? new[] { Boss.DARK_LINK } : new[] { Boss.DARK_LINK, Boss.THUNDERBIRD, Boss.DARK_LINK }, end);
        Assert.IsNull(palace.BossRoom!.Right);

        for (int i = 0; i < palace.AllRooms.Count; i++)
        {
            var room = palace.AllRooms[i];
            room.FinalPalaceNumber = 7;
            room.Map = (byte)i;
            room.GeneratedEnemies = new GeneratedEnemyData(room.Enemies!);
        }
        var gateRow = GuardianDoors.PlacedGuardians(palace.AllRooms).Select(row => row.Id).ToArray();
        CollectionAssert.AreEqual(new byte[] { GuardianDoors.GateRowId + 6 }, gateRow);
        Assert.AreEqual(6, palace.AllRooms.Count(GauntletPalaceGenerator.IsGauntletBossRoom));
    }

    /// <summary>The vanilla ROM with stand-ins for the parts of Bosses.s that the Gauntlet edits.</summary>
    private static byte[] VanillaWithBossPatches()
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        // The Helmethead check, which compares the map number
        new byte[] { 0x20, 0xF0, 0xBF }.CopyTo(vanilla, 0x13AD3);
        new byte[] { 0xA9, 0x00, 0x4D, 0x61, 0x05, 0x60 }.CopyTo(vanilla, 0x14000);
        // The end of Rebonack's start: inc $3C,x / lda #$20 / sta $4E,x / rts
        new byte[] { 0xF6, 0x3C, 0xA9, 0x20, 0x95, 0x4E, 0x60 }.CopyTo(vanilla, 0x12FB2);
        // P346CallScrollCheck, which locks the screen one page before Rebonack's
        new byte[] { 0x20, 0x60, 0xBF }.CopyTo(vanilla, 0x1321D);
        new byte[] { 0xB5, 0xA1, 0xC9, 0x20, 0xD0, 0x08, 0xD6, 0x3C, 0x20, 0xA1, 0xBC, 0xF6, 0x3C, 0x60 }.CopyTo(vanilla, 0x13F70);
        return vanilla;
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task OnlyTheCopyOfTheBossBankGetsHarder()
    {
        var vanilla = VanillaWithBossPatches();
        var rom = new ROM(vanilla, true);
        rom.BuildGauntletBossBank(null!, ohko: true, helmetheadMap: 0x2A, barbaMap: 0x2B, await HarderCarockFor(rom));

        CollectionAssert.AreEqual(vanilla[0x10010..0x14010], rom.GetBytes(0x10010, 0x4000));
        Assert.AreEqual(0x07, rom.GetByte(0x23C36)); // Horsehead's swing, 0x0F in bank 4
        Assert.AreEqual(0xEA, rom.GetByte(0x23EA5)); // no boss music request, 0xA9 in bank 4
        // Gooma walks and swings his mace as in palace 5, and uses damage class 6 (Thunderbird fireball scaling).
        CollectionAssert.AreEqual(vanilla[0x130BA..0x130BD], rom.GetBytes(0x230BA, 3));
        CollectionAssert.AreEqual(vanilla[0x134BD..0x136BD], rom.GetBytes(0x234BD, 0x200));
        Assert.AreEqual(0x36, rom.GetByte(0x23C8B));
        // Rebonack starts at $00E0, left of the arena, facing and moving right. At his own $0220 Link would run into him unseen.
        Assert.AreEqual(0x20, rom.GetByte(0x22FB2));
        CollectionAssert.AreEqual(
            new byte[] { 0xD6, 0x3C, 0xA9, 0xE0, 0x95, 0x4E, 0xA9, 0x01, 0x95, 0x60, 0xA9, 0x10, 0x95, 0x71, 0x60 },
            rom.GetBytes(rom.GetShort(0x22FB4, 0x22FB3) - 0x8000 + 0x20010, 15));
        // The screen locks one page after his: inc $3C,x / jsr $BCA1 / dec $3C,x.
        CollectionAssert.AreEqual(new byte[] { 0xF6, 0x3C, 0x20, 0xA1, 0xBC, 0xD6, 0x3C }, rom.GetBytes(0x23F76, 7));
        Assert.AreEqual(0x2A, rom.GetByte(0x24001)); // the gauntlet's Helmethead room
        // Barba, 16 pixels wide, comes up in the middle of his room's lava pits, which are two tiles wide.
        var rooms = new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(VanillaRomTestInputs.ReadBaseRom()));
        var barba = new SideviewEditable<GreatPalaceObject>(rooms.RoomsInInputOrder.Single(room => room.Name == "Gauntlet Barba").SideView);
        CollectionAssert.AreEquivalent(
            barba.FindAll(command => command.IsLava()).Select(pit => pit.AbsX * 16 + 8 - 0x100).ToArray(),
            rom.GetBytes(0x23127, 8).Distinct().Select(x => (int)x).ToArray());
        // The item he drops lands on solid ground.
        byte[] drop = rom.GetBytes(rom.GetShort(0x229A0, 0x2299F) - 0x8000 + 0x20010, 14);
        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x61, 0x05, 0xC9, 0x2B, 0xD0, 0x04, 0xA9, drop[8], 0x95, 0x4E, 0x4C, 0x59, 0xD9 }, drop);
        Assert.IsTrue(barba.CreateSolidGrid()[(0x100 + drop[8]) / 16, 10] && !barba.FindAll(command => command.IsLava()).Any(pit => (0x100 + drop[8]) / 16 - pit.AbsX is 0 or 1));
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public void ThunderbirdsStatueIsHimInFrontOfTheBrickWall()
    {
        var rom = new ROM(VanillaRomTestInputs.ReadBaseRom(), true);
        byte[] Tile(int bank, int tile) => rom.GetBytes(ROM.ChrRomOffset + bank * 0x400 + tile * 16, 16);
        Assert.IsTrue(rom.GetBytes(ROM.ChrRomOffset + 0x7F * 0x400, 0x400).All(b => b == 0xFF), "the graphics bank is blank");
        Assert.IsTrue(rom.GetBytes(ROM.ChrRomOffset + 0x7E * 0x400, 0x400).All(b => b == 0xFF), "the hub graphics bank is blank");
        rom.DrawThunderbirdStatue();

        CollectionAssert.AreEqual(Tile(0x34, 0x34), Tile(0x7F, 0x34), "the dragon head");
        CollectionAssert.AreEqual(Tile(0x34, 0x34), Tile(0x7E, 0x34), "the hub dragon head");
        // The mirrored Fokka statue swaps left/right columns of $40-$43 and $48-$4B (bank $35) and reverses each row's bits.
        CollectionAssert.AreEqual(Tile(0x35, 0x02).Select(Util.ReverseByte).ToArray(), Tile(0x7E, 0x00), "mirrored Fokka top-left");
        CollectionAssert.AreEqual(Tile(0x35, 0x00).Select(Util.ReverseByte).ToArray(), Tile(0x7E, 0x02), "mirrored Fokka top-right");
        CollectionAssert.AreEqual(Tile(0x35, 0x0A).Select(Util.ReverseByte).ToArray(), Tile(0x7E, 0x04), "mirrored Fokka bottom-left");
        CollectionAssert.AreEqual(Tile(0x35, 0x08).Select(Util.ReverseByte).ToArray(), Tile(0x7E, 0x06), "mirrored Fokka bottom-right");
        // Tiles 32 and 34 are the left and right half of the middle block in the fourth row, and 17 is in the bottom left corner.
        CollectionAssert.AreEqual(Tile(0x34, 0x22), Tile(0x7F, 32), "his body");
        CollectionAssert.AreEqual(Tile(0x34, 0x22).Select(row => Enumerable.Range(0, 8).Sum(bit => (row >> bit & 1) << (7 - bit))).ToArray(),
            Tile(0x7F, 34).Select(row => (int)row).ToArray(), "his body, mirrored");
        CollectionAssert.AreEqual(Tile(0x34, 0x69), Tile(0x7F, 17), "the wall");
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task HarderCarockIsAddedWithoutChangingBank4()
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var rom = new ROM(vanilla, true);
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), null!, null) { ROMData = rom };
        using var engine = (js65.Assembler)typeof(Hyrule).GetMethod("CreateAssemblyEngine", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hyrule, [false])!;

        byte[] bank4 = await rom.HarderCarockBank4(engine);

        Assert.AreEqual(0x4C, bank4[0x2EC4]); // jmp ChooseNewCarrockXPosition, in place of lda $051B,x
        // Beams must not use $057E, the Y velocity of the enemy in the same slot: in an item room that is the item.
        static int EnemyYVelocityUses(byte[] bank) => bank.Zip(bank.Skip(1)).Count(pair => pair == (0x7E, 0x05));
        Assert.AreEqual(EnemyYVelocityUses(vanilla[0x10010..0x14010]), EnemyYVelocityUses(bank4));
        CollectionAssert.AreEqual(vanilla[0x10010..0x14010], rom.GetBytes(0x10010, 0x4000));
    }

    // The Gauntlet's copy takes Harder Carock from the assembler when Hard Bosses is off. Tests use the same path.
    private static async Task<byte[]> HarderCarockFor(ROM rom)
    {
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), null!, null) { ROMData = rom };
        using var engine = (js65.Assembler)typeof(Hyrule).GetMethod("CreateAssemblyEngine", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hyrule, [false])!;
        return await rom.HarderCarockBank4(engine);
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task GauntletCarockShootsThreeFastBeams()
    {
        var vanilla = VanillaWithBossPatches();
        var rom = new ROM(vanilla, true);
        byte[] harder = await HarderCarockFor(rom);
        rom.BuildGauntletBossBank(null!, ohko: true, helmetheadMap: 0x2A, barbaMap: 0x2B, harder);

        // Harder Carock's "and #1 / beq +16" makes half its beams fast. The copy skips that branch with two nops.
        static int Count(byte[] bank, byte[] pattern) =>
            Enumerable.Range(0, bank.Length - pattern.Length + 1).Count(i => bank.AsSpan(i, pattern.Length).SequenceEqual(pattern));
        byte[] check = [0x29, 0x01, 0xF0, 0x10, 0xB9, 0x77, 0x00];
        byte[] fast = [0x29, 0x01, 0xEA, 0xEA, 0xB9, 0x77, 0x00];
        byte[] copy = rom.GetBytes(0x20010, 0x4000);
        Assert.AreEqual(1, Count(harder, check));
        Assert.AreEqual(0, Count(copy, check));
        Assert.AreEqual(1, Count(copy, fast));
        // He fires at timers $E8, $E0 and $D8: three beams per attack.
        int fire = rom.GetShort(0x22EAB + 2, 0x22EAB + 1) - 0x8000 + 0x20010;
        CollectionAssert.AreEqual(
            new byte[] { 0xC9, 0xE8, 0xF0, 0x08, 0xC9, 0xE0, 0xF0, 0x04, 0xC9, 0xD8, 0xD0, 0x05, 0xA9, 0x02, 0x4C, 0xD3, 0xAE, 0x60 },
            rom.GetBytes(fire, 18));
        CollectionAssert.AreEqual(vanilla[0x10010..0x14010], rom.GetBytes(0x10010, 0x4000));
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task TheBossBankEditsFindFreeBytesWhenTheEndOfTheBankIsTaken()
    {
        var vanilla = VanillaWithBossPatches();
        // Other patches, such as Hard Bosses and guardian doors, can use all of $BF60 to $BFEF.
        Array.Fill<byte>(vanilla, 0x60, 0x13F7E, 0x82);
        var rom = new ROM(vanilla, true);
        rom.BuildGauntletBossBank(null!, ohko: true, helmetheadMap: 0x2A, barbaMap: 0x2B, await HarderCarockFor(rom));

        // The calls and the length of each routine: Rebonack's start, flying heads' spit, Helmethead's spit, Carock's beams, Barba's two-volley window.
        foreach (var (call, length) in new[] { (0x22FB2, 15), (0x23D79, 5), (0x23AED, 10), (0x22EAB, 18), (0x23193, 8), (0x232C1, 8), (0x23336, 8) })
        {
            Assert.AreEqual(0x20, rom.GetByte(call));
            int target = rom.GetShort(call + 2, call + 1);
            Assert.IsTrue(target is >= 0x8000 and < 0xC000);
            Assert.IsFalse(target is >= 0xBF60 and < 0xBFF0, "the routine overwrote taken bytes");
            Assert.AreEqual(0x60, rom.GetByte(0x20010 + target - 0x8000 + length - 1), "the routine ends with rts");
        }
        Assert.AreEqual(0xD0, rom.GetByte(0x23172)); // Barba stays up for 208 frames (two volleys, 128 frames apart)
        Assert.AreEqual(rom.GetShort(0x23195, 0x23194), rom.GetShort(0x232C3, 0x232C2));
        Assert.AreEqual(rom.GetShort(0x23195, 0x23194), rom.GetShort(0x23338, 0x23337));
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CarockAndGoomaNeedWhatTheirOwnPalacesBossesNeed(bool mario)
    {
        var rooms = new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(VanillaRomTestInputs.ReadBaseRom()));
        var config = new RandomizerConfiguration
        {
            NormalPalaceStyle = PalaceStyle.RANDOM_WALK,
            GpStyle = PalaceStyle.GAUNTLET,
            MarioMode = mario,
        };
        var props = config.Export(new Random(1), includeDifficulty: false);
        var random = new Random(1);
        List<Palace> palaces = [];
        for (int attempt = 0; attempt < 50 && palaces.Count != 7; attempt++)
        {
            // Like Hyrule, try again when the palaces fail the logic check (an empty list).
            palaces = await new Palaces().CreatePalaces(random, props, rooms, null, false, CancellationToken.None);
        }
        Assert.AreEqual(7, palaces.Count);

        RequirementType[] all = Enum.GetValues<RequirementType>();
        foreach (var (boss, source) in new[] { (Boss.CAROCK, palaces[3].BossRoom!), (Boss.GOOMA, palaces[4].BossRoom!) })
        {
            var room = palaces[6].AllRooms.Single(r => GauntletPalaceGenerator.IsGauntletBossRoom(r) && r.Boss == boss);
            var needed = source.GetEffectiveRequirements(mario);
            var actual = room.GetEffectiveRequirements(mario);
            Assert.IsTrue(actual.AreSatisfiedBy(new HashSet<RequirementType>(all), RequirementTarget.EXIT));
            // Take away each requirement type in turn: the gauntlet room must fail whenever the original room does.
            foreach (RequirementType type in all)
            {
                var without = new HashSet<RequirementType>(all.Where(t => t != type));
                Assert.AreEqual(needed.AreSatisfiedBy(without, RequirementTarget.EXIT), actual.AreSatisfiedBy(without, RequirementTarget.EXIT), $"{boss} without {type}");
            }
        }
        var carock = palaces[6].AllRooms.Single(r => GauntletPalaceGenerator.IsGauntletBossRoom(r) && r.Boss == Boss.CAROCK);
        Assert.IsFalse(carock.GetEffectiveRequirements(mario).AreSatisfiedBy(new HashSet<RequirementType>(Enum.GetValues<RequirementType>().Where(t => t != RequirementType.REFLECT)), RequirementTarget.EXIT), "Carock needs Reflect");

        // Mario mode replaces the code at $E6F3 and reuses the bytes after it, so the downstab hook must stay out of its way.
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var rom = new ROM(vanilla, true);
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), null!, null) { ROMData = rom };
        var engine = (js65.Assembler)typeof(Hyrule).GetMethod("CreateAssemblyEngine", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hyrule, [true])!;
        engine.Module().Code("""
            .export SwapPRG, SwapToSavedPRG, CheckToOverwriteChrBank, RestoreBgChrBank
            SwapPRG = $C000
            SwapToSavedPRG = $C000
            CheckToOverwriteChrBank = $C000
            RestoreBgChrBank = $C000
            """, "GauntletImports.s");
        rom.Global5050Jar(engine);
        rom.AddGauntlet(engine, palaces[6], mario);
        var result = await rom.ApplyAsm(engine);
        Assert.IsTrue(result.success, string.Join("\n", result.messages));
        int hook = 0x1C010 + 0xE6F3 - 0xC000;
        Assert.AreEqual(mario ? vanilla[hook] : 0x20, result.romdata[hook]); // 0x20 is jsr
        if (!mario)
        {
            // Link can't downstab Rebonack, but he can downstab the item Rebonack drops: cpy #1 / beq
            int downstab = 0x1C010 + (result.romdata[hook + 1] | result.romdata[hook + 2] << 8) - 0xC000;
            CollectionAssert.AreEqual(new byte[] { 0xC0, 0x01, 0xF0 }, result.romdata[(downstab + 10)..(downstab + 13)]);
        }
        // The brick palette keeps its 17 blocks of 4 tiles. Thunderbird's statue adds 15, which leave tiles $34 to $37 to the dragon head.
        int tiles = 0x14010 + (result.romdata[0x14512] | result.romdata[0x14513] << 8) - 0x8000;
        CollectionAssert.AreEqual(vanilla[0x142D7..0x1431B], result.romdata[tiles..(tiles + 68)]);
        CollectionAssert.AreEqual(Enumerable.Range(0, 64).Where(tile => tile is < 0x34 or > 0x37).ToArray(), result.romdata[(tiles + 68)..(tiles + 128)].Select(tile => (int)tile).ToArray());
        CollectionAssert.AreEqual(Enumerable.Range(0, 8).ToArray(), result.romdata[(tiles + 128)..(tiles + 136)].Select(tile => (int)tile).ToArray());
        // The hub statue always drops the red jar: jmp $A541 skips the Red Fokka. Global5050Jar's jsr and beq before it stay whole.
        Assert.AreEqual(0x20, result.romdata[0x16546]);
        CollectionAssert.AreEqual(new byte[] { 0xF0, 0x06, 0x4C, 0x41, 0xA5 }, result.romdata[0x16549..0x1654E]);
        // The fairy (enemy 0) moves 4 pixels right and down from her place in the room data, to be opposite the dragon head.
        int fairy = 0x14010 + (result.romdata[0x15455] | result.romdata[0x15456] << 8) - 0x8000;
        CollectionAssert.AreEqual(new byte[] { 0xB5, 0x4E, 0x09, 0x04, 0x95, 0x4E, 0xB5, 0x2A, 0x09, 0x04, 0x95, 0x2A, 0x60 }, result.romdata[fairy..(fairy + 13)]);
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public void OtherPalaceStylesCannotPickGauntletRooms()
    {
        var rooms = new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(VanillaRomTestInputs.ReadBaseRom()));
        var gauntletRooms = rooms.RoomsInInputOrder.Where(room => room.Name.StartsWith("Gauntlet ")).ToList();
        Assert.AreEqual(10, gauntletRooms.Count);
        Assert.IsTrue(gauntletRooms.All(room => room.Group == RoomGroup.NONE), "room pools pick rooms by group");

        var spec = new RoomPoolSpec { Authors = [new GroupOverride { Name = "TheGobOne", Enabled = true }], TagsInclude = [GuardianDoors.GateTag] };
        var props = new RandomizerProperties
        {
            PalaceStyles = [.. Enumerable.Repeat(PalaceStyle.SEQUENTIAL, 7)], BlockersAnywhere = false, ReplaceFireWithDash = false,
            KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY, MarioMode = false,
        };
        var pool = new RoomPool(rooms, 7, props, spec);
        var allPicked = pool.NormalRooms.Concat(pool.Entrances).Concat(pool.BossRooms).Concat(pool.TbirdRooms).Concat(pool.ItemRooms);
        Assert.IsFalse(allPicked.Any(room => room.Name.StartsWith("Gauntlet ")), "author and tag selectors must not pull Gauntlet rooms into normal GP pools");
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task OptionsThatDoNotFitWithMarioModeAreNamed()
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            Seed = "1", NormalPalaceStyle = PalaceStyle.RANDOM_WALK, GpStyle = PalaceStyle.GAUNTLET, MarioMode = true, FluteWarpMode = FluteWarpMode.VISITED_TOWNS,
        };

        VanillaRomTestInputs.ReadBaseRom(); // without a ROM this skips the test; the assert below would fail it
        var error = await Assert.ThrowsExactlyAsync<UserFacingException>(() => VanillaRomTestInputs.Generate(config));

        StringAssert.Contains(error.Message, "Turn off Mario Mode");
    }

    /// The patches stay out of Link's hurt sound at $F300. Mario Mode with the Gauntlet only fits in its space.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task HurtSoundIsVanillaUnlessItsSpaceIsNeeded(bool mario)
    {
        var config = new RandomizerConfiguration
        {
            Seed = "1", RoomPoolOption = RoomPoolOption.V5_0, NormalPalaceStyle = PalaceStyle.RANDOM_WALK, GpStyle = PalaceStyle.GAUNTLET, MarioMode = mario,
        };

        var (_, rom) = await VanillaRomTestInputs.Generate(config);

        Assert.AreEqual(!mario, VanillaRomTestInputs.ReadBaseRom().AsSpan(0x1F310, 193).SequenceEqual(rom.AsSpan(0x1F310, 193)));
    }

    /// The game over laugh is played from bank $1F, so its samples are copied there from the fixed bank.
    /// Mario Mode with the Gauntlet links the patches twice.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task GameOverLaughIsVanilla(bool mario)
    {
        const int sampleTable = 0x1918B, fixedBank = 0x1C010, bank1F = 0x3C010;
        var vanilla = VanillaRomTestInputs.ReadBaseRom();

        var config = new RandomizerConfiguration
        {
            Seed = "1", RoomPoolOption = RoomPoolOption.V5_0, NormalPalaceStyle = PalaceStyle.RANDOM_WALK, GpStyle = PalaceStyle.GAUNTLET, MarioMode = mario,
        };

        var (_, rom) = await VanillaRomTestInputs.Generate(config);

        foreach (int sample in new[] { 2, 4, 5, 6, 7 })
        {
            int entry = sampleTable + sample * 2;
            int length = vanilla[entry + 1] * 16 + 1;
            var expected = vanilla.AsSpan(fixedBank + vanilla[entry] * 64, length);
            Assert.IsTrue(expected.SequenceEqual(rom.AsSpan(bank1F + rom[entry] * 64, length)), $"sample {sample}");
        }
        // $CA49 (lda #2, sta $e9) starts the laugh one frame before the game maps bank $1F.
        CollectionAssert.AreNotEqual(new byte[] { 0xA9, 0x02, 0x85, 0xE9 }, rom[0x1CA59..0x1CA5D]);
    }

    /// Uses a build with little free space in the fixed rom bank. Mario mode with a flute warp option does not fit.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(AttackEffectiveness.AVERAGE, false)]
    [DataRow(AttackEffectiveness.AVERAGE, true)]
    [DataRow(AttackEffectiveness.OHKO, true)] // half damage would take two hits
    public async Task ThunderbirdHasOverhealthUnlessOneHitKills(AttackEffectiveness attack, bool shuffleGuardians)
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug),
            new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(vanilla)), null!);
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            Seed = "7", NormalPalaceStyle = PalaceStyle.RANDOM_WALK, GpStyle = PalaceStyle.GAUNTLET, AttackEffectiveness = attack,
            LockedDoorsBlockFairy = false, ItemGuardian = true, ShuffleItemGuardians = shuffleGuardians, BossGuardian = true, ShareSeedAcrossDifficulty = true,
            MarioMode = true, RandomizeMusic = true, KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE, FluteWarpMode = FluteWarpMode.NONE,
            ShuffleBossHP = EnemyLifeOption.VANILLA,
        };

        var result = await hyrule.Randomize(vanilla, config, _ => Task.CompletedTask, CancellationToken.None);

        Assert.IsTrue(result.success, result.messages);
        // With vanilla boss health the boss bar table is all zeros, and the assembler puts it on top of this enemy table.
        CollectionAssert.AreEqual(result.romdata![0x11551..0x11575], result.romdata[0x21551..0x21575]);
        // The gate shares its screen with a jar and a fairy, so its item bit is the one of page 3: bmi, bvc, ldx #3, jmp $C2A6.
        int doorBit = 0x1C010 + (result.romdata[0x1117] | result.romdata[0x1118] << 8) - 0xC000;
        CollectionAssert.AreEqual(new byte[] { 0x30, 0x04, 0x50, 0x02, 0xA2, 0x03, 0x4C, 0xA6, 0xC2 }, result.romdata[(doorBit + 3)..(doorBit + 12)]);
        bool overhealth = attack != AttackEffectiveness.OHKO;
        Assert.AreEqual(overhealth ? 0x20 : 0xB5, result.romdata![0x1C010 + 0xE72F - 0xC000]); // jsr SubtractEnemyDamage, or lda $C2,x
        Assert.AreEqual(overhealth ? 12 : 24, result.romdata[0x16406]); // health for each bar segment
        // LoadDamage checks Horsehead (row 1 -> 4x) and Helmethead (row 2 -> 2x) right after FindGauntletRow.
        int loadDamage = 0x1C010 + (result.romdata[0x1E337] | result.romdata[0x1E338] << 8) - 0xC000;
        CollectionAssert.AreEqual(new byte[] { 0xC9, 1, 0xF0, 0x11, 0xC9, 2, 0xF0, 0x08 }, result.romdata[(loadDamage + 21)..(loadDamage + 29)]);
    }

    [TestMethod]
    public void OnlyTheGreatPalaceCanBeAGauntlet()
    {
        Assert.IsTrue(PalaceStyle.GAUNTLET.IsGpStyle());
        Assert.IsFalse(PalaceStyle.GAUNTLET.NormalPalaceStyle());
        // These are the lists behind the two Palace Style drop-downs.
        CollectionAssert.AreEqual(new[] { "Gauntlet", "Random" }, Enums.GpStyleList.Select(style => style.Description).TakeLast(2).ToArray());
        Assert.IsFalse(Enums.NormalPalaceStyleList.Any(style => style.Description == "Gauntlet"));
    }

    [TestMethod]
    public void Bank4FreeRangesMatchFreeSpaceAssembly()
    {
        var expected = new (int Start, int End)[]
        {
            (0x83DC, 0x8470), (0x84F0, 0x8500), (0x8508, 0x850C), (0x870E, 0x871B), (0x8817, 0x88A0), (0x8EC3, 0x9400),
            (0x9EE0, 0xA000), (0xA3FB, 0xA440), (0xA539, 0xA640), (0xA765, 0xA900), (0xBEFD, 0xBF00), (0xBF60, 0xC000),
        };
        CollectionAssert.AreEqual(expected, ROM.Bank4FreeRanges);
    }
}
