using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClipTyper.Core.Settings.Serialization;

/// <summary>
/// Source-generated JSON metadata for the settings file. Converters for domain value types are registered here,
/// so the domain types themselves carry no serialization attributes.
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    Converters = [typeof(HotkeyJsonConverter), typeof(InputModeJsonConverter), typeof(ThemePreferenceJsonConverter)])]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
