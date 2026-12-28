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

    /// <summary>
    /// Key logic skips Vanilla palaces, so without the Magic Key only Fairy opens them.
    /// The mix is refused when it is picked by hand, and Random options never roll it.
    /// </summary>
    [TestMethod]
    [DataRow(PalaceStyle.VANILLA, true)]
    [DataRow(PalaceStyle.VANILLA, null)]
    [DataRow(PalaceStyle.VANILLA, false)]
    [DataRow(PalaceStyle.RANDOM_PER_PALACE, true)]
    [DataRow(PalaceStyle.RANDOM_PER_PALACE, null)]
    [DataRow(PalaceStyle.RANDOM_ALL, true)]
    [DataRow(PalaceStyle.RANDOM_UNIQUE, true)]
    public void VanillaPalacesNeedFairyOrMagicKey(PalaceStyle style, bool? blocksFairy)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            LockedDoorsBlockFairy = blocksFairy,
            RemoveMagicKey = true,
            NormalPalaceStyle = style,
            RandomStylesAllowVanilla = true,
            GpStyle = PalaceStyle.RECONSTRUCTED,
            KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE,
        };
        if (style == PalaceStyle.VANILLA && blocksFairy == true)
        {
            Assert.ThrowsExactly<UserFacingException>(config.CheckForFlagConflicts);
            return;
        }
        config.CheckForFlagConflicts();
        var rolls = Enumerable.Range(0, 100).Select(seed => config.Export(new Random(seed)))
            .Select(props => (props.LockedDoorsBlockFairy, Vanilla: props.PalaceStyles.Take(6).Contains(PalaceStyle.VANILLA))).ToList();
        Assert.IsFalse(rolls.Any(roll => roll.LockedDoorsBlockFairy && roll.Vanilla));
        // Only the Random option gives way.
        if (blocksFairy == true) { Assert.IsTrue(rolls.All(roll => roll.LockedDoorsBlockFairy)); }
        else { Assert.IsTrue(rolls.Any(roll => roll.Vanilla)); }
        if (blocksFairy == null && style != PalaceStyle.VANILLA) { Assert.IsTrue(rolls.Any(roll => roll.LockedDoorsBlockFairy)); }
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
    [DataRow(PalaceStyle.VANILLA, PalaceStyle.VANILLA, false)]
    [DataRow(PalaceStyle.VANILLA, PalaceStyle.RANDOM_WALK, false)]
    [DataRow(PalaceStyle.RANDOM_WALK, PalaceStyle.RANDOM_WALK, true)]
    public void RaftLockedInPalaceIsRefused(PalaceStyle style, PalaceStyle gpStyle, bool keyLogicHelps)
    {
        var config = RaftLockedInPalace(style);
        config.GpStyle = gpStyle;
        var error = Assert.ThrowsExactly<UserFacingException>(config.CheckForFlagConflicts);
        Assert.AreEqual(keyLogicHelps, error.Message.Contains("Keys Per Palace"));

        // Key Logic is ignored in Vanilla palaces.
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
