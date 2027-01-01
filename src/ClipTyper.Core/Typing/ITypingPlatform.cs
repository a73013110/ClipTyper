using ClipTyper.Core.Input;

namespace ClipTyper.Core.Typing;

/// <summary>The window that receives the typed text. A platform can derive from it to remember more about the window.</summary>
public record TargetWindow(nint Handle, string Title, bool IsOwnProcess);

/// <summary>Injects keystrokes.</summary>
public interface IKeySender
{
    /// <summary>Injects the keystroke atomically (modifier, key down, key up). Returns <see langword="false"/> if the system refused it.</summary>
    bool Send(in Keystroke keystroke);
}

/// <summary>Precise, cancellable waits for one typing session.</summary>
public interface IPacer : IDisposable
{
    /// <summary>Waits the given time. Returns <see langword="false"/> as soon as the session's token is cancelled.</summary>
    bool Wait(int milliseconds);
}

/// <summary>The operating-system services a typing session needs.</summary>
public interface ITypingPlatform
{
    IKeySender KeySender { get; }

    /// <summary>Completes with <see langword="true"/> once no key is held down, or <see langword="false"/> on timeout.</summary>
    Task<bool> WaitForKeysReleasedAsync(TimeSpan timeout, CancellationToken cancellationToken);

    TargetWindow? GetForegroundWindow();

    /// <summary>
    /// Whether a key pressed now reaches the target: it is the foreground window, and the control that had the focus in it
    /// has not lost it, as happens just before another window comes forward.
    /// </summary>
    bool HasFocus(TargetWindow target);

    /// <summary>The keyboard layout (and lock-key state) the target window will interpret key presses with.</summary>
    IKeyboardLayout GetKeyboardLayout(TargetWindow target);

    IPacer CreatePacer(CancellationToken cancellationToken);

    /// <summary>
    /// Turns the target window's input method (IME) off until disposed, then turns it back on. While on, an input
    /// method treats typed characters as its own input: it holds some of them (such as full-width punctuation) in
    /// an uncommitted composition, which later text is typed in front of and which only a later Enter commits.
    /// Does nothing when the target has no input method open.
    /// </summary>
    IDisposable SuspendInputMethod(TargetWindow target);

    /// <summary>
    /// Watches the user's real keyboard and mouse until disposed and reports any key press or click. Injected input is
    /// ignored. Key presses are kept away from the target window; disposing waits until the keys kept away so far are
    /// released, so the rest of a combination or a repeating key does not slip through once typing has stopped.
    /// </summary>
    IAsyncDisposable MonitorUserInput(Action<TypingOutcome> onInterrupt);
}
