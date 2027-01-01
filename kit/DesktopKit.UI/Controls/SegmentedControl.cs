using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Controls.Metadata;
using DesktopKit.UI.Motion;

namespace DesktopKit.UI.Controls;

/// <summary>
/// A list shown as one row of equally wide segments, of which one is chosen; arrow keys move the choice, round and round. The
/// marker slides to the chosen segment.
/// </summary>
[TemplatePart(MarkerPart, typeof(Control))]
[TemplatePart(SegmentsPart, typeof(Control))]
public class SegmentedControl : ListBox
{
    private const string MarkerPart = "PART_Marker";
    private const string SegmentsPart = "PART_Segments";

    private readonly TranslateTransform _offset = new();
    private Control? _marker;
    private Control? _segments;

    public SegmentedControl() => SelectionMode = SelectionMode.Single | SelectionMode.AlwaysSelected;

    protected override Type StyleKeyOverride => typeof(SegmentedControl);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        _segments?.SizeChanged -= OnSegmentsSizeChanged;
        base.OnApplyTemplate(e);
        _marker = e.NameScope.Find<Control>(MarkerPart);
        _segments = e.NameScope.Find<Control>(SegmentsPart);
        _marker?.RenderTransform = _offset;
        _segments?.SizeChanged += OnSegmentsSizeChanged;
        PlaceMarker(slide: false);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedIndexProperty)
        {
            PlaceMarker(slide: IsEffectivelyVisible && change.OldValue is int and >= 0);
        }
        else if (change.Property == ItemCountProperty)
        {
            PlaceMarker(slide: false);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var step = e.Key switch
        {
            Key.Left or Key.Up => -1,
            Key.Right or Key.Down => 1,
            _ => 0,
        };

        if (step != 0 && ItemCount > 0)
        {
            SelectedIndex = (Math.Max(SelectedIndex, 0) + step + ItemCount) % ItemCount;
            ContainerFromIndex(SelectedIndex)?.Focus(NavigationMethod.Directional);
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private void OnSegmentsSizeChanged(object? sender, SizeChangedEventArgs e) => PlaceMarker(slide: false);

    private void PlaceMarker(bool slide)
    {
        if (_marker is null || _segments is null)
        {
            return;
        }

        _marker.IsVisible = SelectedIndex >= 0;
        if (SelectedIndex < 0 || ItemCount == 0 || _segments.Bounds.Width == 0)
        {
            return;
        }

        var width = _segments.Bounds.Width / ItemCount;
        _marker.Width = width;
        _offset.Transitions = slide && MotionSystem.IsEnabled
            ? [new DoubleTransition { Property = TranslateTransform.XProperty, Duration = MotionSystem.Normal, Easing = MotionSystem.Decelerate }]
            : null;
        _offset.X = width * SelectedIndex;
    }
}
