using DesktopKit.Core.Settings;
using DesktopKit.Presentation.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace DesktopKit.Testing;

/// <summary>Keeps settings in memory.</summary>
public sealed class InMemorySettingsStore<TSettings>(TSettings? initial = null, SettingsProblem? problem = null) : ISettingsStore<TSettings>
    where TSettings : class, IAppSettings<TSettings>, new()
{
    public TSettings? Saved { get; private set; }

    public int Saves { get; private set; }

    public Exception? SaveFailure { get; set; }

    public SettingsLoad<TSettings> Load() => new((initial ?? new TSettings()).Sanitized(), problem);

    public void Save(TSettings settings)
    {
        if (SaveFailure is not null)
        {
            throw SaveFailure;
        }

        Saved = settings;
        Saves++;
    }

    /// <summary>The settings service an app would have with this store.</summary>
    public SettingsService<TSettings> CreateService(StatusService status) =>
        new(this, status, NullLogger<SettingsService<TSettings>>.Instance);
}
