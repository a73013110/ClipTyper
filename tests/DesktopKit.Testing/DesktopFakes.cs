using DesktopKit.Core.Desktop;
using DesktopKit.Core.Input;

namespace DesktopKit.Testing;

public sealed class FakeClipboard : IClipboard
{
    public string? Text { get; set; }

    public Task<string?> GetTextAsync(CancellationToken cancellationToken = default) => Task.FromResult(Text);
}

public sealed class FakeGlobalHotkeys : IGlobalHotkeys
{
    private readonly Dictionary<Hotkey, Action> _active = [];

    /// <summary>Combinations another program holds: registering them fails.</summary>
    public HashSet<Hotkey> Taken { get; } = [];

    /// <summary>Every attempt to register, in order.</summary>
    public List<Hotkey> Registrations { get; } = [];

    /// <summary>The combinations registered now.</summary>
    public IReadOnlyCollection<Hotkey> Active => _active.Keys;

    public IDisposable? Register(Hotkey hotkey, Action pressed)
    {
        Registrations.Add(hotkey);
        return !Taken.Contains(hotkey) && _active.TryAdd(hotkey, pressed) ? new Registration(this, hotkey) : null;
    }

    /// <summary>Presses a combination, which does nothing unless it is registered.</summary>
    public void Press(Hotkey hotkey) => _active.GetValueOrDefault(hotkey)?.Invoke();

    private sealed class Registration(FakeGlobalHotkeys owner, Hotkey hotkey) : IDisposable
    {
        public void Dispose() => owner._active.Remove(hotkey);
    }
}

public sealed class FakeWebBrowser : IWebBrowser
{
    /// <summary>Every page opened, in order.</summary>
    public List<Uri> Opened { get; } = [];

    public bool IsMissing { get; set; }

    public bool Open(Uri address)
    {
        if (!IsMissing)
        {
            Opened.Add(address);
        }

        return !IsMissing;
    }
}

public sealed class FakeLoginStartup : ILoginStartup
{
    public bool IsEnabled { get; set; }

    public Exception? Failure { get; set; }

    public void SetEnabled(bool enabled) => IsEnabled = Failure is null ? enabled : throw Failure;

    public void Repair()
    {
    }
}
