using CrossPlatformUI.Presets;
using Desktop.Common;
using FluentAssertions;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Enemy;
using Z2Randomizer.RandomizerCore.Overworld;
using Z2Randomizer.RandomizerCore.Sidescroll;
using Z2Randomizer.RandomizerCore.Sidescroll.Palace;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using Random = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class PalaceTests
{
    [TestMethod]
    [DataRow(false, true)]
    [DataRow(null, true)]
    [DataRow(true, false)]
    [DataRow(true, null)]
    public void GreatPalaceStartRequiresBothShuffleOptionsEnabled(bool? swapContinents, bool? shuffleGP)
    {
        var config = new RandomizerConfiguration
        {
            StartingLocation = StartingLocation.GREAT_PALACE,
            PalacesCanSwapContinents = swapContinents,
            ShuffleGP = shuffleGP,
        };

        config.Invoking(c => c.CheckForFlagConflicts()).Should().Throw<UserFacingException>()
            .WithMessage("*Starting at Great Palace*");
        config.Invoking(c => c.Export(new Random(42))).Should().Throw<UserFacingException>()
            .WithMessage("*Starting at Great Palace*");
    }

    [TestMethod]
    public void GreatPalaceStartAllowsGuaranteedWesternPlacement()
    {
        var config = new RandomizerConfiguration
        {
            StartingLocation = StartingLocation.GREAT_PALACE,
            PalacesCanSwapContinents = true,
            ShuffleGP = true,
        };

        config.Invoking(c => c.CheckForFlagConflicts()).Should().NotThrow();
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void PalaceSwapKeepsRevealRequirementsAtTheLocation(bool startAtGreatPalace)
    {
        var west = new Location(LocationID.WEST_PALACE1, 62, 32, 0, Continent.WEST)
        {
            Palace = new Palace(6, false),
            AccessRequirements = new([RequirementType.FLUTE])
        };
        var east = new Location(LocationID.EAST_GREAT_PALACE, 82, 37, 0, Continent.EAST)
        {
            Palace = new Palace(7, false)
        };
        var revealRule = west.AccessRequirements;

        // A maximum roll leaves the regular shuffle unchanged, so only the
        // forced Great Palace swap can move Palace 6 in the second case.
        IRandom rng = startAtGreatPalace ? new MockRandomMaxRoll() : new MockRandomMinRoll();
        Hyrule.ShufflePalaceLocations([west, east], startAtGreatPalace, rng);

        west.Palace!.Number.Should().Be(7);
        west.AccessRequirements.Should().BeSameAs(revealRule);
        east.Palace!.Number.Should().Be(6);
        east.AccessRequirements.Should().BeSameAs(Requirements.NONE);
        var props = new RandomizerProperties { KeyLogic = KeyLogicOption.KEYS_PER_PALACE_SOLVABLE, BlockersAnywhere = false };
        west.Palace.MeetsKeyRequirements(props, []).Should().BeTrue();
        east.Palace.MeetsKeyRequirements(props, []).Should().BeFalse();
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow("1", null, DisplayName = "Vanilla Palace 4 with Keys Per Palace")]
    [DataRow("288781113", "AAABvvyhAKChiAAAACRJACRA7H+AAAAAAAAAAAAAAVJA", DisplayName = "Vanilla Shuffled with fixed palace items")]
    public async Task KeysPerPalaceSeedFinishes(string seed, string? flags)
    {
        var config = flags != null ? new RandomizerConfiguration(flags) : new RandomizerConfiguration
        {
            NormalPalaceStyle = PalaceStyle.VANILLA,
            GpStyle = PalaceStyle.RECONSTRUCTED,
            RoomPoolOption = RoomPoolOption.V5_0,
            PalaceItemRoomCount = PalaceItemRoomCount.ONE,
            ShufflePalaceItems = false,
            ShufflePalaceEnemies = true,
        };
        config.Seed = seed;
        var hyrule = new Hyrule((options, debug) => new DesktopJsEngine(options, debug), TestRoomFiles.LoadBundledWithBaseRom(), null);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var result = await hyrule.Randomize(VanillaRomTestInputs.ReadBaseRom(), config, _ => Task.CompletedTask, timeout.Token);
        result.success.Should().BeTrue($"seed {seed} should finish");
    }

    private static async Task<(Palace Palace, RandomizerProperties Props)> CreateVanillaPalace(int number)
    {
        var config = new RandomizerConfiguration
        {
            NormalPalaceStyle = PalaceStyle.VANILLA,
            GpStyle = PalaceStyle.RECONSTRUCTED,
            PalaceItemRoomCount = PalaceItemRoomCount.ONE,
            RandomizeBossItemDrop = false,
        };
        var r = new Random(1);
        var props = config.Export(r);
        var pool = new VanillaRoomPool(TestRoomFiles.LoadBundledWithBaseRom(), number, props);
        var generator = new VanillaPalaceGenerator();
        var palace = await generator.GeneratePalace(props, pool, r, Palaces.VANILLA_LENGTHS[number - 1], number, 0);
        return (palace, props);
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(1, new int[] { 1, 2, 3 })]
    [DataRow(2, new int[] { 17, 23, 28, 30 })]
    [DataRow(3, new int[] { 4, 6, 7, 10 })]
    [DataRow(4, new int[] { 16, 17, 22, 25, 32, 35 })]
    [DataRow(5, new int[] { 37, 43, 50, 52, 54 })]
    public async Task VanillaPalaceIsKeySolvable(int number, int[] keyMaps)
    {
        var (palace, props) = await CreateVanillaPalace(number);
        var original = palace.AllRooms.Select(room => new Room(room)).ToList();
        HashSet<RequirementType> inventory = number switch
        {
            1 => [],
            2 => [RequirementType.GLOVE, RequirementType.JUMP],
            3 => [RequirementType.GLOVE, RequirementType.DOWNSTAB],
            4 => [RequirementType.GLOVE, RequirementType.JUMP, RequirementType.UPSTAB,
                RequirementType.DOWNSTAB, RequirementType.FAIRY, RequirementType.REFLECT],
            5 => [RequirementType.JUMP, RequirementType.FAIRY],
            _ => throw new ArgumentOutOfRangeException(nameof(number))
        };
        inventory.UnionWith(RequirementTypeExtensions.UpToXContainers(4));

        // Count each physical pickup once even when the map has two segments (P5 M50).
        var maps = palace.AllRooms.Where(room => room.Enabled).ToList();
        maps.SelectMany(room => Enumerable.Repeat((int)room.Map, room.CountSmallKeys()))
            .Should().BeEquivalentTo(keyMaps);
        maps.Sum(room => room.LockedDoors()).Should().Be(keyMaps.Length + 1);

        palace.SolveKeyLogic(inventory, bossesDropKeys: true, startingKeys: 0, createKeys: false, r: null)
            .Should().BeTrue("the player should be able to open every door regardless of which one they open first");
        palace.SolveKeyLogic(inventory, false, 0, false, null).Should().BeFalse("the last door needs the boss drop");

        foreach (int map in keyMaps)
        {
            var room = maps.Single(room => room.Map == map);
            var key = new SideviewEditable<PalaceObject>(room.SideView).Commands
                .Single(cmd => cmd.IsItem(Collectable.KEY) && room.GetItemBit(cmd.Page));
            room.SetItemBit(key.Page, false);
            palace.SolveKeyLogic(inventory, true, 0, false, null).Should().BeFalse($"the key in map {map} is required");
            room.SetItemBit(key.Page, true);
        }

        var vanillaItems = palace.GetVanillaCollectables(1);
        palace.SetCollectables(vanillaItems);
        if (number == 2) inventory.Remove(RequirementType.GLOVE);
        palace.GetGettableItems(props, inventory, false).Should().Equal(vanillaItems);

        props.RequiresSmallKeyValidation(number).Should().BeTrue();
        new VanillaPalaceGenerator().AddKeysForKeyLogic(props, palace, true, new Random(1)).Should().BeTrue();
        for (int i = 0; i < original.Count; i++)
        {
            palace.AllRooms[i].SideView.Should().Equal(original[i].SideView);
            palace.AllRooms[i].ItemPresenceBits.Should().Equal(original[i].ItemPresenceBits);
        }
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task VanillaPalaceFourNeedsTheKeyBeforeTheDoor()
    {
        var (palace, _) = await CreateVanillaPalace(4);
        var inventory = RequirementTypeExtensions.ALL.Except([RequirementType.KEY, RequirementType.MAGIC_KEY]).ToList();
        var keyRoom = palace.AllRooms.Single(room => room.Map == 17);
        keyRoom.KeysBeforeDoor(inventory, true, Direction.EAST).Should().Be(1);
        keyRoom.KeysBeforeDoor(inventory, true, Direction.WEST).Should().Be(0);
        keyRoom.KeysBeforeDoor(inventory, true, Direction.SOUTH).Should().Be(0);
        var mirrored = keyRoom.Mirror<PalaceObject, EnemiesPalace125>();
        mirrored.KeysBeforeDoor(inventory, true, Direction.WEST).Should().Be(1);
        mirrored.KeysBeforeDoor(inventory, true, Direction.EAST).Should().Be(0);

        foreach (var missing in new[] { RequirementType.GLOVE, RequirementType.JUMP, RequirementType.UPSTAB })
        {
            palace.SolveKeyLogic(inventory.Except([missing]).ToList(), true, 0, false, null)
                .Should().BeFalse($"the key in room 17 requires {missing}");
        }
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(3, 8, Direction.WEST, Direction.SOUTH)]
    [DataRow(4, 18, Direction.NORTH, Direction.EAST)]
    [DataRow(4, 21, Direction.NORTH, Direction.EAST)]
    [DataRow(5, 47, Direction.EAST, Direction.SOUTH)]
    [DataRow(6, 40, Direction.NORTH, Direction.WEST)]
    [DataRow(6, 52, Direction.WEST, Direction.SOUTH)]
    public async Task VanillaJunctionHasAFreeRoute(int number, int map, Direction entry, Direction freeExit)
    {
        var (palace, _) = await CreateVanillaPalace(number);
        var room = palace.AllRooms.Single(room => room.Map == map);
        room.LockedDoors().Should().Be(1);
        var free = room.FreeExitsInLockedDoorRoom(entry, []).Select(exit => exit.Left);
        free.Should().Contain(room.Exits().Single(exit => exit.ExitTo == freeExit).Neighbor);
        free.Should().NotContain(number is 3 or 6 ? room.Right : room.Left);
    }

    private static readonly (PalaceLengthOption Option, bool VanillaPool, int[] Min, int[] Max)[] EXPECTED_LENGTHS = [
        (PalaceLengthOption.SHORT, true,   [11, 16, 10, 19, 23, 20, 31], [11, 16, 12, 19, 23, 20, 36]),
        (PalaceLengthOption.MEDIUM, true,  [11, 16, 10, 19, 23, 20, 33], [13, 17, 13, 19, 23, 20, 44]),
        (PalaceLengthOption.FULL, true,    [14, 21, 15, 21, 28, 27, 55], [14, 21, 15, 21, 28, 27, 55]),
        (PalaceLengthOption.RANDOM, true,  [11, 16, 10, 19, 23, 20, 31], [14, 21, 15, 21, 28, 27, 55]),
        (PalaceLengthOption.SHORT, false,  [9, 10, 9, 10, 12, 12, 28],   [11, 14, 12, 14, 16, 16, 36]),
        (PalaceLengthOption.MEDIUM, false, [10, 13, 10, 13, 16, 15, 33], [13, 17, 13, 17, 21, 20, 44]),
        (PalaceLengthOption.FULL, false,   [12, 18, 13, 18, 24, 23, 47], [16, 24, 17, 24, 23, 22, 61]),
        (PalaceLengthOption.RANDOM, false, [7, 10, 8, 10, 14, 14, 28],   [16, 24, 17, 24, 23, 22, 61]),
    ];

    [TestMethod]
    public void RollPalaceLengths_AllLowSeed_MatchesExpected()
    {
        foreach ((PalaceLengthOption option, bool vanillaPool, int[] min, _) in EXPECTED_LENGTHS)
        {
            int[] sizes = Palaces.RollPalaceLengths(
                BuildConfig(option), BuildProps(vanillaPool), new MockRandomMinRoll());

            sizes.Should().Equal(min, $"{option} pool={vanillaPool}");
        }
    }

    [TestMethod]
    public void RollPalaceLengths_AllHighSeed_MatchesExpected()
    {
        foreach ((PalaceLengthOption option, bool vanillaPool, _, int[] max) in EXPECTED_LENGTHS)
        {
            int[] sizes = Palaces.RollPalaceLengths(
                BuildConfig(option), BuildProps(vanillaPool), new MockRandomMaxRoll());

            sizes.Should().Equal(max, $"{option} pool={vanillaPool}");
        }
    }

    [TestMethod]
    public void ShortMirrorPalaceDoesNotGetExtraItemsWhenFillingSeparatePools()
    {
        var config = new RandomizerConfiguration("AAABvvyhAKChiAAAACRzJCEAoAg!AABCAARAAAAAAAECA");
        var r = new Random(MD5Hash.ComputeHashInt("200604334"u8.ToArray()));
        var props = config.Export(r, includeDifficulty: !config.ShareSeedAcrossDifficulty);

        // Filling the six palace slots used to put three items in nine-room Palace 3.
        props.PalaceStyles[2].Should().Be(PalaceStyle.MIRROR);
        props.PalaceLengths[2].Should().Be(9);
        props.PalaceItemRoomCounts[2].Should().BeLessThanOrEqualTo(1);
        props.PalaceItemRoomCounts.Sum().Should().Be(6);
    }

    [TestMethod]
    [DataRow(10, 1)]
    [DataRow(15, 1)]
    [DataRow(16, 2)]
    [DataRow(25, 2)]
    [DataRow(26, 3)]
    public void ExtraItemRoomsRespectPalaceLength(int length, int maximum)
    {
        var config = new RandomizerConfiguration { PalaceItemRoomCount = PalaceItemRoomCount.RANDOM_INCLUDE_ZERO };
        var props = new RandomizerProperties
        {
            PalaceStyles = Enumerable.Repeat(PalaceStyle.SEQUENTIAL, 7).ToArray(),
            PalaceLengths = [length, length, length, length, length, length, 40],
            ShufflePalaceItems = true,
            MixOverworldPalaceItems = false,
        };

        // This roll fills Palace 6 to its limit, then tries to add another item there.
        config.AssignPalaceItemCounts(props, new Random(23));

        props.PalaceItemRoomCounts.Sum().Should().Be(6);
        props.PalaceItemRoomCounts.Max().Should().Be(maximum);
    }

    /// Shuffle Small Items leaves the keys of Vanilla palaces alone, and the spoiler gives their number of rooms.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    public async Task VanillaPalacesKeepTheirKeys()
    {
        async Task<Hyrule> Generate(bool shuffle) => (await VanillaRomTestInputs.Generate(new RandomizerConfiguration
        {
            Seed = "1", NormalPalaceStyle = PalaceStyle.VANILLA, GpStyle = PalaceStyle.VANILLA, ShuffleSmallItems = shuffle,
        })).Hyrule;
        static int[] Keys(Hyrule hyrule) => [.. hyrule.palaces.Take(6).Select(palace => palace.AllRooms.Sum(room => room.CountSmallKeys()))];

        var shuffled = await Generate(true);

        Keys(shuffled).Should().Equal(Keys(await Generate(false)));
        var rooms = shuffled.GenerateSpoiler().Split('\n').Where(line => line.StartsWith("Rooms: ")).Select(line => int.Parse(line[7..]));
        rooms.Should().Equal(14, 21, 15, 21, 28, 27, 55);
    }

    /// This used to loop forever.
    [TestMethod]
    [Timeout(10000, CooperativeCancellation = false)]
    public void UnmixedItemsGetAPlaceWithZeroItemRooms()
    {
        var config = new RandomizerConfiguration { PalaceItemRoomCount = PalaceItemRoomCount.ZERO };
        var props = new RandomizerProperties
        {
            PalaceStyles = Enumerable.Repeat(PalaceStyle.SEQUENTIAL, 7).ToArray(),
            PalaceLengths = [10, 10, 10, 10, 10, 10, 40],
            ShufflePalaceItems = true,
            MixOverworldPalaceItems = false,
        };

        config.AssignPalaceItemCounts(props, new Random(1));

        props.PalaceItemRoomCounts.Should().Equal(1, 1, 1, 1, 1, 1, 0);
    }

    [TestMethod]
    public void DropZoneWithoutAnUpExitIsNotConnectedUpwards()
    {
        var dropZone = new Room { IsDropZone = true };
        var drop = new Room { HasDrop = true };
        dropZone.SetConnections([0xFC, 0xFC, 0xFC, 0xFC]);
        drop.SetConnections([0xFC, 0x00, 0xFC, 0xFC]);

        dropZone.FitsWithUp(drop).Should().Be(1);
        dropZone.ConnectRandomly(drop, new Random(0)).Should().BeFalse();
        dropZone.Up.Should().BeNull();
        drop.ConnectRandomly(dropZone, new Random(0)).Should().BeTrue();
        drop.Down.Should().BeSameAs(dropZone);
    }

    /// Shortening can end below the length rolled, and the spoiler lists the rooms in the ROM. Map numbers count up from the entrance.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [Timeout(120000)]
    public async Task ShortVanillaRoomCountsMatchTheRom()
    {
        var rooms = new PalaceRooms(TestRoomFiles.ReadBundledJson(), false, new VanillaRoomData(VanillaRomTestInputs.ReadBaseRom()));
        var config = new RandomizerConfiguration
        {
            NormalPalaceStyle = PalaceStyle.VANILLA,
            GpStyle = PalaceStyle.VANILLA,
            NormalPalaceLength = PalaceLengthOption.SHORT,
            GpLength = PalaceLengthOption.SHORT,
        };
        for (int seed = 1; seed <= 40; seed++)
        {
            var props = config.Export(new Random(seed), includeDifficulty: false);
            var palaces = await new Palaces().CreatePalaces(new Random(seed), props, rooms, null, false, CancellationToken.None);
            palaces.Select(palace => palace.RoomCount).Should().Equal(palaces.Select(palace => palace.AllRooms.Max(room => room.Map) - palace.Entrance!.Map + 1), $"seed {seed}");
        }
    }

    /// These seeds used to loop forever.
    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [Timeout(120000)]
    [DataRow(PalaceStyle.VANILLA, PalaceItemRoomCount.ONE, false, "1", DisplayName = "Vanilla palace 4 starts with locked doors")]
    [DataRow(PalaceStyle.RECONSTRUCTED, PalaceItemRoomCount.RANDOM_INCLUDE_ZERO, true, "4", DisplayName = "No item room in palaces 1 to 3")]
    public async Task SeedFinishes(PalaceStyle style, PalaceItemRoomCount itemRooms, bool shuffleItems, string seed)
    {
        await VanillaRomTestInputs.Generate(new RandomizerConfiguration
        {
            NormalPalaceStyle = style,
            GpStyle = PalaceStyle.RECONSTRUCTED,
            RoomPoolOption = RoomPoolOption.V5_0,
            PalaceItemRoomCount = itemRooms,
            ShufflePalaceItems = shuffleItems,
            ShufflePalaceEnemies = true,
            Seed = seed,
        });
    }

    [TestMethod]
    [DataRow(PalaceItemRoomCount.ZERO, 8)]
    [DataRow(PalaceItemRoomCount.ONE, 8)]
    [DataRow(PalaceItemRoomCount.TWO, 10)]
    public async Task ShortestMirrorPalaceFitsItsItemRooms(PalaceItemRoomCount itemRooms, int expectedLength)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            NormalPalaceStyle = PalaceStyle.MIRROR,
            NormalPalaceLength = PalaceLengthOption.RANDOM,
            PalaceItemRoomCount = itemRooms,
            BossRoomsExitType = BossRoomsExitType.OVERWORLD,
            RoomPoolOption = RoomPoolOption.V5_0,
        };
        if (itemRooms == PalaceItemRoomCount.ZERO)
        {
            // Standard has only three spare overworld slots for the six displaced palace items.
            config.StartWithCandle = config.StartWithGlove = config.StartWithRaft = true;
        }
        var r = new Random(1);
        var props = config.Export(r);
        using (props.AllowRewrites())
        {
            props.PalaceLengths = Palaces.RollPalaceLengths(config, props, new MockRandomMinRoll());
        }
        props.PalaceLengths[0].Should().Be(expectedLength);
        var pool = new RoomPool(TestRoomFiles.LoadBundledWithBaseRom(), 1, props, RoomPoolConfigs.Get(RoomPoolOption.V5_0));

        for (int attempt = 0; attempt < 1000; attempt++)
        {
            var palace = await new MirrorPalaceGenerator().GeneratePalace(props, pool, r, props.PalaceLengths[0], 1, attempt);
            if (palace.IsValid)
            {
                palace.ItemRooms.Should().HaveCount((int)itemRooms);
                return;
            }
        }
        Assert.Fail($"No valid palace with {props.PalaceLengths[0]} rooms");
    }

    [TestMethod]
    [DataRow(1, false, RoomPoolOption.V5_0, 8)]
    [DataRow(2, false, RoomPoolOption.V5_0, 10)]
    [DataRow(3, false, RoomPoolOption.V5_0, 10)]
    [DataRow(1, true, RoomPoolOption.V5_0, 8)]
    [DataRow(1, true, RoomPoolOption.VANILLA, 12)] // the vanilla pool has the fewest rooms
    [DataRow(2, true, RoomPoolOption.VANILLA, 10)]
    [DataRow(3, true, RoomPoolOption.VANILLA, 10)]
    public async Task ShortestMirrorPalaceFitsGuardianRooms(int itemRooms, bool itemGuardian, RoomPoolOption roomPool, int shortest)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            NormalPalaceStyle = PalaceStyle.MIRROR,
            NormalPalaceLength = PalaceLengthOption.RANDOM, // rolls the shortest palaces
            BossRoomsExitType = BossRoomsExitType.OVERWORLD,
            RoomPoolOption = roomPool,
            ItemGuardian = itemGuardian,
            PalaceItemRoomCount = itemRooms == 1 ? PalaceItemRoomCount.ONE : PalaceItemRoomCount.TWO,
        };
        var r = new Random(1);
        var props = config.Export(r);
        using var rewrites = props.AllowRewrites();
        props.PalaceLengths = Palaces.RollPalaceLengths(config, props, new MockRandomMinRoll());
        Assert.AreEqual(shortest, props.PalaceLengths[0]);
        props.PalaceItemRoomCounts = [itemRooms, itemRooms, itemRooms, itemRooms, itemRooms, itemRooms, 0];
        var pool = new RoomPool(TestRoomFiles.LoadBundledWithBaseRom(), 1, props, RoomPoolConfigs.Get(config.RoomPoolOption));

        for (int attempt = 0; attempt < 1000; attempt++)
        {
            var palace = await new MirrorPalaceGenerator().GeneratePalace(props, pool, r, props.PalaceLengths[0], 1, attempt);
            if (palace.IsValid)
            {
                // Under 16 rooms, only a palace with one item room has a guardian.
                Assert.AreEqual(itemGuardian && itemRooms == 1, palace.ItemRooms.All(GuardianDoors.IsGuardianRoom));
                return;
            }
        }
        Assert.Fail($"No valid palace with {props.PalaceLengths[0]} rooms");
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public async Task ShortestTowerPalaceFitsTwoItemRooms(bool itemGuardian, bool bossGuardian)
    {
        var config = new RandomizerConfiguration
        {
            NormalPalaceStyle = PalaceStyle.TOWER,
            GpStyle = PalaceStyle.VANILLA,
            NormalPalaceLength = PalaceLengthOption.RANDOM,
            RoomPoolOption = RoomPoolOption.V5_0,
            ShufflePalaceItems = true,
            PalaceItemRoomCount = PalaceItemRoomCount.TWO,
            ItemGuardian = itemGuardian,
            BossGuardian = bossGuardian,
        };
        var r = new Random(1);
        var props = config.Export(r);
        using (props.AllowRewrites())
        {
            props.PalaceLengths = [Palaces.RollPalaceLengths(config, props, new MockRandomMinRoll())[0], .. props.PalaceLengths.Skip(1)];
        }

        var palaces = await new Palaces().CreatePalaces(r, props, TestRoomFiles.LoadBundledWithBaseRom(), null, false, CancellationToken.None);

        Assert.AreEqual(2, palaces[0].ItemRooms.Count);
    }

    /// More Palace holds in every Mirror palace, also with a pool of vanilla rooms.
    [TestMethod]
    [Timeout(120000)]
    [DataRow(PalaceLengthOption.FULL, false, PalaceItemRoomCount.ONE, RoomPoolOption.USE_CHECKBOXES, true)]
    [DataRow(PalaceLengthOption.FULL, true, PalaceItemRoomCount.ONE, RoomPoolOption.USE_CHECKBOXES, true)]
    [DataRow(PalaceLengthOption.SHORT, false, PalaceItemRoomCount.ZERO, RoomPoolOption.USE_CHECKBOXES, true)]
    [DataRow(PalaceLengthOption.FULL, false, PalaceItemRoomCount.ONE, RoomPoolOption.V5_0, false, DisplayName = "A fixed pool with newer rooms")]
    [DataRow(PalaceLengthOption.SHORT, false, PalaceItemRoomCount.ONE, RoomPoolOption.USE_CHECKBOXES, false)]
    [DataRow(PalaceLengthOption.SHORT, false, PalaceItemRoomCount.ONE, RoomPoolOption.VANILLA, true)]
    public async Task MirrorPalacesContinuePastTheBoss(
        PalaceLengthOption length, bool itemGuardian, PalaceItemRoomCount itemRooms, RoomPoolOption pool, bool v5Checkbox)
    {
        var (hyrule, _) = await VanillaRomTestInputs.Generate(new RandomizerConfiguration
        {
            Seed = "1", NormalPalaceStyle = PalaceStyle.MIRROR, GpStyle = PalaceStyle.RECONSTRUCTED, NormalPalaceLength = length,
            RoomPoolOption = pool, IncludeVanillaRooms = !v5Checkbox, Includev5_0Rooms = v5Checkbox,
            ItemGuardian = itemGuardian, PalaceItemRoomCount = itemRooms, BossRoomsExitType = BossRoomsExitType.PALACE,
            ShufflePalaceItems = true, ShuffleOverworldItems = true, MixOverworldAndPalaceItems = true,
            StartWithCandle = true, StartWithGlove = true, StartWithRaft = true, StartWithBoots = true,
            StartWithFlute = true, StartWithCross = true, StartWithHammer = true, StartWithMagicKey = true,
        });
        foreach (var palace in hyrule.palaces.Take(6))
        {
            var boss = palace.BossRoom!;
            int exits = new[] { boss.Left, boss.Right, boss.Up, boss.Down }.Count(room => room != null);
            Assert.IsTrue(exits > 1, $"palace {palace.Number}");
        }
    }

    /// Short Mirror palaces with no vanilla rooms still make seeds when the bosses exit to the overworld.
    [TestMethod]
    [DataRow("1", false, true, false, PalaceItemRoomCount.ONE)]
    [DataRow("1", false, true, true, PalaceItemRoomCount.ONE)]
    [DataRow("7", true, false, false, PalaceItemRoomCount.TWO)]
    public async Task ShortMirrorPalacesWorkWithoutVanillaRooms(string seed, bool v4, bool v5, bool expert, PalaceItemRoomCount itemRooms)
    {
        await VanillaRomTestInputs.Generate(new RandomizerConfiguration("AAABvvyhAKChiAAAACRzZECFADhH+AAAAABAAAAAAAARJA")
        {
            Seed = seed, Includev4_0Rooms = v4, Includev5_0Rooms = v5, IncludeExpertRooms = expert, PalaceItemRoomCount = itemRooms,
            BossRoomsExitType = BossRoomsExitType.OVERWORLD,
        });
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(1, false, true, false, PalaceItemRoomCount.ONE)]
    [DataRow(1, false, true, true, PalaceItemRoomCount.ONE)]
    [DataRow(7, true, false, false, PalaceItemRoomCount.TWO)]
    [DataRow(7, false, false, false, PalaceItemRoomCount.TWO)]
    public async Task ShortMirrorPalacesContinuePastTheBoss(int seed, bool v4, bool v5, bool expert, PalaceItemRoomCount itemRooms)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            NormalPalaceStyle = PalaceStyle.MIRROR,
            NormalPalaceLength = PalaceLengthOption.RANDOM,
            PalaceItemRoomCount = itemRooms,
            BossRoomsExitType = BossRoomsExitType.PALACE,
            RoomPoolOption = RoomPoolOption.USE_CHECKBOXES,
            IncludeVanillaRooms = !v4 && !v5,
            Includev4_0Rooms = v4,
            Includev5_0Rooms = v5,
            IncludeExpertRooms = expert,
        };
        var r = new Random(seed);
        var props = config.Export(r);
        using (props.AllowRewrites())
        {
            props.PalaceLengths = Palaces.RollPalaceLengths(config, props, new MockRandomMinRoll());
        }
        var rooms = TestRoomFiles.LoadBundledWithBaseRom();
        for (int number = 1; number <= 6; number++)
        {
            props.BossRoomsExitToPalace[number - 1].Should().BeTrue();
            var pool = new RoomPool(rooms, number, props);
            pool.BossRooms.Should().Contain(room => room.CategorizeExits() == RoomExitType.DEADEND_EXIT_LEFT);
            pool.GetItemRoomsForShape(RoomExitType.HORIZONTAL_PASSTHROUGH).Should().Contain(room => room.LinkedRoomName == null);
            int attempt = 0;
            for (; attempt < 1000; attempt++)
            {
                var palace = await new MirrorPalaceGenerator().GeneratePalace(props, pool, r, props.PalaceLengths[number - 1], number, attempt);
                if (!palace.IsValid) continue;
                palace.ItemRooms.Should().HaveCount((int)itemRooms);
                palace.BossRoom!.HasRightExit.Should().BeTrue();
                break;
            }
            attempt.Should().BeLessThan(1000, $"Palace {number} should fit its item rooms");
        }
    }

    [TestMethod]
    [TestCategory("RequiresVanillaRom")]
    [DataRow(true)]
    [DataRow(false)]
    public void MirrorPoolSupportsThreeDistinctItemRooms(bool preventDuplicates)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            NormalPalaceStyle = PalaceStyle.MIRROR,
            BossRoomsExitType = BossRoomsExitType.PALACE,
            NoDuplicateRoomsByLayout = preventDuplicates,
            NoDuplicateRoomsByEnemies = preventDuplicates,
        };
        var props = config.Export(new Random(1));
        using (props.AllowRewrites())
        {
            props.PalaceLengths = [26, 26, 26, 26, 26, 26, 40];
            props.PalaceItemRoomCounts = [3, 3, 3, 3, 3, 3, 0];
        }
        var rooms = TestRoomFiles.LoadBundledWithBaseRom();
        var spec = RoomPoolSpecDeserializer.FromString("groups_include: [VANILLA, V5_0]\ntags_exclude: [Expert]")!;
        for (int number = 1; number <= 6; number++)
        {
            var pool = new RoomPool(rooms, number, props, spec);
            pool.GetItemRoomsForShape(RoomExitType.HORIZONTAL_PASSTHROUGH)
                .Where(room => room.LinkedRoomName == null).Select(room => room.Name).Distinct().Should().HaveCountGreaterThanOrEqualTo(3);
        }
    }

    /// Remove Thunderbird used to reject every Great Palace of these three styles.
    [TestMethod]
    [DataRow(PalaceStyle.SEQUENTIAL)]
    [DataRow(PalaceStyle.RANDOM_WALK)]
    [DataRow(PalaceStyle.TOWER)]
    public async Task GreatPalaceCanBeBuiltWithoutThunderbird(PalaceStyle style)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            GpStyle = style,
            GpLength = PalaceLengthOption.SHORT,
            RoomPoolOption = RoomPoolOption.V5_0,
            TBirdRequired = false,
            RemoveTBird = true,
        };
        var r = new Random(1);
        var props = config.Export(r);
        using var rewrites = props.AllowRewrites();
        props.PalaceLengths = Palaces.RollPalaceLengths(config, props, new MockRandomMinRoll());
        Assert.IsTrue(props.RemoveTbird);
        var pool = new RoomPool(TestRoomFiles.LoadBundledWithBaseRom(), 7, props, RoomPoolConfigs.Get(config.RoomPoolOption));
        PalaceGenerator generator = style switch
        {
            PalaceStyle.SEQUENTIAL => new SequentialPlacementCoordinatePalaceGenerator(),
            PalaceStyle.RANDOM_WALK => new RandomWalkCoordinatePalaceGenerator(),
            _ => new TowerCoordinatePalaceGenerator(),
        };

        for (int attempt = 0; attempt < 2000; attempt++)
        {
            var palace = await generator.GeneratePalace(props, pool, r, props.PalaceLengths[6], 7, attempt);
            if (palace.IsValid)
            {
                Assert.IsNull(palace.TbirdRoom);
                return;
            }
        }
        Assert.Fail($"No valid Great Palace with {props.PalaceLengths[6]} rooms");
    }

    [TestMethod, Timeout(180000)]
    [DataRow(PalaceStyle.SEQUENTIAL)]
    [DataRow(PalaceStyle.RANDOM_WALK)]
    [DataRow(PalaceStyle.TOWER)]
    public async Task SeedWithoutThunderbirdFinishes(PalaceStyle style)
    {
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            Seed = "1", GpStyle = style, GpLength = PalaceLengthOption.SHORT, TBirdRequired = false, RemoveTBird = true,
        };
        var (hyrule, _) = await VanillaRomTestInputs.Generate(config);
        Assert.IsNull(hyrule.palaces[6].TbirdRoom);
    }

    /// Without mixed items, extra item rooms are added until the palaces have six.
    [TestMethod]
    public void MirrorPalacesGetOnlyItemRoomsThatFit()
    {
        int shortPalaces = 0;
        var config = new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            NormalPalaceStyle = PalaceStyle.MIRROR,
            PalaceItemRoomCount = PalaceItemRoomCount.RANDOM_INCLUDE_ZERO,
            MixOverworldAndPalaceItems = false,
            NormalPalaceLength = PalaceLengthOption.RANDOM,
        };
        for (int seed = 0; seed < 300; seed++)
        {
            var props = config.Export(new Random(seed));
            for (int i = 0; i < 6; i++)
            {
                bool isShort = props.PalaceLengths[i] < 10;
                if (isShort) { shortPalaces++; }
                props.PalaceItemRoomCounts[i].Should().BeLessThanOrEqualTo(isShort ? 1 : 3, $"seed {seed}, palace {i + 1}");
            }
        }
        shortPalaces.Should().BePositive();
    }

    private static RandomizerConfiguration BuildConfig(PalaceLengthOption option) => new()
    {
        NormalPalaceLength = option,
        GpLength = option
    };

    private static RandomizerProperties BuildProps(bool vanillaPool)
    {
        PalaceStyle style = vanillaPool ? PalaceStyle.VANILLA : PalaceStyle.SEQUENTIAL;
        return new RandomizerProperties
        {
            PalaceStyles = Enumerable.Range(0, 7).Select(_ => style).ToArray()
        };
    }

    private static RandomizerProperties ReachabilityProps(bool dropsMayBypassBosses = false, bool tBirdRequired = false) => new()
    {
        KeyLogic = KeyLogicOption.FAIRY_OR_MAGICKEY,
        DropsMayBypassBosses = dropsMayBypassBosses,
        RequireTbird = tBirdRequired,
    };

    [TestMethod]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public void WriteConnections_KeepsRightExitSeparateFromElevators(int pageCount)
    {
        var palace = new Palace(1, false);
        var center = AddRoom(palace, 0, 0, "Center", hasLeftExit: true, hasDownExit: true, hasUpExit: true, hasRightExit: true);
        center.SideView[1] = (byte)((pageCount - 1) << 5);
        var left = AddRoom(palace, -1, 0, "Left", hasRightExit: true);
        var down = AddRoom(palace, 0, -1, "Down", hasUpExit: true);
        var up = AddRoom(palace, 0, 1, "Up", hasDownExit: true);
        var right = AddRoom(palace, 1, 0, "Right", hasLeftExit: true);
        for (byte map = 0; map < palace.AllRooms.Count; map++)
        {
            palace.AllRooms[map].FinalPalaceNumber = 1;
            palace.AllRooms[map].Map = map;
        }
        center.Left = left;
        center.Down = down;
        center.Up = up;
        center.Right = right;
        right.Left = center;

        var rom = new ROM(new byte[VanillaRom.Size]);
        PalaceRoomRomWriter.WriteConnections(palace.AllRooms, rom);

        byte[] ReadSlots(Room room) =>
            rom.GetBytes(RomMap.GetPalaceConnectionAddress(PalaceGrouping.Palace125, room.Map), 4);

        ReadSlots(center).Should().Equal(7, 8, 12, 16);
        ReadSlots(right).Should().Equal((byte)(pageCount - 1), 0xFC, 0xFC, 0xFC);
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void WriteConnections_FillsMiddleDropSlotsWithoutOverwritingUpElevator(bool linkedDrop, bool hasUpExit)
    {
        var palace = new Palace(1, false);
        var room = AddRoom(palace, 0, 0, "Room", hasDrop: !linkedDrop, hasDownExit: !linkedDrop, hasUpExit: hasUpExit);
        var dropZone = AddRoom(palace, 0, -1, "Landing", hasRightExit: true, isDropZone: true);
        dropZone.Map = 1;
        if (hasUpExit)
        {
            room.Up = AddRoom(palace, 0, 1, "Upstairs", hasDownExit: true);
            room.Up.Map = 2;
        }
        if (linkedDrop)
        {
            var linked = AddRoom(palace, 0, 0, "Linked drop", hasDrop: true, hasDownExit: true);
            linked.Enabled = false;
            linked.Down = dropZone;
            room.LinkedRoomName = linked.Name;
            room.LinkedRoom = linked;
            palace.MergeLinkedRooms();
        }
        else
        {
            room.Down = dropZone;
        }
        foreach (var placed in palace.AllRooms) { placed.FinalPalaceNumber = 1; }

        var rom = new ROM(new byte[VanillaRom.Size]);
        PalaceRoomRomWriter.WriteConnections(palace.AllRooms, rom);

        byte[] slots = rom.GetBytes(RomMap.GetPalaceConnectionAddress(PalaceGrouping.Palace125, room.Map), 4);
        slots.Should().Equal(0xFC, 4, hasUpExit ? (byte)8 : (byte)4, 0xFC);
    }

    #region Drop bypasses boss

    // The test layouts put their elevator connectors on the first page.
    private static byte[] SideviewWithElevator() => [0x06, 0x60, 0x88, 0x08, 0xF7, 0x54];

    private static Room AddRoom(
    Palace palace, int x, int y, string name,
    bool isEntrance = false, bool hasItem = false,
    bool hasBoss = false, bool isBossRoom = false, bool isThunderBirdRoom = false,
    bool hasDrop = false, bool isDropZone = false,
    bool hasLeftExit = false, bool hasRightExit = false,
    bool hasUpExit = false, bool hasDownExit = false)
    {
        Room room = new()
        {
            Name = name,
            Group = RoomGroup.VANILLA,
            Enabled = true,
            IsEntrance = isEntrance,
            HasItem = hasItem,
            Boss = isThunderBirdRoom ? Boss.THUNDERBIRD : hasBoss ? Boss.HORSEHEAD : Boss.NONE,
            IsBossRoom = isBossRoom,
            HasDrop = hasDrop,
            IsDropZone = isDropZone,
            coords = new(x, y),
            SideView = hasUpExit || (hasDownExit && !hasDrop)
                ? SideviewWithElevator()
                : [0x04, 0x60, 0x00, 0x08],
            Enemies = [0x01],
            ItemPresenceBits = [0x0F],
            Connections = BuildConnections(hasLeftExit, hasRightExit, hasUpExit, hasDownExit),
        };
        room.OnDeserialized();
        palace.AllRooms.Add(room);
        if (isEntrance) { palace.Entrance = room; }
        if (isBossRoom) { palace.BossRoom = room; }
        return room;
    }

    private static byte[] BuildConnections(bool hasLeftExit=false, bool hasRightExit=false, bool hasUpExit=false, bool hasDownExit=false)
    {
        return [
                hasLeftExit ? (byte)0 : (byte)0xFC,
                hasDownExit ? (byte)0 : (byte)0xFC,
                hasUpExit ? (byte)0 : (byte)0xFC,
                hasRightExit ? (byte)0 : (byte)0xFC,
            ];
    }

    // Base palace skeleton
    //
    //   E
    //   |
    //   A--C--D--F--I
    //   |
    //   G--b--H--B
    //
    private static Palace PalaceSkeleton(int palaceNumber)
    {
        Palace palace = new(palaceNumber, false);

        AddRoom(palace, 0, 0, "Entrance", isEntrance: true, hasDownExit: true);
        AddRoom(palace, 0, -1, "A", hasUpExit: true, hasRightExit: true, hasDownExit: true);
        AddRoom(palace, 1, -1, "C", hasLeftExit: true, hasRightExit: true);
        AddRoom(palace, 2, -1, "D", hasLeftExit: true, hasRightExit: true);
        AddRoom(palace, 3, -1, "F", hasLeftExit: true, hasRightExit: true);
        AddRoom(palace, 4, -1, "I", hasLeftExit: true, hasItem: true);
        AddRoom(palace, 0, -2, "G", hasUpExit: true, hasRightExit: true);
        if (palaceNumber == 7)
        {
            AddRoom(palace, 1, -2, "T", hasLeftExit: true, hasRightExit: true, isThunderBirdRoom: true);
        }
        else
        {
            AddRoom(palace, 1, -2, "b", hasLeftExit: true, hasRightExit: true, hasBoss: true);
        }
        AddRoom(palace, 2, -2, "H", hasLeftExit: true, hasRightExit: true);
        AddRoom(palace, 3, -2, "B", hasLeftExit: true, hasBoss: true, isBossRoom: true);
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    // Palace continues after final boss
    //
    //   E
    //   |
    //   A--C--D--F--I
    //   |
    //   G--b--H--B--J
    //
    private static Palace ContinueAfterBoss(int palaceNumber)
    {
        Palace palace = PalaceSkeleton(palaceNumber);
        AddRoom(palace, 4, -2, "J", hasLeftExit: true);
        var B = palace.AllRooms.First(room => room.Name == "B");
        B.SetConnections(BuildConnections(hasLeftExit: true, hasRightExit: true));
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    //   E
    //   |
    //   A--C--D--F--I
    //   |     v     v
    //   G--b--H--B--J
    //
    private static Palace BuildDoubleDropBypassPalace(int palaceNumber)
    {
        Palace palace = ContinueAfterBoss(palaceNumber);
        var D = palace.AllRooms.First(room => room.Name == "D");
        var H = palace.AllRooms.First(room => room.Name == "H");
        D.SetConnections(BuildConnections(hasLeftExit: true, hasRightExit: true, hasDownExit: true));
        D.HasDrop = true;
        H.IsDropZone = true;
        var I = palace.AllRooms.First(room => room.Name == "I");
        var J = palace.AllRooms.First(room => room.Name == "J");
        I.SetConnections(BuildConnections(hasLeftExit: true, hasDownExit: true));
        I.HasDrop = true;
        J.IsDropZone = true;
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    // Drop bypass MiniBoss (b) (palace 7 draws T in b's slot)
    //
    //   E
    //   |
    //   A--C--D--F--I
    //   |     v
    //   G--b--H--B--J
    //
    private static Palace BuildDropBypassPalace(int palaceNumber)
    {
        Palace palace = ContinueAfterBoss(palaceNumber);
        var D = palace.AllRooms.First(room => room.Name == "D");
        var H = palace.AllRooms.First(room => room.Name == "H");
        D.SetConnections(BuildConnections(hasLeftExit: true, hasRightExit: true, hasDownExit: true));
        D.HasDrop = true;
        H.IsDropZone = true;
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    // Drop bypass FinalBoss
    //
    //   E
    //   |
    //   A--C--D--F--I
    //   |           v
    //   G--b--H--B--J
    //
    private static Palace BuildFinalBossDropBypassPalace(int palaceNumber)
    {
        Palace palace = ContinueAfterBoss(palaceNumber);
        var I = palace.AllRooms.First(room => room.Name == "I");
        var J = palace.AllRooms.First(room => room.Name == "J");
        I.SetConnections(BuildConnections(hasLeftExit: true, hasDownExit: true));
        I.HasDrop = true;
        J.IsDropZone = true;
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    // Elevator past MiniBoss
    //
    //   E
    //   |
    //   A--C--D--F--I
    //   |     |
    //   G--b--H--B--J
    //
    private static Palace BuildCorridorBypassPalace(int palaceNumber)
    {
        Palace palace = ContinueAfterBoss(palaceNumber);
        var D = palace.AllRooms.First(room => room.Name == "D");
        var H = palace.AllRooms.First(room => room.Name == "H");
        D.SetConnections(BuildConnections(hasLeftExit: true, hasRightExit: true, hasDownExit: true));
        H.SetConnections(BuildConnections(hasLeftExit: true, hasRightExit: true, hasUpExit: true));
        D.SideView = SideviewWithElevator();
        H.SideView = SideviewWithElevator();
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    // Elevator past FinalBoss
    //
    //   E
    //   |
    //   A--C--D--F--I
    //   |           |
    //   G--b--H--B--J
    //
    private static Palace BuildFinalBossCorridorBypassPalace(int palaceNumber)
    {
        Palace palace = ContinueAfterBoss(palaceNumber);
        var I = palace.AllRooms.First(room => room.Name == "I");
        var J = palace.AllRooms.First(room => room.Name == "J");
        I.SetConnections(BuildConnections(hasLeftExit: true, hasDownExit: true));
        J.SetConnections(BuildConnections(hasLeftExit: true, hasUpExit: true));
        I.SideView = SideviewWithElevator();
        J.SideView = SideviewWithElevator();
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    // Mini boss no entrance going right (the door left of b is removed):
    //
    //   E
    //   |
    //   A--C--D--F--I
    //   |     v
    //   G  b--H--B--J
    //
    private static Palace BuildLeftOnlyBossPalace(int palaceNumber)
    {
        Palace palace = ContinueAfterBoss(palaceNumber);
        var D = palace.AllRooms.First(room => room.Name == "D");
        var H = palace.AllRooms.First(room => room.Name == "H");
        D.SetConnections(BuildConnections(hasLeftExit: true, hasRightExit: true, hasDownExit: true));
        D.HasDrop = true;
        H.IsDropZone = true;
        var G = palace.AllRooms.First(room => room.Name == "G");
        string miniName = palaceNumber == 7 ? "T" : "b";
        var mini = palace.AllRooms.First(room => room.Name == miniName);
        G.SetConnections(BuildConnections(hasUpExit: true));
        mini.SetConnections(BuildConnections(hasRightExit: true));
        G.Right = null;
        mini.Left = null;
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    // FinalBoss (the door left of B is removed):
    //
    //   E
    //   |
    //   A--C--D--F--I
    //   |           v
    //   G--b--H  B--J
    //
    private static Palace BuildFinalBossLeftOnlyPalace(int palaceNumber)
    {
        Palace palace = ContinueAfterBoss(palaceNumber);
        var I = palace.AllRooms.First(room => room.Name == "I");
        var J = palace.AllRooms.First(room => room.Name == "J");
        I.SetConnections(BuildConnections(hasLeftExit: true, hasDownExit: true));
        I.HasDrop = true;
        J.IsDropZone = true;
        var H = palace.AllRooms.First(room => room.Name == "H");
        var B = palace.AllRooms.First(room => room.Name == "B");
        H.SetConnections(BuildConnections(hasLeftExit: true));
        B.SetConnections(BuildConnections(hasRightExit: true));
        H.Right = null;
        B.Left = null;
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    // An unsolvable palace: the final boss's half of the map is walled off from the entrance,
    // so no amount of boss-entry leniency can make every room reachable. The miniboss b sits in
    // the reachable half, entered from the west with no room east of it, so it passes every boss
    // check and only the missing rooms can reject the palace.
    //
    //   E--A--b     B--C
    //
    private static Palace BuildUnreachableBossPalace()
    {
        Palace palace = new(1, false);
        AddRoom(palace, 0, 0, "Entrance", isEntrance: true, hasRightExit: true);
        AddRoom(palace, 1, 0, "A", hasLeftExit: true, hasRightExit: true);
        AddRoom(palace, 2, 0, "b", hasBoss: true, hasLeftExit: true);
        AddRoom(palace, 4, 0, "B", hasBoss: true, isBossRoom: true, hasRightExit: true);
        AddRoom(palace, 5, 0, "C", hasLeftExit: true);
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    //   Thunderbird gates Dark Link     Thunderbird not required
    //
    //   E                               E
    //   |                               |
    //   A--T--B                         A--B
    //                                   |
    //                                   C--T
    private static Palace BuildThunderbirdGatePalace(bool tbirdGates)
    {
        Palace palace = new(7, false);
        AddRoom(palace, 0, 0, "Entrance", isEntrance: true, hasDownExit: true);
        AddRoom(palace, 0, -1, "A", hasUpExit: true, hasRightExit: true, hasDownExit: !tbirdGates);
        if (tbirdGates)
        {
            AddRoom(palace, 1, -1, "T", isThunderBirdRoom: true, hasLeftExit: true, hasRightExit: true);
            AddRoom(palace, 2, -1, "B", hasBoss: true, isBossRoom: true, hasLeftExit: true);
        }
        else
        {
            AddRoom(palace, 1, -1, "B", hasBoss: true, isBossRoom: true, hasLeftExit: true);
            AddRoom(palace, 0, -2, "C", hasUpExit: true, hasRightExit: true);
            AddRoom(palace, 1, -2, "T", isThunderBirdRoom: true, hasLeftExit: true);
        }
        ShapeFirstCoordinatePalaceGenerator.ConnectRooms(palace).Wait();
        return palace;
    }

    [TestMethod]
    public void DropBypass_BossWithCorridorToItsEast_IsNeverReachable()
    {
        Palace palace = BuildCorridorBypassPalace(1);
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: false)).Should().BeFalse();
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: true)).Should().BeFalse();
    }

    [TestMethod]
    public void DropBypass_BossEastSideReachableOnlyByDrop_RequiresOption()
    {
        Palace palace = BuildDropBypassPalace(1);
        Room boss = palace.AllRooms.First(room => room.Name == "b");

        //Without the option, the drop does not excuse reaching the boss's east side.
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: false)).Should().BeFalse();

        //With the option the drop bypass is allowed, and the boss is still enterable going right.
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: true)).Should().BeTrue();
        palace.GetReachableRooms(dropsMayBypassMiniBosses: true).Should().Contain([boss]);
    }

    [TestMethod]
    public void DropBypass_DarkLinkBossRoom_IsNotRelaxedByMiniOption()
    {
        Palace palace = BuildFinalBossDropBypassPalace(7);
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: true)).Should().BeFalse();
    }

    [TestMethod]
    public void DropBypass_MiniOption_DoesNotRelaxRequiredThunderbird()
    {
        Palace palace = BuildDropBypassPalace(7);
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: true, tBirdRequired: true)).Should().BeFalse();
    }

    [TestMethod]
    public void DropBypass_OptionalThunderbird_IsRelaxed()
    {
        Palace palace = BuildDropBypassPalace(7);
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: true, tBirdRequired: false)).Should().BeTrue();
    }

    [TestMethod]
    public void DropBypass_BossOnlyEnterableGoingLeft_IsRejectedEvenWithOption()
    {
        Palace palace = BuildLeftOnlyBossPalace(1);
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: true)).Should().BeFalse();
    }

    [TestMethod]
    public void AllowMiniBossEnterGoingLeft_AcceptsBossBypassPalaces()
    {
        //For mini bosses the option turns off the strict check, the drop-aware check and the
        //"every boss needs a non-left entry" requirement, leaving only plain reachability. The
        //final boss is still validated (see the _IsRejected test below).
        Palace corridor = BuildCorridorBypassPalace(1);
        corridor.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true).Should().BeTrue();

        Palace drop = BuildDropBypassPalace(1);
        drop.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true).Should().BeTrue();

        Palace leftOnly = BuildLeftOnlyBossPalace(1);
        leftOnly.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true).Should().BeTrue();
    }

    [TestMethod]
    public void AllowMiniBossEnterGoingLeft_RequiredThunderbird_IsNotRelaxed()
    {
        //A Thunderbird that isn't required is a mini boss, so the mini option covers it. A
        //required one is a gate, so the mini option leaves the strict check in place: the drop
        //route reaches the east side without fighting it, which rejects the layout.
        Palace tbird = BuildDropBypassPalace(7);
        tbird.AllReachable(ReachabilityProps(tBirdRequired: true), allowMiniBossEnterGoingLeft: true).Should().BeFalse();
        tbird.AllReachable(ReachabilityProps(tBirdRequired: false), allowMiniBossEnterGoingLeft: true).Should().BeTrue();
    }

    [TestMethod]
    public void AllowFinalBossEnterGoingLeft_AcceptsRequiredThunderbird()
    {
        //The required Thunderbird is in the final bucket for both leniencies, since it is not a
        //mini boss (see DropBypass_FinalOption_RelaxesRequiredThunderbird).
        Palace tbird = BuildDropBypassPalace(7);
        tbird.AllReachable(ReachabilityProps(tBirdRequired: true), allowFinalBossEnterGoingLeft: true).Should().BeTrue();
    }

    [TestMethod]
    public void AllowMiniBossEnterGoingLeft_FinalBossEnteredGoingLeft_IsRejected()
    {
        //The miniboss option is out of scope for the final boss: it must never be enterable going
        //left, so it is still validated even when the miniboss option is on.
        Palace finalBoss = BuildFinalBossDropBypassPalace(1);
        finalBoss.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true).Should().BeFalse();
    }

    [TestMethod]
    public void AllowFinalBossEnterGoingLeft_Tests()
    {
        Palace p1 = BuildFinalBossDropBypassPalace(1);
        Room bossRoom = p1.AllRooms.First(room => room.Name == "B");
        p1.AllReachable(ReachabilityProps()).Should().BeFalse();

        // tbh this is not a realistic case, allowing the final boss but not mini bosses
        p1.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: false, allowFinalBossEnterGoingLeft: true).Should().BeFalse();
        p1.AllReachable(ReachabilityProps(dropsMayBypassBosses: false)).Should().BeFalse();

        p1.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true, allowFinalBossEnterGoingLeft: true).Should().BeTrue();
        p1.AllReachable(ReachabilityProps(dropsMayBypassBosses: true)).Should().BeTrue();

        Palace p7 = BuildFinalBossDropBypassPalace(7);
        p7.AllReachable(ReachabilityProps()).Should().BeFalse();

        p7.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: false, allowFinalBossEnterGoingLeft: true).Should().BeFalse();
        p7.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true, allowFinalBossEnterGoingLeft: true).Should().BeTrue();
        p7.AllReachable(ReachabilityProps(dropsMayBypassBosses: false)).Should().BeFalse();
    }

    [TestMethod]
    public void GuardianBoss_IsNeverEnteredFromBehind()
    {
        // The guardian door behind the boss stays shut until the boss dies, so no option may open that route.
        Palace palace = BuildFinalBossDropBypassPalace(1);
        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: true)).Should().BeTrue();
        palace.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true, allowFinalBossEnterGoingLeft: true).Should().BeTrue();

        palace.AllRooms.First(room => room.Name == "B").Tags.Add(GuardianDoors.Tag);

        palace.AllReachable(ReachabilityProps(dropsMayBypassBosses: true)).Should().BeFalse();
        palace.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true, allowFinalBossEnterGoingLeft: true).Should().BeFalse();

        // Chaos: the boss room's own left exit leads to the room behind the door.
        Palace chaos = new(1, false);
        AddRoom(chaos, 0, 0, "Entrance", isEntrance: true, hasRightExit: true);
        AddRoom(chaos, 1, 0, "B", hasLeftExit: true, hasRightExit: true, hasBoss: true, isBossRoom: true);
        AddRoom(chaos, 2, 0, "C", hasLeftExit: true);
        var (entrance, boss, behind) = (chaos.AllRooms[0], chaos.AllRooms[1], chaos.AllRooms[2]);
        (entrance.Right, boss.Left, boss.Right, behind.Left) = (boss, behind, behind, boss);
        chaos.AllReachable(ReachabilityProps(), allowBacktracking: true).Should().BeTrue();
        boss.Tags.Add(GuardianDoors.Tag);
        chaos.AllReachable(ReachabilityProps(), allowBacktracking: true).Should().BeFalse();

        Palace noBypass = ContinueAfterBoss(1);
        noBypass.AllRooms.First(room => room.Name == "B").Tags.Add(GuardianDoors.Tag);
        noBypass.AllReachable(ReachabilityProps()).Should().BeTrue();
    }

    [TestMethod]
    public void AllowMiniBossEnterGoingLeft_UnsolvablePalace_StillReturnsFalse()
    {
        Palace palace = BuildUnreachableBossPalace();
        palace.AllReachable(ReachabilityProps()).Should().BeFalse();
        palace.AllReachable(ReachabilityProps(), allowMiniBossEnterGoingLeft: true).Should().BeFalse();
    }

    [TestMethod]
    public void RequiredThunderbird_StillGatesTheBoss()
    {
        //The gate is enforced by RequiresThunderbird (a tree walk that treats the Thunderbird
        //room as a wall), not by AllReachable, so boss-entry leniency cannot bypass it.
        Palace gated = BuildThunderbirdGatePalace(tbirdGates: true);
        gated.RequiresThunderbird().Should().BeTrue();

        Palace sideBranch = BuildThunderbirdGatePalace(tbirdGates: false);
        sideBranch.RequiresThunderbird().Should().BeFalse();
    }

    #endregion
}
