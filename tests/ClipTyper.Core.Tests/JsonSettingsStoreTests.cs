using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Typing;

namespace ClipTyper.Core.Tests;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("cliptyper-tests").FullName;

    private string SettingsPath => Path.Combine(_directory, "sub", "settings.json");

    [Fact]
    public void Missing_file_gives_defaults() => Assert.Equal(new AppSettings().Sanitized(), new JsonSettingsStore(SettingsPath).Load());

    [Fact]
    public void Saved_settings_round_trip()
    {
        var store = new JsonSettingsStore(SettingsPath);
        Assert.True(Hotkey.TryParse("Ctrl+Alt+F8", out var hotkey));
        var settings = new AppSettings
        {
            Hotkey = hotkey,
            Theme = ThemePreference.Dark,
            ShowProgressOverlay = false,
            CountdownSeconds = 5,
            Typing = new TypingOptions
            {
                Mode = InputMode.Keyboard,
                Pacing = new PacingOptions { CharDelayMs = 25, ChunkSize = 0 },
            },
        };

        store.Save(settings);
        var loaded = store.Load();

        Assert.Equal(settings.Sanitized(), loaded);
        Assert.Contains("\"Ctrl+Alt+F8\"", File.ReadAllText(SettingsPath));
        Assert.Contains("\"Keyboard\"", File.ReadAllText(SettingsPath));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("{ \"hotkey\": \"Nope+Q\" }")]
    public void Damaged_file_gives_defaults(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, content);

        Assert.Equal(new AppSettings().Sanitized(), new JsonSettingsStore(SettingsPath).Load());
    }

    [Fact]
    public void Partial_file_keeps_defaults_for_missing_values_and_clamps_the_rest()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "countdownSeconds": 999, "typing": { "pacing": { "charDelayMs": -5 } } }""");

        var loaded = new JsonSettingsStore(SettingsPath).Load();

        Assert.Equal(AppSettings.MaxCountdownSeconds, loaded.CountdownSeconds);
        Assert.Equal(0, loaded.Typing.Pacing.CharDelayMs);
        Assert.Equal(new PacingOptions().NewlineDelayMs, loaded.Typing.Pacing.NewlineDelayMs);
        Assert.Equal(Hotkey.Default, loaded.Hotkey);
    }

    [Theory]
    [InlineData("Auto", InputMode.Unicode)]
    [InlineData("UnicodeOnly", InputMode.Unicode)]
    [InlineData("KeyboardOnly", InputMode.Keyboard)]
    [InlineData("keyboard", InputMode.Keyboard)]
    [InlineData("Unknown", InputMode.Unicode)]
    public void Input_modes_saved_by_earlier_versions_are_read_without_losing_other_settings(string saved, InputMode expected)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, $$"""{ "countdownSeconds": 7, "typing": { "mode": "{{saved}}" } }""");

        var loaded = new JsonSettingsStore(SettingsPath).Load();

        Assert.Equal(expected, loaded.Typing.Mode);
        Assert.Equal(7, loaded.CountdownSeconds);
    }

    [Theory]
    [InlineData("\"dark\"", ThemePreference.Dark)]
    [InlineData("\"Sepia\"", ThemePreference.System)]
    [InlineData("3", ThemePreference.System)]
    public void A_theme_this_version_does_not_know_follows_the_system_and_keeps_the_other_settings(string saved, ThemePreference expected)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, $$"""{ "countdownSeconds": 7, "theme": {{saved}} }""");

        var loaded = new JsonSettingsStore(SettingsPath).Load();

        Assert.Equal(expected, loaded.Theme);
        Assert.Equal(7, loaded.CountdownSeconds);
    }

    [Theory]
    [InlineData("Ctrl+Shift+V", "Ctrl+Alt+V")]
    [InlineData("Ctrl+Alt+V", "Ctrl+Shift+V")] // Settings from before there was a resume hotkey may already use its default.
    public void The_resume_hotkey_never_equals_the_other_one(string hotkey, string expected)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, $$"""{ "hotkey": "{{hotkey}}", "resumeHotkey": "{{hotkey}}" }""");

        var loaded = new JsonSettingsStore(SettingsPath).Load();

        Assert.Equal(hotkey, loaded.Hotkey.ToString());
        Assert.Equal(expected, loaded.ResumeHotkey.ToString());
    }

    [Fact]
    public void Unicode_is_the_default_input_mode() => Assert.Equal(InputMode.Unicode, new AppSettings().Sanitized().Typing.Mode);

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
