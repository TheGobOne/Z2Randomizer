using FluentAssertions;
using Z2Randomizer.RandomizerCore;
using GenerationRandom = Z2Randomizer.RandomizerCore.Primitives.Random;

namespace Z2Randomizer.Tests;

[TestClass]
public class RandomSpriteTests
{
    [TestMethod]
    public void ConsecutiveRollsExportTheirOwnPatchesAndKeepRandomSelected()
    {
        var config = new RandomizerConfiguration
        {
            Sprite = CharacterSprite.RANDOM,
            SpriteName = CharacterSprite.RANDOM.DisplayName,
            Seed = "1234"
        };
        var first = new CharacterSprite("First", [1, 2]);
        var second = new CharacterSprite("Second", [3, 4]);

        // One eligible sprite per roll makes the expected result independent of chance.
        var firstRoll = config.WithRandomSprite([CharacterSprite.RANDOM, first]);
        var secondRoll = config.WithRandomSprite([second, CharacterSprite.RANDOM]);

        config.Sprite.Should().BeSameAs(CharacterSprite.RANDOM);
        config.SpriteName.Should().Be("Random");
        firstRoll.SpriteName.Should().Be("Random");
        secondRoll.SpriteName.Should().Be("Random");
        firstRoll.Export(new GenerationRandom(42)).CharSprite.Patch.Should().Equal(1, 2);
        secondRoll.Export(new GenerationRandom(42)).CharSprite.Patch.Should().Equal(3, 4);
    }

    [TestMethod]
    public void RandomCanResolveToLinkWhenNoPatchesAreInstalled()
    {
        var config = new RandomizerConfiguration
        {
            Sprite = CharacterSprite.RANDOM,
            SpriteName = CharacterSprite.RANDOM.DisplayName
        };

        var roll = config.WithRandomSprite([CharacterSprite.LINK, CharacterSprite.RANDOM]);

        roll.Sprite.Should().BeSameAs(CharacterSprite.LINK);
        config.Sprite.Should().BeSameAs(CharacterSprite.RANDOM);
        config.SpriteName.Should().Be("Random");
    }

    [TestMethod]
    public void CommandLineRandomResolvesToAConcreteSprite()
    {
        var service = new CommandLine.PlayerOptionsService();
        var options = new CommandLine.Models.PlayerOptions { Sprite = "Random" };
        var config = new RandomizerConfiguration();

        service.ApplyOptionsToConfiguration(options, config);

        config.SpriteName.Should().Be("Random");
        config.Sprite.Should().NotBeSameAs(CharacterSprite.RANDOM);
        if (config.Sprite != CharacterSprite.LINK)
        {
            config.Sprite.Patch.Should().NotBeNullOrEmpty();
        }
    }

    [TestMethod]
    public void CommandLineExplicitLinkStaysLink()
    {
        var service = new CommandLine.PlayerOptionsService();
        var config = new RandomizerConfiguration { Sprite = CharacterSprite.RANDOM, SpriteName = "Random" };

        service.ApplyOptionsToConfiguration(new CommandLine.Models.PlayerOptions { Sprite = "Link" }, config);

        config.Sprite.Should().BeSameAs(CharacterSprite.LINK);
        config.SpriteName.Should().Be("Link");
    }
}
