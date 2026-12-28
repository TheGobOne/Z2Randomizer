using System;
using System.Linq;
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

    [GeneratedRegex(@"^gob-stuff-beta-(\d+)$")]
    private static partial Regex BetaTag();

    private static int? SingleBetaNumber(string tag) =>
        BetaTag().Match(tag.Trim()) is { Success: true } match && int.TryParse(match.Groups[1].Value, out var number) ? number : null;

    // The highest beta number in one or more comma-joined tags such as gob-stuff-beta-3.
    public static int? BetaNumber(string tag) =>
        tag.Split(',').Select(SingleBetaNumber).Max();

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
                && SingleBetaNumber(release.GetProperty("tag_name").GetString() ?? "") is { } number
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
        {
            if (App.TopLevel?.DataContext is not MainViewModel main) { return; }
            if (!always && (main.GenerateRomDialogOpen || main.RoomDiagnostics.IsOpen || main.SaveNewPresetDialogOpen
                || main.RemovePresetDialogOpen || main.UpdatePresetDialogOpen || main.UpdateNoticeDialogOpen))
            {
                return;
            }
            main.UpdateNoticeViewModel.Show(heading, message, url);
        });
        try
        {
            var newest = Newest(await Http.GetStringAsync(ReleasesUrl));
            if (newest is { } latest && latest.Number > mine)
            {
                Say($"Beta {latest.Number} is out", $"You have beta {mine}. The new beta is on GitHub.", latest.Url);
            }
            else if (always)
            {
                Say("No newer beta found", $"You have beta {mine}.");
            }
        }
        catch (Exception e)
        {
            if (always) { Say("Could not check for updates", e.Message); }
        }
    }
}
