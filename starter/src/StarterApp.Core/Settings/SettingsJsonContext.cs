using System.Text.Json;
using System.Text.Json.Serialization;
using DesktopKit.Core.Settings;
using DesktopKit.Core.Settings.Serialization;

namespace StarterApp.Core.Settings;

/// <summary>Source-generated JSON metadata for the settings file.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    Converters = [typeof(HotkeyJsonConverter), typeof(TolerantEnumJsonConverter<ThemePreference>)])]
[JsonSerializable(typeof(AppSettings))]
public sealed partial class SettingsJsonContext : JsonSerializerContext;
