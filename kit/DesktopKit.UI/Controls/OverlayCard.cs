using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.UI.Controls;

/// <summary>
/// The content of an <see cref="OverlayWindow"/>: <see cref="IsOpen"/> shows and hides the window, whose size follows the card.
/// Give the card a <see cref="FrameworkElement.Width"/>; its height follows what it holds.
/// </summary>
[TemplateVisualState(GroupName = "BackdropStates", Name = "Backdrop")]
[TemplateVisualState(GroupName = "BackdropStates", Name = "NoBackdrop")]
public partial class OverlayCard : ContentControl
{
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(OverlayCard), new PropertyMetadata(false, OnIsOpenChanged));

    private bool _hasBackdrop = true;

    public OverlayCard()
    {
        DefaultStyleKey = typeof(OverlayCard);
    }

    /// <summary>Raised after <see cref="IsOpen"/> changes.</summary>
    public event EventHandler? IsOpenChanged;

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Whether Windows draws a material behind the card; without one, the card has a color of its own.</summary>
    internal bool HasBackdrop
    {
        get => _hasBackdrop;
        set
        {
            _hasBackdrop = value;
            _ = VisualStateManager.GoToState(this, value ? "Backdrop" : "NoBackdrop", false);
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        HasBackdrop = _hasBackdrop;
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var card = (OverlayCard)d;
        card.IsOpenChanged?.Invoke(card, EventArgs.Empty);
    }
}
