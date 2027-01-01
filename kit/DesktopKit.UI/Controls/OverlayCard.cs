using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace DesktopKit.UI.Controls;

/// <summary>
/// The content of an <see cref="OverlayWindow"/>: <see cref="IsOpen"/> shows and hides the window, whose size follows the card.
/// Give the card a <see cref="FrameworkElement.Width"/>; its height follows what it holds. Progress shows along its bottom edge.
/// </summary>
[TemplateVisualState(GroupName = "BackdropStates", Name = "Backdrop")]
[TemplateVisualState(GroupName = "BackdropStates", Name = "NoBackdrop")]
[TemplateVisualState(GroupName = "ProgressStates", Name = "NoProgress")]
[TemplateVisualState(GroupName = "ProgressStates", Name = "Progress")]
[TemplateVisualState(GroupName = "ProgressStates", Name = "StoppedProgress")]
public partial class OverlayCard : ContentControl
{
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(OverlayCard), new PropertyMetadata(false, OnIsOpenChanged));

    public static readonly DependencyProperty IsPointerOverProperty =
        DependencyProperty.Register(nameof(IsPointerOver), typeof(bool), typeof(OverlayCard), new PropertyMetadata(false));

    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(nameof(Progress), typeof(double), typeof(OverlayCard), new PropertyMetadata(0d));

    public static readonly DependencyProperty ShowsProgressProperty =
        DependencyProperty.Register(nameof(ShowsProgress), typeof(bool), typeof(OverlayCard), new PropertyMetadata(false, OnProgressStateChanged));

    public static readonly DependencyProperty IsStoppedProperty =
        DependencyProperty.Register(nameof(IsStopped), typeof(bool), typeof(OverlayCard), new PropertyMetadata(false, OnProgressStateChanged));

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

    /// <summary>From 0 to 1, shown while <see cref="ShowsProgress"/>.</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public bool ShowsProgress
    {
        get => (bool)GetValue(ShowsProgressProperty);
        set => SetValue(ShowsProgressProperty, value);
    }

    /// <summary>Shows the progress in the color of an error: this is how far it got.</summary>
    public bool IsStopped
    {
        get => (bool)GetValue(IsStoppedProperty);
        set => SetValue(IsStoppedProperty, value);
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
        ShowProgressState();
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

    private static void OnProgressStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((OverlayCard)d).ShowProgressState();

    private void ShowProgressState() => _ = VisualStateManager.GoToState(
        this, !ShowsProgress ? "NoProgress" : IsStopped ? "StoppedProgress" : "Progress", false);
}
