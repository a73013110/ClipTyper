using System.Diagnostics;

namespace DesktopKit.Testing.Wpf;

/// <summary>Collects what WPF only writes to the debugger: bindings that lead nowhere.</summary>
internal sealed class BindingErrors : TraceListener
{
    private readonly List<string> _messages = [];

    public BindingErrors()
    {
        PresentationTraceSources.Refresh(); // Without a debugger, tracing is off until this is called.
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;
        PresentationTraceSources.DataBindingSource.Listeners.Add(this);
    }

    public IReadOnlyList<string> Messages => _messages;

    public override void TraceEvent(
        TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? format, params object?[]? args) =>
        _messages.Add(args is { Length: > 0 } ? string.Format(null, format ?? string.Empty, args) : format ?? string.Empty);

    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message) =>
        _messages.Add(message ?? string.Empty);

    public override void Write(string? message)
    {
    }

    public override void WriteLine(string? message)
    {
    }

    protected override void Dispose(bool disposing)
    {
        PresentationTraceSources.DataBindingSource.Listeners.Remove(this);
        base.Dispose(disposing);
    }
}
