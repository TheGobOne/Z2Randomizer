using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;

namespace CrossPlatformUI.Controls;

/// <summary>An app-styled ComboBox for arbitrary items and item templates.</summary>
public class Z2SelectionBox : ComboBox
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<Z2SelectionBox, string?>(nameof(Label));

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == LabelProperty)
            AutomationProperties.SetName(this, Label);
    }
}
