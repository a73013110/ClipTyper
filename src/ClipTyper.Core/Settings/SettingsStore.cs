using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClipTyper.Core.Settings;

/// <summary>Loads and saves <see cref="AppSettings"/> as JSON. A missing or damaged file yields the defaults.</summary>
public sealed class SettingsStore(string path)
{
    /// <summary>Keeps the file readable for hand editing (e.g. "Ctrl+Shift+V" instead of escaped '+').</summary>
    private static readonly SettingsJsonContext Json = new(new JsonSerializerOptions(SettingsJsonContext.Default.Options)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });

    public string Path { get; } = path ?? throw new ArgumentNullException(nameof(path));

    public static string DefaultPath { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClipTyper", "settings.json");

    public AppSettings Load()
    {
        try
        {
            using var stream = File.OpenRead(Path);
            return (JsonSerializer.Deserialize(stream, Json.AppSettings) ?? new()).Sanitized();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Writes to a temporary file first, so an interrupted save never leaves a half-written file behind.</summary>
    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!);
        var temporary = Path + ".tmp";
        using (var stream = File.Create(temporary))
        {
            JsonSerializer.Serialize(stream, settings.Sanitized(), Json.AppSettings);
        }

        File.Move(temporary, Path, overwrite: true);
    }
}

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
