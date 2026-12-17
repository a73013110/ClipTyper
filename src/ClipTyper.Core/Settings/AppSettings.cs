using ClipTyper.Core.Input;
using ClipTyper.Core.Typing;

namespace ClipTyper.Core.Settings;

/// <remarks>
/// Settings types use settable properties so the JSON source generator keeps the defaults of values missing from
/// the file (it would reset init-only properties to zero). Treat instances as values: change them with <c>with</c>.
/// </remarks>
public sealed record AppSettings
{
    public const int MaxCountdownSeconds = 30;

    public Hotkey Hotkey { get; set; } = Hotkey.Default;

    /// <summary>Seconds between "send" in the editor and the first character, to switch to the target window.</summary>
    public int CountdownSeconds { get; set; } = 3;

    public TypingOptions Typing { get; set; } = new();

    public AppSettings Sanitized() => this with
    {
        Hotkey = Hotkey.IsValid ? Hotkey : Hotkey.Default,
        CountdownSeconds = Math.Clamp(CountdownSeconds, 0, MaxCountdownSeconds),
        Typing = (Typing ?? new()).Sanitized(),
    };
}
