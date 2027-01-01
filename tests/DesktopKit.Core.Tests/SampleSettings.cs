using System.Text.Json;
using System.Text.Json.Serialization;
using DesktopKit.Core.Input;
using DesktopKit.Core.Settings;
using DesktopKit.Core.Settings.Serialization;

namespace DesktopKit.Core.Tests;

/// <summary>The settings of an imaginary app.</summary>
public sealed record SampleSettings : IAppSettings<SampleSettings>
{
    public static Hotkey DefaultHotkey { get; } = Hotkey.Parse("Ctrl+Alt+S");

    public ThemePreference Theme { get; set; }

    public Hotkey Hotkey { get; set; } = DefaultHotkey;

    public int Count { get; set; } = 3;

    public SampleSettings WithTheme(ThemePreference theme) => this with { Theme = theme };

    public SampleSettings Sanitized() => this with
    {
        Hotkey = Hotkey.IsValid ? Hotkey : DefaultHotkey,
        Count = Math.Clamp(Count, 0, 10),
    };
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    Converters = [typeof(HotkeyJsonConverter), typeof(TolerantEnumJsonConverter<ThemePreference>)])]
[JsonSerializable(typeof(SampleSettings))]
internal sealed partial class SampleJsonContext : JsonSerializerContext;
