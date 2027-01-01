using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace DesktopKit.UI.Accessibility;

/// <summary>Has screen readers read an element out, without moving there, when it has news.</summary>
public static class LiveRegion
{
    /// <summary>
    /// The news. The element is read out whenever this changes, so bind it to what is worth interrupting the user for; what
    /// the element shows can change far more often, like the progress of something.
    /// </summary>
    public static readonly DependencyProperty NewsProperty =
        DependencyProperty.RegisterAttached("News", typeof(string), typeof(LiveRegion), new PropertyMetadata(null, OnNewsChanged));

    public static string? GetNews(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(NewsProperty);
    }

    public static void SetNews(DependencyObject element, string? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(NewsProperty, value);
    }

    private static void OnNewsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        AutomationProperties.SetLiveSetting(element, AutomationLiveSetting.Polite);

        // Nobody listens unless a screen reader or a test runs; then the element has a peer that can tell them.
        if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
        {
            FrameworkElementAutomationPeer.CreatePeerForElement(element)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
