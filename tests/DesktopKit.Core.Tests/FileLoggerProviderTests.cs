using DesktopKit.Core.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace DesktopKit.Core.Tests;

public sealed class FileLoggerProviderTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("desktopkit-tests").FullName;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2027, 1, 2, 3, 4, 5, TimeSpan.Zero));

    private string LogPath => Path.Combine(_directory, "logs", "app.log");

    [Fact]
    public void Nothing_to_report_leaves_no_file()
    {
        using (var provider = new FileLoggerProvider(LogPath, _time))
        {
            _ = provider.CreateLogger("App");
        }

        Assert.False(Directory.Exists(Path.GetDirectoryName(LogPath)));
    }

    [Fact]
    public void An_entry_says_when_where_what_and_why_and_is_readable_at_once()
    {
        using var provider = new FileLoggerProvider(LogPath, _time);

        provider.CreateLogger("App").LogError(new InvalidOperationException("broken"), "Saving {File} failed.", "a.txt");

        var log = Read();
        Assert.StartsWith("2027-01-02 03:04:05.000 +00:00 [Error] App: Saving a.txt failed.", log);
        Assert.Contains("System.InvalidOperationException: broken", log);
    }

    [Fact]
    public void A_long_file_makes_room_for_a_new_one_and_is_kept_once()
    {
        foreach (var run in (string[])["first", "second"])
        {
            using var provider = new FileLoggerProvider(LogPath, _time, maxLength: 10);
            provider.CreateLogger("App").LogWarning("The {Run} run.", run);
        }

        Assert.Contains("second", Read());
        Assert.DoesNotContain("first", Read());
        Assert.Contains("first", ReadOld());
    }

    [Fact]
    public void It_makes_room_while_the_app_runs_too()
    {
        using var provider = new FileLoggerProvider(LogPath, _time, maxLength: 10);
        var logger = provider.CreateLogger("App");
        logger.LogWarning("The first.");
        logger.LogWarning("The second.");
        logger.LogWarning("The third.");

        Assert.Contains("third", Read());
        Assert.DoesNotContain("second", Read());
        Assert.Contains("second", ReadOld());
    }

    [Fact]
    public void A_log_that_cannot_be_written_troubles_nobody()
    {
        File.WriteAllText(Path.Combine(_directory, "logs"), "a file where the folder should be");
        using var provider = new FileLoggerProvider(LogPath, _time);

        provider.CreateLogger("App").LogError("Lost.");
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string ReadOld() => File.ReadAllText(Path.Combine(_directory, "logs", "app.old.log"));

    private string Read()
    {
        using var stream = new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
