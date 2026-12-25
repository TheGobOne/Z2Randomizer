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

    private static async Task<Hyrule> Generate(RandomizerConfiguration config, string? roomJson = null)
    {
        var vanilla = VanillaRomTestInputs.ReadBaseRom();
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug),
            new PalaceRooms(roomJson ?? TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(vanilla)), null!);
        var result = await hyrule.Randomize(vanilla, config, _ => Task.CompletedTask, CancellationToken.None);
        result.success.Should().BeTrue();
        return hyrule;
    }

    [TestMethod]
    public async Task RoomChangeChangesTheCode()
    {
        var original = await Generate(Config());
        // Swap the knight statue for a dragon head. In this seed only palace 2's entrance comes from the room file.
        var changed = await Generate(Config(), TestRoomFiles.ReadBundledJson().Replace("7702206009", "7702206001"));

        changed.palaces[1].Entrance!.SideView.Should().NotEqual(original.palaces[1].Entrance!.SideView);
        changed.Hash.Should().NotBe(original.Hash);
    }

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

    [TestMethod]
    public async Task DifficultyChangesOnlyTheLastTwoCharacters()
    {
        var normal = Config();
        normal.ShareSeedAcrossDifficulty = true;
        var hard = Config();
        hard.ShareSeedAcrossDifficulty = true;
        hard.StartWithCandle = !normal.StartWithCandle;
        hard.AttackLevelCap = 4;
        hard.AttackEffectiveness = AttackEffectiveness.OHKO;
        hard.ShuffleEnemyHP = EnemyLifeOption.WIDE;
        hard.EnemyXPDrops = XPEffectiveness.NONE;

        string normalCode = (await Generate(normal)).Hash, hardCode = (await Generate(hard)).Hash;

        // Characters are separated by spaces.
        hardCode[..7].Should().Be(normalCode[..7]);
        hardCode[7..].Should().NotBe(normalCode[7..]);
    }
}
