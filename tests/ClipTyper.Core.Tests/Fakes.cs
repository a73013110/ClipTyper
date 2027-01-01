using ClipTyper.Core.Input;
using ClipTyper.Core.Typing;
using DesktopKit.Core.Input;

namespace ClipTyper.Core.Tests;

/// <summary>A small US-like layout: letters, digits and common punctuation; '€' needs AltGr; 'é' is not on it.</summary>
internal sealed class FakeUsLayout : IKeyboardLayout
{
    private const string Shifted = "~!@#$%^&*()_+{}|:\"<>?";
    private const string Unshifted = @"`1234567890-=[]\;',./";

    public int Lookups { get; private set; }

    public bool TryMap(char character, out KeyChord chord)
    {
        Lookups++;
        chord = default;
        if (character is >= 'a' and <= 'z')
        {
            chord = new KeyChord((ushort)char.ToUpperInvariant(character), (ushort)character, false, KeyModifiers.None);
        }
        else if (character is >= 'A' and <= 'Z')
        {
            chord = new KeyChord(character, character, false, KeyModifiers.Shift);
        }
        else if (character is >= '0' and <= '9' or ' ')
        {
            chord = new KeyChord(character, character, false, KeyModifiers.None);
        }
        else if (Unshifted.Contains(character))
        {
            chord = new KeyChord(0xBA, character, false, KeyModifiers.None);
        }
        else if (Shifted.Contains(character))
        {
            chord = new KeyChord(0xBA, character, false, KeyModifiers.Shift);
        }
        else if (character == (char)0x20AC)
        {
            chord = new KeyChord('E', 'E', false, KeyModifiers.Control | KeyModifiers.Alt);
        }
        else
        {
            return false;
        }

        return true;
    }
}

internal sealed class RecordingSender : IKeySender
{
    public List<Keystroke> Sent { get; } = [];

    /// <summary>Refuse every keystroke from this index on.</summary>
    public int BlockFrom { get; set; } = int.MaxValue;

    /// <summary>Invoked after each accepted keystroke with the number sent so far.</summary>
    public Action<int>? AfterSend { get; set; }

    public bool Send(in Keystroke keystroke)
    {
        if (Sent.Count >= BlockFrom)
        {
            return false;
        }

        Sent.Add(keystroke);
        AfterSend?.Invoke(Sent.Count);
        return true;
    }
}

internal sealed class RecordingPacer(CancellationToken cancellationToken = default) : IPacer
{
    public List<int> Waits { get; } = [];

    public bool Disposed { get; private set; }

    public bool Wait(int milliseconds)
    {
        Waits.Add(milliseconds);
        return !cancellationToken.IsCancellationRequested;
    }

    public void Dispose() => Disposed = true;
}

internal sealed class FakePlatform : ITypingPlatform
{
    public static readonly TargetWindow Editor = new(42, "Remote Desktop", false);

    public RecordingSender Sender { get; } = new();

    public RecordingPacer? Pacer { get; private set; }

    public TargetWindow? Foreground { get; set; } = Editor;

    public bool KeysReleased { get; set; } = true;

    public Action<TypingOutcome>? Interrupt { get; private set; }

    public bool MonitorActive { get; private set; }

    public IKeySender KeySender => Sender;

    public Task<bool> WaitForKeysReleasedAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        Task.FromResult(KeysReleased);

    public TargetWindow? GetForegroundWindow() => Foreground;

    public bool HasFocus(TargetWindow target) => Foreground == target;

    public IKeyboardLayout GetKeyboardLayout(TargetWindow target) => new FakeUsLayout();

    public IPacer CreatePacer(CancellationToken cancellationToken) => Pacer = new RecordingPacer(cancellationToken);

    /// <summary>Whether the target's input method is suspended right now.</summary>
    public bool InputMethodSuspended { get; private set; }

    /// <summary>Every window whose input method was suspended, in order.</summary>
    public List<TargetWindow> SuspendedTargets { get; } = [];

    public IDisposable SuspendInputMethod(TargetWindow target)
    {
        SuspendedTargets.Add(target);
        InputMethodSuspended = true;
        return new Release(() => InputMethodSuspended = false);
    }

    public IAsyncDisposable MonitorUserInput(Action<TypingOutcome> onInterrupt)
    {
        Interrupt = onInterrupt;
        MonitorActive = true;
        return new Release(() => MonitorActive = false);
    }

    private sealed class Release(Action release) : IDisposable, IAsyncDisposable
    {
        public void Dispose() => release();

        public ValueTask DisposeAsync()
        {
            release();
            return ValueTask.CompletedTask;
        }
    }
}
