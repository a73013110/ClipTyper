using Microsoft.UI.Xaml;

namespace DesktopKit.UI.Controls;

/// <summary>
/// When something is shown, for compiled bindings that take a function: <c>Visibility="{x:Bind ui:Show.Unless(ViewModel.IsBusy), Mode=OneWay}"</c>.
/// A <see cref="bool"/> alone needs none of these, as <c>x:Bind</c> turns it into a <see cref="Visibility"/> by itself.
/// </summary>
public static class Show
{
    public static Visibility Unless(bool condition) => condition ? Visibility.Collapsed : Visibility.Visible;

    public static Visibility WhenAll(bool first, bool second) => first && second ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility WhenNeither(bool first, bool second) => first || second ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>Shown while <paramref name="shown"/> and not while <paramref name="hidden"/>.</summary>
    public static Visibility WhenNot(bool shown, bool hidden) => shown && !hidden ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility WhenText(string? text) => string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
}
