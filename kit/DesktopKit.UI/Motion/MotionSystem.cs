using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DesktopKit.UI.Motion;

/// <summary>
/// How things move: short, and only in opacity and position, which cost no layout. The durations are those of Windows 11.
/// Nothing moves for a user who has turned animation effects off in Windows (Settings, Accessibility, Visual effects).
/// </summary>
public static class MotionSystem
{
    /// <summary>A color that changes under the pointer.</summary>
    public static Duration Fast { get; } = new(TimeSpan.FromMilliseconds(83));

    /// <summary>A part of a control that moves to another place, and anything that leaves.</summary>
    public static Duration Normal { get; } = new(TimeSpan.FromMilliseconds(167));

    /// <summary>A page or a window that comes.</summary>
    public static Duration Entrance { get; } = new(TimeSpan.FromMilliseconds(250));

    /// <summary>Starts at once and settles softly.</summary>
    public static IEasingFunction Decelerate { get; } = Freeze(new QuinticEase { EasingMode = EasingMode.EaseOut });

    /// <summary>Gathers speed on the way out.</summary>
    public static IEasingFunction Accelerate { get; } = Freeze(new CubicEase { EasingMode = EasingMode.EaseIn });

    /// <summary>How far something slides while it comes or goes.</summary>
    public const double SlideDistance = 12;

    public static bool IsEnabled => SystemParameters.ClientAreaAnimation;

    /// <summary>Set on an element, slides it up and fades it in each time it is shown.</summary>
    public static readonly DependencyProperty EntersProperty =
        DependencyProperty.RegisterAttached("Enters", typeof(bool), typeof(MotionSystem), new PropertyMetadata(false, OnEntersChanged));

    public static bool GetEnters(DependencyObject element) => (bool)element.GetValue(EntersProperty);

    public static void SetEnters(DependencyObject element, bool value) => element.SetValue(EntersProperty, value);

    /// <summary>Plays the way in. The element is left as it was before, so nothing has to be cleaned up.</summary>
    internal static void Enter(UIElement element) =>
        Play(element, new DoubleAnimation(0, 1, Entrance), new DoubleAnimation(SlideDistance, 0, Entrance), Decelerate, FillBehavior.Stop);

    /// <summary>Plays the way out, then runs <paramref name="left"/>, with the element still out of sight.</summary>
    internal static void Leave(UIElement element, Action left)
    {
        var fade = new DoubleAnimation(0, Normal);
        fade.Completed += (_, _) => left();
        Play(element, fade, new DoubleAnimation(SlideDistance, Normal), Accelerate, FillBehavior.HoldEnd);
    }

    /// <summary>Ends what <see cref="Leave"/> or <see cref="Enter"/> plays and shows the element in its place.</summary>
    internal static void Reset(UIElement element)
    {
        element.BeginAnimation(UIElement.OpacityProperty, null);
        element.RenderTransform = Transform.Identity;
    }

    private static void Play(UIElement element, DoubleAnimation fade, DoubleAnimation slide, IEasingFunction easing, FillBehavior after)
    {
        fade.EasingFunction = slide.EasingFunction = easing;
        fade.FillBehavior = slide.FillBehavior = after;
        if (element.RenderTransform is not TranslateTransform { IsFrozen: false } offset)
        {
            element.RenderTransform = offset = new TranslateTransform();
        }

        offset.BeginAnimation(TranslateTransform.YProperty, slide);
        element.BeginAnimation(UIElement.OpacityProperty, fade);
    }

    private static void OnEntersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        element.IsVisibleChanged -= OnIsVisibleChanged;
        if (e.NewValue is true)
        {
            element.IsVisibleChanged += OnIsVisibleChanged;
        }
    }

    private static void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && IsEnabled)
        {
            Enter((UIElement)sender);
        }
    }

    private static EasingFunctionBase Freeze(EasingFunctionBase easing)
    {
        easing.Freeze();
        return easing;
    }
}
