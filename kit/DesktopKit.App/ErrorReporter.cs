using DesktopKit.App.Native;
using DesktopKit.Core;
using DesktopKit.Presentation.Resources;
using Microsoft.Extensions.Logging;

namespace DesktopKit.App;

/// <summary>
/// Writes every error that nobody handled to the log, with its stack trace. One on the UI thread is also shown, and the app
/// goes on; one on another thread ends the app, as .NET has it, and the log is then all that is left of it.
/// </summary>
internal sealed class ErrorReporter
{
    private readonly ILogger _logger;
    private readonly AppInfo _app;
    private readonly string _logFile;
    private bool _isShowing;

    public ErrorReporter(ILogger logger, AppInfo app, string logFile)
    {
        _logger = logger;
        _app = app;
        _logFile = logFile;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log(LogLevel.Critical, e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => Log(LogLevel.Error, e.Exception);
    }

    public void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        Report(e.Exception);
    }

    /// <summary>Logs an error and tells the user about it.</summary>
    public void Report(Exception exception)
    {
        Log(LogLevel.Error, exception);

        // The message runs a message loop, in which the same error may come again.
        if (_isShowing)
        {
            return;
        }

        _isShowing = true;
        try
        {
            // Drawn by Windows, so it shows even when it is the app's own views that fail.
            _ = NativeMethods.MessageBox(
                0, KitStrings.Error_Unexpected.Format(exception.Message, _logFile), _app.Name, NativeMethods.MB_OK | NativeMethods.MB_ICONERROR);
        }
        finally
        {
            _isShowing = false;
        }
    }

    private void Log(LogLevel level, Exception? exception) =>
        _logger.Log(level, exception, "Unhandled error in version {Version}, commit {Commit}.", _app.Version, _app.Commit);
}
