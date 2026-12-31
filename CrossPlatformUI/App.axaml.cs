using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;
using CrossPlatformUI.Services;
using CrossPlatformUI.ViewModels;
using CrossPlatformUI.Views;
using Z2Randomizer.RandomizerCore;

namespace CrossPlatformUI;

public sealed partial class App : Application // , IDisposable
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
#if DEBUG
        this.AttachDeveloperTools();
#endif

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        var versionString = version?.ToString(version.Revision > 0 ? 4 : 3);

#pragma warning disable CS0162 // Unreachable code detected
        IsOfficialRelease = versionString == Z2Randomizer.GitInfo.Tag && !Z2Randomizer.GitInfo.IsDirty;
        if (IsOfficialRelease)
        {
            Version = $"v{versionString}";
        }
        else if (!Z2Randomizer.GitInfo.IsDirty && Z2Randomizer.GitInfo.Tag != "")
        {
            Version = $"[{Z2Randomizer.GitInfo.Tag}]";
        }
        else if (!Z2Randomizer.GitInfo.IsDirty)
        {
            Version = $"[{Z2Randomizer.GitInfo.Branch}:{Z2Randomizer.GitInfo.Commit}]";
        }
        else
        {
            Version = $"[{Z2Randomizer.GitInfo.Branch}]";
        }
#pragma warning restore CS0162 // Unreachable code detected
#if DEBUG
        Version += " (Debug)";
#endif

        Title = $"Zelda II Randomizer {Version}";
    }

    public string? StartupError { get; set; }

    public static ServiceCollection? ServiceContainer;

    public static IFileSystemService? FileSystemService;
    public static ICheckUpdateService? CheckUpdateService;

    public static string Version = "";
    public static string Title = "";
    // Only official releases use the official updater, other builds would offer the official installer.
    public static bool IsOfficialRelease { get; private set; }
    public const string SETTINGS_FILENAME = "Settings_v5_1.json";

    public static TopLevel? TopLevel { get; private set; }

    private MainViewModel? main;
    private SettingsStore? settings;

    public override void OnFrameworkInitializationCompleted()
    {
        if (StartupError != null && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime lifetime)
        {
            lifetime.MainWindow = CreateStartupErrorWindow(StartupError);
            base.OnFrameworkInitializationCompleted();
            return;
        }

        ServiceContainer ??= new();
        ServiceContainer.AddSingleton<IFileDialogService>(x => new FileDialogService(TopLevel));
        ServiceContainer.AddSingleton(services => new RoomLoaderService(services.GetRequiredService<IFileSystemService>()));
        ServiceContainer.AddSingleton(services => new SpriteLoaderService(services.GetRequiredService<IFileSystemService>()));
        Services = ServiceContainer.BuildServiceProvider();
        settings = new SettingsStore(FileSystemService!, SETTINGS_FILENAME);
        main = settings.Load(SerializationContext.SettingsReadTypeInfo) ?? new MainViewModel();
        if (settings.Warning != null)
        {
            // The ROM is stored in settings, so a fresh session opens on the ROM screen.
            main.RomFileViewModel.ShowSettingsWarning(settings);
        }

        Bind(RequestedThemeVariantProperty, main.RandomizerViewModel.WhenAnyValue(vm => vm.ThemeVariantName)
            .Select(name => name switch
            {
                nameof(ThemeVariant.Dark) => ThemeVariant.Dark,
                nameof(ThemeVariant.Light) => ThemeVariant.Light,
                _ => ThemeVariant.Default,
            }));

        if (main.Config.SpriteName == CharacterSprite.RANDOM.DisplayName)
        {
            main.Config.Sprite = CharacterSprite.RANDOM;
        }
        else if (main.Config.SpriteName != CharacterSprite.LINK.DisplayName)
        {
            var spriteLoaderService = App.Current?.Services?.GetService<SpriteLoaderService>();
            Debug.Assert(spriteLoaderService != null);

            SubscribeExtensions.Subscribe(
                spriteLoaderService.Sprites
                    .Where(sprites => sprites.Count > 0)
                    .Take(1),
                sprites =>
                {
                    var sprite = sprites.FirstOrDefault(loaded => loaded.DisplayName == main.Config.SpriteName);
                    if (sprite != null)
                    {
                        main.Config.Sprite = sprite;
                    }
                });
        }

        switch (ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                desktop.Exit += (_, _) =>
                {
                    try
                    {
                        PersistStateInternal().Wait();
                    }
                    catch (Exception e)
                    {
                        NLog.LogManager.GetCurrentClassLogger().Error(e, "Unable to save the settings.");
                    }
                };
                // isLaunchingNew.OnNext(Unit.Default);
                var context = main;
                desktop.MainWindow = new MainWindow
                {
                    DataContext = context,
                    Position = new PixelPoint(context!.WindowPosition.X, context!.WindowPosition.Y),
                    Width = context.WindowSize.Width,
                    Height = context.WindowSize.Height,
                    Title = Title,
                };
                TopLevel = TopLevel.GetTopLevel(desktop.MainWindow)!;
                _ = (CheckUpdateService as GitHubCheckUpdateService)?.CheckAtStart();
                break;
            case ISingleViewApplicationLifetime singleViewPlatform:
                singleViewPlatform.MainView = new MainView
                {
                    DataContext = main
                };

                TopLevel = TopLevel.GetTopLevel(singleViewPlatform.MainView)!;
                break;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static Window CreateStartupErrorWindow(string message)
    {
        var close = new Button { Content = "Close", IsDefault = true, IsCancel = true };
        var window = new Window
        {
            Title = "Zelda II Randomizer could not start",
            Width = 500,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 16,
                Children =
                {
                    new ScrollViewer
                    {
                        MaxHeight = 320,
                        Content = new SelectableTextBlock
                        {
                            Text = message,
                            TextWrapping = Avalonia.Media.TextWrapping.Wrap
                        }
                    },
                    close
                }
            }
        };
        close.Click += (_, _) => window.Close();
        return window;
    }

    public static Task<string?> PersistState() => Current!.PersistStateInternal();

    private Task<string?> PersistStateInternal()
    {
        return Task.Run(() => settings!.TrySaveAsync(() =>
            JsonSerializer.Serialize(main!, SerializationContext.SettingsWriter.MainViewModel)));
    }

    public new static App? Current => Application.Current as App;

    /// <summary>
    /// Gets the <see cref="IServiceProvider"/> instance to resolve application services.
    /// </summary>
    public IServiceProvider? Services { get; private set; }
}
