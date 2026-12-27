using System.Text.RegularExpressions;
using CrossPlatformUI.Presets;
using Z2Randomizer.RandomizerCore;

namespace Z2Randomizer.Tests;

[TestClass]
public class HintsTests
{
    //10 is the max that formats well. 11 "works" but runs into the padding. 12+ Overflows off the text box.
    //TODO: This test is probably broken with the new non-spell wizards. Fix it eventually
    const int MAX_HINT_LENGTH = 11;
    [TestMethod]
    public void EnsureAllHintsAreValid()
    {
        List<string> hints = CustomTexts.GENERIC_WIZARD_TEXTS
            .Union(CustomTexts.RIVER_MAN_TEXTS).ToList()
            .Union(CustomTexts.BAGU_TEXTS).ToList();

        CustomTexts.WIZARD_SPELL_TEXTS_BY_COLLECTABLE.Values.SelectMany(i => i).ToList().ForEach(hints.Add);
        CustomTexts.WIZARD_SPELL_TEXTS_BY_TOWN.Values.SelectMany(i => i).ToList().ForEach(hints.Add);

        foreach (string hint in hints)
        {
            Assert.IsTrue(Regex.IsMatch(hint.ToUpper(), @"^[-A-Z0-9 /,.!?*\n$]+$"), "Hint contains an invalid character: " + hint);
            string[] parts = hint.Split('$');
            Assert.IsFalse(parts.Any(i => i.Length > MAX_HINT_LENGTH), "Hint has a part that is too long: " + hint);
        }
    }

    /// <summary>Every difficulty of a shared seed has the same world, but the Candle or Cross that Link starts with is swapped for a small item.</summary>
    [TestMethod]
    public async Task TextsNameTheItemThatReplacesAStartingItem()
    {
        // In this seed two wizards have the Candle and the Cross.
        static async Task<byte[]> Generate(bool start) => (await VanillaRomTestInputs.Generate(new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            Seed = "3",
            ShareSeedAcrossDifficulty = true,
            StartWithCandle = start,
            StartWithCross = start,
            IncludeSpellsInShuffle = true,
            IncludeQuestItemsInShuffle = true,
            EnableTownNameHints = true,
            UseCommunityText = false,
        })).Rom;
        byte[] without = await Generate(false), with = await Generate(true);

        foreach (string text in (string[])["YOU GOT$THE$CANDLE", "CANDLE$town", "YOU GOT$THE$CROSS", "CROSS$town"])
        {
            byte[] bytes = Util.ToGameText(text, true);
            Assert.IsTrue(without.AsSpan().IndexOf(bytes) >= 0, $"This seed no longer has \"{text}\". Use another seed.");
            Assert.IsFalse(with.AsSpan().IndexOf(bytes) >= 0, text);
        }
    }

    /// When the texts are too long, they are made again. A wizard's text must not come from the first try.
    [TestMethod]
    public async Task TownTextsDoNotDependOnEarlierTries()
    {
        var (hyrule, _) = await VanillaRomTestInputs.Generate(new RandomizerConfiguration(StandardPreset.Preset.SerializeFlags())
        {
            Seed = "1",
            MarioMode = true,
            ShuffleSpellLocations = true,
            UseCommunityText = false,
            IncludeSpellsInShuffle = false,
            IncludeSwordTechsInShuffle = false,
            IncludeQuestItemsInShuffle = false,
            HelpfulHints = HelpfulHintOption.NONE,
            EnableSpellItemHints = true,
            EnableTownNameHints = true,
        });
        var vanilla = new ROM(VanillaRomTestInputs.ReadBaseRom(), true).GetGameText();

        // Without community text, no town text is random.
        var results = Enumerable.Range(0, 300).Select(seed =>
        {
            var texts = CustomTexts.GenerateTexts(hyrule.ItemLocations(), [.. vanilla], hyrule.Props, new RandomizerCore.Primitives.Random(seed));
            return string.Join("\n", CustomTexts.townsfolkTextIndexes.Values.Select(i => texts[i].RawText));
        });

        Assert.HasCount(1, results.Distinct().ToList());
    }

    [TestMethod]
    public void OnlyATextAboutTheReplacedItemChanges()
    {
        var table = new Text("I FOUND A$%$UNDER THE$TABLE.", Collectable.CROSS);
        var replaced = table.ReplaceCollectable(Collectable.CROSS, Collectable.BLUE_JAR);

        Assert.AreEqual(new Text("I FOUND A$BLUE JAR$UNDER THE$TABLE."), replaced);
        Assert.AreSame(table, table.ReplaceCollectable(Collectable.CANDLE, Collectable.KEY));
        var river = new Text("I CAN HELP$YOU CROSS.");
        Assert.AreSame(river, river.ReplaceCollectable(Collectable.CROSS, Collectable.KEY));
    }

    [TestMethod]
    public void CustomDialogFitsInTheTextBox()
    {
        string[] dialogs = [
            .. CustomTexts.GENERIC_WIZARD_TEXTS,
            .. CustomTexts.RIVER_MAN_TEXTS,
            .. CustomTexts.BAGU_TEXTS,
            .. CustomTexts.DOWNSTAB_TEXTS,
            .. CustomTexts.UPSTAB_TEXTS,
            .. CustomTexts.KNOW_NOTHING_TEXTS,
            .. CustomTexts.MARIO_KNOW_NOTHING_TEXTS,
            .. CustomTexts.KNOW_NOTHING_OUTSIDE_TEXTS,
            .. CustomTexts.KNOW_NOTHING_KID_TEXTS,
            .. CustomTexts.KNOW_NOTHING_SARIA_GREETER_TEXTS,
            .. CustomTexts.MOVING_NPC_TEXTS,
            .. CustomTexts.ALREADY_HAVE_ITEM_TEXTS,
            .. CustomTexts.NOT_ENOUGH_CONTAINERS_TEXTS,
            .. CustomTexts.COMMUNITY_NONSPELL_GET_TEXT,
            .. CustomTexts.WIZARD_SPELL_TEXTS_BY_TOWN.Values.SelectMany(texts => texts),
            .. CustomTexts.WIZARD_SPELL_TEXTS_BY_COLLECTABLE.Values.SelectMany(texts => texts),
        ];

        foreach (string dialog in dialogs)
        {
            Assert.IsTrue(new Text(dialog).ValidateDialogText(), $"Dialog \"{dialog}\" exceeds the text box limit of 6 lines with 11 characters per line.");
        }
    }
}
