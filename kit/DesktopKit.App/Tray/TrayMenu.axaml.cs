using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DesktopKit.Presentation.Resources;

namespace DesktopKit.App.Tray;

/// <summary>
/// The menu of the notification-area icon: a small window where the pointer is, which goes away when the user clicks
/// elsewhere or presses Esc. Arrow keys move between its items.
/// </summary>
public partial class TrayMenu : Window
{
    public TrayMenu(string appName)
    {
        InitializeComponent();
        Open.Content = KitStrings.Tray_Open.Format(appName);
    }

    public event EventHandler? OpenRequested;

    public event EventHandler? ExitRequested;

    /// <summary>Opens the menu beside a point of the screen, in pixels, and within its work area.</summary>
    public void ShowAt(PixelPoint point)
    {
        var screen = Screens.ScreenFromPoint(point) ?? Screens.Primary;
        var area = screen?.WorkingArea ?? new PixelRect(point, new PixelSize(1, 1));
        Measure(Size.Infinity);
        var size = PixelSize.FromSize(DesiredSize, screen?.Scaling ?? 1);
        var x = point.X + size.Width <= area.Right ? point.X : point.X - size.Width;
        var y = point.Y + size.Height <= area.Bottom ? point.Y : point.Y - size.Height;
        Position = new PixelPoint(Math.Clamp(x, area.X, Math.Max(area.X, area.Right - size.Width)), Math.Clamp(y, area.Y, Math.Max(area.Y, area.Bottom - size.Height)));
        Show();
        Activate();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        Deactivated += (_, _) => Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var items = Items.Children.OfType<Button>().ToList();
        var current = items.FindIndex(item => item.IsFocused);
        switch (e.Key)
        {
            case Key.Escape:
                Close();
                e.Handled = true;
                break;
            case Key.Down or Key.Up:
                var next = current < 0 ? (e.Key == Key.Down ? 0 : items.Count - 1)
                    : (current + (e.Key == Key.Down ? 1 : -1) + items.Count) % items.Count;
                items[next].Focus(NavigationMethod.Directional);
                e.Handled = true;
                break;
        }
    }

    private void OnOpenClick(object? sender, RoutedEventArgs e)
    {
        Close();
        OpenRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnExitClick(object? sender, RoutedEventArgs e)
    {
        Close();
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }
}
