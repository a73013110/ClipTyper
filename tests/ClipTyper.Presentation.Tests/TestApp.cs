using ClipTyper.Core.Settings;
using ClipTyper.Core.Tests;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Services;
using DesktopKit.Presentation.Services;
using DesktopKit.Testing;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace ClipTyper.Presentation.Tests;

/// <summary>The presentation layer wired to fakes, as the composition root wires it to Windows.</summary>
internal sealed class TestApp
{
    public TestApp(AppSettings? settings = null)
    {
        Store = new InMemorySettingsStore<AppSettings>(settings);
        Settings = Store.CreateService(Status);
        Typing = new TypingService(
            new TypingCoordinator(Platform, Time), Clipboard, Settings, Status, Time, NullLogger<TypingService>.Instance);
        HotkeyManager = new HotkeyManager(GlobalHotkeys, Status);
        Hotkeys = new HotkeyService(HotkeyManager, Settings, Typing);
    }

    public FakeTimeProvider Time { get; } = new();

    public FakePlatform Platform { get; } = new();

    public FakeClipboard Clipboard { get; } = new();

    public FakeGlobalHotkeys GlobalHotkeys { get; } = new();

    public FakeLoginStartup LoginStartup { get; } = new();

    public InMemorySettingsStore<AppSettings> Store { get; }

    public StatusService Status { get; } = new();

    public SettingsService<AppSettings> Settings { get; }

    public TypingService Typing { get; }

    public HotkeyManager HotkeyManager { get; }

    public HotkeyService Hotkeys { get; }

    /// <summary>Settings without the delay before typing, so a test need not advance the clock to get past it.</summary>
    public static AppSettings NoStartDelay { get; } = new()
    {
        CountdownSeconds = 2,
        Typing = new TypingOptions { Pacing = new PacingOptions { StartDelayMs = 0 } },
    };

    /// <summary>What has been typed into the target so far.</summary>
    public string TypedText => string.Concat(Platform.Sender.Sent.Select(keystroke => keystroke.Character.ToString()));

    /// <summary>The user presses a key after each of these numbers of typed characters.</summary>
    public void InterruptAfter(params int[] counts) => Platform.Sender.AfterSend = count =>
    {
        if (counts.Contains(count))
        {
            Platform.Interrupt!(TypingOutcome.InterruptedByInput);
        }
    };

    /// <summary>
    /// Advances the clock and lets what waited for it go on. Use inside <see cref="UiContext.Run"/>: the services belong on
    /// one thread, and only there does a progress report never overtake what comes after it.
    /// </summary>
    public async Task AdvanceAsync(TimeSpan time)
    {
        Time.Advance(time);
        await Task.Yield();
    }
}
