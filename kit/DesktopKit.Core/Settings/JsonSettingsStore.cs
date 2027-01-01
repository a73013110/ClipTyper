using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace DesktopKit.Core.Settings;

/// <summary>
/// Stores settings as a JSON file that people can edit. A file that cannot be used is never lost: it is renamed, or, when
/// even that fails, left alone until the next save, which renames it first.
/// </summary>
/// <param name="path">The file. Its folder is created when something is saved.</param>
/// <param name="json">From the app's source-generated <see cref="System.Text.Json.Serialization.JsonSerializerContext"/>.</param>
/// <param name="time">Dates the names of the files kept aside.</param>
public sealed class JsonSettingsStore<TSettings>(string path, JsonTypeInfo<TSettings> json, TimeProvider time) : ISettingsStore<TSettings>
    where TSettings : class, IAppSettings<TSettings>, new()
{
    /// <summary>Keeps the file readable for hand editing (e.g. "Ctrl+Shift+V" instead of an escaped '+').</summary>
    private static readonly JsonWriterOptions Readable = new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly string _path = Path.GetFullPath(path);
    private readonly JsonTypeInfo<TSettings> _json = json ?? throw new ArgumentNullException(nameof(json));
    private readonly TimeProvider _time = time ?? throw new ArgumentNullException(nameof(time));
    private bool _isUnusable;

    public SettingsLoad<TSettings> Load()
    {
        try
        {
            using var stream = File.OpenRead(_path);
            return new((JsonSerializer.Deserialize(stream, _json) ?? new()).Sanitized());
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(new TSettings().Sanitized());
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _isUnusable = true;
            return new(new TSettings().Sanitized(), new SettingsProblem(ex, (ex as JsonException)?.LineNumber + 1, TryKeepAside(ex)));
        }
    }

    /// <summary>Writes to a temporary file first, so an interrupted save never leaves a half-written file behind.</summary>
    public void Save(TSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporary = _path + ".tmp";
        using (var stream = File.Create(temporary))
        {
            using (var writer = new Utf8JsonWriter(stream, Readable))
            {
                JsonSerializer.Serialize(writer, settings.Sanitized(), _json);
            }

            // Onto the disk before the rename is, or a power cut can leave the new name with nothing in it.
            stream.Flush(flushToDisk: true);
        }

        if (_isUnusable)
        {
            _ = KeepAside();
        }

        File.Move(temporary, _path, overwrite: true);
    }

    /// <summary>A file that could not even be opened may be fine, and only in use: it stays until there is something to save.</summary>
    private string? TryKeepAside(Exception cause)
    {
        if (cause is not JsonException)
        {
            return null;
        }

        try
        {
            return KeepAside();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private string? KeepAside()
    {
        string? backup = null;
        if (File.Exists(_path))
        {
            var stamp = _time.GetLocalNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            backup = Path.Combine(
                Path.GetDirectoryName(_path)!, $"{Path.GetFileNameWithoutExtension(_path)}.damaged-{stamp}{Path.GetExtension(_path)}");
            File.Move(_path, backup, overwrite: true);
        }

        _isUnusable = false;
        return backup;
    }
}
