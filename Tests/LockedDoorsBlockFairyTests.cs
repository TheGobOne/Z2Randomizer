using CrossPlatformUI.Presets;
using Z2Randomizer.RandomizerCore;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class LockedDoorsBlockFairyTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OptionSurvivesFlagsAndExport(bool enabled)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            LockedDoorsBlockFairy = enabled,
            ShareSeedAcrossDifficulty = true,
        };
        var roundTrip = new RandomizerConfiguration(config.SerializeFlags());
        Assert.AreEqual(enabled, roundTrip.LockedDoorsBlockFairy);
        Assert.AreEqual(enabled, roundTrip.Export(new Random(42)).LockedDoorsBlockFairy);
    }

    [TestMethod]
    [DataRow(PalaceStyle.VANILLA, true)]
    [DataRow(PalaceStyle.RANDOM_WALK, true)]
    [DataRow(PalaceStyle.VANILLA, null)]
    [DataRow(PalaceStyle.RANDOM_WALK, null)]
    public void NoMagicKeyAndNoFairyBypassRejectsLegacyKeyLogic(PalaceStyle style, bool? blocksFairy)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            LockedDoorsBlockFairy = blocksFairy,
            RemoveMagicKey = true,
            NormalPalaceStyle = style,
            GpStyle = style,
            KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
        };
        Assert.Throws<UserFacingException>(config.CheckForFlagConflicts);
        Assert.Throws<UserFacingException>(() => config.Export(new Random(42)));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(null)]
    public void SmallKeyLogicSupportsNoMagicKeyWithoutRemovingFairy(bool? blocksFairy)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            LockedDoorsBlockFairy = blocksFairy,
            RemoveMagicKey = true,
            KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE,
            BlockingRoomsInAnyPalace = true,
        };
        var roundTrip = new RandomizerConfiguration(config.SerializeFlags());
        Assert.IsFalse(roundTrip.blockingRoomsInAnyPalaceIncluded());
        var props = roundTrip.Export(new Random(42));
        Assert.IsFalse(props.BlockersAnywhere);
        Assert.IsFalse(props.RemoveItems.Contains(Collectable.FAIRY_SPELL));
        Assert.IsTrue(props.RequiresSmallKeyValidation(6));
    }

    /// <summary>Every palace needs the Magic Key in the east, and the Raft to get there is in a palace.</summary>
    private static RandomizerConfiguration RaftLockedInPalace(PalaceStyle style) => new()
    {
        LockedDoorsBlockFairy = true,
        NormalPalaceStyle = style,
        GpStyle = style,
        KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
        ShuffleOverworldItems = false,
        ContinentConnectionType = ContinentConnectionType.NORMAL,
    };

    [TestMethod]
    [DataRow(PalaceStyle.VANILLA, false)]
    [DataRow(PalaceStyle.RANDOM_WALK, true)]
    public void RaftLockedInPalaceIsRefused(PalaceStyle style, bool keyLogicHelps)
    {
        var config = RaftLockedInPalace(style);
        var error = Assert.ThrowsExactly<UserFacingException>(config.CheckForFlagConflicts);
        Assert.AreEqual(keyLogicHelps, error.Message.Contains("Keys Per Palace"));

        // Key Logic is ignored when every palace is Vanilla.
        config.KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE;
        if (keyLogicHelps) { config.CheckForFlagConflicts(); }
        else { Assert.ThrowsExactly<UserFacingException>(config.CheckForFlagConflicts); }
    }

    [TestMethod]
    public void MixesThatCanBuildAreAllowed()
    {
        Action<RandomizerConfiguration>[] fixes = [
            c => c.LockedDoorsBlockFairy = false,
            c => c.LockedDoorsBlockFairy = null,
            c => c.ShuffleOverworldItems = true,
            c => c.ShuffleOverworldItems = null,
            c => c.ContinentConnectionType = ContinentConnectionType.TRANSPORTATION_SHUFFLE,
            c => c.ContinentConnectionType = ContinentConnectionType.ANYTHING_GOES,
            c => c.StartWithRaft = true,
            c => c.StartWithMagicKey = true,
            c => c.StartingLocation = StartingLocation.REGULAR_PALACE,
            c => c.StartingLocation = StartingLocation.GREAT_PALACE,
            c => c.StartingLocation = StartingLocation.RANDOM,
            c => c.ShuffleStartingItems = true,
        ];
        foreach (var fix in fixes)
        {
            var config = RaftLockedInPalace(PalaceStyle.VANILLA);
            fix(config);
            config.CheckForFlagConflicts();
        }
    }
}
