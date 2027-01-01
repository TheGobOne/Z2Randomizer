using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ReactiveUI.Avalonia;
using Z2Randomizer.RandomizerCore;
using CrossPlatformUI.ViewModels;
using CrossPlatformUI.Views.Tabs;

namespace CrossPlatformUI.Views;

public partial class RandomizerView : ReactiveUserControl<RandomizerViewModel>
{
    public RandomizerView()
    {
        AvaloniaXamlLoader.Load(this);
        var tabs = this.FindControl<TabControl>("Tabs")!;
        var sections = this.FindControl<ComboBox>("PhoneSection")!;
        sections.ItemsSource = tabs.Items.OfType<TabItem>().Select(item => item.Header).ToArray();
        SizeChanged += (_, _) => UpdateLayoutMode(tabs);
        tabs.SizeChanged += (_, _) => UpdateLayoutMode(tabs);
        UpdateLayoutMode(tabs);
        AddHandler(PointerPressedEvent, OnSearchInputPressed, RoutingStrategies.Tunnel);
    }

    private void UpdateLayoutMode(TabControl tabs)
    {
        bool phone = ResponsiveLayout.UsePhoneLayout(Bounds.Width, Bounds.Height, OperatingSystem.IsBrowser());
        if (phone && !Classes.Contains("PhoneLayout") && tabs.IsKeyboardFocusWithin)
        {
            Classes.Set("EditingSettings", true);
        }
        Classes.Set("PhoneLayout", phone);
        // The tab strip has no measured width on the phone setup page.
        Classes.Set("CompactLayout", phone || tabs.Bounds.Width < ResponsiveLayout.CompactTabStripWidth);
        Classes.Set("StackedToolbar", !phone && tabs.Bounds.Width < ResponsiveLayout.StackedToolbarWidth);
    }

    private void ShowSettings(object? sender, RoutedEventArgs e)
    {
        Classes.Set("EditingSettings", true);
        this.FindControl<ComboBox>("PhoneSection")!.Focus();
    }

    private void ShowSetup(object? sender, RoutedEventArgs e)
    {
        Classes.Set("EditingSettings", false);
        this.FindControl<ScrollViewer>("Setup")!.ScrollToHome();
        this.FindControl<Button>("GenerateButton")!.Focus();
    }

    private async void PasteFlags(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not RandomizerViewModel vm) return;
        bool fromButton = sender is Button;
        var originalFlags = vm.FlagInput;
        string? text = null;
        try
        {
            if (App.TopLevel?.Clipboard is { } clipboard)
            {
                var read = clipboard.TryGetTextAsync();
                if (OperatingSystem.IsBrowser() && fromButton && !read.IsCompleted)
                {
                    ShowClipboardStatus("Allow clipboard access or paste into the flag field.");
                }
                text = OperatingSystem.IsBrowser()
                    ? await read.WaitAsync(TimeSpan.FromSeconds(6))
                    : await read;
            }
        }
        catch (Exception) when (OperatingSystem.IsBrowser())
        {
            // Mobile browsers can deny clipboard access. Native paste may still be available.
        }
        // A permission prompt can outlive the form or a manual edit.
        if (sender is Button button && (!button.IsEffectivelyVisible || vm.FlagInput != originalFlags)) return;
        if (string.IsNullOrEmpty(text))
        {
            if (fromButton)
            {
                var flagsBox = this.FindControl<TextBox>("FlagInputTextBox")!;
                flagsBox.Focus();
                flagsBox.SelectAll();
                ShowClipboardStatus("Paste directly into the flag field.");
            }
            return;
        }

        var (flags, seed) = FlagPasteParser.Parse(text);
        if (flags == null)
        {
            if (fromButton) ShowClipboardStatus("No valid flag string found.");
            return;
        }

        vm.FlagInput = flags;
        if (seed != null) vm.Seed = seed;
        e.Handled = true;
        if (fromButton) ShowClipboardStatus(seed == null ? "Flags pasted." : "Flags and seed pasted.");
    }

    private IDisposable? hideClipboardStatus;

    private void ShowClipboardStatus(string message)
    {
        var status = this.FindControl<TextBlock>("ClipboardStatus")!;
        status.Text = message;
        status.IsVisible = true;
        hideClipboardStatus?.Dispose();
        hideClipboardStatus = DispatcherTimer.RunOnce(() => status.IsVisible = false, TimeSpan.FromSeconds(4));
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        ResolveSearchTabIndex();
    }

    private void OnSearchInputPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is not Visual hit)
        {
            return;
        }

        var input = hit.GetSelfAndVisualAncestors().OfType<TextBox>().FirstOrDefault();
        if (input?.Name != "SearchInputTextBox" || !e.GetCurrentPoint(input).Properties.IsLeftButtonPressed)
        {
            return;
        }
        if (input.InnerRightContent is Visual clearButton && hit.GetSelfAndVisualAncestors().Contains(clearButton))
        {
            return;
        }

        (input.DataContext as RandomizerViewModel)?.OpenSearch();
    }

    private void OnSearchInputFocused(object? sender, FocusChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && sender is TextBox { DataContext: RandomizerViewModel vm })
        {
            vm.OpenSearch();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        ResolveSearchTabIndex();
    }

    /// <summary>
    /// Tells the view model the index of the hidden search page, so it
    /// can switch to it when a search starts. It is resolved from the strip
    /// itself rather than hard-coded, so reordering the tabs in XAML cannot
    /// desynchronize the view model.
    /// </summary>
    private void ResolveSearchTabIndex()
    {
        if (DataContext is not RandomizerViewModel vm)
        {
            return;
        }

        var tabs = this.FindControl<TabControl>("Tabs");
        if (tabs is null)
        {
            return;
        }

        var index = tabs.Items.OfType<TabItem>().ToList()
            .FindIndex(item => item.Content is SearchView);
        if (index < 0)
        {
            return;
        }

        vm.SearchTabIndex = index;
    }
}
