namespace DesktopKit.Presentation.ViewModels;

/// <summary>One of a few values a setting offers: a short title for the switch and, if needed, a sentence on when to use it.</summary>
public sealed record ChoiceOption<T>(T Value, string Title, string? Description = null);
