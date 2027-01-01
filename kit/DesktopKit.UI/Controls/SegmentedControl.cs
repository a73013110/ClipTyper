using DesktopKit.UI.Motion;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.System;

namespace DesktopKit.UI.Controls;

/// <summary>
/// A few values shown as one row of equally wide segments, of which one is chosen; arrow keys move the choice. The marker
/// slides to the chosen segment. Screen readers see a list of radio buttons.
/// </summary>
[TemplatePart(Name = SegmentsPart, Type = typeof(Grid))]
[TemplatePart(Name = MarkerPart, Type = typeof(FrameworkElement))]
public partial class SegmentedControl : Control
{
    public static readonly DependencyProperty SegmentsProperty =
        DependencyProperty.Register(nameof(Segments), typeof(object), typeof(SegmentedControl), new PropertyMetadata(null, OnSegmentsChanged));

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(nameof(SelectedIndex), typeof(int), typeof(SegmentedControl), new PropertyMetadata(-1, OnSelectedIndexChanged));

    /// <summary>The style of each segment, a <see cref="RadioButton"/>.</summary>
    public static readonly DependencyProperty ItemStyleProperty =
        DependencyProperty.Register(nameof(ItemStyle), typeof(Style), typeof(SegmentedControl), new PropertyMetadata(null, OnSegmentsChanged));

    private const string SegmentsPart = "PART_Segments";
    private const string MarkerPart = "PART_Marker";

    private readonly List<RadioButton> _segments = [];
    private readonly TranslateTransform _offset = new();
    private readonly string _group = $"Segments{Guid.NewGuid():N}";
    private Grid? _panel;
    private FrameworkElement? _marker;
    private Storyboard? _slide;
    private bool _isSelecting;

    public SegmentedControl()
    {
        DefaultStyleKey = typeof(SegmentedControl);
    }

    /// <summary>What each segment says.</summary>
    public IReadOnlyList<string>? Segments
    {
        get => (IReadOnlyList<string>?)GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    /// <summary>The chosen segment; -1 while there is none.</summary>
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public Style? ItemStyle
    {
        get => (Style?)GetValue(ItemStyleProperty);
        set => SetValue(ItemStyleProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        _panel?.SizeChanged -= OnPanelSizeChanged;
        base.OnApplyTemplate();
        _panel = GetTemplateChild(SegmentsPart) as Grid;
        _marker = GetTemplateChild(MarkerPart) as FrameworkElement;
        _marker?.RenderTransform = _offset;
        _panel?.SizeChanged += OnPanelSizeChanged;
        Build();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        var step = e.Key switch
        {
            VirtualKey.Left or VirtualKey.Up => -1,
            VirtualKey.Right or VirtualKey.Down => 1,
            _ => 0,
        };

        if (step != 0 && _segments.Count > 0)
        {
            var index = Math.Clamp(Math.Max(SelectedIndex, 0) + step, 0, _segments.Count - 1);
            _segments[index].IsChecked = true;
            _ = _segments[index].Focus(FocusState.Keyboard);
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    private static void OnSegmentsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((SegmentedControl)d).Build();

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SegmentedControl)d).ShowSelection(slide: true);

    private void Build()
    {
        if (_panel is null)
        {
            return;
        }

        foreach (var segment in _segments)
        {
            segment.Checked -= OnSegmentChecked;
        }

        _panel.Children.Clear();
        _panel.ColumnDefinitions.Clear();
        _segments.Clear();
        foreach (var text in Segments ?? [])
        {
            var segment = new RadioButton
            {
                Content = text,
                GroupName = _group,
                Style = ItemStyle,
            };
            Grid.SetColumn(segment, _segments.Count);
            segment.Checked += OnSegmentChecked;
            _panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _panel.Children.Add(segment);
            _segments.Add(segment);
        }

        ShowSelection(slide: false);
    }

    private void OnSegmentChecked(object sender, RoutedEventArgs e)
    {
        if (!_isSelecting && sender is RadioButton segment)
        {
            SelectedIndex = _segments.IndexOf(segment);
        }
    }

    private void OnPanelSizeChanged(object sender, SizeChangedEventArgs e) => ShowSelection(slide: false);

    private void ShowSelection(bool slide)
    {
        var index = SelectedIndex;
        _isSelecting = true;
        try
        {
            for (var i = 0; i < _segments.Count; i++)
            {
                _segments[i].IsChecked = i == index;
            }
        }
        finally
        {
            _isSelecting = false;
        }

        if (_marker is null || _panel is null)
        {
            return;
        }

        var isChosen = index >= 0 && index < _segments.Count;
        _marker.Visibility = isChosen ? Visibility.Visible : Visibility.Collapsed;
        if (!isChosen || _panel.ActualWidth == 0)
        {
            return;
        }

        var width = _panel.ActualWidth / _segments.Count;
        _marker.Width = width;
        var x = width * index;
        _slide?.Stop(); // Back to where the marker last settled.
        _slide = null;
        if (slide && MotionSystem.IsEnabled && IsLoaded && x != _offset.X)
        {
            var animation = new DoubleAnimation
            {
                To = x,
                Duration = new Duration(MotionSystem.Normal),
                EasingFunction = MotionSystem.Decelerate(),
            };
            Storyboard.SetTarget(animation, _offset);
            Storyboard.SetTargetProperty(animation, nameof(TranslateTransform.X));
            var story = new Storyboard();
            story.Children.Add(animation);
            story.Completed += (_, _) =>
            {
                if (_slide == story)
                {
                    _offset.X = x; // Settled there, so a later change starts from it.
                    story.Stop();
                    _slide = null;
                }
            };
            _slide = story;
            story.Begin();
        }
        else
        {
            _offset.X = x;
        }
    }

    /// <summary>A list that holds the segments, each a radio button.</summary>
    private sealed partial class Peer(SegmentedControl owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;

        protected override string GetClassNameCore() => nameof(SegmentedControl);
    }
}
