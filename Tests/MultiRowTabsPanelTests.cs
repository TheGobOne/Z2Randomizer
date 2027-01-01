using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CrossPlatformUI.Views;

namespace Z2Randomizer.Tests;

[TestClass]
public class MultiRowTabsPanelTests
{
    // First row: A, B and the search box. Second row: C to G.
    [TestMethod]
    [DataRow("A", NavigationDirection.Left, null)]
    [DataRow("A", NavigationDirection.Right, "B")]
    [DataRow("B", NavigationDirection.Right, "Search")]
    [DataRow("C", NavigationDirection.Left, "Search")]
    [DataRow("G", NavigationDirection.Right, null)]
    [DataRow("D", NavigationDirection.First, "A")]
    [DataRow("D", NavigationDirection.Last, "G")]
    [DataRow("B", NavigationDirection.Down, "D")]
    [DataRow("D", NavigationDirection.Up, "B")]
    [DataRow("G", NavigationDirection.Up, "Search")]
    [DataRow("F", NavigationDirection.Down, null)]
    [DataRow("Search", NavigationDirection.Down, "F")]
    [DataRow("Search", NavigationDirection.Up, null)]
    [DataRow("Search", NavigationDirection.Right, null)] // moves the cursor in the text
    [DataRow("Search", NavigationDirection.Left, null)]
    [DataRow("Search", NavigationDirection.First, null)]
    [DataRow("Search", NavigationDirection.Last, null)]
    public void ArrowKeysReachEveryTabAndTheSearchBox(string from, NavigationDirection direction, string? expected)
    {
        var panel = CreatePanel();
        Layout(panel, 800);
        var start = from == "Search" ? panel.FirstRowContent : panel.Children.Single(child => child.Name == from);

        var target = ((INavigableContainer)panel).GetControl(direction, start, false);

        Assert.AreEqual(expected, (target as Control)?.Name);
    }

    [TestMethod]
    public void NavigationAtTheEndsUsesVisibleTabsWhenWrappingIsRequested()
    {
        var panel = CreatePanel();
        Layout(panel, 800);
        INavigableContainer navigation = panel;
        var first = navigation.GetControl(NavigationDirection.First, null, false);
        var last = navigation.GetControl(NavigationDirection.Last, null, false);

        Assert.AreSame(panel.Children[0], first);
        Assert.AreSame(panel.Children[6], last);
        Assert.AreSame(first, navigation.GetControl(NavigationDirection.Right, last, true));
        Assert.AreSame(last, navigation.GetControl(NavigationDirection.Left, first, true));
    }

    [TestMethod]
    public void SearchAboveTheTabsIsReachedVerticallyWithoutSkippingARow()
    {
        var panel = CreatePanel();
        INavigableContainer navigation = panel;
        var search = panel.FirstRowContent!;
        var b = panel.Children[1];
        var c = panel.Children[2];
        var g = panel.Children[6];

        Layout(panel, 220);
        Assert.IsTrue(search.Bounds.Bottom <= b.Bounds.Top);
        Assert.AreSame(c, navigation.GetControl(NavigationDirection.Right, b, false));
        Assert.AreSame(b, navigation.GetControl(NavigationDirection.Left, c, false));
        Assert.AreSame(b, navigation.GetControl(NavigationDirection.Up, g, false));
        Assert.AreSame(search, navigation.GetControl(NavigationDirection.Up, b, false));
        Assert.AreSame(b, navigation.GetControl(NavigationDirection.Down, search, false));

        Layout(panel, 800);
        Assert.AreSame(search, navigation.GetControl(NavigationDirection.Right, b, false));
        Assert.AreSame(search, navigation.GetControl(NavigationDirection.Up, g, false));
    }

    [TestMethod]
    public void TabTargetsTheSearchBoxOnlyWhileTheHiddenPageIsSelected()
    {
        var panel = CreatePanel();
        KeyboardNavigation.SetTabOnceActiveElement(panel, panel.Children[^1]);
        Assert.AreSame(panel.FirstRowContent, KeyboardNavigation.GetTabOnceActiveElement(panel));

        KeyboardNavigation.SetTabOnceActiveElement(panel, panel.Children[0]);
        Assert.AreSame(panel.Children[0], KeyboardNavigation.GetTabOnceActiveElement(panel));
    }

    [TestMethod]
    [DataRow(Key.Down, KeyModifiers.Shift, true)]
    [DataRow(Key.Down, KeyModifiers.Control, true)]
    [DataRow(Key.Up, KeyModifiers.Meta, true)]
    [DataRow(Key.Down, KeyModifiers.None, false)]
    [DataRow(Key.Tab, KeyModifiers.Shift, false)]
    public void SearchOnlyStopsModifiedVerticalArrowsFromReachingTabControl(Key key, KeyModifiers modifiers, bool handled)
    {
        var panel = CreatePanel();
        var args = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers };

        panel.FirstRowContent!.RaiseEvent(args);

        Assert.AreEqual(handled, args.Handled);
    }

    private static MultiRowTabsPanel CreatePanel()
    {
        var panel = new MultiRowTabsPanel { FirstRowContent = new Border { Name = "Search", MinHeight = 20 } };
        foreach (var name in "ABCDEFG")
        {
            panel.Children.Add(new Border { Name = name.ToString(), MinHeight = 20, MinWidth = 20 });
        }
        panel.Children.Add(new Border { Name = "Hidden", IsVisible = false });
        return panel;
    }

    private static void Layout(MultiRowTabsPanel panel, double width)
    {
        var size = new Size(width, 100);
        panel.Measure(size);
        panel.Arrange(new Rect(size));
    }
}
