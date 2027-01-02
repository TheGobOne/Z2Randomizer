using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using ReactiveUI;
using ReactiveUI.Binding;
using RUISG = ReactiveUI.SourceGenerators;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using RxVoid = ReactiveUI.Primitives.RxVoid;
using Z2Randomizer.RandomizerCore;
using Z2Randomizer.RandomizerCore.Sidescroll.Room;
using CrossPlatformUI.Presets;
using CrossPlatformUI.Services;
using CrossPlatformUI.ViewModels.Tabs;

namespace CrossPlatformUI.ViewModels;

public partial class RandomizerViewModel : ReactiveObject, IRoutableViewModel, IActivatableViewModel
{
    [JsonIgnore]
    public IObservable<string> GenerationHint { get; }

    [RUISG.Reactive]
    public partial bool FlagsValid { get; set; } = true;

    [JsonIgnore]
    [RUISG.Reactive]
    public partial string RoomPoolText { get; private set; } = "";

    [JsonIgnore]
    [RUISG.Reactive]
    public partial bool IsLoadingCustomRooms { get; private set; }

    [JsonIgnore]
    [RUISG.Reactive]
    public partial bool CustomRoomsReady { get; private set; }

    [JsonIgnore]
    [RUISG.Reactive]
    public partial IReadOnlyList<string> RoomPoolFiles { get; private set; } = [];

    /// <summary>The saved pool file, or null until it is listed, because the drop-down only shows a listed item.</summary>
    [JsonIgnore]
    public string? SelectedRoomPoolFile
    {
        get => RoomPoolFiles.FirstOrDefault(f => f.Equals(Main.Config.CustomRoomPoolFile, StringComparison.OrdinalIgnoreCase));
        // The drop-down sends null when its list changes. That must not erase the saved choice.
        set { if (value != null) { Main.Config.CustomRoomPoolFile = value; } }
    }

    // The browser version has no local page, so it does not show the button.
    private static readonly FileInfo roomPickerPage = new(Path.Combine(AppContext.BaseDirectory, "room-picker.html"));

    [JsonIgnore]
    public bool HasRoomPicker => roomPickerPage.Exists;

    private CancellationTokenSource? customRoomRefresh;
    private bool suppressRoomInputRefresh;
    private (string Rooms, string Spec, RoomDiagnostic[] Warnings)? acknowledgedWarnings;
    // Set when the app had to pick another pool file, until the player has seen the message.
    private RoomDiagnostic? missingPoolFile;

    private static bool IsFlagStringValid(string flags) => FlagPasteParser.IsValidFlagString(flags);

    [JsonIgnore]
    public string FlagInput { get; set { field = value.Trim(); this.RaisePropertyChanged(); } } = "";

    [JsonIgnore]
    public string Seed
    {
        get => Main.Config.Seed ?? "";
        set
        {
            Main.Config.Seed = value.Trim();
            this.RaisePropertyChanged();
        }
    }

    [RUISG.Reactive]
    public partial string ThemeVariantName { get; set; } = "";

    [JsonIgnore]
    public string AppVersion
    {
        get => $"Z2R {App.Version}";
    }

    // Remembers the selected tab between app restarts.
    [RUISG.Reactive]
    public partial int CurrentTabIndex { get; set; }

    // This remembers the preset you had selected in the list between app restarts (not which preset you *loaded*)
    public string? SelectedPresetName { get; set; }

    [JsonConstructor]
#pragma warning disable CS8618 
    public RandomizerViewModel() {}
#pragma warning restore CS8618
    public RandomizerViewModel(MainViewModel main)
    {
        Main = main;
        HostScreen = Main;
        PresetViewModel = new(Main);
        SearchViewModel = new(Main);
        SearchViewModel.SearchStarted += (_, _) => OpenSearch();
        SearchViewModel.SearchEnded += OnSearchEnded;
        Activator = new ViewModelActivator();

        RerollSeed = ReactiveCommand.Create(() =>
        {
            Main.Config.Seed = new System.Random().Next(0, 999999999).ToString();
        });

        LoadRom = ReactiveCommand.CreateFromObservable(
            () => Main.Router.Navigate.Execute(Main.RomFileViewModel)
        );

        SaveFolder = ReactiveCommand.CreateFromTask(async () =>
        {
            var folder = await SelectSaveFolder();
            if (!string.IsNullOrEmpty(folder))
            {
                Main.OutputFilePath = folder;
            }
        });

        CheckForUpdates = ReactiveCommand.CreateFromTask(async () =>
        {
            var checkUpdateService = App.Current?.Services?.GetService<ICheckUpdateService>();
            if (checkUpdateService == null)
            {
                throw new Exception("Unable to load update service");
            }
            await checkUpdateService.CheckUpdate();
        });

        ToggleTheme = ReactiveCommand.Create(() =>
        {
            ThemeVariantName = App.Current?.ActualThemeVariant == ThemeVariant.Dark
                ? nameof(ThemeVariant.Light)
                : nameof(ThemeVariant.Dark);
        });

        var generationState = this.WhenAnyValue(
                vm => vm.Main.GenerateRomViewModel.IsRunning,
                vm => vm.Main.RomFileViewModel.HasRomData,
                vm => vm.FlagsValid,
                vm => vm.Main.Config.Seed,
                vm => vm.Main.Config.RoomPoolOption,
                vm => vm.CustomRoomsReady,
                GetGenerationState)
            .DistinctUntilChanged()
            .Replay(1)
            .RefCount();

        GenerationHint = generationState.Select(state => state.Hint);
        var canGenerate = generationState.Select(state => state.CanGenerate).DistinctUntilChanged();

        Generate = ReactiveCommand.CreateFromTask(async () =>
        {
            if (Main.Config.RoomPoolOption != RoomPoolOption.CUSTOM)
            {
                Main.GenerateRomViewModel.Open(null);
                return;
            }

            var snapshot = await RefreshRoomPool();
            if (snapshot != null && Main.Config.RoomPoolOption == RoomPoolOption.CUSTOM)
            {
                Main.GenerateRomViewModel.Open(snapshot);
            }
        }, canGenerate);

        var canReload = Main.RomFileViewModel.HasRomDataObservable
            .CombineLatest(this.WhenAnyValue(x => x.IsLoadingCustomRooms), (hasRom, loading) => hasRom && !loading);
        ReloadRooms = ReactiveCommand.CreateFromTask(async () =>
        {
            suppressRoomInputRefresh = true;
            try { await RefreshRoomPoolFiles(); }
            finally { suppressRoomInputRefresh = false; }
            await RefreshRoomPool(reviewAgain: true);
        }, canReload);

        CreateCustomRooms = ReactiveCommand.CreateFromTask<Control>(async control =>
        {
            var topLevel = TopLevel.GetTopLevel(control);
            if (topLevel is not null)
            {
                await topLevel.Launcher.LaunchFileInfoAsync(roomPickerPage);
            }
        });

        VisitDiscord = ReactiveCommand.CreateFromTask<Control>(async control =>
        {
            var topLevel = TopLevel.GetTopLevel(control);
            if (topLevel is not null)
            {
                await topLevel.Launcher.LaunchUriAsync(new Uri("https://discord.com/invite/BsK47Nsrde"));
            }
        });

        VisitWiki = ReactiveCommand.CreateFromTask<Control>(async control =>
        {
            var topLevel = TopLevel.GetTopLevel(control);
            if (topLevel is not null)
            {
                await topLevel.Launcher.LaunchUriAsync(new Uri("https://github.com/Ellendar/Z2Randomizer/wiki"));
            }
        });

        VisitThirdPartyNotices = ReactiveCommand.CreateFromTask<Control>(async control =>
        {
            var topLevel = TopLevel.GetTopLevel(control);
            if (topLevel is not null)
            {
                await topLevel.Launcher.LaunchUriAsync(new Uri("https://github.com/TheGobOne/Z2Randomizer/blob/main/THIRD-PARTY-NOTICES.md"));
            }
        });

        this.WhenActivated(OnActivate);
    }

    /// <summary>Lists the pool files, and picks another one when the saved choice is gone.</summary>
    /// <returns>True when the choice changed. That change starts its own room refresh.</returns>
    private async Task<bool> RefreshRoomPoolFiles()
    {
        var roomLoader = App.Current!.Services!.GetRequiredService<RoomLoaderService>();
        var files = await roomLoader.ListRoomPools();
        // Replacing an identical list would make the drop-down clear its selection.
        if (!files.SequenceEqual(RoomPoolFiles)) { RoomPoolFiles = files; }
        var saved = Main.Config.CustomRoomPoolFile;
        var matched = files.FirstOrDefault(f => f.Equals(saved, StringComparison.OrdinalIgnoreCase));
        if (matched != null && matched != saved)
        {
            Main.Config.CustomRoomPoolFile = matched;
        }
        bool replaceSaved = files.Count != 0 && matched == null;
        if (replaceSaved)
        {
            var replacement = files.FirstOrDefault(f => f.Equals(CustomRoomLoader.SpecFilename, StringComparison.OrdinalIgnoreCase)) ?? files[0];
            missingPoolFile = new("MissingRoomPoolFile", RoomDiagnosticSeverity.Warning, "", null, null, false,
                $"{saved} is not in the {CustomRoomLoader.SpecFolder} folder. The Pool File is now {replacement}. To use {saved} again, put it back, press Reload Rooms and choose it.");
            Main.Config.CustomRoomPoolFile = replacement;
        }
        this.RaisePropertyChanged(nameof(SelectedRoomPoolFile));
        return Main.Config.CustomRoomPoolFile != saved;
    }

    private static (bool CanGenerate, string Hint) GetGenerationState(
        bool isRunning, bool hasRom, bool flagsValid, string? seed, RoomPoolOption roomPool, bool customRoomsReady)
    {
        if (isRunning) return (false, "Generating…");
        if (!hasRom) return (false, "Provide a Zelda II ROM to enable generation");
        if (!flagsValid) return (false, "Enter a valid flag string or load a preset");
        if (string.IsNullOrWhiteSpace(seed)) return (false, "Enter a seed or tap the dice to roll one");
        if (roomPool == RoomPoolOption.CUSTOM && !customRoomsReady) return (false, "Check the custom room pool");
        return (true, "Ready to generate");
    }

    private async Task<CustomRoomSnapshot?> RefreshRoomPool(bool reviewAgain = false)
    {
        customRoomRefresh?.Cancel();
        Main.RoomDiagnostics.Dismiss();
        CustomRoomsReady = false;
        var rom = Main.RomFileViewModel.RomData;
        var option = Main.Config.RoomPoolOption;
        if (option != RoomPoolOption.CUSTOM || rom.Length == 0)
        {
            customRoomRefresh = null;
            IsLoadingCustomRooms = false;
            RoomPoolText = option switch
            {
                RoomPoolOption.USE_CHECKBOXES => "",
                RoomPoolOption.CUSTOM => "Select a base ROM to load custom rooms.",
                _ => RoomPoolConfigs.Get(option).Description,
            };
            return null;
        }

        using var refresh = new CancellationTokenSource();
        customRoomRefresh = refresh;
        IsLoadingCustomRooms = true;
        RoomPoolText = "Loading custom rooms…";
        try
        {
            var roomLoader = App.Current!.Services!.GetRequiredService<RoomLoaderService>();
            var snapshot = await roomLoader.LoadCustomRooms(new VanillaRoomData(rom), Main.Config.CustomRoomPoolFile, refresh.Token);
            refresh.Token.ThrowIfCancellationRequested();

            var diagnostics = snapshot.Result.Diagnostics;
            if (snapshot.Result.LoadedRoomsHash is not { } hash)
            {
                RoomPoolText = "Custom rooms could not be loaded.";
                await Main.RoomDiagnostics.ShowAsync(diagnostics, allowContinue: false);
                return null;
            }

            RoomPoolText = $"{snapshot.Spec.Description}\n\n(Pool hash: {snapshot.Spec.Hash}, rooms hash: {hash})".TrimStart();
            RoomDiagnostic[] warnings = missingPoolFile is { } missing ? [missing, .. diagnostics] : [.. diagnostics];
            bool accepted = true;
            if (warnings.Length != 0 && (reviewAgain || acknowledgedWarnings is not { } previous ||
                previous.Rooms != hash || previous.Spec != snapshot.Spec.Hash || !previous.Warnings.SequenceEqual(warnings)))
            {
                accepted = await Main.RoomDiagnostics.ShowAsync(warnings, allowContinue: true);
                refresh.Token.ThrowIfCancellationRequested();
                missingPoolFile = null;
                if (accepted) { acknowledgedWarnings = (hash, snapshot.Spec.Hash, warnings); }
                else { acknowledgedWarnings = null; }
            }
            CustomRoomsReady = true;
            return accepted ? snapshot : null;
        }
        catch (OperationCanceledException) when (refresh.IsCancellationRequested) { return null; }
        catch (Exception exception)
        {
            if (refresh.IsCancellationRequested) { return null; }
            NLog.LogManager.GetCurrentClassLogger().Error(exception, "Unable to load custom rooms.");
            RoomPoolText = "Custom rooms could not be loaded.";
            string message = exception is UserFacingException ? exception.Message : "Unable to read the room files. See the application log for details.";
            await Main.RoomDiagnostics.ShowAsync([new("CustomRoomLoadFailed", RoomDiagnosticSeverity.Error, "", null, null, false, message)], allowContinue: false);
            return null;
        }
        finally
        {
            if (ReferenceEquals(customRoomRefresh, refresh))
            {
                customRoomRefresh = null;
                IsLoadingCustomRooms = false;
            }
        }
    }

    public static async Task<string?> SelectSaveFolder()
    {
        var fileDialog = App.Current?.Services?.GetService<IFileDialogService>()!;
        var folder = await fileDialog.OpenFolderAsync();
        Uri? path = folder?.Path;
        // both LocalPath and TryGetLocalPath() throw for non-absoloute URIs
        string? localPath = path?.IsAbsoluteUri == true
            ? path.LocalPath
            : path?.OriginalString;
        return localPath;
    }

    private void OnActivate(MultipleDisposable disposables)
    {
        var loadedFlags = Main.Config.SerializeFlags(); // this serializes the configuration
        var defaultFlags = new RandomizerConfiguration().SerializeFlags();
        // If the flags are entirely default, use the vanilla preset
        if (loadedFlags == defaultFlags)
        {
            Main.Config.DeserializeFlags(VanillaPreset.Preset.SerializeFlags());
        }

        var roomInputs = Main.RomFileViewModel.RomDataObservable.CombineLatest(
            Main.WhenAnyValue(x => x.Config.RoomPoolOption), Main.WhenAnyValue(x => x.Config.CustomRoomPoolFile),
            (rom, option, poolFile) => (rom, option, poolFile)).DistinctUntilChanged();
        SubscribeExtensions.Subscribe(roomInputs, async inputs =>
        {
            if (suppressRoomInputRefresh) { return; }
            try
            {
                // Changing the saved choice raises this again, so the refresh waits for that pass.
                if (inputs.option == RoomPoolOption.CUSTOM && await RefreshRoomPoolFiles()) { return; }
                await RefreshRoomPool();
            }
            catch (Exception exception)
            {
                NLog.LogManager.GetCurrentClassLogger().Error(exception, "Unable to refresh custom room pool.");
            }
        })
            .DisposeWith(disposables);

        // The flags that the app wrote itself. Reading them back would clear the options that they leave out.
        string currentFlags = "";

        // flag updates from RandomizerConfiguration always overwrites our flag input
        SubscribeExtensions.Subscribe(Main.FlagsObservable, flags =>
        {
            currentFlags = flags;
            FlagsValid = true;
            FlagInput = flags;
        })
            .DisposeWith(disposables);

        SubscribeExtensions.Subscribe(
            this.WhenAnyValue(viewModel => viewModel.FlagInput),
            input =>
            {
                FlagsValid = input == currentFlags || IsFlagStringValid(input);
                if (FlagsValid && input != currentFlags)
                {
                    Main.Config.DeserializeFlags(input);
                }
            })
            .DisposeWith(disposables);

        SubscribeExtensions.Subscribe(
            Main.Config.WhenAnyValue(x => x.Seed).Select(_ => RxVoid.Default),
            _ => this.RaisePropertyChanged(nameof(Seed)))
            .DisposeWith(disposables);

        // ReactiveUI.Validation (latest 7.1.0) is not updated to ReactiveUI 24 and can't be used
        // this.ValidationRule(viewModel => viewModel.FlagsValid, this.WhenAnyValue(x => x.FlagsValid), "Invalid Flags");

        AddValidationRules(disposables);
    }

    /// <summary>
    /// Opens the search results, remembering the tab the user came from.
    /// </summary>
    internal void OpenSearch()
    {
        if (SearchTabIndex < 0)
        {
            return;
        }

        if (CurrentTabIndex == SearchTabIndex)
        {
            return;
        }

        tabIndexBeforeSearch = CurrentTabIndex;
        CurrentTabIndex = SearchTabIndex;
    }

    /// <summary>
    /// The search box was emptied, so the tabs take over again.
    /// </summary>
    private void OnSearchEnded(object? sender, EventArgs e)
    {
        if (SearchTabIndex < 0)
        {
            return;
        }

        // The user moved on to another tab while searching; leave them there.
        if (CurrentTabIndex != SearchTabIndex)
        {
            tabIndexBeforeSearch = -1;
            return;
        }

        if (tabIndexBeforeSearch >= 0)
        {
            CurrentTabIndex = tabIndexBeforeSearch;
        }

        tabIndexBeforeSearch = -1;
    }

    private void AddValidationRules(MultipleDisposable disposables)
    {
        SubscribeExtensions.Subscribe(
            Main.Config.WhenAnyValue(
                x => x.ShuffleOverworldEnemies,
                x => x.ShufflePalaceEnemies,
                (a,b) => (a ?? true) || (b ?? true)
            ),
            _ =>
        {
            var overworldEnemyShuffle = Main.Config.ShuffleOverworldEnemies ?? true;
            var palaceEnemyShuffle = Main.Config.ShufflePalaceEnemies ?? true;
            if (!overworldEnemyShuffle && !palaceEnemyShuffle)
            {
                Main.Config.MixLargeAndSmallEnemies = false;
            }
            if (!palaceEnemyShuffle)
            {
                Main.Config.DripperEnemyOption = DripperEnemyOption.ONLY_BOTS;
                Main.Config.GeneratorsAlwaysMatch = false;
            }
        })
            .DisposeWith(disposables);

        // When PalaceItems and OverworldItems are off, then don't allow MixingOverworldAndPalaceItems
        SubscribeExtensions.Subscribe(
            Main.Config.WhenAnyValue(
                x => x.ShufflePalaceItems,
                x => x.ShuffleOverworldItems,
                (palaceItems, overworldItems) =>
                    !(palaceItems ?? true) || !(overworldItems ?? true)
            ),
            disabled =>
        {
            if (disabled)
            {
                Main.Config.MixOverworldAndPalaceItems = false;
            }
        })
            .DisposeWith(disposables);

        SubscribeExtensions.Subscribe(
            Main.Config.WhenAnyValue(x => x.ShuffleEncounters).Select(value => value == false),
            disabled =>
        {
            if (!disabled) return;
            Main.Config.IncludeLavaInEncounterShuffle = false;
            Main.Config.AllowUnsafePathEncounters = false;
        })
            .DisposeWith(disposables);

        // If shuffle palaces is off, then don't allow shuffling GP
        SubscribeExtensions.Subscribe(
            Main.Config.WhenAnyValue(x => x.PalacesCanSwapContinents).Select(value => value == false),
            disabled =>
            {
                if (!disabled)
                    return;
                Main.Config.ShuffleGP = false;
            })
            .DisposeWith(disposables);

        SubscribeExtensions.Subscribe(Main.WhenAnyValue(x => x.ShuffleAllExpState), x =>
        {
            if (!x)
                return;
            Main.Config.ShuffleAttackExperience = true;
            Main.Config.ShuffleMagicExperience = true;
            Main.Config.ShuffleLifeExperience = true;
        })
            .DisposeWith(disposables);

        SubscribeExtensions.Subscribe(
            Main.Config.WhenAnyValue(x => x.ShuffleAttackExperience, x => x.ShuffleMagicExperience, x => x.ShuffleLifeExperience)
                .Select(t => t.Property1 && t.Property2 && t.Property3)
                .DistinctUntilChanged(),
            all => Main.ShuffleAllExpState = all)
            .DisposeWith(disposables);

        // At most one of the "no duplicate rooms" settings may be on:
        // checking either clears the other (was view code-behind before).
        SubscribeExtensions.Subscribe(Main.Config.WhenAnyValue(x => x.NoDuplicateRoomsByLayout), byLayout =>
        {
            if (byLayout)
                Main.Config.NoDuplicateRoomsByEnemies = false;
        })
            .DisposeWith(disposables);

        SubscribeExtensions.Subscribe(Main.Config.WhenAnyValue(x => x.NoDuplicateRoomsByEnemies), byEnemies =>
        {
            if (byEnemies)
                Main.Config.NoDuplicateRoomsByLayout = false;
        })
            .DisposeWith(disposables);
    }

    [JsonIgnore]
    public bool IsDesktop { get; } = !OperatingSystem.IsBrowser();
    [JsonIgnore]
    public bool CanCheckForUpdates { get; } = App.CheckUpdateService != null;

    [JsonIgnore]
    public MainViewModel Main { get; }
    public PresetsViewModel PresetViewModel { get; }

    /// <summary>
    /// Searches the flag controls by caption and shows the matches.
    /// </summary>
    [JsonIgnore]
    public SearchViewModel SearchViewModel { get; }

    private int searchTabIndex = -1;

    /// <summary>
    /// Where the "Search" tab sits in the view's tab strip. The view reports it
    /// (the tabs are declared in XAML), so reordering them cannot desynchronize
    /// this.
    /// </summary>
    [JsonIgnore]
    public int SearchTabIndex
    {
        get => searchTabIndex;
        set
        {
            if (searchTabIndex == value)
            {
                return;
            }

            searchTabIndex = value;

            // A session that ended on the Search tab has no search to show, so
            // the app does not come back to it.
            if (value >= 0 &&
                !SearchViewModel.HasQuery &&
                CurrentTabIndex == value)
            {
                CurrentTabIndex = 0;
            }
        }
    }

    /// <summary>The tab the user was on before the search took over.</summary>
    private int tabIndexBeforeSearch = -1;

    [JsonIgnore]
    public ReactiveCommand<RxVoid, RxVoid> RerollSeed { get; }
    [JsonIgnore]
    public ReactiveCommand<RxVoid, RxVoid> Generate { get; }
    [JsonIgnore]
    public ReactiveCommand<RxVoid, RxVoid> ReloadRooms { get; }
    [JsonIgnore]
    public ReactiveCommand<Control, RxVoid> CreateCustomRooms { get; }
    [JsonIgnore]
    public ReactiveCommand<RxVoid, RxVoid> SaveFolder { get; }
    [JsonIgnore]
    public ReactiveCommand<RxVoid, RxVoid> CheckForUpdates { get; }
    [JsonIgnore]
    public ReactiveCommand<RxVoid, RxVoid> ToggleTheme { get; }
    [JsonIgnore]
    public ReactiveCommand<Control, RxVoid> VisitDiscord { get; }
    [JsonIgnore]
    public ReactiveCommand<Control, RxVoid> VisitWiki { get; }

    [JsonIgnore]
    public ReactiveCommand<Control, RxVoid> VisitThirdPartyNotices { get; }
    [JsonIgnore]
    public ReactiveCommand<RxVoid, IRoutableViewModel> LoadRom { get; }

    // Unique identifier for the routable view model.
    [JsonIgnore]
    public string UrlPathSegment { get; } = Guid.NewGuid().ToString()[..5];
    [JsonIgnore]
    public IScreen HostScreen { get; }
    [JsonIgnore]
    public ViewModelActivator Activator { get; }
}
