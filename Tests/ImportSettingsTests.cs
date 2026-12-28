using CrossPlatformUI;
using Desktop.Common;

namespace Z2Randomizer.Tests;

[TestClass]
public class ImportSettingsTests
{
    [TestMethod]
    public void OnlyTheFirstStartCopiesTheOfficialSettings()
    {
        var root = Directory.CreateTempSubdirectory("z2r-import").FullName;
        try
        {
            string official = Path.Combine(root, "official"), own = Path.Combine(root, "own");
            string officialFile = Path.Combine(official, App.SETTINGS_FILENAME), ownFile = Path.Combine(own, App.SETTINGS_FILENAME);
            Directory.CreateDirectory(official);
            File.WriteAllText(officialFile, "first");
            File.WriteAllText(Path.Combine(official, "CustomRoomPool.yaml"), "pool");

            DesktopFileService.ImportSettings(official, own);

            Assert.AreEqual("first", File.ReadAllText(ownFile));
            Assert.AreEqual("pool", File.ReadAllText(Path.Combine(own, "CustomRoomPool.yaml")));

            File.WriteAllText(ownFile, "changed in the beta");
            DesktopFileService.ImportSettings(official, own);

            Assert.AreEqual("changed in the beta", File.ReadAllText(ownFile));
            Assert.AreEqual("first", File.ReadAllText(officialFile));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void WithoutOfficialSettingsTheFolderStartsEmpty()
    {
        var root = Directory.CreateTempSubdirectory("z2r-import").FullName;
        try
        {
            var own = Path.Combine(root, "own");
            DesktopFileService.ImportSettings(Path.Combine(root, "missing"), own);
            Assert.IsEmpty(Directory.GetFileSystemEntries(own));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
