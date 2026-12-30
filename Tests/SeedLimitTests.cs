using FluentAssertions;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Overworld;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

/// <summary>Option mixes that used to run forever must end with a seed or a clear error.</summary>
[TestClass]
public class SeedLimitTests
{
    [TestMethod]
    [Timeout(30000)]
    [DataRow("hBABvvyhAKChiAAAACRAAJAyQ#AAAAACqAAAAAAAAAqR")]
    [DataRow("hAABuByhAKChiAAAACRSJCEAPAg!AAAAAFAAEAAAAAAFCA")]
    [DataRow("hBABKKyhAKChiAAAACRSJCEAPAg!AAAAAFAAAAAAAAABRhA")]
    public void ExportRejectsItemsThatNeverFit(string flags)
    {
        var config = new RandomizerConfiguration(flags);

        Assert.ThrowsExactly<UserFacingException>(() => config.Export(new Random(1)));
    }

    [TestMethod]
    public void GauntletForPalaces1To6IsRefused()
    {
        // Its palaces have no item room, which crashed beta 2 while the Glove was being checked.
        var config = new RandomizerConfiguration { NormalPalaceStyle = PalaceStyle.GAUNTLET };

        Assert.ThrowsExactly<UserFacingException>(config.CheckForFlagConflicts);
    }

    [TestMethod]
    [Timeout(120000)]
    public async Task UnbeatableMixEndsWithAnError()
    {
        // Every palace needs the Magic Key, the River Devil blocks the way to it, and the Flute is in a palace.
        var config = new RandomizerConfiguration("AAABvvyhAKChiAAAACRAAqByQ#AAAAAAAAAAAAAAqR") { Seed = "1", StartWithRaft = true, NormalPalaceStyle = PalaceStyle.SEQUENTIAL, KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY };

        VanillaRomTestInputs.ReadBaseRom(); // without a ROM this skips the test; the assert below would fail it
        await Assert.ThrowsExactlyAsync<UserFacingException>(() => VanillaRomTestInputs.Generate(config));
    }

    [TestMethod]
    [Timeout(60000)]
    [DataRow(RoomPoolOption.VANILLA)]
    [DataRow(RoomPoolOption.V4_0)]
    [DataRow(RoomPoolOption.V5_0)]
    public async Task ChaosGreatPalaceFinishes(RoomPoolOption pool)
    {
        var config = new RandomizerConfiguration("AAABvvyhAKChiAAAACREhCEAPAg!AAAAAAAAAAAAABRh") { Seed = "1", RoomPoolOption = pool };

        await VanillaRomTestInputs.Generate(config);
    }
}
