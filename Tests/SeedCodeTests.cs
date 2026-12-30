using CrossPlatformUI.Presets;
using Desktop.Common;
using FluentAssertions;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Enemy;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;

namespace Z2Randomizer.Tests;

/// <summary>The code on the title and file select screens that racers compare.</summary>
[TestClass]
public class SeedCodeTests
{
    private static RandomizerConfiguration Config() => new(StandardPreset.Preset.SerializeFlags()) { Seed = "1" };

    private static async Task<Hyrule> Generate(RandomizerConfiguration config, string? roomJson = null) =>
        (await VanillaRomTestInputs.Generate(config, roomJson)).Hyrule;

    [TestMethod]
    public async Task CustomizeOptionsKeepTheCode()
    {
        var plain = Config();
        plain.DisableMusic = true;
        var custom = Config();
        custom.UseCommunityText = !plain.UseCommunityText;
        custom.BeepFrequency = BeepFrequency.Off;
        custom.BeepThreshold = BeepThreshold.HalfBar;
        custom.DisableMusic = false;
        custom.RandomizeMusic = true;
        custom.UpdatedHud = !plain.UpdatedHud;
        custom.FastSpellCasting = !plain.FastSpellCasting;
        custom.UpAOnController1 = !plain.UpAOnController1;
        custom.RemoveFlashing = !plain.RemoveFlashing;
        custom.DarkenThunderbird = !plain.DarkenThunderbird;
        custom.HorizontalBossBarsGP = !plain.HorizontalBossBarsGP;
        custom.ShuffleSpritePalettes = !plain.ShuffleSpritePalettes;
        custom.DisableHUDLag = !plain.DisableHUDLag;
        custom.Tunic = NesColor.NavyBlue;
        custom.BeamSprite = BeamSprites.FIRE;

        (await Generate(custom)).Hash.Should().Be((await Generate(plain)).Hash);
    }
}
