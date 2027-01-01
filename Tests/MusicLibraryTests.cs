using FluentAssertions;
using FtRandoLib.Importer;
using Z2Randomizer.RandomizerCore;

namespace Z2Randomizer.Tests;

[TestClass]
public class MusicLibraryTests
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory();

    [TestCleanup]
    public void Cleanup() => folder.Delete(recursive: true);

    [TestMethod]
    [DataRow("broken.json", "{\"groups\": [")]
    [DataRow("broken.yaml", "groups: [")]
    public void InvalidLibraryNamesTheFileAndKeepsParserDetails(string filename, string contents)
    {
        var path = Path.Combine(folder.FullName, filename);
        File.WriteAllText(path, contents);
        var importer = new Z2Importer(new SimpleRomAccess([]), []);

        Action load = () => MusicRandomizer.LoadLibrariesSongs([path],
            data => filename.EndsWith(".json")
                ? importer.LoadFtJsonLibrarySongs(data)
                : importer.LoadFtYamlLibrarySongs(data),
            true, []);

        var error = load.Should().Throw<UserFacingException>().Which;
        error.Heading.Should().Be("Custom Music Error");
        error.Message.Should().Contain(filename).And.Contain("On line ");
        error.InnerException.Should().BeNull();
    }

    [TestMethod]
    public void MissingLibraryNamesTheFileWithoutWrappingTheReadError()
    {
        var path = Path.Combine(folder.FullName, "missing.json");

        Action load = () => MusicRandomizer.LoadLibrariesSongs([path], _ => [], true, []);

        var error = load.Should().Throw<UserFacingException>().Which;
        error.Message.Should().Contain("missing.json");
        error.InnerException.Should().BeNull();
    }
}
