using CommunityToolkit.Mvvm.ComponentModel;
using DesktopKit.Presentation.Resources;

namespace DesktopKit.Presentation.Services;

/// <summary>The one line that tells the user what the app is doing or what just happened.</summary>
public sealed partial class StatusService : ObservableObject
{
    /// <summary>What the line says now.</summary>
    [ObservableProperty]
    public partial string Message { get; private set; } = KitStrings.Status_Ready;

    /// <summary>What of it is news: screen readers read the line out when this changes.</summary>
    [ObservableProperty]
    public partial string News { get; private set; } = KitStrings.Status_Ready;

    /// <param name="message">What to show.</param>
    /// <param name="news">
    /// The part that stays the same while something makes progress, so that not every step is read out; by default the whole message.
    /// </param>
    public void Report(string message, string? news = null)
    {
        Message = message ?? throw new ArgumentNullException(nameof(message));
        News = news ?? message;
    }
}
