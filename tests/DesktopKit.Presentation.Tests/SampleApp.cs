using System.Text;
using DesktopKit.Core;
using DesktopKit.Core.Input;
using DesktopKit.Core.Licensing;
using DesktopKit.Core.Settings;
using DesktopKit.Presentation.Services;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.Testing;

namespace DesktopKit.Presentation.Tests;

/// <summary>The settings of an imaginary app with two hotkeys.</summary>
internal sealed record SampleSettings : IAppSettings<SampleSettings>
{
    public ThemePreference Theme { get; init; }

    public Hotkey Open { get; init; } = Hotkey.Parse("Ctrl+Alt+O");

    public Hotkey Close { get; init; } = Hotkey.Parse("Ctrl+Alt+C");

    public int Count { get; init; } = 3;

    public SampleSettings WithTheme(ThemePreference theme) => this with { Theme = theme };

    public SampleSettings Sanitized() => this with { Count = Math.Clamp(Count, 0, 10) };
}

/// <summary>The shared services wired to stand-ins, as an app wires them to Windows.</summary>
internal sealed class SampleApp
{
    public SampleApp(SampleSettings? settings = null, SettingsProblem? problem = null)
    {
        Store = new InMemorySettingsStore<SampleSettings>(settings, problem);
        Settings = Store.CreateService(Status);
        Hotkeys = new HotkeyManager(GlobalHotkeys, Status);
        Licenses = new LicensesViewModel(new LicenseCatalog(name => new MemoryStream(Encoding.UTF8.GetBytes(name switch
        {
            "licenses/index.tsv" => "MyApp\t1.2.3\tMIT\tCopyright © me\thttps://example.com/me/my-app\t\tA\n"
                + "Package\t4.5.6\t\t© them\t\thttps://example.com/terms\t\n",
            _ => "Do as you like.",
        }))), Browser, Status);
    }

    public FakeGlobalHotkeys GlobalHotkeys { get; } = new();

    public FakeLoginStartup LoginStartup { get; } = new();

    public FakeWebBrowser Browser { get; } = new();

    public AppInfo Info { get; } = new(
        "MyApp", "Does things.", "1.2.3", "0123456789abcdef", "Copyright © me", "MIT", new Uri("https://example.com/me/my-app"));

    /// <summary>Of the app, and of a package that only says where its terms are.</summary>
    public LicensesViewModel Licenses { get; }

    public InMemorySettingsStore<SampleSettings> Store { get; }

    public StatusService Status { get; } = new();

    public SettingsService<SampleSettings> Settings { get; }

    public HotkeyManager Hotkeys { get; }
}
