using System;
using ReactiveUI;
using RUISG = ReactiveUI.SourceGenerators;
using RxVoid = ReactiveUI.Primitives.RxVoid;

namespace CrossPlatformUI.ViewModels;

public partial class UpdateNoticeViewModel : ReactiveObject
{
    [RUISG.Reactive]
    public partial string Heading { get; set; } = "";

    [RUISG.Reactive]
    public partial string Message { get; set; } = "";

    // The page to open. Without one, the dialog only has a Close button.
    [RUISG.Reactive]
    public partial string? Url { get; set; }

    public MainViewModel Main { get; }

    public ReactiveCommand<RxVoid, RxVoid> Open { get; }
    public ReactiveCommand<RxVoid, RxVoid> Close { get; }

    public UpdateNoticeViewModel(MainViewModel main)
    {
        Main = main;

        Open = ReactiveCommand.CreateFromTask(async () =>
        {
            if (Url is not null && App.TopLevel is { } topLevel)
            {
                if (!await topLevel.Launcher.LaunchUriAsync(new Uri(Url)))
                {
                    Message = $"Could not open your browser. Open this page yourself:\n{Url}";
                    return;
                }
            }
            Main.UpdateNoticeDialogOpen = false;
        });

        Close = ReactiveCommand.Create(() =>
        {
            Main.UpdateNoticeDialogOpen = false;
        });
    }

    public void Show(string heading, string message, string? url)
    {
        (Heading, Message, Url) = (heading, message, url);
        Main.UpdateNoticeDialogOpen = true;
    }
}
