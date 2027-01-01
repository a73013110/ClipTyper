using System.Text.Json;
using System.Text.Json.Serialization;
using DesktopKit.Core.Input;

namespace DesktopKit.Core.Settings.Serialization;

/// <summary>
/// Stores a <see cref="Hotkey"/> as its text form, e.g. <c>"Ctrl+Shift+V"</c>. Anything else becomes an invalid hotkey, which
/// <see cref="IAppSettings{TSelf}.Sanitized"/> replaces, instead of costing the user the rest of their settings.
/// </summary>
public sealed class HotkeyJsonConverter : JsonConverter<Hotkey>
{
    public override bool HandleNull => true;

    public override Hotkey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return Hotkey.TryParse(reader.GetString(), out var hotkey) ? hotkey : default;
        }

        reader.Skip();
        return default;
    }

    public override void Write(Utf8JsonWriter writer, Hotkey value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
