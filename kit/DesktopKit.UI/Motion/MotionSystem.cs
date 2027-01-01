using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;
using Avalonia.Styling;
using DesktopKit.UI.Interop;

namespace DesktopKit.UI.Motion;

/// <summary>
/// How things move: short, and only in opacity and position, which cost no layout. The durations are those of Windows 11.
/// Nothing moves for a user who has turned animation effects off in Windows (Settings, Accessibility, Visual effects): the
/// control themes' transitions are switched off (<see cref="CreateStillStyles"/>), and what plays here goes straight to its end.
/// </summary>
public static class MotionSystem
{
    /// <summary>A color that changes under the pointer.</summary>
    public static TimeSpan Fast { get; } = TimeSpan.FromMilliseconds(83);

    /// <summary>A part of a control that moves to another place, and anything that leaves.</summary>
    public static TimeSpan Normal { get; } = TimeSpan.FromMilliseconds(167);

    /// <summary>A page or a window that comes.</summary>
    public static TimeSpan Entrance { get; } = TimeSpan.FromMilliseconds(250);

    /// <summary>Starts at once and settles softly.</summary>
    public static Easing Decelerate { get; } = new QuinticEaseOut();

    /// <summary>Gathers speed on the way out.</summary>
    public static Easing Accelerate { get; } = new CubicEaseIn();

    /// <summary>How far something slides while it comes or goes.</summary>
    public const double SlideDistance = 12;

    /// <summary>Whether Windows animates what is inside windows; elsewhere always.</summary>
    public static unsafe bool IsEnabled
    {
        get
        {
            if (!OperatingSystem.IsWindows())
            {
                return true;
            }

            int enabled = 1;
            return !NativeMethods.SystemParametersInfo(NativeMethods.SPI_GETCLIENTAREAANIMATION, 0, &enabled, 0) || enabled != 0;
        }
    }

    /// <summary>
    /// Switches off every transition of the control themes: added to an app's styles while <see cref="IsEnabled"/> is
    /// <see langword="false"/>. Styles win over control themes, inside templates too. New each time, as styles belong to one
    /// app.
    /// </summary>
    public static Styles CreateStillStyles() =>
    [
        new Style(selector => selector.Is<StyledElement>()) { Setters = { new Setter(Animatable.TransitionsProperty, null) } },
        new Style(selector => selector.Is<Avalonia.Controls.Primitives.TemplatedControl>().Template().Is<StyledElement>())
        {
            Setters = { new Setter(Animatable.TransitionsProperty, null) },
        },
    ];

    /// <summary>Set on an element, slides it up and fades it in each time it is shown.</summary>
    public static readonly AttachedProperty<bool> EntersProperty =
        AvaloniaProperty.RegisterAttached<Visual, bool>("Enters", typeof(MotionSystem));

    static MotionSystem()
    {
        EntersProperty.Changed.AddClassHandler<Visual>((visual, e) =>
        {
            visual.PropertyChanged -= OnEnteringPropertyChanged;
            if (e.NewValue is true)
            {
                visual.PropertyChanged += OnEnteringPropertyChanged;
            }
        });
    }

    public static bool GetEnters(Visual element) => element.GetValue(EntersProperty);

    public static void SetEnters(Visual element, bool value) => element.SetValue(EntersProperty, value);

    /// <summary>Plays the way in. The element is left as it was before, so nothing has to be cleaned up.</summary>
    public static Task EnterAsync(Visual element, CancellationToken cancellationToken = default) =>
        PlayAsync(element, from: 0, to: 1, slideFrom: SlideDistance, slideTo: 0, Entrance, Decelerate, cancellationToken);

    /// <summary>Plays the way out and leaves the element out of sight; <see cref="Reset"/> brings it back.</summary>
    public static Task LeaveAsync(Visual element, CancellationToken cancellationToken = default) =>
        PlayAsync(element, from: 1, to: 0, slideFrom: 0, slideTo: SlideDistance, Normal, Accelerate, cancellationToken);

    /// <summary>Shows the element in its place, as after <see cref="EnterAsync"/>.</summary>
    public static void Reset(Visual element)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.Opacity = 1;
        element.RenderTransform = null;
    }

    private static async Task PlayAsync(
        Visual element, double from, double to, double slideFrom, double slideTo, TimeSpan duration, Easing easing, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(element);

        // Where it ends is set first: the animation holds its first frame until it starts, and ends on those values.
        element.RenderTransform = new TranslateTransform(0, slideTo);
        element.Opacity = to;
        if (IsEnabled)
        {
            await new Animation
            {
                Duration = duration,
                Easing = easing,
                FillMode = FillMode.Backward,
                Children =
                {
                    new KeyFrame { Cue = new Cue(0), Setters = { new Setter(Visual.OpacityProperty, from), new Setter(TranslateTransform.YProperty, slideFrom) } },
                    new KeyFrame { Cue = new Cue(1), Setters = { new Setter(Visual.OpacityProperty, to), new Setter(TranslateTransform.YProperty, slideTo) } },
                },
            }.RunAsync(element, cancellationToken);
        }
    }

    private static void OnEnteringPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Visual.IsVisibleProperty && e.NewValue is true && sender is Visual element)
        {
            _ = EnterAsync(element);
        }
    }
}
