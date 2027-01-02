using CrossPlatformUI.Services;
using Desktop.Common;
using FluentAssertions;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;

namespace Z2Randomizer.Tests;

[TestClass]
public class DesktopFileServiceTests
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory();

    [TestInitialize]
    public void EnablePortableMode() =>
        File.WriteAllText(Path.Combine(folder.FullName, "portable_mode.txt"), "");

    [TestCleanup]
    public void Cleanup() => folder.Delete(recursive: true);

    [TestMethod]
    public async Task CustomRoomPoolLoadsFromRoomPoolsAndUserSettingsOverridesBundled()
    {
        var loader = new RoomLoaderService(new DesktopFileService(folder.FullName));
        var filename = CustomRoomLoader.SpecFilename;
        Directory.CreateDirectory(Path.Combine(folder.FullName, CustomRoomLoader.SpecFolder));
        File.WriteAllText(Path.Combine(folder.FullName, CustomRoomLoader.SpecFolder, filename), "name: Beside executable");

        var bundled = await loader.GetRoomPoolSpec(filename);
        bundled.Should().BeEquivalentTo(new { Name = "Beside executable" });

        File.WriteAllText(Path.Combine(folder.FullName, "Settings", CustomRoomLoader.SpecFolder, filename), "name: Settings");
        var overridden = await loader.GetRoomPoolSpec(filename);
        overridden.Should().BeEquivalentTo(new { Name = "Settings" });
    }

    [TestMethod]
    [DataRow("Sprites")]
    [DataRow("Settings")]
    public void ConflictingFileIsPreservedAndIdentifiedInStartupError(string name)
    {
        var path = Path.Combine(folder.FullName, name);
        File.WriteAllText(path, "keep me");

        Action start = () => new DesktopFileService(folder.FullName);

        var error = start.Should().Throw<IOException>().Which;
        error.Message.Should().Contain(path).And.Contain("Move or rename");
        File.ReadAllText(path).Should().Be("keep me");
    }

    [TestMethod]
    public void StartupCreatesMissingFoldersAndAcceptsExistingOnes()
    {
        _ = new DesktopFileService(folder.FullName);
        Directory.Exists(Path.Combine(folder.FullName, "Sprites")).Should().BeTrue();
        Directory.Exists(Path.Combine(folder.FullName, "Settings")).Should().BeTrue();

        _ = new DesktopFileService(folder.FullName);
    }
}
