using System.Windows;
using System.Windows.Controls;
using DesktopKit.Presentation.Resources;

namespace DesktopKit.App.Tray;

public partial class TrayMenu : ContextMenu
{
    public TrayMenu(string appName)
    {
        InitializeComponent();
        Open.Header = KitStrings.Tray_Open.Format(appName);
    }

    public event EventHandler? OpenRequested;

    public event EventHandler? ExitRequested;

    private void OnOpenClick(object sender, RoutedEventArgs e) => OpenRequested?.Invoke(this, EventArgs.Empty);

    private void OnExitClick(object sender, RoutedEventArgs e) => ExitRequested?.Invoke(this, EventArgs.Empty);
}
