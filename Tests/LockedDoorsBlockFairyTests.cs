using CrossPlatformUI.Presets;
using Desktop.Common;
using Z2Randomizer.RandomizerCore;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class LockedDoorsBlockFairyTests
{
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task RaftInPalaceWithLockedDoorsBlockFairy()
    {
        var config = new RandomizerConfiguration("AAABvvyhAKChiAAAACRAAqByQ#AAAAAAAAAAAAABRh") { Seed = "615951333" };
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), TestRoomFiles.LoadBundledWithBaseRom(), null);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        var result = await hyrule.Randomize(VanillaRomTestInputs.ReadBaseRom(), config, _ => Task.CompletedTask, timeout.Token);
        Assert.IsTrue(result.success);
        Assert.AreEqual(KeyLogicOption.FAIRY_OR_MAGICKEY, hyrule.Props.KeyLogic);

        var inventory = new HashSet<RequirementType>(RequirementTypeExtensions.UpToXContainers(4)) { RequirementType.JUMP };
        var p2 = hyrule.palaces.Single(p => p.Number == 2);
        var p3 = hyrule.palaces.Single(p => p.Number == 3);
        Assert.Contains(Collectable.GLOVE, p2.GetGettableItems(hyrule.Props, inventory, false));
        inventory.UnionWith([RequirementType.GLOVE, RequirementType.DOWNSTAB]);
        Assert.Contains(Collectable.RAFT, p3.GetGettableItems(hyrule.Props, inventory, false));
    }

    [TestMethod]
    [DataRow(PalaceStyle.VANILLA, true, true)]
    [DataRow(PalaceStyle.VANILLA, false, false)]
    [DataRow(PalaceStyle.RANDOM_WALK, true, false)]
    public void SharedKeysUseVanillaSmallKeysWhenFairyIsBlocked(PalaceStyle style, bool blocksFairy, bool validate)
    {
        var config = new RandomizerConfiguration
        {
            LockedDoorsBlockFairy = blocksFairy,
            NormalPalaceStyle = style,
            GpStyle = style,
            KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
            ShuffleOverworldItems = true,
            ContinentConnectionType = ContinentConnectionType.NORMAL,
        };
        var props = config.Export(new Random(42));
        for (int number = 1; number <= 5; number++)
            Assert.AreEqual(validate, props.RequiresSmallKeyValidation(number));
        Assert.IsFalse(props.RequiresSmallKeyValidation(6));
        Assert.IsFalse(props.RequiresSmallKeyValidation(7));
    }

    [TestMethod]
    [DataRow(PalaceStyle.SHUFFLED, StartingLocation.NORTH_PALACE)]
    [DataRow(PalaceStyle.RANDOM_WALK, StartingLocation.NORTH_PALACE)]
    [DataRow(PalaceStyle.VANILLA_WEIGHTED, StartingLocation.REGULAR_PALACE)]
    [DataRow(PalaceStyle.SHUFFLED, StartingLocation.GREAT_PALACE)]
    [DataRow(PalaceStyle.SHUFFLED, StartingLocation.RANDOM)]
    public void RaftLockedBehindMagicKeyIsRefused(PalaceStyle style, StartingLocation start)
    {
        var config = RaftLockedInPalace();
        config.NormalPalaceStyle = style;
        config.StartingLocation = start;
        var error = Assert.ThrowsExactly<UserFacingException>(config.CheckForFlagConflicts);
        StringAssert.Contains(error.Message, "Raft");
        StringAssert.Contains(error.Message, "Magic Key");
        Assert.ThrowsExactly<UserFacingException>(() => config.Export(new Random(42)));
    }

    [TestMethod]
    [DataRow(1, false, false, 1, false)]
    [DataRow(3, false, false, 1, true)]
    [DataRow(1, true, false, 1, true)]
    [DataRow(1, true, false, 0, false)]
    [DataRow(4, true, false, 1, false)]
    [DataRow(4, true, true, 1, true)]
    [DataRow(6, true, true, 1, false)]
    public void MixedStylesNeedAWesternPalaceThatCanHoldTheRaft(
        int vanillaPalace, bool shuffleItems, bool swapContinents, int itemRooms, bool expected)
    {
        var styles = Enumerable.Repeat(PalaceStyle.SHUFFLED, 7).ToArray();
        styles[vanillaPalace - 1] = PalaceStyle.VANILLA;
        int[] counts = [1, 1, 1, 1, 1, 1, 0];
        counts[vanillaPalace - 1] = itemRooms;
        var props = new RandomizerProperties
        {
            KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
            LockedDoorsBlockFairy = true,
            PalaceStyles = styles,
            PalaceItemRoomCounts = counts,
            ShufflePalaceItems = shuffleItems,
            PalacesCanSwapContinent = swapContinents,
        };
        Assert.AreEqual(expected, props.HasWesternPalaceSlotForRaft());
    }

    [TestMethod]
    public void MixedPoolsAllowTheRaftOutsidePalacesWhenThereAreNoPalaceItems()
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            NormalPalaceStyle = PalaceStyle.RANDOM_WALK,
            PalaceItemRoomCount = PalaceItemRoomCount.ZERO,
            KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
            LockedDoorsBlockFairy = true,
            ContinentConnectionType = ContinentConnectionType.NORMAL,
            // Free three more overworld slots for the displaced palace items.
            StartWithCandle = true,
            StartWithGlove = true,
            StartWithBoots = true,
        };
        config.CheckForFlagConflicts();
        var props = config.Export(new Random(42));
        Assert.IsTrue(props.MixOverworldPalaceItems);
        Assert.IsFalse(props.StartRaft);
        Assert.IsFalse(props.StartKey);
        Assert.AreEqual(0, props.PalaceItemRoomCounts.Sum());
    }

    private static RandomizerConfiguration RaftLockedInPalace() => new()
    {
        LockedDoorsBlockFairy = true,
        NormalPalaceStyle = PalaceStyle.SHUFFLED,
        KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
        ShuffleOverworldItems = false,
        ContinentConnectionType = ContinentConnectionType.NORMAL,
    };

    [TestMethod]
    public void FlagsThatCanBreakTheRaftDependencyAreAllowed()
    {
        Action<RandomizerConfiguration>[] fixes = [
            c => c.NormalPalaceStyle = PalaceStyle.VANILLA,
            c => c.KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE,
            c => c.LockedDoorsBlockFairy = false,
            c => c.LockedDoorsBlockFairy = null,
            c => c.ShuffleOverworldItems = true,
            c => c.ShuffleOverworldItems = null,
            c => c.ContinentConnectionType = ContinentConnectionType.TRANSPORTATION_SHUFFLE,
            c => c.ContinentConnectionType = ContinentConnectionType.ANYTHING_GOES,
            c => c.StartWithRaft = true,
            c => c.StartWithMagicKey = true,
            c => c.ShuffleStartingItems = true,
        ];
        foreach (var fix in fixes)
        {
            var config = RaftLockedInPalace();
            fix(config);
            config.CheckForFlagConflicts();
        }
    }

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
        var error = Assert.Throws<UserFacingException>(config.CheckForFlagConflicts);
        Assert.AreEqual(style == PalaceStyle.VANILLA, error.Message.Contains("other than Vanilla"));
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
}
