using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Layout;
using DesktopKit.Testing.Avalonia;
using DesktopKit.UI.Controls;

namespace DesktopKit.UI.Tests;

public sealed class SegmentedControlTests
{
    [Fact]
    public void The_marker_covers_the_chosen_segment() => UiThread.Run(() =>
    {
        var control = new SegmentedControl { ItemsSource = new[] { "One", "Two", "Three" }, SelectedIndex = 0 };
        var window = new Window { Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { control } } };
        window.Show();
        UiThread.Settle();
        Assert.Equal(Bounds(control, 0), MarkerBounds(control));

        control.SelectedIndex = 2;
        UiThread.Wait(TimeSpan.FromSeconds(0.5)); // It slides there.
        Assert.Equal(Bounds(control, 2), MarkerBounds(control));

        control.ItemsSource = new[] { "One", "Two", "Three", "A longer one" };
        UiThread.Settle();
        control.SelectedIndex = 3;
        UiThread.Wait(TimeSpan.FromSeconds(0.5));
        Assert.Equal(Bounds(control, 3), MarkerBounds(control));
        window.Close();
    });

    /// <summary>Left edge and width, in whole pixels.</summary>
    private static (double Left, double Width) Bounds(SegmentedControl control, int index) =>
        Measure(control, control.ContainerFromIndex(index)!);

    private static (double Left, double Width) MarkerBounds(SegmentedControl control) =>
        Measure(control, control.GetVisualDescendants().Single(part => part.Name == "PART_Marker"));

    private static (double Left, double Width) Measure(Visual control, Visual part)
    {
        var bounds = new Rect(part.Bounds.Size).TransformToAABB(part.TransformToVisual(control)!.Value);
        return (Math.Round(bounds.Left), Math.Round(bounds.Width));
    }
}
