using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ReactiveUI;
using ReactiveUI.Avalonia;
using ReactiveUI.Primitives.Disposables;
using CrossPlatformUI.ViewModels.Tabs;

namespace CrossPlatformUI.Views.Tabs;

public partial class PresetsView : ReactiveUserControl<PresetsViewModel>
{
    public PresetsView()
    {
        this.WhenActivated((MultipleDisposable disposables) => { });
        AvaloniaXamlLoader.Load(this);
        var details = this.FindControl<ScrollViewer>("PresetDetails")!;
        this.FindControl<ListBox>("PresetList")!.SelectionChanged += (_, _) => details.ScrollToHome();
    }
}
