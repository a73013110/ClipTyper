using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using DesktopKit.UI.Motion;

namespace DesktopKit.UI.Controls;

/// <summary>
/// A list shown as one row of equally wide segments, of which one is chosen; arrow keys move the choice. The marker slides
/// to the chosen segment.
/// </summary>
[TemplatePart(Name = MarkerPart, Type = typeof(FrameworkElement))]
[TemplatePart(Name = SegmentsPart, Type = typeof(FrameworkElement))]
public class SegmentedControl : ListBox
{
    private const string MarkerPart = "PART_Marker";
    private const string SegmentsPart = "PART_Segments";

    private readonly TranslateTransform _offset = new();
    private FrameworkElement? _marker;
    private FrameworkElement? _segments;

    public override void OnApplyTemplate()
    {
        _segments?.SizeChanged -= OnSegmentsSizeChanged;
        base.OnApplyTemplate();
        _marker = GetTemplateChild(MarkerPart) as FrameworkElement;
        _segments = GetTemplateChild(SegmentsPart) as FrameworkElement;
        _marker?.RenderTransform = _offset;
        _segments?.SizeChanged += OnSegmentsSizeChanged;
        PlaceMarker(slide: false);
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        PlaceMarker(slide: IsVisible && e.RemovedItems.Count > 0);
    }

    private void OnSegmentsSizeChanged(object sender, SizeChangedEventArgs e) => PlaceMarker(slide: false);

    private void PlaceMarker(bool slide)
    {
        if (_marker is null || _segments is null)
        {
            return;
        }

        _marker.Visibility = SelectedIndex < 0 ? Visibility.Hidden : Visibility.Visible;
        if (SelectedIndex < 0 || _segments.ActualWidth == 0)
        {
            return;
        }

        var width = _segments.ActualWidth / Items.Count;
        var x = width * SelectedIndex;
        _marker.Width = width;
        if (slide && MotionSystem.IsEnabled)
        {
            _offset.BeginAnimation(
                TranslateTransform.XProperty, new DoubleAnimation(x, MotionSystem.Normal) { EasingFunction = MotionSystem.Decelerate });
        }
        else
        {
            _offset.BeginAnimation(TranslateTransform.XProperty, null);
            _offset.X = x;
        }
    }
}
