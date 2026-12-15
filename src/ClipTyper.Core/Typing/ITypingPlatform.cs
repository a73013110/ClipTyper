using ClipTyper.Core.Input;

namespace ClipTyper.Core.Typing;

/// <summary>The window that receives the typed text.</summary>
public sealed record TargetWindow(nint Handle, string Title, bool IsOwnProcess);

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

    bool IsForeground(TargetWindow target);

    /// <summary>The keyboard layout (and lock-key state) the target window will interpret key presses with.</summary>
    IKeyboardLayout GetKeyboardLayout(TargetWindow target);

    IPacer CreatePacer(CancellationToken cancellationToken);

    /// <summary>
    /// Watches the user's real keyboard and mouse until disposed and reports any key press or click.
    /// Injected input is ignored. Key presses are kept away from the target window.
    /// </summary>
    IDisposable MonitorUserInput(Action<TypingOutcome> onInterrupt);
}
