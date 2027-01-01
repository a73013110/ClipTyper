using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DesktopKit.Testing.Wpf;
using DesktopKit.UI.Controls;

namespace DesktopKit.UI.Tests;

public sealed class SegmentedControlTests
{
    [Fact]
    public void The_marker_covers_the_chosen_segment() => WpfThread.Run(() =>
    {
        var control = new SegmentedControl { ItemsSource = new[] { "One", "Two", "Three" }, SelectedIndex = 0 };
        var window = new Window
        {
            Resources = { Source = new Uri("pack://application:,,,/DesktopKit.UI;component/Themes/DesignSystem.xaml") },
            Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { control } },
            Left = -10_000,
            ShowActivated = false,
            ShowInTaskbar = false,
        };
        window.Show();
        WpfThread.Settle();
        Assert.Equal(Bounds(control, 0), MarkerBounds(control));

        control.SelectedIndex = 2;
        WpfThread.Wait(TimeSpan.FromSeconds(0.5)); // It slides there.
        Assert.Equal(Bounds(control, 2), MarkerBounds(control));

        control.ItemsSource = new[] { "One", "Two", "Three", "A longer one" };
        WpfThread.Settle();
        control.SelectedIndex = 3;
        WpfThread.Wait(TimeSpan.FromSeconds(0.5));
        Assert.Equal(Bounds(control, 3), MarkerBounds(control));
        window.Close();
    });

    /// <summary>Left edge and width, in whole pixels.</summary>
    private static (double Left, double Width) Bounds(SegmentedControl control, int index) =>
        Measure(control, (FrameworkElement)control.ItemContainerGenerator.ContainerFromIndex(index));

    private static (double Left, double Width) MarkerBounds(SegmentedControl control) =>
        Measure(control, (FrameworkElement)control.Template.FindName("PART_Marker", control));

    private static (double Left, double Width) Measure(Visual control, FrameworkElement part)
    {
        var bounds = part.TransformToAncestor(control).TransformBounds(new Rect(part.RenderSize));
        return (Math.Round(bounds.Left), Math.Round(bounds.Width));
    }
}
