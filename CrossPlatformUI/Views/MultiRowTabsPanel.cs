using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace CrossPlatformUI.Views;

/// <summary>
/// <see cref="FirstRowCount"/> items are placed on the first row and
/// the remaining items wrap onto as many rows as the headers need.
/// </summary>
public class MultiRowTabsPanel : Panel, INavigableContainer
{
    private const int TrailingColumnSpan = 2;
    private const double TrailingGap = 12;
    private const double MinimumTrailingSpace = 160;

    /// <summary>How many tab items occupy the first row. Defaults to 2.</summary>
    public static readonly StyledProperty<int> FirstRowCountProperty =
        AvaloniaProperty.Register<MultiRowTabsPanel, int>(nameof(FirstRowCount), 2);

    public static readonly StyledProperty<Control?> FirstRowContentProperty =
        AvaloniaProperty.Register<MultiRowTabsPanel, Control?>(nameof(FirstRowContent));

    private bool trailingOnOwnRow;
    private int firstLowerRow;
    private readonly List<Control> visibleTabs = new();
    private readonly List<Control[]> rows = new();

    static MultiRowTabsPanel()
    {
        AffectsMeasure<MultiRowTabsPanel>(FirstRowCountProperty, FirstRowContentProperty);
        AffectsParentMeasure<MultiRowTabsPanel>(IsVisibleProperty);
    }

    public int FirstRowCount
    {
        get => GetValue(FirstRowCountProperty);
        set => SetValue(FirstRowCountProperty, value);
    }

    public Control? FirstRowContent
    {
        get => GetValue(FirstRowContentProperty);
        set => SetValue(FirstRowContentProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == KeyboardNavigation.TabOnceActiveElementProperty)
        {
            // The Tab key would skip the whole strip while the selected tab is a hidden one, like Search.
            if (change.NewValue is Control { IsVisible: false } && FirstRowContent is { IsVisible: true } content)
            {
                KeyboardNavigation.SetTabOnceActiveElement(this, content);
            }
            return;
        }
        if (change.Property != FirstRowContentProperty) return;

        // The ItemsPresenter uses Children for its tab indices.
        if (change.OldValue is Control oldContent)
        {
            VisualChildren.Remove(oldContent);
            LogicalChildren.Remove(oldContent);
        }
        if (change.NewValue is Control newContent)
        {
            LogicalChildren.Add(newContent);
            VisualChildren.Add(newContent);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // At the end of the text, even Shift+Down can bubble up to the TabControl.
        // Only plain arrows should move focus out of the search box.
        if (e.Source == FirstRowContent && e.KeyModifiers != KeyModifiers.None && e.Key is Key.Up or Key.Down)
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Left and Right go through all rows of tabs, including <see cref="FirstRowContent"/>
    /// when it fits beside the first row. Up and Down go to the nearest control in the
    /// adjacent row. The other keys move the cursor inside the search box.
    /// </summary>
    IInputElement? INavigableContainer.GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        if (from is not null && from == FirstRowContent && direction != NavigationDirection.Down) return null;
        if (direction == NavigationDirection.First) return visibleTabs.FirstOrDefault();
        if (direction == NavigationDirection.Last) return visibleTabs.LastOrDefault();
        if (from is not Control current) return null;

        if (direction is NavigationDirection.Up or NavigationDirection.Down)
        {
            int row = rows.FindIndex(controls => controls.Contains(current));
            if (row < 0) return null;
            int targetRow = row + (direction == NavigationDirection.Up ? -1 : 1);
            return rows.ElementAtOrDefault(targetRow)?.MinBy(stop =>
                Math.Abs(stop.Bounds.Center.X - current.Bounds.Center.X));
        }

        int index = visibleTabs.IndexOf(current);
        if (index < 0) return null;
        int firstRowCount = Math.Clamp(FirstRowCount, 0, visibleTabs.Count);
        var inlineContent = !trailingOnOwnRow && FirstRowContent is { IsVisible: true } content ? content : null;
        return direction switch
        {
            NavigationDirection.Left when index == firstRowCount && inlineContent != null => inlineContent,
            NavigationDirection.Right when index + 1 == firstRowCount && inlineContent != null => inlineContent,
            NavigationDirection.Left when wrap && index == 0 => visibleTabs[^1],
            NavigationDirection.Right when wrap && index == visibleTabs.Count - 1 => visibleTabs[0],
            NavigationDirection.Left => visibleTabs.ElementAtOrDefault(index - 1),
            NavigationDirection.Right => visibleTabs.ElementAtOrDefault(index + 1),
            _ => null,
        };
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var constraint = new Size(double.PositiveInfinity, availableSize.Height);
        rows.Clear();
        visibleTabs.Clear();
        foreach (var child in Children)
        {
            if (!child.IsVisible) continue;
            child.Measure(constraint);
            visibleTabs.Add(child);
        }
        int firstRowCount = Math.Clamp(FirstRowCount, 0, visibleTabs.Count);
        int lowerCount = visibleTabs.Count - firstRowCount;
        double columnWidth = lowerCount > 0 && double.IsFinite(availableSize.Width)
            ? availableSize.Width / lowerCount
            : 0;
        var firstRow = visibleTabs.Take(firstRowCount).ToArray();
        double width = firstRow.Sum(tab => Math.Max(columnWidth, tab.DesiredSize.Width));
        trailingOnOwnRow = false;
        if (FirstRowContent is { IsVisible: true } trailing)
        {
            double remainingWidth = availableSize.Width - width - TrailingGap;
            double trailingWidth = Math.Max(MinimumTrailingSpace, columnWidth * TrailingColumnSpan);
            trailingOnOwnRow = columnWidth <= 0 || trailingWidth > remainingWidth;
            trailing.Measure(new Size(trailingOnOwnRow ? availableSize.Width : trailingWidth, availableSize.Height));
            if (trailingOnOwnRow)
            {
                rows.Add([trailing]);
                width = Math.Max(width, trailing.DesiredSize.Width);
            }
            else
            {
                firstRow = [.. firstRow, trailing];
                width = availableSize.Width;
            }
        }
        if (firstRow.Length > 0) rows.Add(firstRow);
        firstLowerRow = rows.Count;

        // Try balanced rows so a slightly too narrow window doesn't strand one tab on a line.
        var lowerTabs = visibleTabs.Skip(firstRowCount);
        for (int rowCount = 1; rowCount <= lowerCount; rowCount++)
        {
            int columns = (int)Math.Ceiling((double)lowerCount / rowCount);
            var lowerRows = lowerTabs.Chunk(columns).ToArray();
            double widest = lowerRows.Max(row => row.Sum(tab => tab.DesiredSize.Width));
            if (widest > availableSize.Width && columns > 1) continue;
            rows.AddRange(lowerRows);
            width = Math.Max(width, widest);
            break;
        }

        return new Size(width, rows.Sum(row => row.Max(tab => tab.DesiredSize.Height)));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        int firstRowCount = Math.Clamp(FirstRowCount, 0, visibleTabs.Count);
        int lowerCount = visibleTabs.Count - firstRowCount;
        double columnWidth = lowerCount > 0 ? finalSize.Width / lowerCount : 0;
        double top = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double height = row.Max(tab => tab.DesiredSize.Height);
            if (i < firstLowerRow)
            {
                double x = 0;
                foreach (var tab in row)
                {
                    if (tab == FirstRowContent)
                    {
                        double trailingWidth = trailingOnOwnRow ? finalSize.Width : Math.Max(MinimumTrailingSpace, columnWidth * TrailingColumnSpan);
                        double y = top + (height - tab.DesiredSize.Height) / 2;
                        tab.Arrange(new Rect(finalSize.Width - trailingWidth, y, trailingWidth, tab.DesiredSize.Height));
                        continue;
                    }
                    double width = Math.Max(columnWidth, tab.DesiredSize.Width);
                    tab.Arrange(new Rect(x, top, width, height));
                    x += width;
                }
            }
            else
            {
                ArrangeTabRow(row, top, finalSize.Width, height);
            }
            top += height;
        }
        return finalSize;
    }

    private void ArrangeTabRow(Control[] row, double top, double width, double height)
    {
        // Keep equal columns where possible. Otherwise reserve each label's width first.
        double columnWidth = width / row.Length;
        bool equalWidths = row.All(tab => tab.DesiredSize.Width <= columnWidth);
        double spare = (width - row.Sum(tab => tab.DesiredSize.Width)) / row.Length;
        // Round shared edges instead of rounding every tab's width up independently.
        double scale = LayoutHelper.GetLayoutScale(this);
        double x = 0, left = 0;
        foreach (var tab in row)
        {
            x += equalWidths ? columnWidth : tab.DesiredSize.Width + spare;
            double right = UseLayoutRounding ? LayoutHelper.RoundLayoutValue(x, scale) : x;
            tab.Arrange(new Rect(left, top, right - left, height));
            left = right;
        }
    }
}
