using System.ComponentModel;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>What the parts around the main window need of its view model.</summary>
public interface IShellViewModel : INotifyPropertyChanged
{
    /// <summary>Shown when pointing at the icon in the notification area.</summary>
    string TrayToolTip { get; }
}
