using ClipTyper.Core.Settings;
using ClipTyper.Core.Tests;
using ClipTyper.Core.Typing;
using ClipTyper.Presentation.Services;
using Microsoft.Extensions.Time.Testing;

namespace ClipTyper.Presentation.Tests;

/// <summary>The presentation layer wired to fakes, as the composition root wires it to Windows.</summary>
internal sealed class TestApp
{
    public TestApp(AppSettings? settings = null)
    {
        Store = new InMemorySettingsStore(settings);
        Settings = new SettingsService(Store, Status);
        Typing = new TypingService(new TypingCoordinator(Platform, Time), Clipboard, Settings, Status, Time);
        Hotkeys = new HotkeyService(GlobalHotkey, Settings, Typing, Status);
    }

    public FakeTimeProvider Time { get; } = new();

    public FakePlatform Platform { get; } = new();

    public FakeClipboard Clipboard { get; } = new();

    public FakeGlobalHotkey GlobalHotkey { get; } = new();

    public InMemorySettingsStore Store { get; }

    public StatusService Status { get; } = new();

    public SettingsService Settings { get; }

    public TypingService Typing { get; }

    public HotkeyService Hotkeys { get; }

    /// <summary>
    /// Runs a test with no synchronization context, as the services would run without a UI dispatcher: whatever waits on
    /// the fake clock resumes inside <see cref="FakeTimeProvider.Advance"/>, so a test can check the state right after it.
    /// </summary>
    public static Task RunOnClock(Func<Task> test) => Task.Run(test);
}
