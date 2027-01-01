namespace DesktopKit.App;

/// <summary>What the command line asks for.</summary>
/// <param name="StartInBackground">Start in the notification area, without showing the window.</param>
internal sealed record LaunchOptions(bool StartInBackground)
{
    /// <summary>Passed by Windows when it starts the app at sign-in.</summary>
    public const string BackgroundArgument = "--background";

    public static LaunchOptions Parse(IEnumerable<string> args) =>
        new(StartInBackground: args.Contains(BackgroundArgument, StringComparer.OrdinalIgnoreCase));
}
