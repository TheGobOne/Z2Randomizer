using System;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia.Threading;
using CrossPlatformUI.ViewModels;

namespace CrossPlatformUI.Services;

// Looks for a newer Gob Stuff beta in the releases of the fork. It reads the list and downloads nothing.
public partial class GitHubCheckUpdateService : ICheckUpdateService
{
    private const string Repo = "https://github.com/TheGobOne/Z2Randomizer/";
    private const string ReleasesUrl = "https://api.github.com/repos/TheGobOne/Z2Randomizer/releases?per_page=30";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    static GitHubCheckUpdateService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("Z2Randomizer-gob-stuff"); // GitHub rejects requests without one
    }

    [GeneratedRegex(@"gob-stuff-beta-(\d+)")]
    private static partial Regex BetaTag();

    // The number in a tag such as gob-stuff-beta-3. A build without such a tag has no number to compare.
    public static int? BetaNumber(string tag) =>
        BetaTag().Match(tag) is { Success: true } match && int.TryParse(match.Groups[1].Value, out var number) ? number : null;

    public static bool IsBetaBuild => !Z2Randomizer.GitInfo.IsDirty && BetaNumber(Z2Randomizer.GitInfo.Tag) is not null;

    // The newest beta in a GitHub releases list: its number and its page.
    public static (int Number, string Url)? Newest(string releasesJson)
    {
        using var releases = JsonDocument.Parse(releasesJson);
        (int Number, string Url)? newest = null;
        foreach (var release in releases.RootElement.EnumerateArray())
        {
            var url = release.GetProperty("html_url").GetString() ?? "";
            if (!release.GetProperty("draft").GetBoolean() && url.StartsWith(Repo, StringComparison.Ordinal)
                && BetaNumber(release.GetProperty("tag_name").GetString() ?? "") is { } number
                && number > (newest?.Number ?? 0))
            {
                newest = (number, url);
            }
        }
        return newest;
    }

    // The menu item: always tells the user what it found.
    public Task CheckUpdate() => Check(always: true);

    // At start: speaks up only when a newer beta exists.
    public Task CheckAtStart() => Check(always: false);

    private static async Task Check(bool always)
    {
        if (BetaNumber(Z2Randomizer.GitInfo.Tag) is not { } mine) { return; }
        void Say(string heading, string message, string? url = null) => Dispatcher.UIThread.Post(() =>
            (App.TopLevel?.DataContext as MainViewModel)?.UpdateNoticeViewModel.Show(heading, message, url));
        try
        {
            var newest = Newest(await Http.GetStringAsync(ReleasesUrl));
            if (newest is { } latest && latest.Number > mine)
            {
                Say($"Beta {latest.Number} is out", $"You have beta {mine}. The new beta is on GitHub.", latest.Url);
            }
            else if (always)
            {
                Say("You have the newest beta", $"Beta {mine} is the newest beta on GitHub.");
            }
        }
        catch (Exception e)
        {
            if (always) { Say("Could not check for updates", e.Message); }
        }
    }
}
