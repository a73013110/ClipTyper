using System.Diagnostics;
using Microsoft.UI.Xaml.Media;

namespace DesktopKit.UI.Motion;

/// <summary>
/// A value between 0 and 1 that moves over time, for what no storyboard reaches, such as a window itself. Turned around
/// halfway, it goes back from where it is. It costs nothing while it stands still.
/// </summary>
/// <param name="show">Shows the value; called once per frame on the UI thread while it moves.</param>
internal sealed class Transition(Action<double> show)
{
    private readonly Stopwatch _clock = new();
    private double _from;
    private double _to;
    private TimeSpan _duration;
    private Action? _arrived;
    private bool _isRunning;

    public double Value { get; private set; }

    /// <summary>Moves the value, or sets it at once for a user who has turned animation effects off.</summary>
    /// <param name="arrived">Called when the value gets there, unless it is sent elsewhere before.</param>
    public void Run(double to, TimeSpan duration, Action? arrived = null)
    {
        Stop();
        (_from, _to, _duration, _arrived) = (Value, to, duration, arrived);
        if (Value == to || !MotionSystem.IsEnabled)
        {
            Arrive();
            return;
        }

        _clock.Restart();
        _isRunning = true;
        CompositionTarget.Rendering += OnRendering;
    }

    public void Stop()
    {
        if (_isRunning)
        {
            CompositionTarget.Rendering -= OnRendering;
            _isRunning = false;
        }
    }

    private void OnRendering(object? sender, object e)
    {
        var elapsed = _clock.Elapsed / _duration;
        if (elapsed >= 1)
        {
            Arrive();
            return;
        }

        Value = _from + ((_to - _from) * (1 - Math.Pow(1 - elapsed, 3)));
        show(Value);
    }

    private void Arrive()
    {
        Stop();
        Value = _to;
        show(Value);
        _arrived?.Invoke();
    }
}
