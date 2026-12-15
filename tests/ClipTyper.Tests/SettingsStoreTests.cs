using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Typing;

namespace ClipTyper.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("cliptyper-tests").FullName;

    private string SettingsPath => Path.Combine(_directory, "sub", "settings.json");

    [Fact]
    public void Missing_file_gives_defaults() => Assert.Equal(new AppSettings().Sanitized(), new SettingsStore(SettingsPath).Load());

    [Fact]
    public void Saved_settings_round_trip()
    {
        var store = new SettingsStore(SettingsPath);
        Assert.True(Hotkey.TryParse("Ctrl+Alt+F8", out var hotkey));
        var settings = new AppSettings
        {
            Hotkey = hotkey,
            CountdownSeconds = 5,
            Typing = new TypingOptions
            {
                Mode = InputMode.KeyboardOnly,
                Pacing = new PacingOptions { CharDelayMs = 25, ChunkSize = 0 },
            },
        };

        store.Save(settings);
        var loaded = store.Load();

        Assert.Equal(settings.Sanitized(), loaded);
        Assert.Contains("\"Ctrl+Alt+F8\"", File.ReadAllText(SettingsPath));
        Assert.Contains("\"KeyboardOnly\"", File.ReadAllText(SettingsPath));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{ \"hotkey\": \"Nope+Q\" }")]
    public void Damaged_file_gives_defaults(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, content);

        Assert.Equal(new AppSettings().Sanitized(), new SettingsStore(SettingsPath).Load());
    }

    [Fact]
    public void Partial_file_keeps_defaults_for_missing_values_and_clamps_the_rest()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "countdownSeconds": 999, "typing": { "pacing": { "charDelayMs": -5 } } }""");

        var loaded = new SettingsStore(SettingsPath).Load();

        Assert.Equal(AppSettings.MaxCountdownSeconds, loaded.CountdownSeconds);
        Assert.Equal(0, loaded.Typing.Pacing.CharDelayMs);
        Assert.Equal(new PacingOptions().NewlineDelayMs, loaded.Typing.Pacing.NewlineDelayMs);
        Assert.Equal(Hotkey.Default, loaded.Hotkey);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
