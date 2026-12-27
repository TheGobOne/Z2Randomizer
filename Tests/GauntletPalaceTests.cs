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
        foreach (var hub in new[] { center.Left!, center, center.Right! })
        {
            CollectionAssert.AreEquivalent(
                new[] { EnemiesGreatPalace.FAIRY, EnemiesGreatPalace.STRIKE_FOR_RED_JAR_OR_FOKKA },
                new EnemiesEditable<EnemiesGreatPalace>(hub.Enemies!).Enemies.Select(enemy => enemy.Id).ToArray());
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

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task OnlyTheCopyOfTheBossBankGetsHarder()
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        // Bosses.s makes the Helmethead check a routine that compares the map number. Stand in for it in unused bytes.
        vanilla[0x13AD3] = 0x20;
        vanilla[0x13AD4] = 0xF0;
        vanilla[0x13AD5] = 0xBF;
        new byte[] { 0xA9, 0x00, 0x4D, 0x61, 0x05, 0x60 }.CopyTo(vanilla, 0x14000);
        var rom = new ROM(vanilla, true);
        rom.BuildGauntletBossBank(null!, ohko: true, helmetheadMap: 0x2A, await HarderCarockFor(rom));

        CollectionAssert.AreEqual(vanilla[0x10010..0x14010], rom.GetBytes(0x10010, 0x4000));
        Assert.AreEqual(0x07, rom.GetByte(0x23C36)); // Horsehead's swing, 0x0F in bank 4
        Assert.AreEqual(0xEA, rom.GetByte(0x23EA5)); // no boss music request, 0xA9 in bank 4
        // When the screen locks, Rebonack (enemy $20) moves to $00E0, left of the arena, and rides right. No other boss moves.
        Assert.AreEqual(0x20, rom.GetByte(0x2322C));
        CollectionAssert.AreEqual(
            new byte[] { 0xB5, 0xA1, 0xC9, 0x20, 0xD0, 0x0F, 0xA9, 0x01, 0x95, 0x60, 0x4A, 0x95, 0x3C, 0xA9, 0xE0, 0x95, 0x4E, 0xA9, 0x10, 0x95, 0x71, 0x60 },
            rom.GetBytes(rom.GetShort(0x2322E, 0x2322D) - 0x8000 + 0x20010, 22));
        Assert.AreEqual(0x2A, rom.GetByte(0x24001)); // the gauntlet's Helmethead room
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
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        vanilla[0x13AD3] = 0x20;
        vanilla[0x13AD4] = 0xF0;
        vanilla[0x13AD5] = 0xBF;
        new byte[] { 0xA9, 0x00, 0x4D, 0x61, 0x05, 0x60 }.CopyTo(vanilla, 0x14000);
        var rom = new ROM(vanilla, true);
        byte[] harder = await HarderCarockFor(rom);
        rom.BuildGauntletBossBank(null!, ohko: true, helmetheadMap: 0x2A, harder);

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
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        vanilla[0x13AD3] = 0x20;
        vanilla[0x13AD4] = 0xF0;
        vanilla[0x13AD5] = 0xBF;
        new byte[] { 0xA9, 0x00, 0x4D, 0x61, 0x05, 0x60 }.CopyTo(vanilla, 0x14000);
        // Other patches, such as Hard Bosses and guardian doors, can use all of $BF60 to $BFEF.
        Array.Fill<byte>(vanilla, 0x60, 0x13F70, 0x90);
        var rom = new ROM(vanilla, true);
        rom.BuildGauntletBossBank(null!, ohko: true, helmetheadMap: 0x2A, await HarderCarockFor(rom));

        // The calls and the length of each routine: Rebonack's start, flying heads' spit, Helmethead's spit, Carock's beams.
        foreach (var (call, length) in new[] { (0x2322C, 22), (0x23D79, 5), (0x23AED, 10), (0x22EAB, 18) })
        {
            Assert.AreEqual(0x20, rom.GetByte(call));
            int target = rom.GetShort(call + 2, call + 1);
            Assert.IsTrue(target is >= 0x8000 and < 0xC000);
            Assert.IsFalse(target is >= 0xBF60 and < 0xBFF0, "the routine overwrote taken bytes");
            Assert.AreEqual(0x60, rom.GetByte(0x20010 + target - 0x8000 + length - 1), "the routine ends with rts");
        }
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
        // The hub statue always drops the red jar: jmp $A541 skips the Red Fokka. Global5050Jar's jsr and beq before it stay whole.
        Assert.AreEqual(0x20, result.romdata[0x16546]);
        CollectionAssert.AreEqual(new byte[] { 0xF0, 0x06, 0x4C, 0x41, 0xA5 }, result.romdata[0x16549..0x1654E]);
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public void OtherPalaceStylesCannotPickGauntletRooms()
    {
        var rooms = new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(VanillaRomTestInputs.ReadBaseRom()));
        var gauntletRooms = rooms.RoomsInInputOrder.Where(room => room.Name.StartsWith("Gauntlet ")).ToList();
        Assert.AreEqual(9, gauntletRooms.Count);
        Assert.IsTrue(gauntletRooms.All(room => room.Group == RoomGroup.NONE), "room pools pick rooms by group");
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
    [DataRow(AttackEffectiveness.AVERAGE)]
    [DataRow(AttackEffectiveness.OHKO)] // half damage would take two hits
    public async Task ThunderbirdHasOverhealthUnlessOneHitKills(AttackEffectiveness attack)
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug),
            new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(vanilla)), null!);
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            Seed = "7", NormalPalaceStyle = PalaceStyle.RANDOM_WALK, GpStyle = PalaceStyle.GAUNTLET, AttackEffectiveness = attack,
            LockedDoorsBlockFairy = false, ItemGuardian = true, BossGuardian = true, ShareSeedAcrossDifficulty = true,
            MarioMode = true, RandomizeMusic = true, KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE, FluteWarpMode = FluteWarpMode.NONE,
            ShuffleBossHP = EnemyLifeOption.VANILLA,
        };

        var result = await hyrule.Randomize(vanilla, config, _ => Task.CompletedTask, CancellationToken.None);

        Assert.IsTrue(result.success, result.messages);
        // With vanilla boss health the boss bar table is all zeros, and the assembler puts it on top of this enemy table.
        CollectionAssert.AreEqual(result.romdata![0x11551..0x11575], result.romdata[0x21551..0x21575]);
        bool overhealth = attack != AttackEffectiveness.OHKO;
        Assert.AreEqual(overhealth ? 0x20 : 0xB5, result.romdata![0x1C010 + 0xE72F - 0xC000]); // jsr SubtractEnemyDamage, or lda $C2,x
        Assert.AreEqual(overhealth ? 12 : 24, result.romdata[0x16406]); // health for each bar segment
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
}
