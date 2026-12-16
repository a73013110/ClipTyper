using System.Text.Json.Serialization;
using ClipTyper.Core.Input;
using ClipTyper.Core.Settings;
using ClipTyper.Core.Text;

namespace ClipTyper.Core.Typing;

public sealed record TypingOptions
{
    public const int MaxAllowedLength = 1_000_000;

    [JsonConverter(typeof(InputModeJsonConverter))]
    public InputMode Mode { get; set; } = InputMode.Unicode;

    public TextOptions Text { get; set; } = new();

    public PacingOptions Pacing { get; set; } = new();

    /// <summary>
    /// Press Esc before each Enter and Tab so a code editor's open completion list (SSMS IntelliSense, for one)
    /// closes instead of taking the key. Leave it off for consoles, where Esc clears the line being typed.
    /// </summary>
    public bool CloseCompletionLists { get; set; }

    /// <summary>Longest text (before normalisation) that will be typed; protects against pasting a huge clipboard by accident.</summary>
    public int MaxLength { get; set; } = 50_000;

    public TypingOptions Sanitized() => this with
    {
        Mode = Enum.IsDefined(Mode) ? Mode : InputMode.Unicode,
        Text = (Text ?? new()).Sanitized(),
        Pacing = (Pacing ?? new()).Sanitized(),
        MaxLength = Math.Clamp(MaxLength, 1, MaxAllowedLength),
    };
}
