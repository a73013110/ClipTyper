using System.Text.Json;
using System.Text.Json.Serialization;
using ClipTyper.Core.Input;

namespace ClipTyper.Core.Settings.Serialization;

/// <summary>Stores a <see cref="Hotkey"/> as its text form, e.g. <c>"Ctrl+Shift+V"</c>.</summary>
internal sealed class HotkeyJsonConverter : JsonConverter<Hotkey>
{
    public override Hotkey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Hotkey.TryParse(reader.GetString(), out var hotkey)
            ? hotkey
            : throw new JsonException($"Invalid hotkey '{reader.GetString()}'.");

    public override void Write(Utf8JsonWriter writer, Hotkey value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
