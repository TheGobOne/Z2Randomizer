using System.Reflection;
using Desktop.Common;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Enemy;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class GuardianDoorTests
{
    private const string HallName = "Guardian Door Hall";
    private const byte Knight = GuardianDoors.GuardianEnemyId;

    private static (PalaceRooms Rooms, Room Hall) LoadHall()
    {
        var rooms = TestRoomFiles.LoadNonVanillaRooms();
        return (rooms, rooms.GetRoomByName(HallName)!);
    }

    internal static Room Placed(Room hall, int palaceNumber, byte map)
    {
        var room = new Room(hall) { Enabled = true, FinalPalaceNumber = palaceNumber, Map = map };
        room.GeneratedEnemies = new GeneratedEnemyData(room.Enemies!);
        return room;
    }

    [TestMethod]
    public void HallIsAValidGuardianRoom()
    {
        var (_, hall) = LoadHall();
        Assert.IsTrue(GuardianDoors.IsGuardianRoom(hall));
        Assert.IsFalse(RoomValidator.Validate([new(hall, "hall.yaml")]).Any(d => d.Severity == RoomDiagnosticSeverity.Error));
    }

    [TestMethod]
    [DataRow("palette", "GuardianSpritePalette")]
    [DataRow("noGuardian", "GuardianCount")]
    [DataRow("twoGuardians", "GuardianCount")]
    [DataRow("openFromBehind", "GuardianEntranceBehindDoor")]
    public void ValidatorRejectsBrokenGuardianRooms(string breakage, string expectedId)
    {
        var (_, hall) = LoadHall();
        var room = new Room(hall);
        switch (breakage)
        {
            case "palette": room.SideView = [.. room.SideView]; room.SideView[3] |= 0x40; break;
            case "noGuardian": room.Enemies = [0x07, 0x0F, 0x0B, 0x13, 0x86, 0x00, 0xCB]; break;
            case "openFromBehind": room.LinkRequirements = new Requirements(); break;
            case "twoGuardians": room.Enemies = [0x09, 0x7A, 0x1A, 0x7C, 0x1A, 0x13, 0x86, 0x00, 0xCB]; break;
        }
        Assert.IsTrue(RoomValidator.Validate([new(room, "hall.yaml")]).Any(d => d.Id == expectedId && d.Severity == RoomDiagnosticSeverity.Error));
    }

    [TestMethod]
    public void LogicNeverCrossesFromBehindTheDoor()
    {
        var (_, hall) = LoadHall();
        var all = RequirementTypeExtensions.ALL;
        Assert.IsTrue(hall.LinkRequirements.AreSatisfiedBy(all, RequirementTarget.EXIT, Direction.WEST, Direction.EAST));
        Assert.IsFalse(hall.LinkRequirements.AreSatisfiedBy(all, RequirementTarget.EXIT, Direction.EAST, Direction.WEST));
    }

    [TestMethod]
    public void DefaultPoolsNeverHoldGuardianRooms()
    {
        var rooms = TestRoomFiles.LoadBundledWithSyntheticRom();
        var props = GuardianOptionTests.PoolProps();
        props.AllowVanillaRooms = props.AllowV4Rooms = props.AllowV5_0Rooms = true;
        props.ItemGuardian = props.BossGuardian = false;
        foreach (int palace in new[] { 1, 4, 7 })
        {
            Assert.IsFalse(new RoomPool(rooms, palace, props).NormalRooms.Any(GuardianDoors.IsGuardianRoom));
        }
    }

    [TestMethod]
    public void GuardianDoorCostsNoKey()
    {
        var (_, hall) = LoadHall();
        Assert.AreEqual(0, hall.LockedDoors());
        var plain = new Room(hall);
        plain.Tags.Clear();
        Assert.AreEqual(1, plain.LockedDoors());
    }

    [TestMethod]
    public void EnemyShuffleKeepsTheGuardian()
    {
        var (_, hall) = LoadHall();
        var ordinary = new Room(hall) { FinalPalaceNumber = 1, Tags = [] };
        bool ordinaryLostIt = false;
        for (int seed = 0; seed < 40; seed++)
        {
            foreach (int palace in new[] { 1, 4, 7 })
            {
                foreach (bool mix in new[] { false, true })
                {
                    var other = PalaceEnemyShuffler.Shuffle(new Room(hall) { FinalPalaceNumber = palace }, true, mix, new Random(seed));
                    Assert.AreEqual(1, new EnemiesEditable(other).Enemies.Count(e => e.IdByte == Knight && e.X == 10), $"palace {palace}, mix {mix}, seed {seed}");
                }
            }
            ordinaryLostIt |= new EnemiesEditable(PalaceEnemyShuffler.Shuffle(ordinary, true, true, new Random(seed)))
                .Enemies.All(e => e.IdByte != GuardianDoors.GuardianEnemyId);
        }
        Assert.IsTrue(ordinaryLostIt, "Without the tag the shuffle should sometimes replace the knight.");
    }

    [TestMethod]
    public void EnemyShuffleDoesNotAddASecondGuardianToACustomGuardianRoom()
    {
        var (_, hall) = LoadHall();
        var editable = new EnemiesEditable(hall.Enemies!);
        // Add a second large ground enemy (Orange Iron Knuckle / Orange Fokka) that shuffling could turn into 0x1A.
        editable.Enemies.Add(new EnemyEntry([0x8C, 0x18]));
        var custom = new Room(hall) { Enemies = editable.ToBytes() };
        for (int seed = 0; seed < 50; seed++)
        {
            foreach (int palace in new[] { 1, 4, 7 })
            {
                foreach (bool mix in new[] { false, true })
                {
                    var shuffled = PalaceEnemyShuffler.Shuffle(new Room(custom) { FinalPalaceNumber = palace }, mix, false, new Random(seed));
                    Assert.AreEqual(1, new EnemiesEditable(shuffled).Enemies.Count(e => e.IdByte == Knight), $"palace {palace}, mix {mix}, seed {seed}");
                }
            }
        }
    }

    [TestMethod]
    public void TableHasOneRowPerGuardianRoomInItsPalaceGroup()
    {
        var (_, hall) = LoadHall();
        CollectionAssert.AreEqual(new (byte, byte)[] { (5, Knight), (64 + 9, Knight), (128 + 63, Knight) },
            GuardianDoors.PlacedGuardians([Placed(hall, 1, 5), Placed(hall, 3, 9), Placed(hall, 7, 63)]));
    }

    [TestMethod]
    public void TableRefusesARoomWhoseGuardianWasLost()
    {
        var (_, hall) = LoadHall();
        var room = Placed(hall, 1, 5);
        room.GeneratedEnemies = new GeneratedEnemyData([0x03, 0x0F, 0x0B]);
        Assert.Throws<ImpossibleException>(() => GuardianDoors.PlacedGuardians([room]));
    }

    [TestMethod]
    public void GauntletGateOutsidePalace7IsRejectedAndExcluded()
    {
        var (_, hall) = LoadHall();
        var badGate = new Room(hall) { Name = "Bad Gate", TargetPalaceNumber = 1, Tags = [GuardianDoors.Tag, GuardianDoors.GateTag] };
        Assert.IsTrue(RoomValidator.Validate([new(badGate, "gate.yaml")]).Any(d => d.Id == "GauntletGatePalace" && d.Severity == RoomDiagnosticSeverity.Error));

        var bundled = TestRoomFiles.LoadBundledWithSyntheticRom();
        var rooms = new PalaceRooms(bundled, bundled.RoomsInInputOrder.Append(badGate));
        var props = GuardianOptionTests.PoolProps();
        props.ItemGuardian = false;
        var spec = RoomPoolSpecDeserializer.FromString("groups_include: [VANILLA, V4_0, V5_0]\nrooms_include: [\"Bad Gate\"]")!;
        Assert.IsFalse(new RoomPool(rooms, 1, props, spec).NormalRooms.Any(r => r.Name == "Bad Gate"));
    }

    [TestMethod]
    public void RoomPoolHoldsGuardianRooms()
    {
        var rooms = TestRoomFiles.LoadBundledWithSyntheticRom();
        var spec = RoomPoolSpecDeserializer.FromString($"groups_include: [VANILLA, V4_0, V5_0]\nrooms_include: [\"{HallName}\"]")!;
        var props = GuardianOptionTests.PoolProps();
        props.ItemGuardian = false; // the synthetic rom has no palace bosses
        var pool = new RoomPool(rooms, 1, props, spec);
        Assert.IsTrue(pool.NormalRooms.Any(room => room.Name == HallName));
    }

    [TestMethod]
    public async Task PatchHooksTheDoorTheKillAndThePalette()
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var rom = new ROM(vanilla, true);
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), null!, null) { ROMData = rom };
        var engine = (js65.Assembler)typeof(Hyrule).GetMethod("CreateAssemblyEngine", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hyrule, [true])!;
        var (_, hall) = LoadHall();
        rom.AddGuardianDoors(engine, GuardianDoors.PlacedGuardians([Placed(hall, 1, 5), Placed(hall, 3, 9), Placed(hall, 7, 63)]));

        var result = await rom.ApplyAsm(engine);

        Assert.IsTrue(result.success, string.Join("\n", result.messages));
        int Bank7(int address) => 0x1C010 + address - 0xC000;
        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x8C, 0x07 }, vanilla[Bank7(0xD9DA)..(Bank7(0xD9DA) + 3)]);
        CollectionAssert.AreEqual(new byte[] { 0xF6, 0xB6, 0x60 }, vanilla[Bank7(0xDCBF)..(Bank7(0xDCBF) + 3)]);
        CollectionAssert.AreEqual(new byte[] { 0xA9, 0x01, 0x99, 0x02, 0x02 }, vanilla[Bank7(0xF172)..(Bank7(0xF172) + 5)]);
        CollectionAssert.AreEqual(new byte[] { 0x20, 0x20, 0xDE }, vanilla[Bank7(0xDE15)..(Bank7(0xDE15) + 3)]);
        Assert.AreEqual(0x20, result.romdata[Bank7(0xD9DA)]); // jsr
        Assert.AreEqual(0x4C, result.romdata[Bank7(0xDCBF)]); // jmp
        Assert.AreEqual(0x20, result.romdata[Bank7(0xF172)]); // jsr
        Assert.AreEqual(0x20, result.romdata[Bank7(0xDE15)]); // jsr, now to the boss hook
        // The Spell spell skips enemies with bit 4 in their flags. The guardian gets that bit through a hook in bank 0.
        int spellFlags = 0x10 + 0x91C1 - 0x8000;
        CollectionAssert.AreEqual(new byte[] { 0xB9, 0xF9, 0x6D }, vanilla[spellFlags..(spellFlags + 3)]);
        Assert.AreEqual(0x20, result.romdata[spellFlags]); // jsr
        Assert.AreNotEqual(0xDE20, result.romdata[Bank7(0xDE16)] | result.romdata[Bank7(0xDE17)] << 8);
        // Each palace bank looks a room up in two short lists when it reads the room's door. They hold only the guardian rooms.
        foreach (var (bank, readDoor) in new[] { (4, 0x8245), (5, 0x8256) })
        {
            int start = 0x10 + bank * 0x4000;
            int hook = start + readDoor - 0x8000;
            CollectionAssert.AreEqual(new byte[] { 0xAD, 0x0A, 0x01 }, vanilla[hook..(hook + 3)]);
            Assert.AreEqual(0x20, result.romdata[hook]); // jsr
            var data = result.romdata.AsSpan(start, 0x4000);
            Assert.IsTrue(data.IndexOf(new byte[] { 5, 64 + 9, 128 + 63 }) >= 0, $"Room keys missing from bank {bank}.");
            Assert.IsTrue(data.IndexOf(new byte[] { Knight, Knight, Knight }) >= 0, $"Guardian ids missing from bank {bank}.");
        }
    }
}
