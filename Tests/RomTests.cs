using Z2Randomizer.RandomizerCore;

namespace Z2Randomizer.Tests;

[TestClass]
public class RomTests
{
    /// The patches stay out of Link's hurt sound at $F300. Mario Mode with the Gauntlet only fits in its space.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task HurtSoundIsVanillaUnlessItsSpaceIsNeeded(bool mario)
    {
        var config = new RandomizerConfiguration { Seed = "0", MarioMode = mario };

        var (_, rom) = await VanillaRomTestInputs.Generate(config);

        Assert.AreEqual(!mario, VanillaRomTestInputs.ReadBaseRom().AsSpan(0x1F310, 193).SequenceEqual(rom.AsSpan(0x1F310, 193)));
    }

    /// Change Palace Palettes gives every room of the Great Palace the same bricks and curtains.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public void GreatPalaceRoomsShareTheShuffledColors()
    {
        var rom = new ROM(VanillaRomTestInputs.ReadBaseRom(), true);
        byte[] zelda = rom.GetBytes(0x14047, 3);

        Palettes.ShufflePalacePalettes(rom, new RandomizerCore.Primitives.Random(1));

        byte[] bricks = rom.GetBytes(0x14033, 3), curtains = rom.GetBytes(0x1403B, 3);
        CollectionAssert.AreNotEqual(new byte[] { 0x07, 0x27, 0x37 }, bricks);
        CollectionAssert.AreNotEqual(new byte[] { 0x3C, 0x1C, 0x0C }, curtains);
        // By color table: the entrance and Barba, Gooma, Rebonack, Helmethead, Carock, Horsehead, after Dark Link
        foreach (int table in new[] { 0x1401E, 0x1403E, 0x1404E, 0x1405E, 0x1407E, 0x1408E, 0x1C4A3 })
        {
            CollectionAssert.AreEqual(bricks, rom.GetBytes(table + 5, 3));
            bool outdoors = table is 0x1401E or 0x1408E;
            Assert.AreEqual(!outdoors, curtains.SequenceEqual(rom.GetBytes(table + 13, 3)));
        }
        CollectionAssert.AreEqual(zelda, rom.GetBytes(0x14047, 3)); // her face and dress, in Gooma's table
    }
}
