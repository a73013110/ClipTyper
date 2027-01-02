using Microsoft.UI.Xaml;

namespace DesktopKit.UI.Controls;

/// <summary>
/// When something is shown, for compiled bindings that take a function: <c>Visibility="{x:Bind ui:Show.WhenText(ViewModel.Summary), Mode=OneWay}"</c>.
/// A <see cref="bool"/> alone needs none of these, as <c>x:Bind</c> turns it into a <see cref="Visibility"/> by itself.
/// </summary>
public static class Show
{
    /// <summary>Shown while <paramref name="shown"/> and not while <paramref name="hidden"/>.</summary>
    public static Visibility WhenNot(bool shown, bool hidden) => When(shown && !hidden);

    public static Visibility WhenText(string? text) => When(!string.IsNullOrEmpty(text));

    public static Visibility WhenNoText(string? text) => When(string.IsNullOrEmpty(text));

    public static Visibility WhenAny(object? value) => When(value is not null);

    private static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
}
