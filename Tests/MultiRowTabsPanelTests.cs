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
    public void ArrowKeysReachEveryTabAndTheSearchBox(string from, NavigationDirection direction, string? expected)
    {
        var panel = new MultiRowTabsPanel { FirstRowContent = new Border { Name = "Search", MinHeight = 20 } };
        foreach (var name in "ABCDEFG") { panel.Children.Add(new Border { Name = name.ToString(), MinHeight = 20, MinWidth = 20 }); }
        panel.Children.Add(new Border { Name = "Hidden", IsVisible = false });
        panel.Measure(new Size(800, 100));
        panel.Arrange(new Rect(0, 0, 800, 100));
        var start = from == "Search" ? panel.FirstRowContent : panel.Children.Single(child => child.Name == from);

        var target = ((INavigableContainer)panel).GetControl(direction, start, false);

        Assert.AreEqual(expected, (target as Control)?.Name);
    }
}
