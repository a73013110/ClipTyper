using Avalonia.Logging;

namespace DesktopKit.Testing.Avalonia;

/// <summary>
/// Collects what Avalonia only writes to its log while it is in place: bindings that lead nowhere, and any other error.
/// </summary>
public sealed class LogErrors : ILogSink, IDisposable
{
    private readonly ILogSink? _previous = Logger.Sink;
    private readonly List<string> _messages = [];

    public LogErrors() => Logger.Sink = this;

    public IReadOnlyList<string> Messages => _messages;

    public bool IsEnabled(LogEventLevel level, string area) =>
        level >= LogEventLevel.Error || (level >= LogEventLevel.Warning && area == LogArea.Binding);

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
        Log(level, area, source, messageTemplate, []);

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsEnabled(level, area))
        {
            _messages.Add($"{area}: {Format(messageTemplate, propertyValues)} ({source?.GetType().Name})");
        }
    }

    public void Dispose() => Logger.Sink = _previous;

    /// <summary>Fills a template such as <c>Error in binding to {Target}: {Message}</c> in the order of its holes.</summary>
    private static string Format(string template, object?[] values)
    {
        var text = new System.Text.StringBuilder();
        var next = 0;
        for (var i = 0; i < template.Length; i++)
        {
            if (template[i] == '{' && template.IndexOf('}', i) is > 0 and var end)
            {
                text.Append(next < values.Length ? values[next++] : template[i..(end + 1)]);
                i = end;
            }
            else
            {
                text.Append(template[i]);
            }
        }

        return text.ToString();
    }
}
