using System.Reflection;
using Desktop.Common;
using Z2Randomizer.RandomizerCore;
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
    public async Task LinkMeetsEveryBossInOneLine(bool removeTbird)
    {
        var rooms = new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(VanillaRomTestInputs.ReadBaseRom()));
        var props = new RandomizerProperties { RemoveTbird = removeTbird, ShufflePalaceItems = false, DropsMayBypassBosses = false, RequireTbird = false };
        var palace = await new GauntletPalaceGenerator(rooms).GeneratePalace(props, null!, new Random(1), 0, 7, 0);

        List<Boss> bosses = [];
        for (var room = palace.Entrance!.Down; room != null; room = room.Right)
        {
            if (room.Boss != Boss.NONE) { bosses.Add(room.Boss); }
            Assert.IsTrue(room.Right == null || room.Right.Left == room);
        }
        List<Boss> expected =
        [
            Boss.HORSEHEAD, Boss.HELMETHEAD, Boss.REBONACK, Boss.CAROCK, Boss.GOOMA, Boss.BARBA,
            Boss.THUNDERBIRD, Boss.DARK_LINK,
        ];
        if (removeTbird) { expected.Remove(Boss.THUNDERBIRD); }
        CollectionAssert.AreEqual(expected, bosses);
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public void OnlyTheCopyOfTheBossBankGetsHarder()
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        // Bosses.s makes the Helmethead check a routine that compares the map number. Stand in for it in unused bytes.
        vanilla[0x13AD3] = 0x20;
        vanilla[0x13AD4] = 0xF0;
        vanilla[0x13AD5] = 0xBF;
        new byte[] { 0xA9, 0x00, 0x4D, 0x61, 0x05, 0x60 }.CopyTo(vanilla, 0x14000);
        var rom = new ROM(vanilla, true);
        rom.BuildGauntletBossBank(null!, ohko: true, helmetheadMap: 0x2A);

        CollectionAssert.AreEqual(vanilla[0x10010..0x14010], rom.GetBytes(0x10010, 0x4000));
        Assert.AreEqual(0x07, rom.GetByte(0x23C36)); // Horsehead's swing, 0x0F in bank 4
        Assert.AreEqual(0xEA, rom.GetByte(0x2322E)); // no boss music request, 0x85 in bank 4
        Assert.AreEqual(0x2A, rom.GetByte(0x24001)); // the gauntlet's Helmethead room
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public void TheBossBankEditsFindFreeBytesWhenTheEndOfTheBankIsTaken()
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        vanilla[0x13AD3] = 0x20;
        vanilla[0x13AD4] = 0xF0;
        vanilla[0x13AD5] = 0xBF;
        new byte[] { 0xA9, 0x00, 0x4D, 0x61, 0x05, 0x60 }.CopyTo(vanilla, 0x14000);
        // Other patches, such as Hard Bosses and guardian doors, can use all of $BF60 to $BFEF.
        Array.Fill<byte>(vanilla, 0x60, 0x13F70, 0x90);
        var rom = new ROM(vanilla, true);
        rom.BuildGauntletBossBank(null!, ohko: true, helmetheadMap: 0x2A);

        // The calls and the length of each routine: flying heads' spit, Helmethead's spit, Carock's beams.
        foreach (var (call, length) in new[] { (0x23D79, 5), (0x23AED, 10), (0x22EAB, 14) })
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
        var engine = (js65.Assembler)typeof(Hyrule).GetMethod("CreateAssemblyEngine", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hyrule, null)!;
        engine.Module().Code("""
            .export SwapPRG, SwapToSavedPRG, CheckToOverwriteChrBank
            SwapPRG = $C000
            SwapToSavedPRG = $C000
            CheckToOverwriteChrBank = $C000
            """, "GauntletImports.s");
        rom.AddGauntlet(engine, palaces[6], mario);
        var result = await rom.ApplyAsm(engine);
        Assert.IsTrue(result.success, string.Join("\n", result.messages));
        int hook = 0x1C010 + 0xE6F3 - 0xC000;
        Assert.AreEqual(mario ? vanilla[hook] : 0x20, result.romdata[hook]); // 0x20 is jsr
    }

    [TestMethod]
    public void OnlyTheGreatPalaceCanBeAGauntlet()
    {
        Assert.IsTrue(PalaceStyle.GAUNTLET.IsGpStyle());
        Assert.IsFalse(PalaceStyle.GAUNTLET.NormalPalaceStyle());
    }
}
