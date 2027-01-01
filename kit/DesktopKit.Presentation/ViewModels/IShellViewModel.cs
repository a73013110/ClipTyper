using System.ComponentModel;
using DesktopKit.Presentation.Services;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>What DesktopKit needs of the main window's view model, for the window itself and the icon in the notification area.</summary>
public interface IShellViewModel : INotifyPropertyChanged
{
    PageNavigator Navigator { get; }

    StatusService Status { get; }

    /// <summary>Shown when pointing at the icon in the notification area.</summary>
    string TrayToolTip { get; }
}
