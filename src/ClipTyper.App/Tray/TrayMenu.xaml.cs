using System.Windows;
using System.Windows.Controls;

namespace ClipTyper.App.Tray;

public partial class TrayMenu : ContextMenu
{
    public TrayMenu() => InitializeComponent();

    public event EventHandler? OpenRequested;

    public event EventHandler? ExitRequested;

    private void OnOpenClick(object sender, RoutedEventArgs e) => OpenRequested?.Invoke(this, EventArgs.Empty);

    private void OnExitClick(object sender, RoutedEventArgs e) => ExitRequested?.Invoke(this, EventArgs.Empty);
}
