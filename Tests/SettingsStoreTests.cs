using System.Text.Json.Serialization.Metadata;
using Z2Randomizer.RandomizerCore;
using CrossPlatformUI;
using CrossPlatformUI.Services;
using CrossPlatformUI.ViewModels;
using Desktop.Common;
using FluentAssertions;

namespace Z2Randomizer.Tests;

[TestClass]
public class SettingsStoreTests
{
    // Use the configuration payload so deserialization does not need a running Avalonia app.
    private static readonly JsonTypeInfo<RandomizerConfiguration> TypeInfo = SerializationContext.ConfigurationReadTypeInfo;
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory();
    private string SettingsPath => Path.Combine(folder.FullName, App.SETTINGS_FILENAME);

    [TestInitialize]
    public void Setup() => File.WriteAllText(Path.Combine(folder.FullName, "portable_mode.txt"), "");

    private DesktopFileService CreateFileService() => new(folder.FullName);

    [TestCleanup]
    public void Cleanup() => folder.Delete(recursive: true);

    [TestMethod]
    public async Task FailedAutomaticSaveReturnsAWarningAndAllowsTheNextSave()
    {
        File.WriteAllText(SettingsPath, "{}");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().NotBeNull();

        using (File.Open(SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var warning = await store.TrySaveAsync(() => "{ }");
            warning.Should().Contain("settings could not be saved");
        }

        File.ReadAllText(SettingsPath).Should().Be("{}");
        var retryWarning = await store.TrySaveAsync(() => "{ }");
        retryWarning.Should().BeNull();
        File.ReadAllText(SettingsPath).Should().Be("{ }");
    }

    [TestMethod]
    public async Task SerializationFailureReturnsAWarningBeforeWritingTheFile()
    {
        File.WriteAllText(SettingsPath, "{}");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().NotBeNull();

        var warning = await store.TrySaveAsync(() => throw new System.Text.Json.JsonException());

        warning.Should().Contain("settings could not be saved");
        File.ReadAllText(SettingsPath).Should().Be("{}");
    }

    [TestMethod]
    public async Task FirstRunSavesWithoutWarning()
    {
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().BeNull();
        store.Warning.Should().BeNull();

        await store.TrySaveAsync(() => "{}");
        File.ReadAllText(SettingsPath).Should().Be("{}");
    }

    [TestMethod]
    public async Task ValidSettingsLoadAndSaveWithoutABackup()
    {
        File.WriteAllText(SettingsPath, "{}");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().NotBeNull();
        store.Warning.Should().BeNull();

        await store.TrySaveAsync(() => "{ }");
        File.ReadAllText(SettingsPath).Should().Be("{ }");
        File.Exists(SettingsPath + ".bad").Should().BeFalse();
    }

    [TestMethod]
    [DataRow("{")]
    [DataRow("")]
    [DataRow("null")]
    public async Task DamagedSettingsArePreservedBeforeSavingDefaults(string damaged)
    {
        File.WriteAllText(SettingsPath, damaged);
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().BeNull();
        store.Warning.Should().Contain(SettingsPath + ".bad");

        await store.TrySaveAsync(() => "{}");
        File.ReadAllText(SettingsPath + ".bad").Should().Be(damaged);
        File.ReadAllText(SettingsPath).Should().Be("{}");
    }

    [TestMethod]
    public async Task EarlierBackupSurvivesAnotherDamagedFile()
    {
        File.WriteAllText(SettingsPath + ".bad", "first");
        File.WriteAllText(SettingsPath, "second");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().BeNull();
        await store.TrySaveAsync(() => "{}");

        File.ReadAllText(SettingsPath + ".bad").Should().Be("first");
        var backup = Directory.GetFiles(folder.FullName, "*.bad").Single(path => path != SettingsPath + ".bad");
        store.Warning.Should().Contain(backup);
        File.ReadAllText(backup).Should().Be("second");
    }

    [TestMethod]
    public async Task FailedBackupPreventsEverySave()
    {
        Directory.CreateDirectory(SettingsPath + ".bad");
        File.WriteAllText(SettingsPath, "damaged");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().BeNull();
        store.CanSave.Should().BeFalse();

        var screen = new RomFileViewModel();
        screen.ShowSettingsWarning(store);
        screen.NeedsSettingsDecision.Should().BeTrue();
        screen.ContinueWithoutSaving();
        screen.NeedsSettingsDecision.Should().BeFalse();
        screen.Message.Should().Contain("will not be saved");

        await store.TrySaveAsync(() => "generation");
        await store.TrySaveAsync(() => "exit");
        File.ReadAllText(SettingsPath).Should().Be("damaged");
    }

    [TestMethod]
    public async Task DiscardReplacesDamagedSettingsImmediatelyAndRestoresSaving()
    {
        Directory.CreateDirectory(SettingsPath + ".bad");
        File.WriteAllText(SettingsPath, "damaged");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().BeNull();
        var screen = new RomFileViewModel();
        screen.ShowSettingsWarning(store);
        screen.NeedsSettingsDecision.Should().BeTrue();
        File.ReadAllText(SettingsPath).Should().Be("damaged");

        await screen.DiscardDamagedSettings();

        screen.NeedsSettingsDecision.Should().BeFalse();
        store.Warning.Should().BeNull();
        File.ReadAllText(SettingsPath).Should().Be("{}");
        var nextSession = new SettingsStore(CreateFileService(), SettingsPath);
        nextSession.Load(TypeInfo).Should().NotBeNull();
        nextSession.Warning.Should().BeNull();

        await store.TrySaveAsync(() => "{ }");
        File.ReadAllText(SettingsPath).Should().Be("{ }");
    }

    [TestMethod]
    public async Task FailedResetKeepsBothOptionsAvailableAndSavingDisabledUntilRetrySucceeds()
    {
        File.WriteAllText(SettingsPath, "original");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        var screen = new RomFileViewModel();
        using (File.Open(SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            store.Load(TypeInfo).Should().BeNull();
            screen.ShowSettingsWarning(store);
            await screen.DiscardDamagedSettings();
            screen.NeedsSettingsDecision.Should().BeTrue();
            screen.IsResettingSettings.Should().BeFalse();
            screen.Message.Should().Contain("Could not save");
        }

        await store.TrySaveAsync(() => "exit");
        File.ReadAllText(SettingsPath).Should().Be("original");
        await screen.DiscardDamagedSettings();
        screen.NeedsSettingsDecision.Should().BeFalse();
        File.ReadAllText(SettingsPath).Should().Be("{}");
    }

    [TestMethod]
    public async Task SuccessfulBackupDoesNotOfferDiscard()
    {
        File.WriteAllText(SettingsPath, "damaged");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        store.Load(TypeInfo).Should().BeNull();
        var screen = new RomFileViewModel();
        screen.ShowSettingsWarning(store);

        screen.NeedsSettingsDecision.Should().BeFalse();
        screen.Message.Should().Contain(SettingsPath + ".bad");
        await screen.DiscardDamagedSettings();
        File.Exists(SettingsPath).Should().BeFalse();
        File.ReadAllText(SettingsPath + ".bad").Should().Be("damaged");
    }

    [TestMethod]
    public async Task LockedSettingsStayProtectedAfterTheLockIsReleased()
    {
        File.WriteAllText(SettingsPath, "original");
        var store = new SettingsStore(CreateFileService(), SettingsPath);
        using (File.Open(SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            store.Load(TypeInfo).Should().BeNull();
            store.CanSave.Should().BeFalse();
        }

        await store.TrySaveAsync(() => "{}");
        File.ReadAllText(SettingsPath).Should().Be("original");
    }
}
