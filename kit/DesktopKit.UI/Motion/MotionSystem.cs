using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace DesktopKit.UI.Motion;

/// <summary>
/// How things move: short, and only in opacity and position, which cost no layout. The durations are those of Windows 11.
/// Nothing moves for a user who has turned animation effects off in Windows (Settings, Accessibility, Visual effects); WinUI's
/// own controls follow the same setting.
/// </summary>
public static class MotionSystem
{
    /// <summary>How far something slides while it comes.</summary>
    public const double SlideDistance = 12;

    private static readonly UISettings Settings = new();

    /// <summary>Set on an element, slides it up and fades it in each time it is shown.</summary>
    public static readonly DependencyProperty EntersProperty =
        DependencyProperty.RegisterAttached("Enters", typeof(bool), typeof(MotionSystem), new PropertyMetadata(false, OnEntersChanged));

    /// <summary>A color that changes under the pointer.</summary>
    public static TimeSpan Fast { get; } = TimeSpan.FromMilliseconds(83);

    /// <summary>A part of a control that moves to another place, and anything that leaves.</summary>
    public static TimeSpan Normal { get; } = TimeSpan.FromMilliseconds(167);

    /// <summary>A page or a window that comes.</summary>
    public static TimeSpan Entrance { get; } = TimeSpan.FromMilliseconds(250);

    public static bool IsEnabled => Settings.AnimationsEnabled;

    public static bool GetEnters(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(EntersProperty);
    }

    public static void SetEnters(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(EntersProperty, value);
    }

    /// <summary>Starts at once and settles softly. A new one each time: an easing belongs to the thread that made it.</summary>
    public static EasingFunctionBase Decelerate() => new QuinticEase { EasingMode = EasingMode.EaseOut };

    /// <summary>Plays the way in. The element ends as it was, so nothing has to be cleaned up.</summary>
    public static void Enter(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!IsEnabled)
        {
            return;
        }

        if (element.RenderTransform is not TranslateTransform offset)
        {
            element.RenderTransform = offset = new TranslateTransform();
        }

        var story = new Storyboard();
        Add(story, element, nameof(UIElement.Opacity), 0, 1);
        Add(story, offset, nameof(TranslateTransform.Y), SlideDistance, 0);
        story.Begin();
    }

    private static void Add(Storyboard story, DependencyObject target, string property, double from, double to)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(Entrance),
            EasingFunction = Decelerate(),
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        story.Children.Add(animation);
    }

    private static void OnEntersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is UIElement element && e.NewValue is true)
        {
            _ = element.RegisterPropertyChangedCallback(UIElement.VisibilityProperty, OnVisibilityChanged);
        }
    }

    private static void OnVisibilityChanged(DependencyObject sender, DependencyProperty property)
    {
        if (sender is UIElement { Visibility: Visibility.Visible } element && GetEnters(element))
        {
            Enter(element);
        }
    }
}
