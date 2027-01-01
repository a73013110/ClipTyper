using System.Text.Json;
using System.Text.Json.Serialization;
using DesktopKit.Core.Settings;
using DesktopKit.Core.Settings.Serialization;

namespace ClipTyper.Core.Settings.Serialization;

/// <summary>
/// Source-generated JSON metadata for the settings file. Converters for domain value types are registered here,
/// so the domain types themselves carry no serialization attributes.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    Converters = [typeof(HotkeyJsonConverter), typeof(InputModeJsonConverter), typeof(TolerantEnumJsonConverter<ThemePreference>)])]
[JsonSerializable(typeof(AppSettings))]
public sealed partial class SettingsJsonContext : JsonSerializerContext;
