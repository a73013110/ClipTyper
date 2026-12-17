using ClipTyper.Core.Settings;
using ClipTyper.Presentation.Resources;

namespace ClipTyper.Presentation.Services;

/// <summary>
/// The single source of truth for the user's settings. Every change is sanitized, applied at once and saved, so a
/// crash or a forced shutdown never loses it.
/// </summary>
public sealed class SettingsService
{
    private readonly ISettingsStore _store;
    private readonly StatusService _status;

    public SettingsService(ISettingsStore store, StatusService status)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        Current = store.Load();
    }

    /// <summary>Raised after <see cref="Current"/> changes.</summary>
    public event EventHandler? Changed;

    public AppSettings Current { get; private set; }

    /// <summary>
    /// Applies <paramref name="change"/> to the current settings. Values the UI does not show (e.g. a hand-edited start
    /// delay) are kept, because the change only replaces what it names.
    /// </summary>
    /// <returns><see langword="false"/> when the sanitized result equals the current settings, so nothing changed.</returns>
    public bool Update(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var next = change(Current).Sanitized();
        if (next == Current)
        {
            return false;
        }

        Current = next;
        Changed?.Invoke(this, EventArgs.Empty);
        Save(next);
        return true;
    }

    private void Save(AppSettings settings)
    {
        try
        {
            _store.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The change still applies to this session; the previous file stays intact (the store saves atomically).
            _status.Report(Strings.Status_SettingsNotSaved.Format(ex.Message));
        }
    }
}
