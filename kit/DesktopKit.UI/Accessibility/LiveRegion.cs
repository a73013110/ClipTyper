using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace DesktopKit.UI.Accessibility;

/// <summary>Has screen readers say the text of a <see cref="TextBlock"/> whenever it changes, without moving there.</summary>
public static class LiveRegion
{
    /// <summary>The text to show and announce; bind it in place of <see cref="TextBlock.Text"/>.</summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.RegisterAttached("Text", typeof(string), typeof(LiveRegion), new PropertyMetadata(null, OnTextChanged));

    public static string? GetText(DependencyObject element) => (string?)element.GetValue(TextProperty);

    public static void SetText(DependencyObject element, string? value) => element.SetValue(TextProperty, value);

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock block)
        {
            return;
        }

        block.Text = (string?)e.NewValue ?? string.Empty;
        AutomationProperties.SetLiveSetting(block, AutomationLiveSetting.Polite);

        // Nobody listens unless a screen reader or a test runs; then the text has a peer that can tell them.
        if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
        {
            UIElementAutomationPeer.CreatePeerForElement(block)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
