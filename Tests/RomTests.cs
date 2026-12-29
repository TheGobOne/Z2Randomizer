using Z2Randomizer.RandomizerCore;

namespace Z2Randomizer.Tests;

[TestClass]
public class RomTests
{
    /// The patches stay out of Link's hurt sound at $F300. Only Mario Mode with the Gauntlet needs its space.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task HurtSoundIsVanillaWithoutTheGauntlet(bool mario)
    {
        var config = new RandomizerConfiguration { Seed = "0", MarioMode = mario };

        var (_, rom) = await VanillaRomTestInputs.Generate(config);

        Assert.IsTrue(VanillaRomTestInputs.ReadBaseRom().AsSpan(0x1F310, 193).SequenceEqual(rom.AsSpan(0x1F310, 193)));
    }
}
