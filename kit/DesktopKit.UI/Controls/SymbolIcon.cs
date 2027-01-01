using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.LogicalTree;
using Avalonia.Media;

namespace DesktopKit.UI.Controls;

/// <summary>
/// An icon of the design system by its name (<c>Icon.{Symbol}</c> in Themes/Icons.axaml), drawn in the foreground it inherits,
/// so it takes the color of the button or text around it. Decorative: screen readers skip it.
/// </summary>
public sealed class SymbolIcon : Control
{
    /// <summary>The grid the icons are drawn on.</summary>
    private const double Grid = 20;

    public static readonly StyledProperty<string?> SymbolProperty =
        AvaloniaProperty.Register<SymbolIcon, string?>(nameof(Symbol));

    /// <summary>Shows the filled icon of the name, where there is one.</summary>
    public static readonly StyledProperty<bool> IsFilledProperty =
        AvaloniaProperty.Register<SymbolIcon, bool>(nameof(IsFilled));

    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<SymbolIcon, double>(nameof(Size), 16);

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<SymbolIcon>();

    private Geometry? _geometry;

    static SymbolIcon()
    {
        AffectsRender<SymbolIcon>(ForegroundProperty);
        AffectsMeasure<SymbolIcon>(SizeProperty);
        AutomationProperties.AccessibilityViewProperty.OverrideDefaultValue<SymbolIcon>(AccessibilityView.Raw);
        IsHitTestVisibleProperty.OverrideDefaultValue<SymbolIcon>(false);
    }

    public string? Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    public bool IsFilled
    {
        get => GetValue(IsFilledProperty);
        set => SetValue(IsFilledProperty, value);
    }

    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (_geometry is null || Foreground is null)
        {
            return;
        }

        var scale = Size / Grid;
        var offset = new Point((Bounds.Width - Size) / 2, (Bounds.Height - Size) / 2);
        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offset.X, offset.Y)))
        {
            context.DrawGeometry(Foreground, null, _geometry);
        }
    }

    protected override Size MeasureOverride(Size availableSize) => Symbol is null ? default : new Size(Size, Size);

    protected override AutomationPeer OnCreateAutomationPeer() => new NoneAutomationPeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SymbolProperty || change.Property == IsFilledProperty)
        {
            Resolve();
            InvalidateMeasure();
        }
    }

    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);
        Resolve();
    }

    private void Resolve()
    {
        _geometry = Symbol is { } symbol
            && ((IsFilled && this.TryFindResource($"Icon.{symbol}.Filled", out var found)) || this.TryFindResource($"Icon.{symbol}", out found))
            ? found as Geometry
            : null;
        InvalidateVisual();
    }
}
