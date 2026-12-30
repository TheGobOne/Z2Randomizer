using Desktop.Common;
using FluentAssertions;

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
