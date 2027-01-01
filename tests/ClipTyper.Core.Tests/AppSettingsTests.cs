using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Settings.Serialization;
using ClipTyper.Core.Typing;
using DesktopKit.Core.Input;
using DesktopKit.Core.Settings;

namespace ClipTyper.Core.Tests;

/// <summary>ClipTyper's settings file: what is in it, and that files of earlier versions are still read.</summary>
public sealed class AppSettingsTests : IDisposable
{
    /// <summary>What version 1.1.0 and its successors write for the defaults, character for character.</summary>
    private const string DefaultFile = """
        {
          "hotkey": "Ctrl+Shift+V",
          "resumeHotkey": "Ctrl+Alt+V",
          "theme": "System",
          "showProgressOverlay": true,
          "countdownSeconds": 3,
          "typing": {
            "mode": "Unicode",
            "text": {
              "convertTabsToSpaces": false,
              "tabWidth": 4,
              "stripLeadingIndentation": false,
              "trimTrailingWhitespace": false,
              "trimTrailingNewlines": true,
              "replaceNonBreakingSpaces": true,
              "convertFullWidthToHalfWidth": false
            },
            "pacing": {
              "charDelayMs": 15,
              "newlineDelayMs": 60,
              "chunkSize": 64,
              "chunkPauseMs": 200,
              "startDelayMs": 200,
              "keyReleaseTimeoutMs": 5000
            },
            "closeCompletionLists": false,
            "maxLength": 50000
          }
        }
        """;

    private readonly string _path = Path.Combine(Directory.CreateTempSubdirectory("cliptyper-tests").FullName, "settings.json");

    [Fact]
    public void The_file_keeps_the_form_earlier_versions_gave_it()
    {
        CreateStore().Save(new AppSettings());

        Assert.Equal(DefaultFile, File.ReadAllText(_path), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void Saved_settings_round_trip()
    {
        var settings = new AppSettings
        {
            Hotkey = Hotkey.Parse("Ctrl+Alt+F8"),
            Theme = ThemePreference.Dark,
            ShowProgressOverlay = false,
            CountdownSeconds = 5,
            Typing = new TypingOptions
            {
                Mode = InputMode.Keyboard,
                Pacing = new PacingOptions { CharDelayMs = 25, ChunkSize = 0 },
            },
        };

        CreateStore().Save(settings);

        Assert.Equal(settings.Sanitized(), CreateStore().Load().Settings);
    }

    [Fact]
    public void A_partial_file_keeps_the_defaults_of_missing_values_and_clamps_the_rest()
    {
        var loaded = Load("""{ "countdownSeconds": 999, "typing": { "pacing": { "charDelayMs": -5 } } }""");

        Assert.Equal(AppSettings.MaxCountdownSeconds, loaded.CountdownSeconds);
        Assert.Equal(0, loaded.Typing.Pacing.CharDelayMs);
        Assert.Equal(new PacingOptions().NewlineDelayMs, loaded.Typing.Pacing.NewlineDelayMs);
        Assert.Equal(AppSettings.DefaultHotkey, loaded.Hotkey);
    }

    [Theory]
    [InlineData("Auto", InputMode.Unicode)]
    [InlineData("UnicodeOnly", InputMode.Unicode)]
    [InlineData("KeyboardOnly", InputMode.Keyboard)]
    [InlineData("keyboard", InputMode.Keyboard)]
    [InlineData("Unknown", InputMode.Unicode)]
    public void Input_modes_saved_by_earlier_versions_are_read_without_losing_other_settings(string saved, InputMode expected)
    {
        var loaded = Load($$"""{ "countdownSeconds": 7, "typing": { "mode": "{{saved}}" } }""");

        Assert.Equal(expected, loaded.Typing.Mode);
        Assert.Equal(7, loaded.CountdownSeconds);
    }

    [Theory]
    [InlineData("Ctrl+Shift+V", "Ctrl+Alt+V")]
    [InlineData("Ctrl+Alt+V", "Ctrl+Shift+V")] // Settings from before there was a resume hotkey may already use its default.
    public void The_resume_hotkey_never_equals_the_other_one(string hotkey, string expected)
    {
        var loaded = Load($$"""{ "hotkey": "{{hotkey}}", "resumeHotkey": "{{hotkey}}" }""");

        Assert.Equal(hotkey, loaded.Hotkey.ToString());
        Assert.Equal(expected, loaded.ResumeHotkey.ToString());
    }

    public void Dispose() => Directory.Delete(Path.GetDirectoryName(_path)!, recursive: true);

    private JsonSettingsStore<AppSettings> CreateStore() => new(_path, SettingsJsonContext.Default.AppSettings, TimeProvider.System);

    private AppSettings Load(string json)
    {
        File.WriteAllText(_path, json);
        var load = CreateStore().Load();
        Assert.Null(load.Problem);
        return load.Settings;
    }
}
