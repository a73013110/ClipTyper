using DesktopKit.Core.Settings;

namespace DesktopKit.Presentation.Services;

/// <summary>What the parts that serve every app need of its settings, whatever else these hold.</summary>
public interface ISettingsService
{
    ThemePreference Theme { get; }

    /// <summary>Raised after any setting changes.</summary>
    event EventHandler? Changed;
}
