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
}
