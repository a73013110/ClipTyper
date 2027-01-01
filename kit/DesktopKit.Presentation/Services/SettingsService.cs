using DesktopKit.Core.Settings;
using DesktopKit.Presentation.Resources;
using Microsoft.Extensions.Logging;

namespace DesktopKit.Presentation.Services;

/// <summary>
/// The single source of truth for the user's settings. Every change is sanitized, applied at once and saved, so a
/// crash or a forced shutdown never loses it.
/// </summary>
public sealed class SettingsService<TSettings> : ISettingsService
    where TSettings : class, IAppSettings<TSettings>, new()
{
    private readonly ISettingsStore<TSettings> _store;
    private readonly StatusService _status;
    private readonly ILogger _logger;

    public SettingsService(ISettingsStore<TSettings> store, StatusService status, ILogger<SettingsService<TSettings>> logger)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var load = store.Load();
        Current = load.Settings;
        if (load.Problem is { } problem)
        {
            Report(problem);
        }
    }

    /// <summary>Raised after <see cref="Current"/> changes.</summary>
    public event EventHandler? Changed;

    public TSettings Current { get; private set; }

    ThemePreference ISettingsService.Theme => Current.Theme;

    /// <summary>
    /// Applies <paramref name="change"/> to the current settings. Values the UI does not show (e.g. one only found in the
    /// file) are kept, because the change only replaces what it names.
    /// </summary>
    /// <returns><see langword="false"/> when the sanitized result equals the current settings, so nothing changed.</returns>
    public bool Update(Func<TSettings, TSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var next = change(Current).Sanitized();
        if (next.Equals(Current))
        {
            return false;
        }

        Current = next;
        Changed?.Invoke(this, EventArgs.Empty);
        Save(next);
        return true;
    }

    private void Save(TSettings settings)
    {
        try
        {
            _store.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The change still applies to this session; the previous file stays intact (the store saves atomically).
            _logger.LogWarning(ex, "The settings were not saved.");
            _status.Report(KitStrings.Status_SettingsNotSaved.Format(ex.Message));
        }
    }

    private void Report(SettingsProblem problem)
    {
        _logger.LogWarning(problem.Cause, "The saved settings cannot be used; kept as {Backup}.", problem.Backup ?? "they are");
        _status.Report(problem is { Backup: { } backup, Line: { } line }
            ? KitStrings.Status_SettingsDamaged.Format(line, backup)
            : KitStrings.Status_SettingsUnreadable.Format(problem.Cause.Message));
    }
}
