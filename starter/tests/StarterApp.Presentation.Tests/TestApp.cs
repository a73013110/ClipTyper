using DesktopKit.Core;
using DesktopKit.Presentation.Services;
using DesktopKit.Testing;
using StarterApp.Core.Settings;

namespace StarterApp.Presentation.Tests;

/// <summary>The presentation layer wired to fakes, as the composition root wires it to Windows.</summary>
internal sealed class TestApp
{
    public TestApp(AppSettings? settings = null)
    {
        Store = new InMemorySettingsStore<AppSettings>(settings);
        Settings = Store.CreateService(Status);
        Hotkeys = new HotkeyManager(GlobalHotkeys, Status);
    }

    public AppInfo Info { get; } = new(
        "StarterApp", "Does things.", "1.2.3", null, "Copyright © me", "MIT", new Uri("https://example.com/me/my-app"));

    public FakeGlobalHotkeys GlobalHotkeys { get; } = new();

    public FakeLoginStartup LoginStartup { get; } = new();

    public InMemorySettingsStore<AppSettings> Store { get; }

    public StatusService Status { get; } = new();

    public SettingsService<AppSettings> Settings { get; }

    public HotkeyManager Hotkeys { get; }

    public WindowService Window { get; } = new();
}
