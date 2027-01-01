using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;

namespace DesktopKit.UI.Accessibility;

/// <summary>Has screen readers read an element out, without moving there, when it has news.</summary>
public static class LiveRegion
{
    /// <summary>
    /// The news. It becomes the element's name for screen readers, which read it out whenever it changes, so bind it to what
    /// is worth interrupting the user for; what the element shows can change far more often, like the progress of something.
    /// </summary>
    public static readonly AttachedProperty<string?> NewsProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("News", typeof(LiveRegion));

    static LiveRegion()
    {
        NewsProperty.Changed.AddClassHandler<Control>((element, e) =>
        {
            // A live element that gets a new name is read out (AutomationPeer raises LiveRegionChanged).
            AutomationProperties.SetLiveSetting(element, AutomationLiveSetting.Polite);
            AutomationProperties.SetName(element, e.NewValue as string);
        });
    }

    public static string? GetNews(Control element) => element.GetValue(NewsProperty);

    public static void SetNews(Control element, string? value) => element.SetValue(NewsProperty, value);
}
