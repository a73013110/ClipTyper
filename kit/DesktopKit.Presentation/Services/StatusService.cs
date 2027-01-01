using DesktopKit.Presentation.Resources;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopKit.Presentation.Services;

/// <summary>The one line that tells the user what the app is doing or what just happened.</summary>
public sealed partial class StatusService : ObservableObject
{
    [ObservableProperty]
    public partial string Message { get; private set; } = KitStrings.Status_Ready;

    public void Report(string message) => Message = message ?? throw new ArgumentNullException(nameof(message));
}
