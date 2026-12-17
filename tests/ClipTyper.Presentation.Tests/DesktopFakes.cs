using ClipTyper.Core.Desktop;
using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;

namespace ClipTyper.Presentation.Tests;

internal sealed class InMemorySettingsStore(AppSettings? initial = null) : ISettingsStore
{
    public AppSettings? Saved { get; private set; }

    public int Saves { get; private set; }

    public Exception? SaveFailure { get; set; }

    public AppSettings Load() => (initial ?? new AppSettings()).Sanitized();

    public void Save(AppSettings settings)
    {
        if (SaveFailure is not null)
        {
            throw SaveFailure;
        }

        Saved = settings;
        Saves++;
    }
}

internal sealed class FakeClipboard : IClipboard
{
    public string? Text { get; set; }

    public Task<string?> GetTextAsync(CancellationToken cancellationToken = default) => Task.FromResult(Text);
}

internal sealed class FakeGlobalHotkey : IGlobalHotkey
{
    public event EventHandler? Pressed;

    public Hotkey? Current { get; private set; }

    /// <summary>Combinations another program holds: registering them fails.</summary>
    public HashSet<Hotkey> Taken { get; } = [];

    public List<Hotkey> Registrations { get; } = [];

    public bool Register(Hotkey hotkey)
    {
        Registrations.Add(hotkey);
        Current = Taken.Contains(hotkey) ? null : hotkey;
        return Current is not null;
    }

    public void Unregister() => Current = null;

    public void Press() => Pressed?.Invoke(this, EventArgs.Empty);
}
