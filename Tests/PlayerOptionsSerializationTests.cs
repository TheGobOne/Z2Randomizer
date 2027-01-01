using FluentAssertions;
using Newtonsoft.Json;
using Z2Randomizer.CommandLine.Models;
using Z2Randomizer.RandomizerCore;

namespace Z2Randomizer.Tests;

    [TestClass]
    public class PlayerOptionsSerializationTests
    {
        [TestMethod]
        public void DefaultPlayerOptionsContainsOnlyRecognizedSettings()
        {
            var settings = new JsonSerializerSettings
            {
                MissingMemberHandling = MissingMemberHandling.Error
            };
            var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "DefaultPlayerOptions.json"));

            JsonConvert.DeserializeObject<PlayerOptions>(json, settings).Should().NotBeNull();
        }

        [TestClass]
        public class BeepThresholdTests
        {
            [TestMethod]
            public void QuarterBeepThresholdIsSupported()
            {
                var input = "{BeepThreshold: 'QuarterBar'}";
                var output = JsonConvert.DeserializeObject<PlayerOptions>(input);

                Assert.AreEqual(BeepThreshold.QuarterBar, output?.BeepThreshold);
            }

            [TestMethod]
            public void HalfBeepThresholdIsSupported()
            {
                var input = "{BeepThreshold: 'HalfBar'}";
                var output = JsonConvert.DeserializeObject<PlayerOptions>(input);

                Assert.AreEqual(BeepThreshold.HalfBar, output?.BeepThreshold);
            }

            [TestMethod]
            public void NormalThresholdIsSupported()
            {
                var input = "{BeepThreshold: 'Normal'}";
                var output = JsonConvert.DeserializeObject<PlayerOptions>(input);

                Assert.AreEqual(BeepThreshold.Normal, output?.BeepThreshold);
            }

            [TestMethod]
            public void TwoBarsThresholdIsSupported()
            {
                var input = "{BeepThreshold: 'TwoBars'}";
                var output = JsonConvert.DeserializeObject<PlayerOptions>(input);

                Assert.AreEqual(BeepThreshold.TwoBars, output?.BeepThreshold);
            }
        }

        [TestClass]
        public class BeepFrequencyTests
        {
            [TestMethod]
            public void NormalFrequencyIsSupported()
            {
                var input = "{\"BeepFrequency\": \"Normal\"}";
                var output = JsonConvert.DeserializeObject<PlayerOptions>(input);

                Assert.AreEqual(BeepFrequency.Normal, output?.BeepFrequency);
            }

            [TestMethod]
            public void HalfFrequencyIsSupported()
            {
                var input = "{BeepFrequency: 'HalfSpeed'}";
                var output = JsonConvert.DeserializeObject<PlayerOptions>(input);

                Assert.AreEqual(BeepFrequency.HalfSpeed, output?.BeepFrequency);
            }

            [TestMethod]
            public void QuarterFrequencyIsSupported()
            {
                var input = "{BeepFrequency: 'QuarterSpeed'}";
                var output = JsonConvert.DeserializeObject<PlayerOptions>(input);

                Assert.AreEqual(BeepFrequency.QuarterSpeed, output?.BeepFrequency);
            }

            [TestMethod]
            public void BeepsCanBeTurnedOff()
            {
                var input = "{BeepFrequency: 'Off'}";
                var output = JsonConvert.DeserializeObject<PlayerOptions>(input);

                Assert.AreEqual(BeepFrequency.Off, output?.BeepFrequency);

                output!.Sprite = "Link";
                Console.WriteLine(JsonConvert.SerializeObject(output));
            }
        }

        [TestMethod]
        [DataRow("{\"UpdatedHud\":false,\"BeamSprite\":\"DEFAULT\"}", false, BeamSprites.DEFAULT)]
        [DataRow("{\"UpdatedHud\":true,\"BeamSprite\":\"FIRE\"}", true, BeamSprites.FIRE)]
        public void AppliesHudAndBeamSprite(string json, bool hud, BeamSprites beam)
        {
            var options = JsonConvert.DeserializeObject<PlayerOptions>(json)!;
            var config = new RandomizerConfiguration
            {
                UpdatedHud = !hud,
                BeamSprite = beam == BeamSprites.FIRE ? BeamSprites.DEFAULT : BeamSprites.FIRE
            };

            new CommandLine.PlayerOptionsService().ApplyOptionsToConfiguration(options, config);

            config.UpdatedHud.Should().Be(hud);
            config.BeamSprite.Should().Be(beam);
        }

        [TestMethod]
        public void OmittedHudAndBeamSpritePreserveConfiguration()
        {
            var config = new RandomizerConfiguration { UpdatedHud = false, BeamSprite = BeamSprites.FIRE };

            new CommandLine.PlayerOptionsService().ApplyOptionsToConfiguration(new PlayerOptions(), config);

            config.UpdatedHud.Should().BeFalse();
            config.BeamSprite.Should().Be(BeamSprites.FIRE);
        }
    }
