using System.Collections;
using System.Globalization;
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
/// slides to the chosen segment. Give it the values with <see cref="ItemsSource"/>, and say which property of an item is its
/// text and which its value, as a list would. Bind <see cref="SelectedValue"/> both ways through <see cref="AsIs"/>.
/// </summary>
/// <remarks>
/// Screen readers see a list of radio buttons. The values are compared here, in .NET, so any value works, an enum of the
/// app's own too.
/// </remarks>
[TemplatePart(Name = SegmentsPart, Type = typeof(Grid))]
[TemplatePart(Name = MarkerPart, Type = typeof(FrameworkElement))]
public partial class SegmentedControl : Control
{
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(SegmentedControl), new PropertyMetadata(null, OnItemsChanged));

    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(nameof(DisplayMemberPath), typeof(string), typeof(SegmentedControl), new PropertyMetadata(null, OnItemsChanged));

    public static readonly DependencyProperty SelectedValuePathProperty =
        DependencyProperty.Register(nameof(SelectedValuePath), typeof(string), typeof(SegmentedControl), new PropertyMetadata(null, OnItemsChanged));

    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(nameof(SelectedValue), typeof(object), typeof(SegmentedControl), new PropertyMetadata(null, OnSelectedValueChanged));

    /// <summary>The style of each segment, a <see cref="RadioButton"/>.</summary>
    public static readonly DependencyProperty ItemStyleProperty =
        DependencyProperty.Register(nameof(ItemStyle), typeof(Style), typeof(SegmentedControl), new PropertyMetadata(null, OnItemsChanged));

    private const string SegmentsPart = "PART_Segments";
    private const string MarkerPart = "PART_Marker";

    private readonly List<RadioButton> _segments = [];
    private readonly List<object?> _values = [];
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

    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public string? DisplayMemberPath
    {
        get => (string?)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public string? SelectedValuePath
    {
        get => (string?)GetValue(SelectedValuePathProperty);
        set => SetValue(SelectedValuePathProperty, value);
    }

    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    public Style? ItemStyle
    {
        get => (Style?)GetValue(ItemStyleProperty);
        set => SetValue(ItemStyleProperty, value);
    }

    private int SelectedIndex => _values.FindIndex(value => Same(value, SelectedValue));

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

    private static void OnItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((SegmentedControl)d).Build();

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((SegmentedControl)d).ShowSelection(slide: true);

    /// <summary>Equal, or the same enum value once one side has come back from WinUI as its number.</summary>
    private static bool Same(object? first, object? second) =>
        Equals(first, second)
        || (first is Enum || second is Enum) && IsWhole(first) && IsWhole(second)
            && Convert.ToInt64(first, CultureInfo.InvariantCulture) == Convert.ToInt64(second, CultureInfo.InvariantCulture);

    private static bool IsWhole(object? value) => value is Enum or sbyte or byte or short or ushort or int or uint or long;

    private static object? Read(object? item, string? path) =>
        string.IsNullOrEmpty(path) || item is null ? item : item.GetType().GetProperty(path)?.GetValue(item);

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
        _values.Clear();
        foreach (var item in ItemsSource as IEnumerable ?? Array.Empty<object>())
        {
            var segment = new RadioButton
            {
                Content = Read(item, DisplayMemberPath)?.ToString(),
                GroupName = _group,
                Style = ItemStyle,
            };
            Grid.SetColumn(segment, _segments.Count);
            segment.Checked += OnSegmentChecked;
            _panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _panel.Children.Add(segment);
            _segments.Add(segment);
            _values.Add(Read(item, SelectedValuePath));
        }

        ShowSelection(slide: false);
    }

    private void OnSegmentChecked(object sender, RoutedEventArgs e)
    {
        if (!_isSelecting && sender is RadioButton segment)
        {
            SelectedValue = _values[_segments.IndexOf(segment)];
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

        _marker.Visibility = index < 0 ? Visibility.Collapsed : Visibility.Visible;
        if (index < 0 || _panel.ActualWidth == 0)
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
