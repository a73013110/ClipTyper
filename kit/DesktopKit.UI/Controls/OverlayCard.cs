using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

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

    public static readonly DependencyProperty IsPointerOverProperty =
        DependencyProperty.Register(nameof(IsPointerOver), typeof(bool), typeof(OverlayCard), new PropertyMetadata(false));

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

    /// <summary>
    /// Whether the pointer is on the card. Bind it both ways to a view model that closes the card by itself, so that it waits
    /// for a user who may be about to read or click.
    /// </summary>
    public bool IsPointerOver
    {
        get => (bool)GetValue(IsPointerOverProperty);
        set => SetValue(IsPointerOverProperty, value);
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

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        IsPointerOver = true;
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        IsPointerOver = false;
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        IsPointerOver = false;
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var card = (OverlayCard)d;
        if (!card.IsOpen)
        {
            card.IsPointerOver = false; // No pointer leaves a card that is gone.
        }

        card.IsOpenChanged?.Invoke(card, EventArgs.Empty);
    }
}
