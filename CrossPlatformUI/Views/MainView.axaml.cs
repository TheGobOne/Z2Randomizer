using System;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;
using ReactiveUI;
using ReactiveUI.Avalonia;
using ReactiveUI.Primitives.Disposables;
using CrossPlatformUI.ViewModels;

namespace CrossPlatformUI.Views;

public partial class MainView : ReactiveUserControl<MainViewModel>
{
    public static IValueConverter PresetDialogWidthLimit { get; } = new FuncValueConverter<double, double>(
        hostWidth => Math.Max(0, hostWidth - 48));

    public MainView()
    {
        this.WhenActivated((MultipleDisposable disposables) => { });
        AvaloniaXamlLoader.Load(this);
    }
}
