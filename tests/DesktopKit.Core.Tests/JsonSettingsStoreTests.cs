using System.Text.Json;
using DesktopKit.Core.Input;
using DesktopKit.Core.Settings;
using Microsoft.Extensions.Time.Testing;

namespace DesktopKit.Core.Tests;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("desktopkit-tests").FullName;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2027, 1, 2, 3, 4, 5, TimeSpan.Zero));

    private string SettingsPath => Path.Combine(_directory, "sub", "settings.json");

    private string BackupPath => Path.Combine(_directory, "sub", "settings.damaged-20270102-030405.json");

    [Fact]
    public void Without_a_file_the_defaults_apply_and_nothing_is_wrong()
    {
        var load = CreateStore().Load();

        Assert.Equal(new SampleSettings(), load.Settings);
        Assert.Null(load.Problem);
    }

    [Fact]
    public void Saved_settings_round_trip_in_a_form_people_can_read()
    {
        var settings = new SampleSettings { Theme = ThemePreference.Dark, Hotkey = Hotkey.Parse("Ctrl+Shift+F8"), Count = 7 };

        CreateStore().Save(settings);

        Assert.Equal(new SettingsLoad<SampleSettings>(settings), CreateStore().Load());
        var json = File.ReadAllText(SettingsPath);
        Assert.Contains("\"hotkey\": \"Ctrl+Shift+F8\"", json);
        Assert.Contains("\"theme\": \"Dark\"", json);
    }

    [Fact]
    public void A_damaged_file_gives_the_defaults_and_is_kept_under_another_name()
    {
        const string Damaged = "{\n  \"count\": 5\n  \"theme\": \"Dark\"\n}";
        Write(Damaged);

        var load = CreateStore().Load();

        Assert.Equal(new SampleSettings(), load.Settings);
        Assert.IsType<JsonException>(load.Problem?.Cause, exactMatch: false);
        Assert.Equal(3, load.Problem!.Line);
        Assert.Equal(BackupPath, load.Problem.Backup);
        Assert.Equal(Damaged, File.ReadAllText(BackupPath));
        Assert.False(File.Exists(SettingsPath));
    }

    [Fact]
    public void A_file_in_use_gives_the_defaults_and_is_kept_when_something_is_saved()
    {
        const string Content = "{ \"count\": 5 }";
        Write(Content);
        var store = CreateStore();
        SettingsLoad<SampleSettings> load;
        using (new FileStream(SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            load = store.Load();
        }

        Assert.Equal(new SampleSettings(), load.Settings);
        Assert.NotNull(load.Problem);
        Assert.Null(load.Problem.Backup);
        Assert.Equal(Content, File.ReadAllText(SettingsPath));

        store.Save(load.Settings with { Count = 9 });

        Assert.Equal(Content, File.ReadAllText(BackupPath));
        Assert.Equal(9, CreateStore().Load().Settings.Count);
    }

    [Theory]
    [InlineData("""{ "count": 99 }""", 10, "Ctrl+Alt+S", ThemePreference.System)]
    [InlineData("""{ "count": 7, "hotkey": "Nope+Q", "theme": "Sepia" }""", 7, "Ctrl+Alt+S", ThemePreference.System)]
    [InlineData("""{ "count": 7, "hotkey": null, "theme": 3 }""", 7, "Ctrl+Alt+S", ThemePreference.System)]
    [InlineData("""{ "count": 7, "hotkey": ["Ctrl"], "theme": "dark", "added": "later", }""", 7, "Ctrl+Alt+S", ThemePreference.Dark)]
    [InlineData("// by hand\n{ }", 3, "Ctrl+Alt+S", ThemePreference.System)]
    public void A_value_that_means_nothing_costs_only_itself(string json, int count, string hotkey, ThemePreference theme)
    {
        Write(json);

        var load = CreateStore().Load();

        Assert.Null(load.Problem);
        Assert.Equal(new SampleSettings { Count = count, Hotkey = Hotkey.Parse(hotkey), Theme = theme }, load.Settings);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private JsonSettingsStore<SampleSettings> CreateStore() => new(SettingsPath, SampleJsonContext.Default.SampleSettings, _time);

    private void Write(string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, json);
    }
}
