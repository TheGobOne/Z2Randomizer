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
    private const byte GuardianRow = 0x5A; // door on page 1, enemy 0x1A

    private static (PalaceRooms Rooms, Room Hall) LoadHall()
    {
        var rooms = TestRoomFiles.LoadNonVanillaRooms();
        return (rooms, rooms.GetRoomByName(HallName)!);
    }

    private static Room Placed(Room hall, int palaceNumber, byte map)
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
        var props = new RandomizerProperties
        {
            PalaceStyles = Enumerable.Repeat(PalaceStyle.RECONSTRUCTED, 7).ToArray(),
            RemoveItems = [],
            BlockersAnywhere = true,
            ReplaceFireWithDash = true,
            KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
            MarioMode = false,
            LockedDoorsBlockFairy = true,
            AllowVanillaRooms = true,
            AllowV4Rooms = true,
            AllowV5_0Rooms = true,
            RemoveLongDeadEnds = false,
            IncludeExpertRooms = true,
        };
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
        var guardian = new Room(hall) { FinalPalaceNumber = 1 };
        var ordinary = new Room(hall) { FinalPalaceNumber = 1, Tags = [] };
        bool ordinaryLostIt = false;
        for (int seed = 0; seed < 40; seed++)
        {
            var kept = PalaceEnemyShuffler.Shuffle(guardian, true, true, new Random(seed));
            Assert.AreEqual(1, new EnemiesEditable(kept).Enemies.Count(e => e.IdByte == GuardianDoors.GuardianEnemyId && e.X == 10 && e.Page == 0));
            foreach (int palace in new[] { 1, 4, 7 })
            {
                foreach (bool mix in new[] { false, true })
                {
                    var other = PalaceEnemyShuffler.Shuffle(new Room(hall) { FinalPalaceNumber = palace }, true, mix, new Random(seed));
                    Assert.AreEqual(1, new EnemiesEditable(other).Enemies.Count(e => e.IdByte == GuardianDoors.GuardianEnemyId), $"palace {palace}, mix {mix}, seed {seed}");
                }
            }
            ordinaryLostIt |= new EnemiesEditable(PalaceEnemyShuffler.Shuffle(ordinary, true, true, new Random(seed)))
                .Enemies.All(e => e.IdByte != GuardianDoors.GuardianEnemyId);
        }
        Assert.IsTrue(ordinaryLostIt, "Without the tag the shuffle should sometimes replace the knight.");
    }

    [TestMethod]
    public void TableHasOneRowPerGuardianRoomInItsPalaceGroup()
    {
        var (_, hall) = LoadHall();
        Assert.IsNull(GuardianDoors.BuildTable([]));
        var table = GuardianDoors.BuildTable([Placed(hall, 1, 5), Placed(hall, 3, 9), Placed(hall, 7, 63)])!;
        Assert.AreEqual(192, table.Length);
        Assert.AreEqual(GuardianRow, table[5]);
        Assert.AreEqual(GuardianRow, table[64 + 9]);
        Assert.AreEqual(GuardianRow, table[128 + 63]);
        Assert.AreEqual(3, table.Count(row => row != 0));
    }

    [TestMethod]
    public void TableRefusesARoomWhoseGuardianWasLost()
    {
        var (_, hall) = LoadHall();
        var room = Placed(hall, 1, 5);
        room.GeneratedEnemies = new GeneratedEnemyData([0x03, 0x0F, 0x0B]);
        Assert.Throws<ImpossibleException>(() => GuardianDoors.BuildTable([room]));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void RoomPoolHoldsGuardianRoomsOnlyWithTheFairyBlock(bool blocksFairy)
    {
        var rooms = TestRoomFiles.LoadBundledWithSyntheticRom();
        var spec = RoomPoolSpecDeserializer.FromString($"groups_include: [VANILLA, V4_0, V5_0]\nrooms_include: [\"{HallName}\"]")!;
        var props = new RandomizerProperties
        {
            PalaceStyles = Enumerable.Repeat(PalaceStyle.RECONSTRUCTED, 7).ToArray(),
            RemoveItems = [],
            BlockersAnywhere = true,
            ReplaceFireWithDash = true,
            KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
            MarioMode = false,
            LockedDoorsBlockFairy = blocksFairy,
        };
        var pool = new RoomPool(rooms, 1, props, spec);
        Assert.AreEqual(blocksFairy, pool.NormalRooms.Any(room => room.Name == HallName));
    }

    [TestMethod]
    public async Task PatchHooksTheDoorTheKillAndThePalette()
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var rom = new ROM(vanilla, true);
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), null!, null) { ROMData = rom };
        var engine = (js65.Assembler)typeof(Hyrule).GetMethod("CreateAssemblyEngine", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hyrule, null)!;
        var (_, hall) = LoadHall();
        var table = GuardianDoors.BuildTable([Placed(hall, 1, 5)])!;
        rom.AddGuardianDoors(engine, table);

        var result = await rom.ApplyAsm(engine);

        Assert.IsTrue(result.success, string.Join("\n", result.messages));
        int Bank7(int address) => 0x1C010 + address - 0xC000;
        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x8C, 0x07 }, vanilla[Bank7(0xD9DA)..(Bank7(0xD9DA) + 3)]);
        CollectionAssert.AreEqual(new byte[] { 0xF6, 0xB6, 0x60 }, vanilla[Bank7(0xDCBF)..(Bank7(0xDCBF) + 3)]);
        CollectionAssert.AreEqual(new byte[] { 0xA9, 0x01, 0x99, 0x02, 0x02 }, vanilla[Bank7(0xF172)..(Bank7(0xF172) + 5)]);
        Assert.AreEqual(0x20, result.romdata[Bank7(0xD9DA)]); // jsr
        Assert.AreEqual(0x4C, result.romdata[Bank7(0xDCBF)]); // jmp
        Assert.AreEqual(0x20, result.romdata[Bank7(0xF172)]); // jsr
        Assert.IsTrue(result.romdata.AsSpan(0x1C010, 0x4000).IndexOf(table) >= 0, "Room table missing from bank 7.");
    }
}
