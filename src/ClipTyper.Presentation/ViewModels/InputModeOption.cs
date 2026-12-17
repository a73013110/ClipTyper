using ClipTyper.Core.Input;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>An input mode as offered in settings: a short title for the switch and a sentence on when to use it.</summary>
public sealed record InputModeOption(InputMode Mode, string Title, string Description);
