using FluentAssertions;
using Z2Randomizer.RandomizerCore;

namespace Z2Randomizer.Tests;

[TestClass]
public class CommandLineConfigurationTests
{
    private readonly string path = Path.GetTempFileName();

    [TestCleanup]
    public void Cleanup() => File.Delete(path);

    [TestMethod]
    public void JsonResetsDisabledRoomChoicesAndPreservesNonFlagSettings()
    {
        File.WriteAllText(path, """
            {
              "RoomPoolOption": "V5_0",
              "Includev4_0Rooms": null,
              "Includev5_0Rooms": null,
              "IncludeVanillaRooms": null,
              "UpdatedHud": false
            }
            """);
        var cli = new CommandLine.Program { Configuration = path };

        var config = cli.LoadConfiguration();
        var replay = new CommandLine.Program { Flags = cli.Flags }.LoadConfiguration();

        config.RoomPoolOption.Should().Be(RoomPoolOption.V5_0);
        config.Includev4_0Rooms.Should().Be(replay.Includev4_0Rooms);
        config.Includev5_0Rooms.Should().Be(replay.Includev5_0Rooms);
        config.IncludeVanillaRooms.Should().Be(replay.IncludeVanillaRooms);
        config.UpdatedHud.Should().BeFalse();
    }

    [TestMethod]
    public void RejectsFlagsAndConfigurationTogetherBeforeReadingEitherInput()
    {
        var exitCode = CommandLine.Program.Main(["-f", "invalid", "-c", path]);

        exitCode.Should().Be(-1);
    }
}
