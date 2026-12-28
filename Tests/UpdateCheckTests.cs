using CrossPlatformUI.Services;

namespace Z2Randomizer.Tests;

[TestClass]
public class UpdateCheckTests
{
    [TestMethod]
    [DataRow("gob-stuff-beta-3", 3)]
    [DataRow("gob-stuff-beta-12,gob-stuff", 12)]
    [DataRow("gob-stuff-beta-3,gob-stuff-beta-4", 4)]
    [DataRow("test-gob-stuff-beta-99", null)]
    [DataRow("gob-stuff-beta-4-rc1", null)]
    [DataRow("v5.2.5", null)]
    [DataRow("", null)]
    public void TheBetaNumberComesFromTheTag(string tag, int? expected)
    {
        Assert.AreEqual(expected, GitHubCheckUpdateService.BetaNumber(tag));
    }

    [TestMethod]
    public void TheNewestBetaIsTheHighestOneThatIsPublishedOnTheForksPage()
    {
        const string repo = "https://github.com/TheGobOne/Z2Randomizer/releases/tag/";
        string Release(string tag, bool draft = false, string? url = null) =>
            $$"""{"tag_name":"{{tag}}","draft":{{(draft ? "true" : "false")}},"html_url":"{{url ?? repo + tag}}"}""";
        var json = "[" + string.Join(",",
            Release("gob-stuff-beta-4", draft: true),
            Release("v5.2.5"),
            Release("gob-stuff-beta-3"),
            Release("gob-stuff-beta-9", url: "https://example.com/beta-9"),
            Release("gob-stuff-beta-2")) + "]";

        var newest = GitHubCheckUpdateService.Newest(json);

        Assert.AreEqual(3, newest!.Value.Number);
        Assert.AreEqual(repo + "gob-stuff-beta-3", newest.Value.Url);
        Assert.IsNull(GitHubCheckUpdateService.Newest("[]"));
    }
}
