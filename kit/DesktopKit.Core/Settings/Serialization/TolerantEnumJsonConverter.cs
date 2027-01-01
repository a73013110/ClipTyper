using System.Text.Json;
using System.Text.Json.Serialization;

namespace DesktopKit.Core.Settings.Serialization;

/// <summary>
/// Stores an enum by name. An unknown name, such as a typo made by hand or a value from a newer version, means the enum's
/// default instead of costing the user the rest of their settings.
/// </summary>
public class TolerantEnumJsonConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    public override bool HandleNull => true;

    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return Parse(reader.GetString()!);
        }

        reader.Skip();
        return default;
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());

    /// <summary>The value with this name; override to also accept names that earlier versions saved.</summary>
    protected virtual TEnum Parse(string name) =>
        Enum.TryParse<TEnum>(name, ignoreCase: true, out var value) && Enum.IsDefined(value) ? value : default;
}
