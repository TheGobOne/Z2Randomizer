using CrossPlatformUI.Presets;
using Desktop.Common;
using FluentAssertions;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;

namespace Z2Randomizer.Tests;

[TestClass]
public class EntranceDragonHeadTests
{
    // "Palace 6 Up Entrance" from v5_0.json: ceiling ends with a 1-wide brick at (10, 0).
    private static readonly byte[] Entrance = Convert.FromHexString(
        "3260900032075408A0219277022060098041017423C6027F907F22C624C624C624C6027690788523F2567021D20E807FA02F");

    [TestMethod]
    public void AddDragonHeadStatue_HangsHeadUnderCeilingEnd()
    {
        var room = new Room { SideView = Entrance };
        int before = new SideviewEditable<PalaceObject>(Entrance).Commands.Count;

        room.AddDragonHeadStatue();

        var after = new SideviewEditable<PalaceObject>(room.SideView);
        after.Commands.Count.Should().Be(before + 1);
        after.Find(o => o.Id == PalaceObject.DRAGON_HEAD_MIRRORED && o.AbsX == 10 && o.Y == 1).Should().NotBeNull();
    }

    [TestMethod]
    public void AddDragonHeadStatue_KeepsItemRoomCloudsAndStatues()
    {
        for (int itemRooms = 0; itemRooms <= 6; itemRooms++)
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var room = new Room { SideView = Entrance };
                room.AdjustEntrance(itemRooms, new Z2Randomizer.RandomizerCore.Primitives.Random(seed));
                var before = Objects(room);

                room.AddDragonHeadStatue();

                Objects(room).Should().BeEquivalentTo(before.Append((10, 1, PalaceObject.DRAGON_HEAD_MIRRORED, 1, 1)));
                new SideviewEditable<PalaceObject>(room.SideView).Commands
                    .Count(o => o.Y < 13 && o.Intersects(10, 10, 1, 1)).Should().Be(1, "nothing may share the head's cell");
            }
        }
    }

    private static List<(int X, int Y, PalaceObject Id, int Width, int Height)> Objects(Room room) =>
        [.. new SideviewEditable<PalaceObject>(room.SideView).Commands
            .Where(o => o.Y < 13).Select(o => (o.AbsX, o.Y, o.Id, o.Width, o.Height))];

    [TestMethod]
    [DataRow("04600008", DisplayName = "No ceiling")]
    [DataRow("066000080A21", DisplayName = "Ceiling end is 2 wide")]
    [DataRow("086000080A201002", DisplayName = "Another object in the head's cell")]
    public void AddDragonHeadStatue_SkipsEntranceWithoutRoomForTheHead(string sideview)
    {
        var bytes = Convert.FromHexString(sideview);
        var room = new Room { SideView = bytes };

        room.AddDragonHeadStatue();

        room.SideView.Should().Equal(bytes);
    }

    [TestMethod]
    public async Task GeneratedSeed_HasTheHeadOnlyAtPalace6()
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug),
            new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(vanilla)), null!);
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags()) { Seed = "1" };

        var result = await hyrule.Randomize(vanilla, config, _ => Task.CompletedTask, CancellationToken.None);

        result.success.Should().BeTrue();
        hyrule.palaces.Where(palace => palace.Number != 7).SelectMany(palace => palace.AllRooms)
            .Where(room => Objects(room).Any(o => o.Id == PalaceObject.DRAGON_HEAD_MIRRORED))
            .Should().Equal(hyrule.palaces[5].Entrance!);

        var rom = result.romdata!;
        int Bank4(int address) => 0x10010 + address - 0x8000;
        int drawHead = Bank4(rom[Bank4(0x813F)] | rom[Bank4(0x8140)] << 8);
        // jsr $C944, lda #$41, sta ($0E),y, rts: one cell, nothing below it
        rom[drawHead..(drawHead + 8)].Should().Equal(0x20, 0x44, 0xC9, 0xA9, 0x41, 0x91, 0x0E, 0x60);

        // Metatiles list top left, bottom left, top right, bottom right.
        byte[] Metatile(int id) => rom[Bank4(0x833D + (id - 0x40) * 4)..Bank4(0x833D + (id - 0x3F) * 4)];
        byte[] Tile(int id) => rom[(ROM.ChrRomOffset + 0x19000 + id * 16)..(ROM.ChrRomOffset + 0x19010 + id * 16)];
        var head = Metatile(0x46); // the game's dragon head
        var mirrored = Metatile(0x41);
        for (int i = 0; i < 4; i++)
        {
            Tile(mirrored[i]).Should().Equal(Tile(head[i ^ 2]).Select(ROM.MirrorBits), "left and right swap");
        }
    }

    [TestMethod]
    public void MirrorBits_ReversesOneTileRow()
    {
        ROM.MirrorBits(0b1100_0010).Should().Be(0b0100_0011);
    }
}
