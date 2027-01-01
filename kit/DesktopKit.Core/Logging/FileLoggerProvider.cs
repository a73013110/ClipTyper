using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace DesktopKit.Core.Logging;

/// <summary>
/// Appends log entries to one text file, for a user to send along with a bug report. The file is opened with the first entry,
/// so an app that has nothing to report pays nothing, and written through at once, so the last entry before a crash is there.
/// Past <paramref name="maxLength"/> it starts afresh, with the previous one kept as <c>*.old.log</c>, so an error that keeps
/// coming back never fills the disk.
/// </summary>
/// <remarks>Logging must never be the reason an app fails: when the file cannot be written, entries are dropped.</remarks>
public sealed class FileLoggerProvider(string path, TimeProvider time, long maxLength = 1024 * 1024) : ILoggerProvider
{
    private readonly string _path = Path.GetFullPath(path);
    private readonly TimeProvider _time = time ?? throw new ArgumentNullException(nameof(time));
    private readonly Lock _lock = new();
    private StreamWriter? _writer;
    private bool _isClosed;

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
        lock (_lock)
        {
            _isClosed = true;
            _writer?.Dispose();
            _writer = null;
        }
    }

    private void Write(string entry)
    {
        lock (_lock)
        {
            if (_isClosed)
            {
                return;
            }

            try
            {
                _writer ??= Open();
                if (_writer.BaseStream.Length > maxLength)
                {
                    _writer.Dispose();
                    File.Move(_path, Path.ChangeExtension(_path, ".old" + Path.GetExtension(_path)), overwrite: true);
                    _writer = Open();
                }

                _writer.WriteLine(entry);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _isClosed = true;
            }
        }
    }

    private StreamWriter Open()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        // Others may read the file, or delete it, while the app runs.
        var stream = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        return new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { AutoFlush = true };
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var entry = string.Create(
                CultureInfo.InvariantCulture,
                $"{provider._time.GetLocalNow():yyyy-MM-dd HH:mm:ss.fff zzz} [{logLevel}] {category}: {formatter(state, exception)}");
            provider.Write(exception is null ? entry : entry + Environment.NewLine + exception);
        }
    }
}
