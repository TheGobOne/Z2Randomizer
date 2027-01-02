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
    public static IValueConverter DialogSizeLimit { get; } = new FuncValueConverter<double, double>(
        available => Math.Max(0, available - 48));

    // Keep progress messages at a stable width while allowing long filenames to expand the dialog.
    public static IValueConverter GenerateDialogMinWidth { get; } = new FuncValueConverter<double, double>(
        maxWidth => Math.Min(440, maxWidth));

    public MainView()
    {
        this.WhenActivated((MultipleDisposable disposables) => { });
        AvaloniaXamlLoader.Load(this);
    }
}
