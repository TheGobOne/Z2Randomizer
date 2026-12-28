using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Avalonia;
using Avalonia.Controls;
using ReactiveUI.Avalonia;
using CrossPlatformUI.Services;
using CrossPlatformUI.ViewModels;
using Desktop.Common;
using Z2Randomizer.RandomizerCore;

namespace CrossPlatformUI.Desktop;

public static class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        BuildAvaloniaApp()
            .AfterSetup(_ =>
            {
                App.ServiceContainer ??= new();
                App.ServiceContainer.AddSingleton<Hyrule.NewAssemblerFn>((opts, debug) => new DesktopJsEngine(opts, debug));
                App.ServiceContainer.AddSingleton<IFileSystemService>(x => App.FileSystemService!);
                App.FileSystemService = CreateFileService();
                App.ServiceContainer.AddSingleton<RomLoadedHandler>((main, file) =>
                {
                    if (string.IsNullOrEmpty(main.OutputFilePath))
                    {
                        main.OutputFilePath = new Uri(file.Path, ".").LocalPath;
                    }

                    return Task.CompletedTask;
                });
                // App.ServiceContainer.AddSingleton<IPersistenceService>(x => new LocalFilePersistenceService());
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && App.IsOfficialRelease)
                {
                    var version = Assembly.GetEntryAssembly()!.GetName().Version!;
                    var versionString = $"{version.Major}.{version.Minor}.{version.Build}";
                    WinSparkle.win_sparkle_set_appcast_url(
                        "https://raw.githubusercontent.com/Ellendar/Z2Randomizer/refs/heads/main/appcast.xml");
                    WinSparkle.win_sparkle_set_app_details("Z2Randomizer", "Z2Randomizer",
                        versionString); // THIS CALL NOT IMPLEMENTED YET
                    WinSparkle.win_sparkle_init();
                    App.CheckUpdateService = new DesktopCheckUpdateService();
                    App.ServiceContainer.AddSingleton<ICheckUpdateService>(x => App.CheckUpdateService!);
                }
                else if (GitHubCheckUpdateService.IsBetaBuild)
                {
                    App.CheckUpdateService = new GitHubCheckUpdateService();
                    App.ServiceContainer.AddSingleton<ICheckUpdateService>(x => App.CheckUpdateService!);
                }
            })
            .StartWithClassicDesktopLifetime(args);
    }

    private static DesktopFileService CreateFileService()
    {
        try
        {
            return new DesktopFileService();
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            string message = "The randomizer cannot start, because it cannot write to a folder it needs.\n\n" + exception.Message
                + "\n\nMove the randomizer to a folder where you can save files, such as Documents. Program Files does not work.";
            if (OperatingSystem.IsWindows())
            {
                const uint errorIcon = 0x10;
                MessageBox(IntPtr.Zero, message, "Zelda II Randomizer", errorIcon);
            }
            else
            {
                Console.Error.WriteLine(message);
            }
            Environment.Exit(1);
            throw;
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBox(IntPtr owner, string text, string caption, uint type);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
             .With(new SkiaOptions
             {
                 MaxGpuResourceSizeBytes = 64 * 1024 * 1024, // Default is 28 MB
             })
            .WithInterFont()
            .LogToTrace()
            .AfterSetup(_ =>
            {
                if (Design.IsDesignMode)
                {
                    // This can be before or after InitializeComponent.
                    App.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
                }
            })
            .UseReactiveUI(_ =>
            {
            });
}
