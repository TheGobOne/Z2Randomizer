using FluentAssertions;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Overworld;

namespace Z2Randomizer.Tests;

[TestClass]
public class ApYamlTests
{
    private static RandomizerProperties Props() => new()
    {
        Seed = "277201822",
        Flags = "RANBvv1h+/=",
        StartMagicContainers = 4,
        StartHearts = 4,
        StartGems = 6,
        NewKasutoBasementRequirement = 7,
        IncludeSpellsInShuffle = true,
        IncludeSwordTechsInShuffle = false,
        IncludeQuestItemsInShuffle = true,
        StartCandle = true,
        StartLife = true,
        StartFairy = true,
        StartWithDownstab = true,
    };

    private static ApManifest Manifest(string slot = "PlayerName") => new("277201822", "flags", slot, "d",
    [
        new ApLocation("WEST_CAVE_TROPHY", "Trophy", ApFlagKind.ItemPresence, 1552, 8, 0),
        new ApLocation("WEST_GRASS", "Grass", ApFlagKind.ItemPresence, 1555, 32, 0),
    ], []);

    private static RequirementRoutes Routes() => new("277201822", "flags", false, "d", "WEST_NORTH_PALACE", [],
    [
        new TargetAccess("WEST_GRASS", "Grass", GraphNodeKind.Location, true, false,
            [new TargetRoute(["BOOTS"], []), new TargetRoute(["HAMMER", "RAFT"], [])]),
        new TargetAccess("WEST_CAVE_TROPHY", "Trophy", GraphNodeKind.Location, true, false, [new TargetRoute([], [])]),
        new TargetAccess("EAST_GREAT_PALACE:room1", "GP", GraphNodeKind.PalaceRoom, false, true,
            [new TargetRoute(["DOWNSTAB", "GLOVE", "HAMMER", "KEY", "RAFT", "UPSTAB"], [])]),
        new TargetAccess("WEST_NEVER", "Never", GraphNodeKind.Location, false, true, []),
    ]);

    // the hash has spaces between the icons when read from the ROM
    private static string Build(RandomizerProperties props, ApManifest manifest, RequirementRoutes routes,
        IReadOnlyList<(string NodeId, Collectable Item)>? fixedItems = null) =>
        ApYamlBuilder.Build(props, manifest, routes, "A B C D E F", "5.2.4", "EAST_GREAT_PALACE:room1", fixedItems ?? []);

    [TestMethod]
    public void CurrentVersion_HasThreeNumbers()
    {
        ApYamlBuilder.CurrentVersion().Should().MatchRegex(@"^\d+\.\d+\.\d+$");
    }

    [TestMethod]
    public void Build_WritesTheExpectedFile()
    {
        string yaml = Build(Props(), Manifest(), Routes());

        yaml.Should().Be("""
            name: PlayerName
            game: Z2R
            requires:
              version: 0.6.7
            Z2R:
              rom_seed: "277201822"
              format_version: 1
              randomizer_version: "5.2.4"
              flags: "RANBvv1h+/="
              hash: "ABCDEF"
              progression_balancing: 50
              replace_fire_with_dash: false
              start_magic_containers: 4
              start_heart_containers: 4
              crystals_required: 6
              great_palace: EAST_GREAT_PALACE:room1
              new_kasuto_basement_requirement: 7
              include_spells_in_shuffle: true
              include_sword_techs_in_shuffle: false
              include_quest_items_in_shuffle: true
              starting_items: {Candle: 1, Life Spell: 1, Fairy Spell: 1, Downstab: 1}
              priority_locations: []
              hint_slots: []
              hint_places: {}
              spell_hint_slots: {}
              item_text_slots: {}
              locations:
                WEST_CAVE_TROPHY: {address: 1552, mask: 8, collected: 0}
                WEST_GRASS: {address: 1555, mask: 32, collected: 0}
              fixed_items: {}
              rules:
                EAST_GREAT_PALACE:room1: [[DOWNSTAB, GLOVE, HAMMER, KEY, RAFT, UPSTAB]]
                WEST_CAVE_TROPHY: [[]]
                WEST_GRASS: [[BOOTS], [HAMMER, RAFT]]
                WEST_NEVER: []

            """.Replace("\r\n", "\n"));
    }

    [TestMethod]
    public void Build_WritesAnEmptyStartingItemsMap()
    {
        var props = Props();
        props.StartCandle = props.StartLife = props.StartFairy = props.StartWithDownstab = false;

        Build(props, Manifest(), Routes()).Should().Contain("  starting_items: {}\n");
    }

    [TestMethod]
    public void Build_FailsWhenALocationHasNoRule()
    {
        var routes = Routes() with { Targets = Routes().Targets.Where(t => t.Target != "WEST_GRASS").ToList() };

        var act = () => Build(Props(), Manifest(), routes);

        act.Should().Throw<ImpossibleException>().WithMessage("*WEST_GRASS*");
    }

    [TestMethod]
    public void StartingItems_FollowTheDashAndMarioOptions()
    {
        var props = Props();
        props.StartJump = true;
        props.StartFire = true;

        ApYamlBuilder.StartingItems(props).Should().Contain([Collectable.JUMP_SPELL, Collectable.FIRE_SPELL])
            .And.NotContain([Collectable.TANOOKI, Collectable.DASH_SPELL]);

        props.ReplaceFireWithDash = true;
        props.MarioMode = true;

        ApYamlBuilder.StartingItems(props).Should().Contain([Collectable.TANOOKI, Collectable.DASH_SPELL])
            .And.NotContain([Collectable.JUMP_SPELL, Collectable.FIRE_SPELL]);
    }

    [TestMethod]
    [DataRow(Collectable.CANDLE, "Candle")]
    [DataRow(Collectable.LIFE_SPELL, "Life Spell")]
    [DataRow(Collectable.DOWNSTAB, "Downstab")]
    [DataRow(Collectable.MAGIC_KEY, "Magic Key")]
    [DataRow(Collectable.BAGUS_NOTE, "Bagus Note")]
    public void ItemName_UsesTitleCaseWords(Collectable collectable, string expected)
    {
        ApYamlBuilder.ItemName(collectable).Should().Be(expected);
    }

    [TestMethod]
    [DataRow("PlayerName", "PlayerName")]
    [DataRow("Link One", "Link One")]
    [DataRow("Link_1", "Link_1")]
    [DataRow("1234", "\"1234\"")]
    [DataRow("yes", "\"yes\"")]
    [DataRow("Null", "\"Null\"")]
    [DataRow("a: b", "\"a: b\"")]
    [DataRow("x # y", "\"x # y\"")]
    [DataRow("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [DataRow("back\\slash", "\"back\\\\slash\"")]
    [DataRow("{player}", "\"{player}\"")]
    [DataRow("-dash", "\"-dash\"")]
    [DataRow("trailing ", "\"trailing \"")]
    public void Scalar_QuotesAnythingYamlCouldMisread(string text, string expected)
    {
        ApYamlBuilder.Scalar(text).Should().Be(expected);
    }

    [TestMethod]
    public void Build_ListsFixedItemsAndRequiresARuleForEach()
    {
        var routes = Routes();
        routes.Targets.Add(new TargetAccess("WEST_TOWN_MIDO:map44", "Mido", GraphNodeKind.TownMap, false, false,
            [new TargetRoute(["FAIRY", "FOUR_CONTAINERS"], [])]));
        var fixedItems = new List<(string, Collectable)>
        {
            ("WEST_TOWN_RAURU:map36", Collectable.SHIELD_SPELL),
            ("WEST_TOWN_MIDO:map44", Collectable.DOWNSTAB),
        };

        var withoutRule = () => Build(Props(), Manifest(), Routes(), fixedItems);
        withoutRule.Should().Throw<ImpossibleException>().WithMessage("*WEST_TOWN_MIDO:map44*");

        routes.Targets.Add(new TargetAccess("WEST_TOWN_RAURU:map36", "Rauru", GraphNodeKind.TownMap, false, false, [new TargetRoute([], [])]));
        string yaml = Build(Props(), Manifest(), routes, fixedItems);

        yaml.Should().Contain("""
              fixed_items:
                WEST_TOWN_MIDO:map44: Downstab
                WEST_TOWN_RAURU:map36: Shield Spell
              rules:
            """.Replace("\r\n", "\n") + "\n");
        yaml.Should().Contain("    WEST_TOWN_MIDO:map44: [[FAIRY, FOUR_CONTAINERS]]\n");
    }

    [TestMethod]
    public void Build_ReportsEachShuffleOptionFromTheSeed()
    {
        var props = Props();
        props.IncludeSpellsInShuffle = false;
        props.IncludeSwordTechsInShuffle = true;
        props.IncludeQuestItemsInShuffle = false;

        string yaml = Build(props, Manifest(), Routes());

        yaml.Should().Contain("  include_spells_in_shuffle: false\n")
            .And.Contain("  include_sword_techs_in_shuffle: true\n")
            .And.Contain("  include_quest_items_in_shuffle: false\n");
    }

    [TestMethod]
    public void Build_WritesACrystalAsALocationWithTheRuleOfTheBossAndAFixedItem()
    {
        var manifest = Manifest() with
        {
            Locations = [.. Manifest().Locations,
                new ApLocation("PALACE1:crystal", "Palace 1 crystal", ApFlagKind.Event, 0x078d, 0xff, 1, "Crystal 1")]
        };
        var routes = Routes();
        routes = routes with { Targets = [.. routes.Targets,
            new TargetAccess("PALACE1:boss", "Boss", GraphNodeKind.PalaceRoom, false, true, [new TargetRoute(["HAMMER"], [])])] };

        string yaml = Build(Props(), manifest, routes);

        yaml.Should().Contain("    PALACE1:crystal: {address: 1933, mask: 255, collected: 1}\n")
            .And.Contain("  fixed_items:\n    PALACE1:crystal: Crystal 1\n")
            .And.Contain("    PALACE1:crystal: [[HAMMER]]\n")
            .And.NotContain("events");
    }

    [TestMethod]
    public void Build_ListsTheItemTextSlotsByNodeId()
    {
        var props = Props();
        props.ArchipelagoItemTextSlots = new() { ["WEST_TOWN_SARIA_NORTH:table"] = (21, 1), ["WEST_TOWN_RAURU:wizard"] = (15, 0) };

        Build(props, Manifest(), Routes()).Should().Contain(
            "  item_text_slots: {WEST_TOWN_RAURU:wizard: [15, 0], WEST_TOWN_SARIA_NORTH:table: [21, 1]}\n");
    }

    [TestMethod]
    public void Build_ListsTheSpellHintSlotsInItemOrder()
    {
        var props = Props();
        props.ArchipelagoSpellHintSlots = new() { [Collectable.WATER] = 65, [Collectable.TROPHY] = 13, [Collectable.UPSTAB] = 78 };

        Build(props, Manifest(), Routes()).Should().Contain("  spell_hint_slots: {Trophy: 13, Water: 65, Upstab: 78}\n");
    }

    [TestMethod]
    public void Build_WritesProgressionBalancing()
    {
        var props = Props();

        Build(props, Manifest(), Routes()).Should().Contain("  progression_balancing: 50\n");

        props.ProgressionBalancing = ProgressionBalancing.EXTREME;

        Build(props, Manifest(), Routes()).Should().Contain("  progression_balancing: 99\n");
    }

    [TestMethod]
    public void Build_PrioritizesThePalaceItemLocationsWhenAsked()
    {
        var manifest = Manifest() with { Locations = [.. Manifest().Locations,
            new ApLocation("EAST_PALACE:room2", "Room", ApFlagKind.ItemPresence, 1560, 4, 0),
            new ApLocation("EAST_PALACE:crystal", "Crystal", ApFlagKind.Event, 0x078d, 0xff, 1, "Crystal 1")] };
        var routes = Routes();
        routes = routes with { Targets = [.. routes.Targets,
            new TargetAccess("EAST_PALACE:room2", "Room", GraphNodeKind.PalaceRoom, true, false, [new TargetRoute([], [])]),
            new TargetAccess("EAST_PALACE:boss", "Boss", GraphNodeKind.PalaceRoom, false, true, [new TargetRoute([], [])])] };
        var props = Props();

        Build(props, manifest, routes).Should().Contain("  priority_locations: []\n");

        props.PrioritizePalaceItems = true;

        Build(props, manifest, routes).Should().Contain("  priority_locations: [EAST_PALACE:room2]\n");
    }

    [TestMethod]
    public void Build_FailsWhenTheGreatPalaceBossHasNoRule()
    {
        var act = () => ApYamlBuilder.Build(Props(), Manifest(), Routes(), "A B C D E F", "5.2.4", "NOWHERE:boss", []);

        act.Should().Throw<ImpossibleException>().WithMessage("*NOWHERE:boss*");
    }

    private static Location PalaceLocation(LocationID id, int palaceNumber, bool withBoss = true)
    {
        var palace = new Z2Randomizer.RandomizerCore.Sidescroll.Palace.Palace(palaceNumber, true);
        var boss = new Z2Randomizer.RandomizerCore.Sidescroll.Palace.Room { Name = "boss", IsBossRoom = true };
        palace.AllRooms.Add(boss);
        if (withBoss)
        {
            palace.BossRoom = boss;
        }
        return new Location(id, 30, 5, 1, Continent.WEST) { Palace = palace };
    }

    [TestMethod]
    public void GreatPalaceBoss_FindsTheGreatPalaceWhereverItIs()
    {
        // the Great Palace is number 7 and can be at any palace location when it is in the shuffle
        Location[] locations = [PalaceLocation(LocationID.WEST_PALACE1, 3), PalaceLocation(LocationID.WEST_PALACE3, 7),
            PalaceLocation(LocationID.EAST_GREAT_PALACE, 1)];

        ApYamlBuilder.GreatPalaceBoss(locations).Should().Be("GREAT_PALACE:boss");
    }

    [TestMethod]
    public void GreatPalaceBoss_FailsWithoutAGreatPalace()
    {
        var act = () => ApYamlBuilder.GreatPalaceBoss([PalaceLocation(LocationID.WEST_PALACE1, 3)]);

        act.Should().Throw<ImpossibleException>();
    }

    private const string NewYaml = "name: \"Gob-Z2R\"\ngame: Z2R\nrequires:\n";

    [TestMethod]
    [DataRow("Z2_1_FLAGS_ap.yaml", "name: Gob-Z2R\ngame: Z2R\n", true)]     // made by this app for this slot
    [DataRow("Z2_1_FLAGS_ap.yaml", "name: Someone\ngame: Z2R\n", false)]    // made by this app, but another player's slot
    [DataRow("Gob-Z2R.yaml", "name: \"Gob-Z2R\"\ngame: Z2R\n", true)]      // saved under another file name
    [DataRow("Gob-Z2R.yml", "name: Gob-Z2R # me\r\ngame: 'Z2R'\r\n", true)]
    [DataRow("Friend.yaml", "name: Friend\ngame: Z2R\n", false)]           // another player's Z2R slot
    [DataRow("Gob-ZORA.yaml", "name: \"Gob-Z2R\"\ngame: \"ZORA\"\n", false)] // another game
    [DataRow("Z2_1_FLAGS_ap.yaml", "name: Someone\ngame: ZORA\n", false)]
    [DataRow("Notes.yaml", "just text", false)]
    public void ReplacedBy_OnlyOlderZ2rYamlsForThisSlot(string fileName, string existing, bool expected)
    {
        ApYamlBuilder.ReplacedBy(fileName, existing, NewYaml).Should().Be(expected);
    }

    [TestMethod]
    public void ReplacedBy_IgnoresIndentedKeys()
    {
        // only top-level keys count: "game" under an option block is not the YAML's game
        ApYamlBuilder.ReplacedBy("Other.yaml", "name: Gob-Z2R\nZORA:\n  game: Z2R\n", NewYaml).Should().BeFalse();
    }

    [TestMethod]
    public void Spoiler_LeavesOutEmptyArchipelagoSlotMaps()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new RandomizerProperties(), SourceGenerationContext.Default.RandomizerProperties);
        json.Should().NotContain("ArchipelagoSpellHintSlots").And.NotContain("ArchipelagoItemTextSlots");
    }

    [TestMethod]
    public void Spoiler_WritesTheArchipelagoSlotMapsWhenSet()
    {
        var props = new RandomizerProperties();
        props.ArchipelagoSpellHintSlots[Collectable.TROPHY] = 12;
        props.ArchipelagoItemTextSlots["WEST_TOWN_RAURU:wizard"] = (34, 0);
        var json = System.Text.Json.JsonSerializer.Serialize(props, SourceGenerationContext.Default.RandomizerProperties);
        json.Should().Contain("\"ArchipelagoSpellHintSlots\":{\"")
            .And.Contain("\"ArchipelagoItemTextSlots\":{\"WEST_TOWN_RAURU:wizard\":[34,0]}");
    }
}
