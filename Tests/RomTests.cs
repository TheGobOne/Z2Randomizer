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

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public void GreatPalaceShuffleUsesIndoorColorsAndRestoresThemAfterDarkLink()
    {
        var rom = new ROM(VanillaRomTestInputs.ReadBaseRom(), true);
        byte[] entrance = rom.GetBytes(0x14026, 8);
        byte[] otherBackgrounds = rom.GetBytes(0x1403E, 0x60);

        Palettes.ShufflePalacePalettes(rom, new RandomizerCore.Primitives.Random(1));

        byte[] bricks = rom.GetBytes(0x14033, 3);
        byte[] curtains = rom.GetBytes(0x1403B, 3);
        CollectionAssert.AreNotEqual(new byte[] { 0x07, 0x27, 0x37 }, bricks);
        CollectionAssert.AreNotEqual(new byte[] { 0x3C, 0x1C, 0x0C }, curtains);
        CollectionAssert.AreEqual(bricks, rom.GetBytes(0x14023, 3));
        Assert.AreEqual(bricks[0], rom.GetByte(0x14037));
        CollectionAssert.AreEqual(entrance, rom.GetBytes(0x14026, 8));
        CollectionAssert.AreEqual(otherBackgrounds, rom.GetBytes(0x1403E, 0x60));
        CollectionAssert.AreEqual(bricks, rom.GetBytes(0x1C4A8, 3));
        CollectionAssert.AreEqual(curtains, rom.GetBytes(0x1C4B0, 3));
    }
}
