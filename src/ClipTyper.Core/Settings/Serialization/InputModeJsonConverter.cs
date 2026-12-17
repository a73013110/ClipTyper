using System.Text.Json;
using System.Text.Json.Serialization;
using ClipTyper.Core.Input;

namespace ClipTyper.Core.Settings.Serialization;

/// <summary>
/// Reads <see cref="InputMode"/> by name, including the names earlier versions saved ("Auto", "UnicodeOnly",
/// "KeyboardOnly"), so an upgrade keeps the user's choice and the rest of their settings. An unknown name means
/// the default.
/// </summary>
internal sealed class InputModeJsonConverter : JsonConverter<InputMode>
{
    public override InputMode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            reader.Skip();
            return InputMode.Unicode;
        }

        var name = reader.GetString();
        return string.Equals(name, nameof(InputMode.Keyboard), StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "KeyboardOnly", StringComparison.OrdinalIgnoreCase)
            ? InputMode.Keyboard
            : InputMode.Unicode;
    }

    public override void Write(Utf8JsonWriter writer, InputMode value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
